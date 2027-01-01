using System.Text.Json.Nodes;
using Aronia;
using Aronia.Content;
using Aronia.Operations.Entries;
using Aronia.Razor;
using Aronia.Testing;
using AroniaSite.Cms;
using AroniaSite.Cms.Docs;
using AroniaSite.Cms.Highlighting;
using AroniaSite.Cms.Performance;
using AroniaSite.Model;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace AroniaSite.Tests;

/// <summary>A release's notes, taken apart by reader: on its page, in the list of releases and as Markdown.</summary>
public sealed class ReleaseNotesTests
{
    private const string Body = """
        ## Upgrade

        See [the docs](aronia:$docs) and [Forms](#forms).

        ## Breaking changes

        ### Forms

        **Affects you if** you draw forms yourself. Call `Draw`.

        ## New

        ### Forms

        :::change{for=editors}
        :::

        Editors build forms in the admin. They are in [the docs](/docs).

        ### Select with `Select`

        :::change{for=developers}
        `Posts.cs`

        ```csharp
        Select(p => p.Heading)
        ```

        `Program.cs`

        ```csharp
        Run();
        ```

        It reads two fields.
        :::

        Typed reads:

        - Only the fields you select.

        ### Without a reader

        Falls to developers.

        ## Fixed

        - A bug.
        """;

    [Fact]
    public async Task A_release_is_set_by_reader_on_its_page_in_the_list_and_as_Markdown()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms =>
        {
            cms.AddSite<MainSite>().AddRazorSite<App>();
            cms.Services.AddHttpContextAccessor();
            cms.Services.AddSingleton(new HighlightOptions { Enabled = false, Directory = "" });
            cms.Services.AddSingleton<HighlightWorker>();
            cms.Services.AddSingleton<HighlightedCode>();
            cms.Services.AddSingleton<AdminShots>();
            cms.Services.AddTransient<IStartupFilter, AtAGlanceTests.MarkdownViewsFilter>();
        }, configuration: new Dictionary<string, string?> { ["Aronia:Sites:main:Origin"] = "https://www.example.com" });
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var list = await host.CreateAsync(new ChangelogPage { Heading = "Release notes" }, slug: "release-notes", parent: home.Entry.Id, site: "main");
        var settings = await host.CreateAsync(new SiteSettings { Changelog = list.Entry.Id }, site: "main");
        var release = await host.ExecuteAsync(new CreateEntry
        {
            Type = "release",
            Site = "main",
            Target = "shared",
            Fields = new JsonObject
            {
                ["slug"] = "1", ["version"] = "0.1.0-preview.1", ["releasedOn"] = "2026-12-08", ["headline"] = "Forms", ["upgradeNote"] = "Stop older hosts.",
                ["body"] = new JsonObject { ["$markdown"] = Body.Replace("aronia:$docs", $"aronia:{docs.Entry.Id}", StringComparison.Ordinal) },
            },
        });
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, list.Entry.Id, settings.Entry.Id, release.Entry.Id })
        {
            await host.PublishAsync(id);
        }
        using var client = new HttpClient(host.CreateHandler());
        async Task<string> GetAsync(string path)
        {
            var source = await client.GetStringAsync(new Uri("https://www.example.com" + path), TestContext.Current.CancellationToken);
            return string.Concat(source.Split('\n').Select(line => line.Trim()));
        }

        // The second heading with the same text has the second anchor, on the page as in the list's links.
        var page = await GetAsync("/release-notes/1");
        var editors = page[page.IndexOf("id=\"editors\"", StringComparison.Ordinal)..page.IndexOf("id=\"developers\"", StringComparison.Ordinal)];
        Assert.Contains("id=\"forms-2\"", editors);
        Assert.Contains("<span class=\"note-line\">Editors build forms in the admin.</span>", editors);
        var developers = page[page.IndexOf("id=\"developers\"", StringComparison.Ordinal)..page.IndexOf("id=\"upgrade\"", StringComparison.Ordinal)];
        Assert.Contains("Select with <code>Select</code>", developers);
        Assert.Contains(">Posts.cs</button>", developers);
        Assert.Contains("It reads two fields.", developers);
        Assert.Contains("<details class=\"rn-details\" open>", developers);
        Assert.Contains("Without a reader", developers);
        Assert.DoesNotContain("id=\"operations\"", page);
        var upgrade = page[page.IndexOf("id=\"upgrade\"", StringComparison.Ordinal)..];
        Assert.Contains("If you draw forms yourself.", upgrade);
        // A link in the text goes to its page, though the text was taken apart.
        Assert.Contains("href=\"/docs\"", upgrade);
        Assert.Contains("A bug.", upgrade);
        Assert.Contains("Stop older hosts.</span> 1\u00a0breaking change.", System.Net.WebUtility.HtmlDecode(page));

        var index = await GetAsync("/release-notes");
        Assert.Contains("href=\"/release-notes/1#forms-2\"", index);
        Assert.Contains("href=\"/release-notes/1#without-a-reader\"", index);
        var markdown = await client.GetStringAsync(new Uri("https://www.example.com/release-notes/1.md"), TestContext.Current.CancellationToken);
        Assert.Contains("For developers.\n\n`Posts.cs`\n\n```csharp\nSelect(p => p.Heading)\n```", markdown);
        Assert.Contains("Stop older hosts.", markdown);
        Assert.Contains("1\u00a0release since 8 December 2026.", System.Net.WebUtility.HtmlDecode(index));
    }

    [Fact]
    public void A_measured_change_is_against_the_release_before_and_leaves_out_what_runs_differ_by()
    {
        Assert.Empty(MeasureChange.In("0.1.0-preview.1"));
        Assert.Empty(MeasureChange.In("9.9.9"));
        var changes = ReleaseResults.All.SelectMany(release => MeasureChange.In(release.Version)).ToList();
        Assert.NotEmpty(changes);
        Assert.All(changes, change =>
        {
            Assert.True(Math.Abs(change.To / change.From - 1) >= .06);
            Assert.NotEqual(change.Measure.Show(change.From), change.Measure.Show(change.To));
            Assert.EndsWith(change.To < change.From ? "less" : "more", change.Percent);
        });
    }
}
