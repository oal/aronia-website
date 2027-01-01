using System.Text.Json.Nodes;
using Aronia;
using Aronia.Content;
using Aronia.Operations.Entries;
using Aronia.Reading;
using Aronia.Search;
using Aronia.Testing;
using AroniaSite.Cms.Docs;
using AroniaSite.Model;
using Microsoft.Extensions.DependencyInjection;

namespace AroniaSite.Tests;

/// <summary>The docs pages' summaries are kept in a static, by site and locale, which other tests' hosts share: these run alone.</summary>
[CollectionDefinition(nameof(KeptSummaries), DisableParallelization = true)]
public sealed class KeptSummaries;

[Collection(nameof(KeptSummaries))]
public sealed class KeptSummaryTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Summaries_are_kept_between_requests_until_a_docs_page_is_published()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var topics = await host.CreateAsync(new DocPage { Heading = "Topic guides" }, slug: "topics", parent: docs.Entry.Id, site: "main");
        var routes = await host.CreateAsync(new DocPage { Heading = "Routes", Summary = "How pages get their addresses.", Subject = DocSubject.ContentModel }, slug: "routes", parent: topics.Entry.Id, site: "main");
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, topics.Entry.Id, routes.Entry.Id })
        {
            await host.PublishAsync(id);
        }
        var readers = host.Services.GetRequiredService<SiteReaders>();
        async Task<(IReadOnlyList<string?> Summaries, IReadOnlyList<string> Tags)> ReadAsync()
        {
            var site = await readers.OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
            // As an HTML docs page reads: the tree, then the pages under it, whose summaries the tree's read has.
            await DocsReading.TreeAsync(site, docs.Entry.Id, "Documentation", "/docs", Ct);
            var children = await DocsReading.ChildrenAsync(site, topics.Entry.Id, Ct);
            return ([.. children.Select(c => c.Summary)], site.CacheTags);
        }
        async Task<Dictionary<Guid, DocsReading.DocMeta>> KeptAsync() =>
            await DocsReading.SummariesAsync(await readers.OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct), Ct);

        // Read, then kept: the second request is given the same summaries without reading them (a read makes new ones), and
        // still carries the list's tag and the shown page's.
        var (first, tags) = await ReadAsync();
        Assert.Equal(["How pages get their addresses."], first);
        Assert.Equal(DocSubject.ContentModel, (await KeptAsync())[routes.Entry.Id].Subject);
        Assert.Contains("l:main:docPage:en", tags);
        Assert.Contains($"e:{routes.Entry.Id}", tags);
        var (second, hitTags) = await ReadAsync();
        Assert.Equal(first, second);
        Assert.Contains("l:main:docPage:en", hitTags);
        Assert.Contains($"e:{routes.Entry.Id}", hitTags);
        Assert.Same(await KeptAsync(), await KeptAsync());

        // A summary published: the next request shows it. (The test host's clock stands still; a server's moves on.)
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.ExecuteAsync(new UpdateEntry { Entry = new EntryRef(routes.Entry.Id), Set = new JsonObject { ["summary"] = "Where pages live." } });
        await host.PublishAsync(routes.Entry.Id);
        Assert.Equal(["Where pages live."], (await ReadAsync()).Summaries);
        Assert.Same(await KeptAsync(), await KeptAsync());

        // A new page published, then one taken down: each shows at once.
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        var redirects = await host.CreateAsync(new DocPage { Heading = "Redirects", Summary = "Old links keep working.", Subject = DocSubject.ContentModel }, slug: "redirects", parent: topics.Entry.Id, site: "main");
        await host.PublishAsync(redirects.Entry.Id);
        Assert.Equal(["Where pages live.", "Old links keep working."], (await ReadAsync()).Summaries);
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.ExecuteAsync(new UnpublishEntry { Entry = new EntryRef(routes.Entry.Id) });
        Assert.Equal(["Old links keep working."], (await ReadAsync()).Summaries);
    }
}
