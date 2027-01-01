using System.Globalization;
using System.Text.Json.Nodes;
using Aronia.Content;
using Aronia.Reading;
using AroniaSite.Cms.Docs;
using AroniaSite.Cms.Performance;
using AroniaSite.Model;

namespace AroniaSite.Cms;

/// <summary>
/// The schema.org nodes that several templates write. Aronia writes the site, the page and its breadcrumbs; each template adds
/// what its page is about in <c>JsonLd</c>. Nodes refer to each other by <c>@id</c>, so Aronia, its publisher and an author are
/// each one thing on every page. Only what a page shows belongs here.
/// </summary>
public static class StructuredData
{
    public const string Repository = "https://github.com/oal/aronia";

    private const string License = "https://www.mozilla.org/MPL/2.0/";
    private const string DocsLicense = "https://creativecommons.org/licenses/by-sa/4.0/";

    /// <summary>Who publishes the site. Aronia fills in the address and the <c>@id</c>.</summary>
    /// <param name="origin">The site's origin in this environment, for the logo's absolute address; null for none.</param>
    public static JsonObject Organization(string? origin) => new()
    {
        ["@type"] = "Organization",
        ["name"] = "Aronia",
        ["logo"] = string.IsNullOrEmpty(origin) ? null : new JsonObject
        {
            ["@type"] = "ImageObject",
            ["url"] = origin.TrimEnd('/') + "/brand/aronia-logo-512.png",
            ["width"] = 512,
            ["height"] = 512,
        },
        ["sameAs"] = new JsonArray(Repository),
    };

    /// <summary>
    /// Aronia as another page mentions it. A <c>Thing</c>, with the id of the front page's <c>SoftwareApplication</c>: search engines
    /// check every node of that type for a price and ratings.
    /// </summary>
    public static JsonObject Aronia(JsonLdContext context) => new()
    {
        ["@type"] = "Thing",
        ["@id"] = SoftwareId(context),
        ["name"] = "Aronia",
        ["url"] = context.Absolute("/"),
    };

    /// <summary>Aronia itself, for the front page: the latest release and the features the page lists.</summary>
    public static IEnumerable<JsonObject> Software(JsonLdContext context, string? description, EntryValue<ReleaseItem>? latest, IEnumerable<string> features)
    {
        yield return new JsonObject
        {
            ["@type"] = "SoftwareApplication",
            ["@id"] = SoftwareId(context),
            ["name"] = "Aronia",
            ["alternateName"] = "Aronia CMS",
            ["description"] = description,
            ["url"] = context.Absolute("/"),
            ["applicationCategory"] = "DeveloperApplication",
            ["applicationSubCategory"] = "Content management system",
            ["operatingSystem"] = "Linux, macOS, Windows",
            ["softwareVersion"] = latest?.Value.Version,
            ["dateModified"] = latest is null ? null : Date(latest.Value.ReleasedOn),
            ["releaseNotes"] = context.Absolute(latest?.Url),
            ["softwareHelp"] = new JsonObject { ["@type"] = "CreativeWork", ["url"] = context.Absolute("/docs") },
            ["featureList"] = Texts(features),
            ["image"] = context.Absolute("/brand/aronia-logo-512.png"),
            ["license"] = License,
            ["isAccessibleForFree"] = true,
            ["offers"] = new JsonObject { ["@type"] = "Offer", ["price"] = 0, ["priceCurrency"] = "USD" },
            ["publisher"] = Reference(context.Ids.Organization),
            ["sameAs"] = Repository,
        };
        yield return new JsonObject
        {
            ["@type"] = "SoftwareSourceCode",
            ["name"] = "Aronia",
            ["codeRepository"] = Repository,
            ["programmingLanguage"] = "C#",
            ["runtimePlatform"] = ".NET",
            ["license"] = License,
            ["targetProduct"] = Reference(SoftwareId(context)),
        };
        // Merged into the site's own node.
        yield return new JsonObject
        {
            ["@type"] = "WebSite",
            ["@id"] = context.Ids.Website,
            ["alternateName"] = "Aronia CMS",
            ["about"] = Reference(SoftwareId(context)),
            ["potentialAction"] = new JsonObject
            {
                ["@type"] = "SearchAction",
                ["target"] = new JsonObject { ["@type"] = "EntryPoint", ["urlTemplate"] = context.Absolute("/search") + "?q={search_term_string}" },
                ["query-input"] = "required name=search_term_string",
            },
        };
    }

    /// <summary>A video the front page plays; null without its file or the day the videos were first published, which search engines require.</summary>
    public static JsonObject? Video(JsonLdContext context, HeroVideo video, string? file, string thumbnail, DateTimeOffset? uploaded) =>
        file is null || uploaded is null ? null : new JsonObject
        {
            ["@type"] = "VideoObject",
            ["@id"] = $"{context.Url}#video-{video.Audience.ToString().ToLowerInvariant()}",
            ["name"] = $"Aronia: {video.Heading}",
            ["description"] = video.Text,
            ["thumbnailUrl"] = context.Absolute(thumbnail),
            ["uploadDate"] = uploaded,
            ["duration"] = Duration(video.Length),
            ["contentUrl"] = context.Absolute(file),
            ["embedUrl"] = $"https://www.youtube.com/embed/{video.YouTubeId}",
            ["about"] = Reference(SoftwareId(context)),
            ["publisher"] = Reference(context.Ids.Organization),
        };

