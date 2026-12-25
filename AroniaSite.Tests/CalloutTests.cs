using System.Text.Json.Nodes;
using Aronia;
using Aronia.Content;
using Aronia.Operations.Entries;
using Aronia.Razor;
using Aronia.Testing;
using AroniaSite.Cms;
using AroniaSite.Cms.Docs;
using AroniaSite.Cms.Highlighting;
using AroniaSite.Model;
using Microsoft.Extensions.DependencyInjection;

namespace AroniaSite.Tests;

/// <summary>A callout in a docs page's text: its tone shows by color and icon, and is named for readers who see neither.</summary>
public sealed class CalloutTests
{
    [Fact]
    public async Task A_callout_names_its_tone_with_and_without_a_title()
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
            :::callout{tone=warning title="Database first"}
            Then the `blobs`.
            :::

            :::callout{tone=tip}
            Use the cache.
            :::

            :::callout{title="Preview"}
            It may change.
            :::
            """;
        var page = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(docs.Entry.Id),
            Target = "shared",
            Fields = new JsonObject { ["slug"] = "backups", ["heading"] = "Backups", ["body"] = new JsonObject { ["$markdown"] = body } },
        });
        await host.PublishAsync(page.Entry.Id);
        using var client = new HttpClient(host.CreateHandler());
        var source = await client.GetStringAsync(new Uri("https://www.example.com/docs/backups"), TestContext.Current.CancellationToken);
        var html = string.Concat(source.Split('\n').Select(line => line.Trim()));

        // With a title, the icon says the tone; without one, the title does, and the icon stays silent.
        Assert.Contains("<aside class=\"callout callout-warning\" aria-label=\"Warning: Database first\">", html, StringComparison.Ordinal);
        Assert.Contains("<svg viewBox=\"0 0 24 24\" role=\"img\" aria-label=\"Warning\"><path d=\"M12 3.5 2.5 20", html, StringComparison.Ordinal);
        Assert.Contains("<span>Database first</span>", html, StringComparison.Ordinal);
        Assert.Contains("<code>blobs</code>", html, StringComparison.Ordinal);
        Assert.Contains("<aside class=\"callout callout-tip\" aria-label=\"Tip\">", html, StringComparison.Ordinal);
        Assert.Contains("<svg viewBox=\"0 0 24 24\" aria-hidden=\"true\"><path d=\"M9 18h6", html, StringComparison.Ordinal);
        Assert.Contains("<span>Tip</span>", html, StringComparison.Ordinal);
        // No tone is a note.
        Assert.Contains("<aside class=\"callout callout-note\" aria-label=\"Note: Preview\">", html, StringComparison.Ordinal);
    }
}
