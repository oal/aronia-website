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
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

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
    [InlineData("Alt+↑", "Alt,↑")]
    [InlineData("Shift+↵", "Shift,↵")]
    [InlineData("⌥↑", "⌥,↑")]
    [InlineData("⌘,", "⌘,,")]
    [InlineData("Ctrl+.", "Ctrl,.")]
    [InlineData("Ctrl", "")]
    [InlineData("Option A", "")]
    [InlineData("Shift 1", "")]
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
    public async Task In_preview_a_shortcut_that_opens_a_block_keeps_its_edit_mark()
    {
        var marked = Stega.MarkBefore("Ctrl+K", "body");
        Assert.NotEqual("Ctrl+K", marked);
        var shown = InlineMarks.Shown(marked);
        Assert.NotNull(shown);

        await using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        var html = await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<CascadingValue<string>>(
            ParameterView.FromDictionary(new Dictionary<string, object?> { ["Value"] = "", ["ChildContent"] = shown }))).ToHtmlString());
        html = System.Net.WebUtility.HtmlDecode(html);

        Assert.Equal(Keys("Ctrl", "K"), Stega.Clean(html));
        Assert.Contains(marked[..^"Ctrl+K".Length], html, StringComparison.Ordinal);
    }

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
            `⌘K` opens it.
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
        Assert.Contains("<p><kbd class=\"keys\"><kbd>⌘</kbd><kbd>K</kbd></kbd> opens it.</p>", html, StringComparison.Ordinal);
        Assert.Contains($"Undo with {Keys("Ctrl", "Z")}.", html, StringComparison.Ordinal);
    }

    private static string Keys(params string[] keys) =>
        $"<kbd class=\"keys\">{string.Join("<span class=\"vh\">+</span>", keys.Select(key => $"<kbd>{key}</kbd>"))}</kbd>";
}