    /// <summary>The releases' measurements, which the performance page charts and offers as a file.</summary>
    public static JsonObject Benchmarks(JsonLdContext context, string name, string? description) => new()
    {
        ["@type"] = "Dataset",
        ["name"] = name,
        ["description"] = description,
        ["url"] = context.Url,
        ["about"] = Aronia(context),
        ["creator"] = Reference(context.Ids.Organization),
        ["isAccessibleForFree"] = true,
        ["keywords"] = new JsonArray("Aronia", "CMS", "benchmark", "PostgreSQL", "SQLite"),
        ["version"] = ReleaseResults.Latest.Version,
        ["variableMeasured"] = Nodes(Measures.All.Select(measure => new JsonObject
        {
            ["@type"] = "PropertyValue",
            ["name"] = measure.Name,
            ["description"] = measure.About,
            ["unitText"] = measure.Unit switch { MeasureUnit.Time => "ms", MeasureUnit.Megabytes => "MB", _ => "pages per second" },
        })),
        ["distribution"] = new JsonObject
        {
            ["@type"] = "DataDownload",
            ["encodingFormat"] = "application/json",
            ["contentUrl"] = context.Absolute(ReleaseResults.Path),
        },
    };

    /// <summary>A docs page, comparison or release as an article about Aronia.</summary>
    public static JsonObject Article(JsonLdContext context, string headline, string? description, JsonNode? published, JsonNode? modified) => new()
    {
        ["@type"] = "TechArticle",
        ["headline"] = headline,
        ["description"] = description,
        ["url"] = context.Url,
        ["image"] = context.Absolute(SharePath),
        ["datePublished"] = published,
        ["dateModified"] = modified,
        ["author"] = Reference(context.Ids.Organization),
        ["publisher"] = Reference(context.Ids.Organization),
        ["license"] = DocsLicense,
        ["about"] = Aronia(context),
    };

    /// <summary>A blog post, as its own page or in the blog's list.</summary>
    public static JsonObject Post(JsonLdContext context, string url, BlogPost post, Author? author, string? cover, DateTimeOffset? modified) => new()
    {
        ["@type"] = "BlogPosting",
        ["@id"] = url + "#blogposting",
        ["headline"] = post.Heading,
        ["description"] = post.Summary,
        ["url"] = url,
        ["image"] = context.Absolute(cover ?? SharePath),
        ["datePublished"] = Date(post.PublishedOn),
        ["dateModified"] = modified,
        ["author"] = author is null ? Reference(context.Ids.Organization) : Person(context, post.Author!.Id, author),
        ["publisher"] = Reference(context.Ids.Organization),
    };

    /// <summary>A person who writes posts, with one id on every page.</summary>
    public static JsonObject Person(JsonLdContext context, Guid id, Author author, string? photo = null) => new()
    {
        ["@type"] = "Person",
        ["@id"] = context.Absolute("/") + $"#person-{id}",
        ["name"] = author.Name,
        ["jobTitle"] = author.Role,
        ["description"] = author.Bio,
        ["url"] = author.Url,
        ["image"] = context.Absolute(photo),
    };

    /// <summary>Makes the page a <c>CollectionPage</c> of the pages it links to, in their order.</summary>
    public static IEnumerable<JsonObject?> Collection(JsonLdContext context, IEnumerable<(string? Name, string? Url)> pages)
    {
        var items = pages.Where(page => page.Url is { Length: > 0 } and not "#").DistinctBy(page => page.Url).ToList();
        // Merged into the page's own node.
        yield return new JsonObject { ["@type"] = "CollectionPage", ["@id"] = context.Ids.Page, ["about"] = Aronia(context) };
        yield return items.Count == 0 ? null : new JsonObject
        {
            ["@type"] = "ItemList",
            ["numberOfItems"] = items.Count,
            ["itemListElement"] = Nodes(items.Select((page, i) => new JsonObject
            {
                ["@type"] = "ListItem",
                ["position"] = i + 1,
                ["name"] = page.Name,
                ["url"] = context.Absolute(page.Url),
            })),
        };
    }

    /// <summary>Another page of the site, by the id its own graph gives it.</summary>
    public static JsonObject? Page(JsonLdContext context, string? name, string? url) =>
        context.Absolute(url) is not { } at ? null : new JsonObject { ["@type"] = "WebPage", ["@id"] = at, ["url"] = at, ["name"] = name };

    public static JsonObject Reference(string id) => new() { ["@id"] = id };

    public static JsonArray Nodes(IEnumerable<JsonObject?> nodes) => new([.. nodes]);

    public static JsonArray Texts(IEnumerable<string> texts) => new([.. texts.Select(text => JsonValue.Create(text))]);

    public static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>A length as the page shows it ("1:53") as schema.org writes one ("PT1M53S"); null for anything else.</summary>
    internal static string? Duration(string length) =>
        Stega.Clean(length).Split(':') is [var minutes, var seconds] && int.TryParse(minutes, NumberStyles.None, CultureInfo.InvariantCulture, out var m)
            && int.TryParse(seconds, NumberStyles.None, CultureInfo.InvariantCulture, out var s)
            ? string.Create(CultureInfo.InvariantCulture, $"PT{m}M{s}S") : null;

    /// <summary>The picture a link to a page shows when the page has none of its own (1200 x 630).</summary>
    public const string SharePath = "/brand/aronia-share.png";

    private static string SoftwareId(JsonLdContext context) => context.Absolute("/") + "#software";
}
