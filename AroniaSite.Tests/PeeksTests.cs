using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Aronia;
using Aronia.Content;
using Aronia.Operations.Entries;
using Aronia.Razor;
using Aronia.Reading;
using Aronia.Testing;
using AroniaSite.Cms;
using AroniaSite.Cms.Components.Docs;
using AroniaSite.Cms.Docs;
using AroniaSite.Cms.Highlighting;
using AroniaSite.Model;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace AroniaSite.Tests;

/// <summary>The docs' name peeks: diagnostic codes and links to other docs pages get an info mark, and the index carries an opening excerpt.</summary>
public sealed class PeeksTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void The_opening_excerpt_is_the_first_paragraph_in_plain_words()
    {
        var body = RichText.Parse("""
            {
              "type": "doc",
              "attrs": { "schemaVersion": 1 },
              "content": [
                { "type": "heading", "attrs": { "level": 2 }, "content": [{ "type": "text", "text": "Heading" }] },
                { "type": "paragraph", "content": [
                  { "type": "text", "text": "First paragraph, with \u2064preview marks" },
                  { "type": "hardBreak" },
                  { "type": "text", "text": "and a line break." }
                ] },
                { "type": "paragraph", "content": [{ "type": "text", "text": "Later." }] }
              ]
            }
            """);

        Assert.Equal("First paragraph, with preview marks and a line break.", DocsReading.OpeningExcerpt(body));
        Assert.Null(DocsReading.OpeningExcerpt(RichText.Empty));
        Assert.Null(DocsReading.OpeningExcerpt(RichText.Parse("""
            {"type":"doc","attrs":{"schemaVersion":1},"content":[
              {"type":"heading","attrs":{"level":2},"content":[{"type":"text","text":"Only a heading"}]},
              {"type":"codeBlock","attrs":{"language":"csharp"},"content":[{"type":"text","text":"var x = 1;"}]}
            ]}
            """)));
    }

    [Fact]
    public void A_long_first_paragraph_is_cut_at_a_word_and_never_in_an_emoji()
    {
        var text = string.Join(' ', Enumerable.Repeat("word", 100));
        var body = RichText.Parse($$"""
            {"type":"doc","attrs":{"schemaVersion":1},"content":[{"type":"paragraph","content":[{"type":"text","text":"{{text}}"}]}]}
            """);
        var excerpt = DocsReading.OpeningExcerpt(body);

        Assert.NotNull(excerpt);
        Assert.EndsWith("…", excerpt);
        Assert.True(excerpt.Length <= 360, $"Excerpt is {excerpt.Length} characters.");
        Assert.DoesNotContain("  ", excerpt);
        Assert.Equal("word", excerpt[..^1].Split(' ')[^1]);

        var emoji = RichText.Parse("""
            {"type":"doc","attrs":{"schemaVersion":1},"content":[{"type":"paragraph","content":[{"type":"text","text":"a😀bcd"}]}]}
            """);
        Assert.Equal("a…", DocsReading.OpeningExcerpt(emoji, 3));
    }

    [Fact]
    public void Every_diagnostic_has_its_words()
    {
        Assert.True(Diagnostics.All.Count > 40);
        foreach (var (code, info) in Diagnostics.All)
        {
            Assert.StartsWith("ARN", code, StringComparison.Ordinal);
            Assert.Contains(info.Severity, new[] { "Error", "Warning", "Info" });
            Assert.NotEmpty(info.Title);
            Assert.NotEmpty(info.Meaning);
            Assert.NotEmpty(info.Message);
        }
        Assert.Equal("Localization attribute doesn't apply", Diagnostics.All["ARN0021"].Title);
        Assert.Contains("Localized", Diagnostics.All["ARN0021"].Meaning, StringComparison.Ordinal);
        Assert.Equal("Warning", Diagnostics.All["ARN0034"].Severity);
        Assert.Contains("AllowComponents<…>", Diagnostics.All["ARN0006"].Meaning, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/docs/ref/field-types", true)]
    [InlineData("/docs/ref/field-types#diagnostics", true)]
    [InlineData("/docs/ref/field-types?x=1", true)]
    [InlineData("/nb/docs/ref/field-types", false)]
    [InlineData("/x/docs/ref/field-types", false)]
    [InlineData("/docs", false)]
    [InlineData("/docs/", false)]
    [InlineData("#sites", false)]
    [InlineData("//example.com/docs/ref/field-types", false)]
    [InlineData("https://example.com/docs/ref/field-types", false)]
    [InlineData("/blog/routes", false)]
    public void Only_relative_links_to_a_docs_page_get_a_peek(string href, bool expected) =>
        Assert.Equal(expected, InlineMarks.IsDocsPageLink(href));

    [Fact]
    public async Task A_docs_page_marks_diagnostics_and_links_and_never_nests_a_button_in_an_anchor()
    {
        await using var host = await StartHostAsync();
        var docs = await CreateDocsAsync(host);
        var reference = await CreatePageAsync(host, docs.Entry.Id, "reference", "Field types", "Every supported type, in one page.\n\n## Types\n\nMore.");
        const string body = """
            Use `ARN0021`, `ARN0006`, `dotnet build`, `Ctrl+K`; see [Field types `ARN0021`](/docs/reference), [Outside `ARN0006`](https://example.com), [same page](#sites), [absolute](https://www.example.com/docs/reference), [other docs](https://example.com/docs/reference) or [Docs](/docs).

            ## What `ARN0038` means

            The text.
            """;
        var page = await CreatePageAsync(host, docs.Entry.Id, "peeks", "Peeks", body);
        using var client = new HttpClient(host.CreateHandler());
        var raw = await client.GetStringAsync(new Uri("https://www.example.com/docs/peeks"), Ct);
        var html = System.Net.WebUtility.HtmlDecode(raw);

        // The code stays selectable and the diagnostic's words are on the info button's wrapper.
        Assert.Contains("<span class=\"diag-peek\" data-peek-code=\"ARN0021\"", html, StringComparison.Ordinal);
        Assert.Contains("data-peek-severity=\"Error\"", html, StringComparison.Ordinal);
        Assert.Contains("data-peek-title=\"Localization attribute doesn't apply\"", html, StringComparison.Ordinal);
        Assert.Contains("data-peek-message=\"[Localized]/[Invariant] on '{0}' doesn't apply: {1}\"", html, StringComparison.Ordinal);
        Assert.Contains("data-peek-href=\"/docs/ref/field-types#diagnostics\"", html, StringComparison.Ordinal);
        Assert.Contains("<code>ARN0021</code>", html, StringComparison.Ordinal);
        Assert.Contains("<button type=\"button\" class=\"info-mark\" aria-label=\"Show details for ARN0021\" aria-haspopup=\"dialog\" aria-expanded=\"false\">", html, StringComparison.Ordinal);
        Assert.Contains("<code>dotnet build</code>", html, StringComparison.Ordinal);
        Assert.Contains("class=\"keys\"", html, StringComparison.Ordinal);

        // Metadata that contains angle brackets and quotes is encoded in the attributes.
        Assert.Contains("AllowComponents&lt;…&gt;", raw, StringComparison.Ordinal);
        Assert.DoesNotContain("AllowComponents<…>", raw, StringComparison.Ordinal);

        // Only the two bare diagnostic codes get buttons; the heading's own anchor and links' text do not nest one.
        Assert.Equal(2, Regex.Matches(html, "<button type=\"button\" class=\"info-mark\"").Count);
        var heading = Anchor(html, "class=\"anchor\"");
        Assert.Contains("<code>ARN0038</code>", heading, StringComparison.Ordinal);
        Assert.DoesNotContain("<button", heading, StringComparison.Ordinal);
        Assert.Contains("<code>ARN0021</code>", html, StringComparison.Ordinal);
        Assert.Contains("<a href=\"/docs/reference\" class=\"doc-peek\"><code>ARN0021</code>", html, StringComparison.Ordinal);
        Assert.Equal(2, Regex.Matches(html, "<a [^>]*href=\"/docs/reference\" class=\"doc-peek\"").Count);
        Assert.All(Regex.Matches(html, "<a [^>]*href=\"/docs/reference\" class=\"doc-peek\"[^>]*>.*?</a>", RegexOptions.Singleline), match =>
        {
            Assert.Contains("class=\"info-mark\"", match.Value, StringComparison.Ordinal);
            Assert.DoesNotContain("<button", match.Value, StringComparison.Ordinal);
        });
        Assert.All(Regex.Matches(html, "<a [^>]*href=\"https://example.com\"[^>]*>.*?</a>", RegexOptions.Singleline), match =>
        {
            Assert.DoesNotContain("info-mark", match.Value, StringComparison.Ordinal);
            Assert.DoesNotContain("<button", match.Value, StringComparison.Ordinal);
        });
        Assert.Contains("<a href=\"https://www.example.com/docs/reference\" class=\"doc-peek\">absolute<span class=\"info-mark\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("class=\"doc-peek\"", Anchor(html, "href=\"https://example.com/docs/reference\""), StringComparison.Ordinal);
        Assert.DoesNotContain("info-mark", Anchor(html, "href=\"#sites\""), StringComparison.Ordinal);
        Assert.DoesNotContain("info-mark", Anchor(html, "href=\"/docs\""), StringComparison.Ordinal);

        // The opening excerpts come from the first paragraph, and a body-only publish refreshes them.
        var readers = host.Services.GetRequiredService<SiteReaders>();
        var site = await readers.OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
        var excerpts = await DocsReading.ExcerptsAsync(site, Ct);
        Assert.Equal("Every supported type, in one page.", excerpts[reference.Entry.Id]);
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.ExecuteAsync(new UpdateEntry
        {
            Entry = new EntryRef(reference.Entry.Id),
            Set = new JsonObject { ["body"] = new JsonObject { ["$markdown"] = "A new opening paragraph.\n\nMore." } },
        });
        await host.PublishAsync(reference.Entry.Id);
        var later = await readers.OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
        Assert.Equal("A new opening paragraph.", (await DocsReading.ExcerptsAsync(later, Ct))[reference.Entry.Id]);
    }

    [Fact]
    public async Task The_docs_index_answers_with_excerpts()
    {
        await using var host = await StartHostAsync(withDocsSearch: true);
        var docs = await CreateDocsAsync(host);
        await CreatePageAsync(host, docs.Entry.Id, "reference", "Field types", "Every supported type, in one page.\n\n## Types\n\nMore.");
        using var client = new HttpClient(host.CreateHandler());
        using var response = await client.GetAsync(new Uri("https://www.example.com/docs-index.json"), Ct);
        response.EnsureSuccessStatusCode();
        Assert.Contains("s-maxage=300", response.Headers.CacheControl?.ToString(), StringComparison.Ordinal);
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!;
        var page = json["pages"]!.AsArray().OfType<JsonObject>().Single(item => (string?)item["url"] == "/docs/reference");
        Assert.Equal("Field types", (string?)page["title"]);
        Assert.Equal("Field types", (string?)page["kind"]);
        Assert.Equal("Every supported type, in one page.", (string?)page["excerpt"]);
    }

    [Fact]
    public async Task Preview_renders_diagnostic_code_and_docs_link_without_peek_marks()
    {
        await using var host = await StartHostAsync();
        var docs = await CreateDocsAsync(host);
        await CreatePageAsync(host, docs.Entry.Id, "reference", "Field types", "Every supported type, in one page.");
        await CreatePageAsync(host, docs.Entry.Id, "peeks", "Peeks", "Use `ARN0021` and see [Field types](/docs/reference).");
        var token = await CreatePreviewTokenAsync(host);
        using var client = new HttpClient(host.CreateHandler());
        using var enter = new HttpRequestMessage(HttpMethod.Post, "https://www.example.com/__aronia/preview")
        {
            Content = new FormUrlEncodedContent([new("token", token), new("path", "/docs/peeks")]),
        };
        enter.Headers.TryAddWithoutValidation("Sec-Fetch-Site", "same-origin");
        using var entered = await client.SendAsync(enter, Ct);
        var cookie = entered.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? string.Join("; ", cookies.Select(c => c.Split(';')[0]).Where(c => !c.EndsWith('=')))
            : "";
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://www.example.com/docs/peeks");
        request.Headers.TryAddWithoutValidation("Cookie", cookie);
        using var preview = await client.SendAsync(request, Ct);
        preview.EnsureSuccessStatusCode();
        var html = await preview.Content.ReadAsStringAsync(Ct);

        Assert.Contains("<code>ARN0021</code>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("diag-peek", html, StringComparison.Ordinal);
        Assert.DoesNotContain("doc-peek", html, StringComparison.Ordinal);
        Assert.DoesNotContain("info-mark", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-peek-", html, StringComparison.Ordinal);
    }

    private static async Task<AroniaTestHost> StartHostAsync(bool withDocsSearch = false)
    {
        return await AroniaTestHost.StartAsync<SiteModel>(cms =>
        {
            cms.AddSite<MainSite>().AddRazorSite<App>();
            cms.Services.AddHttpContextAccessor();
            cms.Services.AddSingleton(new HighlightOptions { Enabled = false, Directory = "" });
            cms.Services.AddSingleton<HighlightWorker>();
            cms.Services.AddSingleton<HighlightedCode>();
            cms.Services.AddSingleton<AdminShots>();
            if (withDocsSearch)
            {
                cms.Services.AddSingleton<IStartupFilter, DocsSearchFilter>();
            }
        }, configuration: new Dictionary<string, string?> { ["Aronia:Sites:main:Origin"] = "https://www.example.com" });
    }

    private static async Task<EntryWriteResult> CreateDocsAsync(AroniaTestHost host)
    {
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        await host.PublishAsync(home.Entry.Id);
        await host.PublishAsync(docs.Entry.Id);
        return docs;
    }

    private static async Task<EntryWriteResult> CreatePageAsync(AroniaTestHost host, Guid parent, string slug, string heading, string markdown)
    {
        var page = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(parent),
            Target = "shared",
            Fields = new JsonObject
            {
                ["slug"] = slug,
                ["heading"] = heading,
                ["summary"] = heading + " summary.",
                ["body"] = new JsonObject { ["$markdown"] = markdown },
            },
        });
        await host.PublishAsync(page.Entry.Id);
        return page;
    }

    private static async Task<string> CreatePreviewTokenAsync(AroniaTestHost host)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "preview-tokens")
        {
            Content = new StringContent(new JsonObject { ["site"] = "main", ["shared"] = true }.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        using var response = await host.Authoring.SendAsync(request, Ct);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(Ct));
        return (string)JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!["secret"]!;
    }

    private static string Anchor(string html, string marker)
    {
        var start = html.IndexOf("<a " + marker, StringComparison.Ordinal);
        Assert.True(start >= 0, $"No anchor with {marker}");
        var end = html.IndexOf("</a>", start, StringComparison.Ordinal);
        Assert.True(end > start, $"Unclosed anchor with {marker}");
        return html[start..(end + "</a>".Length)];
    }

    /// <summary>The test host maps Aronia's endpoints; this adds the docs search addresses, as Program.cs does.</summary>
    private sealed class DocsSearchFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.MapWhen(context => context.Request.Path == "/docs-index.json", docs =>
            {
                docs.UseRouting();
                docs.UseEndpoints(endpoints => endpoints.MapDocsSearch());
            });
            next(app);
        };
    }
}
