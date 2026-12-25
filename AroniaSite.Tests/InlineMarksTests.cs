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

/// <summary>Inline code in the docs' text: a keyboard shortcut is shown as its keys, and any other code stays code.</summary>
public sealed class InlineMarksTests
{
    [Theory]
    [InlineData("Ctrl+K", "Ctrl,K")]
    [InlineData("Ctrl K", "Ctrl,K")]
    [InlineData("⌘K", "⌘,K")]
    [InlineData("Alt+Up", "Alt,Up")]
    [InlineData("Ctrl+Shift+F5", "Ctrl,Shift,F5")]
    [InlineData("⇧⌘Z", "⇧,⌘,Z")]
    [InlineData("Ctrl", "")]
    [InlineData("K", "")]
    [InlineData("Ctrl+", "")]
    [InlineData("Shift left", "")]
    [InlineData("Alt text", "")]
    [InlineData("Ctrl+K\n", "")]
    [InlineData("press Ctrl+K", "")]
    [InlineData("", "")]
    public void A_shortcut_is_a_modifier_and_a_key(string text, string keys) =>
        Assert.Equal(keys, string.Join(',', InlineMarks.KeysOf(text)));

    [Fact]
    public async Task A_docs_page_shows_shortcuts_as_keys_wherever_they_are()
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
        const string body = """
            Press `Ctrl+K`, **`Ctrl+X`** or run `dotnet build`.

            :::callout{title="On a Mac"}
            Press `⌘K`.
            :::
            """;
        var page = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(docs.Entry.Id),
            Target = "shared",
            Fields = new JsonObject
            {
                ["slug"] = "keys",
                ["heading"] = "Keys",
                ["atAGlance"] = new JsonObject { ["$markdown"] = "Undo with `Ctrl+Z`." },
                ["body"] = new JsonObject { ["$markdown"] = body },
            },
        });
        await host.PublishAsync(page.Entry.Id);
        using var client = new HttpClient(host.CreateHandler());
        var html = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync(new Uri("https://www.example.com/docs/keys"), TestContext.Current.CancellationToken));

        Assert.Contains($"Press {Keys("Ctrl", "K")}, <strong>{Keys("Ctrl", "X")}</strong> or run <code>dotnet build</code>.", html, StringComparison.Ordinal);
        Assert.Contains($"Press {Keys("⌘", "K")}.", html, StringComparison.Ordinal);
        Assert.Contains($"Undo with {Keys("Ctrl", "Z")}.", html, StringComparison.Ordinal);
    }

    private static string Keys(params string[] keys) =>
        $"<kbd class=\"keys\">{string.Join("<span class=\"vh\">+</span>", keys.Select(key => $"<kbd>{key}</kbd>"))}</kbd>";
}
