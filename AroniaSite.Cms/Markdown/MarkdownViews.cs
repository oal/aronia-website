using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Aronia;
using Aronia.AspNetCore;
using Aronia.Content;
using Aronia.Query;
using Aronia.RateLimits;
using Aronia.Razor;
using Aronia.Reading;
using AroniaSite.Cms.Blog;
using AroniaSite.Cms.Docs;
using AroniaSite.Model;

namespace AroniaSite.Cms;

/// <summary>
/// Plain Markdown views of the site's pages, for agents: every page has one at its path plus <c>.md</c>
/// (<c>/docs/topics/routes</c> → <c>/docs/topics/routes.md</c>, the front page at <c>/index.md</c>), and <c>/llms.txt</c>
/// lists the docs. Links are absolute, and a link to a page that has a Markdown view points at
/// that view. They read the published site, and carry their reads' cache tags as pages do.
/// </summary>
public static partial class MarkdownViews
{
    private const string MarkdownType = "text/markdown; charset=utf-8";
    private const string TextType = "text/plain; charset=utf-8";
    private const string Locale = "en";

    /// <summary>The Aronia version this site builds against, for the commands in the agent note.</summary>
    private static readonly string AroniaVersion =
        typeof(MarkdownViews).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == "AroniaVersion")?.Value ?? "latest";

    /// <summary>
    /// A note for agents that only have the web address. It has no Markdown links, so Aronia's docs import, which takes
    /// its pages from the links in /llms.txt, takes no page from it. The import scripts drop the paragraph that starts
    /// with "For agents: ", so keep it one paragraph with that start.
    /// </summary>
    private static string AgentNote() =>
        $"For agents: to create a project, ask the user which front end (`tanstack`, `astro`, `razor` or `none`) and storage (`postgres` or `sqlite`) they want. "
        + $"Run `dnx Aronia.Cli@{AroniaVersion} -y -- new <name> --frontend <front end> --storage <storage>`, which needs the .NET 10 SDK. "
        + "Then read `AGENTS.md` in the new project. In an existing project, run `dotnet aronia docs search <words> --text`, which matches its version. "
        + "Use these pages if its CLI has no `docs` command.";

    /// <summary>The Markdown view of a page path: <c>/</c> → <c>/index.md</c>, <c>/docs</c> → <c>/docs.md</c>.</summary>
    public static string PathOf(string? path) => path is null or "" or "/" ? "/index.md" : $"{path.TrimEnd('/')}.md";

    /// <summary>The page path of a Markdown view's path, or null when it isn't one: <c>/index.md</c> → <c>/</c>, <c>/docs.md</c> → <c>/docs</c>.</summary>
    public static string? PagePathOf(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (!path.EndsWith(".md", StringComparison.Ordinal))
        {
            return null;
        }
        var page = path[..^".md".Length];
        return page == "/index" ? "/" : page;
    }

    /// <summary>Maps the Markdown views and <c>/llms.txt</c>; the site's own endpoints come after them.</summary>
    public static IEndpointRouteBuilder MapMarkdownViews(this IEndpointRouteBuilder app)
    {
        string[] methods = ["GET", "HEAD"];
        // Counted like the site's own pages.
        var views = app.MapGroup("").RequireRateLimit(RateLimitPolicies.Query);
        views.MapMethods("/llms.txt", methods, LlmsAsync);
        // It held every docs page in one file, too much for a model's context: old links get the list.
        views.MapMethods("/llms-full.txt", methods, (HttpContext context) => Results.Redirect($"/llms.txt{context.Request.QueryString}", permanent: true));
        views.MapMethods("/{**path:regex(\\.md$)}", methods, PageAsync);
        return app;
    }

    /// <summary>The Markdown view of any page. A redirect points at the target's Markdown view.</summary>
    private static async Task<IResult> PageAsync(HttpContext context, SiteReaders sites, IConfiguration configuration, CancellationToken cancellationToken)
    {
        if (PagePathOf(context.Request.Path.Value ?? "") is not { } path)
        {
            return NotFound();
        }
        var site = await OpenAsync(sites, cancellationToken);
        switch (await site.ResolveAsync(path, cancellationToken))
        {
            case ResolvedRedirect redirect:
                var location = redirect.Location.StartsWith('/') && !redirect.Location.StartsWith("//", StringComparison.Ordinal)
                    ? PathOf(redirect.Location.Split('?', '#')[0]) + Tail(redirect.Location)
                    : redirect.Location;
                return Results.Redirect(Ascii(location), permanent: redirect.Status is 301 or 308, preserveMethod: redirect.Status is 307 or 308);
            case ResolvedPage page:
                var (links, known) = Links(context, configuration);
                return Text(context, site, await PageMarkdownAsync(site, page, links, cancellationToken), MarkdownType, known);
            default:
                return NotFound();
        }
    }

    /// <summary>/llms.txt (https://llmstxt.org): what Aronia is and every docs page, linked to its Markdown view.</summary>
    private static async Task<IResult> LlmsAsync(HttpContext context, SiteReaders sites, IConfiguration configuration, CancellationToken cancellationToken)
    {
        var site = await OpenAsync(sites, cancellationToken);
        var (links, known) = Links(context, configuration);
        var parts = new List<string> { "# Aronia" };
        if (await site.ResolveAsync("/", cancellationToken) is ResolvedPage home && Field(home.Page.Document, "summary") is { } summary)
        {
            parts.Add($"> {summary}");
        }
        parts.Add(AgentNote());
        parts.Add("Every page of this site has a Markdown version at its path plus `.md` (the front page at `/index.md`, without its sections). "
            + "Where the docs differ by front end, these show every version under its label; add `?frontend=tanstack`, `astro` or `razor` to a view for one front end's only.");
        if ((await site.Query<DocsIndex>().Select(_ => true).Take(1).ToListAsync(cancellationToken)).FirstOrDefault() is { Url: { } docsUrl } docs)
        {
            var tree = await DocsReading.TreeAsync(site, docs.Id, docs.Title, docs.Url, cancellationToken);
            parts.Add($"## Docs\n\n- [{docs.Title ?? "Docs"}]({links.Markdown(docsUrl)}): the docs' front page\n{Outline(tree, links)}");
        }
        var optional = new List<string>();
        if ((await site.Query<ChangelogPage>().Select(_ => true).Take(1).ToListAsync(cancellationToken)).FirstOrDefault() is { Url: { } logUrl } log)
        {
            optional.Add($"- [{log.Title ?? "Release notes"}]({links.Markdown(logUrl)}): every release, with its notes");
        }
        if ((await site.Query<BlogIndex>().Select(_ => true).Take(1).ToListAsync(cancellationToken)).FirstOrDefault() is { Url: { } blogUrl } blog
            && await BlogReading.HasPostsAsync(site, cancellationToken))
        {
            optional.Add($"- [{blog.Title ?? "Blog"}]({links.Markdown(blogUrl)}): longer essays and architecture notes");
        }
        if (optional.Count > 0)
        {
            parts.Add($"## Optional\n\n{string.Join('\n', optional)}");
        }
        return Text(context, site, string.Join("\n\n", parts) + "\n", TextType, known);
    }

    /// <summary>The front end a Markdown view is for (<c>?frontend=razor</c>), or null for every front end's variants.</summary>
    private static string? FrontEndOf(HttpContext context) => FrontEnds.Parse(context.Request.Query["frontend"].FirstOrDefault());

    /// <summary>The Markdown view of a resolved page, by its type.</summary>
    private static async Task<string> PageMarkdownAsync(SiteReader site, ResolvedPage page, Linker links, CancellationToken cancellationToken)
    {
        var entry = page.Page;
        var doc = entry.Document;
        var source = $"Source: {links.Page(entry.Url ?? "/")}";
        switch (entry.Type)
        {
            case "page":
                // A page's sections (the front page's hero, features, figures, …) are laid out for the eye and only on its HTML page.
                var sections = (doc["fields"]?["sections"] as JsonArray)?.Count > 0
                    ? $"This page's sections are on its HTML page. For the docs, start at [llms.txt]({links.Page("/llms.txt")})."
                    : null;
                return Join($"# {Field(doc, "heading")}", Field(doc, "summary"), RichText(doc, "body", links), sections, source);
            case "docPage":
                var children = Lists(DocSubjects.Group((await DocsReading.ChildrenAsync(site, entry.Id, cancellationToken)).Where(child => child.Url is not null)), links);
                // By its words, as the page does: deleted text leaves an empty paragraph or bullet.
                var glance = doc["fields"]?["atAGlance"] is JsonObject box && Aronia.RichText.FromJson(box).WordCount() > 0
                    ? Quoted("At a glance", RichText(doc, "atAGlance", links).Trim())
                    : null;
                return Join($"# {Field(doc, "heading")}", Field(doc, "summary"), glance, RichText(doc, "body", links),
                    children.Length > 0 ? $"## In this section\n\n{children}" : null, source);
            case "docTag":
                var (_, tagged) = await DocsReading.TaggedAsync(site, entry.Id, cancellationToken);
                return Join($"# {Field(doc, "name")}", Field(doc, "text"), Lists(tagged, links), source);
            case "docTagsPage":
                var tags = (await DocsReading.TagsAsync(site, cancellationToken)).Select(tag => Item(tag.Title, links.Markdown(tag.Url), tag.Text));
                return Join($"# {Field(doc, "heading")}", Field(doc, "intro"), string.Join('\n', tags), source);
            case "comparisonPage":
                // Identity facts and differences as lists, so agents reading the Markdown view see the same pairing
                // as the HTML cards, without a table. The body below them is the prose.
                var other = Field(doc, "otherCms") ?? "";
                var cards = (doc["fields"]?["facts"] as JsonArray ?? []).OfType<JsonObject>().Select(fact =>
                {
                    var fields = fact["fields"] as JsonObject;
                    if (fields is null) return null;
                    return Join($"**{Text(fields, "label")}**", null, $"- Aronia: {RichTextField(fields, "aronia", links).Trim()}", $"- {other}: {RichTextField(fields, "other", links).Trim()}");
                }).Where(part => part is not null);
                var diffs = (doc["fields"]?["differences"] as JsonArray ?? []).OfType<JsonObject>().Select(difference =>
                {
                    var fields = difference["fields"] as JsonObject;
                    if (fields is null) return null;
                    return Join($"## {Text(fields, "title")}", $"- Aronia: {RichTextField(fields, "aronia", links).Trim()}", $"- {other}: {RichTextField(fields, "other", links).Trim()}",
                        !string.IsNullOrWhiteSpace(RichTextField(fields, "matters", links)) ? $"- Matters if: {RichTextField(fields, "matters", links).Trim()}" : null);
                }).Where(part => part is not null);
                return Join($"# {Field(doc, "heading")}", Field(doc, "summary"), cards.Count() > 0 ? "## At a glance\n\n" + string.Join("\n\n", cards) : null,
                    diffs.Count() > 0 ? "## The differences that decide\n\n" + string.Join("\n\n", diffs) : null, RichText(doc, "body", links), source);
            case "comparisonsIndex":
                // The capability table as a Markdown table, one row per capability, cells by index with their column.
                var columnNames = (doc["fields"]?["columns"] as JsonArray ?? []).OfType<JsonObject>()
                    .Select(col => Field(col, "name") ?? "").ToList();
                var matrixRows = (doc["fields"]?["rows"] as JsonArray ?? []).OfType<JsonObject>().Select(row =>
                {
                    var cells = (row["fields"]?["cells"] as JsonArray ?? []).OfType<JsonObject>().Select(cell =>
                    {
                        var state = Field(cell, "state") ?? "";
                        var text = RichTextField(cell["fields"] as JsonObject ?? new JsonObject(), "text", links).Trim();
                        var note = RichTextField(cell["fields"] as JsonObject ?? new JsonObject(), "note", links).Trim();
                        var value = state.ToLowerInvariant() switch
                        {
                            "yes" => text.Length > 0 ? text : "Yes",
                            "no" => "Not found in the documentation checked",
                            "unknown" => "Not stated",
                            _ => text.Length > 0 ? text : "Part",
                        };
                        return note.Length > 0 ? $"{value} (*{note}*)" : value;
                    });
                    return "| " + (Field(row, "label") ?? "") + " | " + string.Join(" | ", cells) + " |";
                }).ToList();
                var matrixTable = columnNames.Count > 0 && matrixRows.Count > 0
                    ? "| Capability | " + string.Join(" | ", columnNames) + " |\n| " + string.Join(" | ", Enumerable.Repeat("---", columnNames.Count + 1)) + " |\n" + string.Join("\n", matrixRows)
                    : null;
                return Join($"# {Field(doc, "heading")}", Field(doc, "summary"), RichText(doc, "body", links), matrixTable, source);
            case "docsIndex":
                var tree = await DocsReading.TreeAsync(site, entry.Id, entry.Title, entry.Url, cancellationToken);
                var index = (await site.EntryAsync<DocsIndex>(entry.Id, cancellationToken: cancellationToken))!.Entry;
                var groups = index.Groups.Select(group => Join($"## {group.Title}", group.Text, Lists(DocsReading.PagesOf(group, tree), links)).TrimEnd());
                var quickstart = RichText(doc, "quickstart", links);
                return Join([$"# {Field(doc, "heading")}", Field(doc, "intro"), AgentNote(), string.IsNullOrWhiteSpace(quickstart) ? null : $"## Quickstart\n\n{quickstart.Trim()}", .. groups, $"## Every page\n\n{Outline(tree, links)}", source]);
            case "changelogPage":
                var releases = (await DocsReading.ReleasesAsync(site, cancellationToken))
                    .Where(release => release.Url is not null)
                    .Select(release => Item($"{release.Value.Version} ({DocsReading.FormatDate(release.Value.ReleasedOn)})", links.Markdown(release.Url!), release.Value.Summary))
                    .ToList();
                return Join($"# {Field(doc, "heading")}", Field(doc, "intro"), releases.Count > 0 ? string.Join('\n', releases) : "No releases yet.", source);
            case "release":
                var released = DateOnly.ParseExact(Field(doc, "releasedOn")!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                var heading = Field(doc, "headline") is { Length: > 0 } headline ? $"# Aronia {Field(doc, "version")}: {headline}" : $"# Aronia {Field(doc, "version")}";
                return Join([heading, $"Released {DocsReading.FormatDate(released)}.", Field(doc, "summary"), Field(doc, "upgradeNote"), RichText(doc, "body", links), source]);
            case "blogIndex":
                var posts = (await BlogReading.PostItemsAsync(site, cancellationToken))
                    .Where(post => post.Url is not null)
                    .Select(post => Item($"{post.Value.Heading} ({DocsReading.FormatDate(post.Value.PublishedOn)})", links.Markdown(post.Url!), post.Value.Summary))
                    .ToList();
                return Join($"# {Field(doc, "heading")}", Field(doc, "intro"), posts.Count > 0 ? string.Join('\n', posts) : "No posts yet.", source);
            case "blogPost":
                var published = DateOnly.ParseExact(Field(doc, "publishedOn")!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                var authorName = doc["fields"]?["author"]?["id"] is JsonValue rawId
                    && rawId.TryGetValue<string>(out var idText)
                    && Guid.TryParse(idText, out var authorId)
                    && (await BlogReading.AuthorsAsync(site, cancellationToken)).TryGetValue(authorId, out var foundAuthor)
                    ? foundAuthor.Entry.Name
                    : null;
                var byline = authorName is { Length: > 0 }
                    ? $"Published {DocsReading.FormatDate(published)} by {authorName}."
                    : $"Published {DocsReading.FormatDate(published)}.";
                return Join($"# {Field(doc, "heading")}", byline, Field(doc, "summary"), RichText(doc, "body", links), source);
            default:
                return Join($"# {entry.Title}", source);
        }
    }

    /// <summary>Docs pages as lists of links with their summaries, each group's under its name.</summary>
    private static string Lists(IEnumerable<DocsGroup> groups, Linker links) =>
        string.Join("\n\n", groups.Select(group =>
            (group.Title is null ? "" : $"### {group.Title}\n\n") + string.Join('\n', group.Pages.Select(page => Item(page.Title ?? "", links.Markdown(page.Url!), page.Summary)))));

    /// <summary>The docs tree as a nested list of links to the pages' Markdown views.</summary>
    private static string Outline(DocsNode root, Linker links, int depth = 0) =>
        string.Join('\n', root.Children.Where(node => node.Url is not null).Select(node =>
        {
            var line = $"{new string(' ', depth * 2)}{Item(node.Title ?? "", links.Markdown(node.Url!), node.Summary)}";
            var nested = Outline(node, links, depth + 1);
            return nested.Length > 0 ? $"{line}\n{nested}" : line;
        }));

    private static readonly Dictionary<string, string> CalloutLabels = new(StringComparer.Ordinal) { ["note"] = "Note", ["tip"] = "Tip", ["warning"] = "Warning" };

    /// <summary>
    /// A rich-text field as Markdown: internal links to their pages' Markdown views, callouts, front-end variants and admin
    /// screenshots (their text) as block quotes under their labels. With a front end, only its variants are kept, and without their labels.
    /// </summary>
    private static string RichText(JsonNode? entry, string field, Linker links) =>
        entry?["fields"] is JsonObject fields ? RichTextField(fields, field, links) : "";

    /// <summary>A rich-text field held in a <c>fields</c> object, as Markdown. See <see cref="RichText(JsonNode?, string, Linker)"/>.</summary>
    private static string RichTextField(JsonObject fields, string field, Linker links)
    {
        if (fields[field] is not JsonObject value)
        {
            return "";
        }
        return MarkdownWriter.Write(WithMarkdownLinks(value, links), new MarkdownWriteOptions
        {
            Component = attrs =>
            {
                if (attrs["fields"] is not JsonObject componentFields)
                {
                    return "";
                }
                var body = componentFields["text"] is JsonObject text ? MarkdownWriter.Write(WithMarkdownLinks(text, links)) : "";
                switch ((string?)attrs["componentType"])
                {
                    case "callout":
                        var tone = CalloutLabels.GetValueOrDefault((string?)componentFields["tone"] ?? "", "Note");
                        return Quoted((string?)componentFields["title"] is { Length: > 0 } title ? $"{tone}: {EscapeInline(title)}" : tone, body);
                    case "variant":
                        var keys = FrontEnds.KeysOf((string?)componentFields["for"]);
                        return links.FrontEnd is null ? Quoted(FrontEnds.NameOf(keys), body) : keys.Contains(links.FrontEnd) ? body : "";
                    case "adminShot":
                        return Quoted("Screenshot of the admin", body);
                    case "change":
                        // Who it is for, its picture and its code, under the heading it belongs to.
                        var reader = $"For {Text(componentFields, "for") ?? "developers"}.";
                        var picture = Text(componentFields, "caption") is { Length: > 0 } shown ? Quoted("Screenshot of the admin", EscapeInline(shown)) : "";
                        return string.Join("\n\n", new[] { reader, picture, body.Trim() }.Where(part => part.Length > 0));
                    case "blogImage":
                        return (string?)componentFields["caption"] is { Length: > 0 } caption ? Quoted("Image", caption) : "";
                    default:
                        return "";
                }
            },
        });
    }

    /// <summary>A string field held directly in a <c>fields</c> object.</summary>
    private static string? Text(JsonNode? fields, string name) => fields?[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    /// <summary>Markdown in a block quote under a bold label.</summary>
    private static string Quoted(string label, string body)
    {
        var quoted = string.Join("\n\n", new[] { $"**{label}**", body }.Where(part => part.Length > 0));
        return string.Join('\n', quoted.Split('\n').Select(line => line.Length > 0 ? $"> {line}" : ">"));
    }

    /// <summary>The document with its internal links pointing at absolute Markdown views and its relative links made absolute.</summary>
    private static JsonObject WithMarkdownLinks(JsonObject document, Linker links)
    {
        var copy = (JsonObject)document.DeepClone();
        Walk(copy);
        return copy;

        void Walk(JsonObject node)
        {
            if ((string?)node["type"] == "component" && node.Parent?.Parent == copy)
            {
                return;
            }
            foreach (var mark in (node["marks"] as JsonArray ?? []).OfType<JsonObject>().Where(mark => (string?)mark["type"] == "link"))
            {
                if (mark["attrs"] is not JsonObject attrs)
                {
                    continue;
                }
                if ((string?)attrs["kind"] == "internal")
                {
                    if (attrs["ref"]?["sys"] is JsonObject sys && (string?)sys["url"] is { } url)
                    {
                        sys["url"] = links.Markdown(url);
                    }
                }
                else if ((string?)attrs["href"] is { } href && href.StartsWith('/') && !href.StartsWith("//", StringComparison.Ordinal))
                {
                    attrs["href"] = links.Page(href);
                }
            }
            foreach (var child in (node["content"] as JsonArray ?? []).OfType<JsonObject>())
            {
                Walk(child);
            }
        }
    }

    /// <summary>Text with the characters that would start Markdown emphasis, links or code escaped.</summary>
    private static string EscapeInline(string text) => InlineMarkup().Replace(text, "\\$0");

    [GeneratedRegex(@"[\\`*_\[\]]")]
    private static partial Regex InlineMarkup();

    /// <summary>A link list item: <c>- [Title](url): summary</c>.</summary>
    private static string Item(string title, string url, string? summary) =>
        $"- [{EscapeInline(title)}]({url}){(string.IsNullOrEmpty(summary) ? "" : $": {summary}")}";

    private static string Join(params string?[] parts) =>
        string.Join("\n\n", parts.Where(part => !string.IsNullOrWhiteSpace(part))) + "\n";

    private static string? Field(JsonNode? node, string name) => node?["fields"]?[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    /// <summary>A location as a header carries it: characters outside ASCII percent-encoded (Kestrel refuses them).</summary>
    private static string Ascii(string location) =>
        location.All(char.IsAscii) ? location : string.Concat(Encoding.UTF8.GetBytes(location).Select(b => b < 0x80 ? ((char)b).ToString() : $"%{b:X2}"));

    private static string Tail(string location)
    {
        var at = location.IndexOfAny(['?', '#']);
        return at < 0 ? "" : location[at..];
    }

    private static ValueTask<SiteReader> OpenAsync(SiteReaders sites, CancellationToken cancellationToken) =>
        sites.OpenAsync(new ReadRequest { Site = "main", Locale = Locale }, cancellationToken: cancellationToken);

    /// <summary>
    /// The links' origin: the site's public one (<c>Aronia:Sites:main:Origin</c>), or the request's when there is none. A
    /// response with links on the request's origin (behind a proxy, possibly an internal one) must not be cached.
    /// </summary>
    private static (Linker Links, bool Known) Links(HttpContext context, IConfiguration configuration)
    {
        var frontEnd = FrontEndOf(context);
        return configuration["Aronia:Sites:main:Origin"] is { Length: > 0 } origin
            ? (new Linker(origin, frontEnd), true)
            : (new Linker($"{context.Request.Scheme}://{context.Request.Host}", frontEnd), false);
    }

    /// <summary>A Markdown (or plain text) response with its reads' cache tags; <c>no-store</c> when its links' origin isn't the site's own.</summary>
    private static IResult Text(HttpContext context, SiteReader site, string body, string contentType, bool cacheable)
    {
        var headers = context.Response.Headers;
        headers["X-Robots-Tag"] = "noindex";
        if (cacheable)
        {
            headers.CacheControl = context.RequestServices.GetRequiredService<RazorSiteOptions>().CacheControl;
            // As the site's pages tag theirs: the configured header, within the tag budget (the site's tag above it).
            var query = context.RequestServices.GetRequiredService<QueryOptions>();
            headers[query.TagHeader] = string.Join(',', query.Budget(site.CacheTags, "main"));
        }
        else
        {
            headers.CacheControl = "no-store";
        }
        return Results.Text(body, contentType, Encoding.UTF8);
    }

    /// <summary>A plain 404 for a Markdown view with no page behind it (not the HTML 404 page).</summary>
    private static IResult NotFound() => Results.Text("Not found\n", TextType, Encoding.UTF8, StatusCodes.Status404NotFound);

    /// <summary>
    /// Writes links: absolute on the site's origin, and to a page's Markdown view where it has one. For a view of one front
    /// end's variants (<c>?frontend=</c>), its links to other views are for that front end too.
    /// </summary>
    private sealed class Linker(string origin, string? frontEnd)
    {
        private readonly Uri _origin = new(origin.TrimEnd('/') + "/");

        /// <summary>The front end whose variants the views keep, or null for every front end's.</summary>
        public string? FrontEnd { get; } = frontEnd;

        /// <summary>A view's URL, absolute, for the same front end as this one.</summary>
        public string Filtered(string url)
        {
            var absolute = new Uri(_origin, url);
            if (FrontEnd is null)
            {
                return absolute.AbsoluteUri;
            }
            var query = absolute.Query.Length > 1 ? $"{absolute.Query}&frontend={FrontEnd}" : $"?frontend={FrontEnd}";
            return new UriBuilder(absolute) { Query = query[1..] }.Uri.AbsoluteUri;
        }

        /// <summary>A page's URL, absolute.</summary>
        public string Page(string url) => new Uri(_origin, url).AbsoluteUri;

        /// <summary>A page's Markdown view, absolute (only for a site path; anything else is returned as it is). Its anchor is dropped: the Markdown has no heading ids.</summary>
        public string Markdown(string url)
        {
            if (!url.StartsWith('/') || url.StartsWith("//", StringComparison.Ordinal))
            {
                return url;
            }
            var parsed = new Uri(_origin, url);
            return Filtered(PathOf(parsed.AbsolutePath) + parsed.Query);
        }
    }
}
