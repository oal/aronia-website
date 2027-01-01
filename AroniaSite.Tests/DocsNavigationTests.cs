using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Aronia;
using Aronia.Content;
using Aronia.Reading;
using Aronia.Testing;
using AroniaSite.Cms.Components.Docs;
using AroniaSite.Cms.Docs;
using AroniaSite.Model;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace AroniaSite.Tests;

public sealed class DocsNavigationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Guides_fold_by_subject_in_the_admins_preview()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var topics = await host.CreateAsync(new DocPage { Heading = "Topic guides" }, slug: "topics", parent: docs.Entry.Id, site: "main");
        var model = await host.CreateAsync(new DocPage { Heading = "The content model", Subject = DocSubject.ContentModel }, slug: "model", parent: topics.Entry.Id, site: "main");
        var drafts = await host.CreateAsync(new DocPage { Heading = "Drafts", Subject = DocSubject.ChangesetsAndPlans }, slug: "drafts", parent: topics.Entry.Id, site: "main");
        var plans = await host.CreateAsync(new DocPage { Heading = "Plans", Subject = DocSubject.ContentModel }, slug: "plans", parent: topics.Entry.Id, site: "main");
        foreach (var page in new[] { home, docs, topics, model, drafts, plans })
        {
            await host.PublishAsync(page.Entry.Id);
        }

        // The admin's preview asks for stega marks, which name the entry a text is from: marked, equal texts of two pages differ.
        var site = await host.Services.GetRequiredService<SiteReaders>()
            .OpenAsync(new ReadRequest { Site = "main", PreviewToken = await PreviewTokenAsync(host), Stega = true }, cancellationToken: Ct);
        var marked = await site.EntryAsync<DocPage>(plans.Entry.Id, cancellationToken: Ct);
        Assert.NotEqual("Plans", marked!.Entry.Heading);
        Assert.Equal("Plans", Stega.Clean(marked.Entry.Heading));
        var tree = await DocsReading.TreeAsync(site, docs.Entry.Id, "Documentation", "/docs", Ct);

        // The pages are read in the same order: by subject, not by where they are under the kind.
        Assert.Equal(["The content model", "Plans", "Drafts"], tree.Children[0].Children.Select(page => Stega.Clean(page.Title!)));

        await using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        var html = await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<DocsShell>(ParameterView.FromDictionary(
            new Dictionary<string, object?> { [nameof(DocsShell.Tree)] = tree, [nameof(DocsShell.Current)] = plans.Entry.Id }))).ToHtmlString());

        // Each subject once, in DocSubject's order, and only the current page's is open.
        Assert.Equal(["Content model", "Changesets and plans"], Regex.Matches(html, "<summary class=\"docs-nav-group-title\">(.*?)</summary>").Select(match => match.Groups[1].Value));
        Assert.Equal([" open", ""], Regex.Matches(html, "<details class=\"docs-nav-group\"( open)?[^>]*>").Select(match => match.Groups[1].Value));
    }

    [Fact]
    public void Sections_that_moved_lead_to_an_anchor_on_another_page()
    {
        foreach (var page in MovedSections.Pages)
        {
            Assert.StartsWith("/docs/", page, StringComparison.Ordinal);
            Assert.All(MovedSections.Of(page), moved =>
            {
                Assert.DoesNotContain('#', moved.Key);
                Assert.StartsWith("/docs/", moved.Value, StringComparison.Ordinal);
                Assert.NotEqual(page, moved.Value.Split('#')[0]);
            });
        }
        Assert.Empty(MovedSections.Of("/docs/no-such-page"));
    }

    private static async Task<string> PreviewTokenAsync(AroniaTestHost host)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "preview-tokens")
        {
            Content = new StringContent(new JsonObject { ["site"] = "main", ["shared"] = true }.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        using var response = await host.Authoring.SendAsync(request, Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.True(response.IsSuccessStatusCode, body);
        return (string)JsonNode.Parse(body)!["secret"]!;
    }
}
