using Aronia.Razor;
using Aronia.Testing;
using AroniaSite.Cms;
using AroniaSite.Cms.Docs;
using AroniaSite.Cms.Highlighting;
using AroniaSite.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AroniaSite.Tests;

/// <summary>No CDN keeps this site's pages: the host does, by appsettings.Production.json.</summary>
public sealed class PageCacheTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Production_keeps_the_front_page_and_the_docs_in_memory()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "AroniaSite.slnx")))
        {
            folder = folder.Parent;
        }
        Assert.NotNull(folder);
        var production = new ConfigurationBuilder().AddJsonFile(Path.Combine(folder.FullName, "AroniaSite.Cms", "appsettings.Production.json")).Build();
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms =>
        {
            cms.AddSite<MainSite>().AddRazorSite<App>();
            cms.Services.AddHttpContextAccessor();
            cms.Services.AddSingleton(new HighlightOptions { Enabled = false, Directory = "" });
            cms.Services.AddSingleton<HighlightWorker>();
            cms.Services.AddSingleton<HighlightedCode>();
            cms.Services.AddSingleton<AdminShots>();
        }, configuration: new Dictionary<string, string?>
        {
            ["Aronia:Sites:main:Origin"] = "https://www.example.com",
            ["Aronia:PageCache:Megabytes"] = production["Aronia:PageCache:Megabytes"],
        });
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var guide = await host.CreateAsync(new DocPage { Heading = "Routes" }, slug: "routes", parent: docs.Entry.Id, site: "main");
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, guide.Entry.Id })
        {
            await host.PublishAsync(id);
        }

        using var client = new HttpClient(host.CreateHandler());
        foreach (var path in new[] { "/", "/docs", "/docs/routes" })
        {
            // The follower reads the publishes above in its own time, and drops the pages they changed.
            var answers = new List<string>();
            do
            {
                using var response = await client.GetAsync(new Uri($"https://www.example.com{path}"), Ct);
                answers.Add(response.Headers.TryGetValues("X-Aronia-Cache", out var values) ? values.Single() : "not kept");
            }
            while (answers[^1] != "hit" && answers.Count < 50 && await PauseAsync());
            Assert.True(answers[^1] == "hit", $"{path}: {string.Join(", ", answers)}");
        }
    }

    private static async Task<bool> PauseAsync()
    {
        await Task.Delay(100, Ct);
        return true;
    }
}
