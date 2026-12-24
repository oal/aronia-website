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

/// <summary>"At a glance" on a docs page: a box above the text when it is filled in, and nothing at all when it isn't.</summary>
public sealed class AtAGlanceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_docs_page_shows_the_box_only_when_it_has_text()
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
        async Task<string> PageAsync(string slug, JsonNode? glance)
        {
            var fields = new JsonObject { ["slug"] = slug, ["heading"] = "Routes", ["body"] = new JsonObject { ["$markdown"] = "The text." } };
            if (glance is not null)
            {
                fields["atAGlance"] = glance;
            }
            var page = await host.ExecuteAsync(new CreateEntry { Type = "docPage", Site = "main", Parent = new EntryRef(docs.Entry.Id), Target = "shared", Fields = fields });
            await host.PublishAsync(page.Entry.Id);
            using var client = new HttpClient(host.CreateHandler());
            return await client.GetStringAsync(new Uri($"https://www.example.com/docs/{slug}"), Ct);
        }

        var filled = await PageAsync("filled", new JsonObject { ["$markdown"] = "Every page has a path.\n\n- It follows the page when it `moves`." });
        var box = filled.IndexOf("<details class=\"glance\" open", StringComparison.Ordinal);
        Assert.True(box >= 0, filled);
        Assert.InRange(filled.IndexOf("Every page has a path.", StringComparison.Ordinal), box, filled.IndexOf("The text.", StringComparison.Ordinal));
        Assert.Contains("<code>moves</code>", filled, StringComparison.Ordinal);

        Assert.DoesNotContain("glance", await PageAsync("unset", null), StringComparison.OrdinalIgnoreCase);
        // What an editor leaves behind when the text is deleted.
        var cleared = new JsonObject { ["type"] = "doc", ["attrs"] = new JsonObject { ["schemaVersion"] = 1 }, ["content"] = new JsonArray(new JsonObject { ["type"] = "paragraph" }) };
        Assert.DoesNotContain("glance", await PageAsync("cleared", cleared), StringComparison.OrdinalIgnoreCase);
    }
}
