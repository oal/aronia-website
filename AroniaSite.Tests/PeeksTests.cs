using System.Text.Json.Nodes;
using Aronia;
using Aronia.Content;
using Aronia.Operations.Entries;
using Aronia.Razor;
using Aronia.Testing;
using AroniaSite.Cms;
using AroniaSite.Cms.Components.Docs;
using AroniaSite.Cms.Docs;
using AroniaSite.Cms.Highlighting;
using AroniaSite.Model;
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
    }

    [Fact]
    public void A_long_first_paragraph_is_cut_at_a_word()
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
    }

    [Theory]
    [InlineData("/docs/ref/field-types", true)]
    [InlineData("/docs/ref/field-types#diagnostics", true)]
    [InlineData("/docs/ref/field-types?x=1", true)]
    [InlineData("/docs", false)]
    [InlineData("/docs/", false)]
    [InlineData("#sites", false)]
    [InlineData("https://example.com/docs/ref/field-types", false)]
    [InlineData("/blog/routes", false)]
    public void Only_relative_links_to_a_docs_page_get_a_peek(string href, bool expected) =>
        Assert.Equal(expected, InlineMarks.IsDocsPageLink(href));

    [Fact]
    public async Task A_docs_page_marks_diagnostics_and_links_to_other_docs_pages()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms =>
        {
            cms.AddSite<MainSite>().AddRazorSite<App>();
            cms.Services.AddHttpContextAccessor();
            cms.Services.AddSingleton(new HighlightOptions { Enabled = false, Directory = "" });
            cms.Services.AddSingleton<HighlightWorker>();
            cms.Services.AddSingleton<HighlightedCode>();
            cms.Services.AddSingleton<AdminShots>();
        }, configuration: new Dictionary<string, string?> { ["Aronia:Sites:main:Origin"] = "https://www.example.com" });
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        await host.PublishAsync(home.Entry.Id);
        await host.PublishAsync(docs.Entry.Id);
        var reference = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(docs.Entry.Id),
            Target = "shared",
            Fields = new JsonObject
            {
                ["slug"] = "reference",
                ["heading"] = "Field types",
                ["summary"] = "Every field type.",
                ["body"] = new JsonObject { ["$markdown"] = "Every supported type, in one page.\n\n## Types\n\nMore." },
            },
        });
        await host.PublishAsync(reference.Entry.Id);
        const string body = """
            Use `ARN0021`, `dotnet build`, `Ctrl+K`; see [Field types](/docs/reference), [Outside](https://example.com), [same page](#sites) or [Docs](/docs).

            ## Sites

            The text.
            """;
        var page = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(docs.Entry.Id),
            Target = "shared",
            Fields = new JsonObject { ["slug"] = "peeks", ["heading"] = "Peeks", ["body"] = new JsonObject { ["$markdown"] = body } },
        });
        await host.PublishAsync(page.Entry.Id);
        using var client = new HttpClient(host.CreateHandler());
        var html = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync(new Uri("https://www.example.com/docs/peeks"), Ct));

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

        // A link to another docs page gets its mark; the docs index, anchors and outside links do not.
        Assert.Contains("<a href=\"/docs/reference\" class=\"doc-peek\">Field types<span class=\"info-mark\" aria-hidden=\"true\">", html, StringComparison.Ordinal);
        Assert.Contains("<a href=\"https://example.com\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"https://example.com\" class=\"doc-peek\"", html, StringComparison.Ordinal);
        Assert.Contains("<a href=\"#sites\">same page</a>", html, StringComparison.Ordinal);
        Assert.Contains("<a href=\"/docs\">Docs</a>", html, StringComparison.Ordinal);

        // The index that peeks.js reads for the page cards carries the opening excerpt.
        var site = await host.Services.GetRequiredService<Aronia.Reading.SiteReaders>().OpenAsync(new Aronia.Reading.ReadRequest { Site = "main" }, cancellationToken: Ct);
        var tree = await DocsReading.TreeAsync(site, docs.Entry.Id, "Documentation", "/docs", Ct);
        var node = tree.ReadingOrder().Single(item => item.Title == "Field types");
        Assert.Equal("Every field type.", node.Summary);
        Assert.Equal("Every supported type, in one page.", node.Excerpt);
    }
}
