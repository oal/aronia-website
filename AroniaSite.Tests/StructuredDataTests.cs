using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Aronia;
using Aronia.AspNetCore;
using Aronia.Razor;
using Aronia.Testing;
using AroniaSite.Cms;
using AroniaSite.Cms.Docs;
using AroniaSite.Cms.Highlighting;
using AroniaSite.Cms.Performance;
using AroniaSite.Model;
using Microsoft.Extensions.DependencyInjection;

namespace AroniaSite.Tests;

/// <summary>What each type of page says about itself to search engines and link previews.</summary>
public sealed partial class StructuredDataTests
{
    private const string Origin = "https://www.example.com";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Every_page_type_describes_what_it_shows()
    {
        var blobs = Path.Combine(Path.GetTempPath(), "aronia-site-tests", Guid.NewGuid().ToString("N"));
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms =>
        {
            cms.AddSite<MainSite>().UseFileSystemBlobs(blobs).AddRazorSite<App>(site =>
            {
                site.SiteName = "Aronia";
                site.Organization = StructuredData.Organization(Origin);
            });
            cms.Services.AddHttpContextAccessor();
            cms.Services.AddSingleton(new HighlightOptions { Enabled = false, Directory = "" });
            cms.Services.AddSingleton<HighlightWorker>();
            cms.Services.AddSingleton<HighlightedCode>();
            cms.Services.AddSingleton<AdminShots>();
        }, configuration: new Dictionary<string, string?> { ["Aronia:Sites:main:Origin"] = Origin });

        async Task<Guid> AddAsync<T>(T entry, string? slug = null, Guid? parent = null) where T : class, IEntry
        {
            var made = await host.CreateAsync(entry, slug: slug, parent: parent, site: "main");
            await host.PublishAsync(made.Entry.Id);
            return made.Entry.Id;
        }
        var home = await AddAsync(new Page
        {
            Heading = "Aronia: Content management",
            Summary = "A CMS.",
            Sections =
            [
                new(new VideoHero { Headline = "A CMS", Videos = [new HeroVideo { Audience = VideoAudience.Editors, Heading = "For editors", Text = "Write a post.", YouTubeId = "XjMXV63Zu58", Length = "1:53" }] }, "videos"),
                new(new FeatureGroups { Heading = "More", Groups = [new FeatureGroup { Title = "Building", Features = [new Feature { Name = "Tests", Text = "Run them." }] }] }, "features"),
            ],
        }, "home");
        await AddAsync(new Page
        {
            Heading = "Performance",
            Summary = "Every release on one machine.",
            Sections = [new(new Benchmarks { Heading = "Server", Shows = BenchmarkView.Server }, "server")],
        }, "performance", home);
        var docs = await AddAsync(new DocsIndex { Heading = "Documentation" }, "docs", home);
        var tags = await AddAsync(new DocTagsPage { Heading = "Tags" }, "tags", docs);
        var changelog = await AddAsync(new ChangelogPage { Heading = "Release notes" }, "release-notes", home);
        await AddAsync(new SiteSettings { Changelog = changelog, DocTags = tags });
        var sqlite = await AddAsync(new DocTag { Name = "SQLite", Text = "One file." }, "sqlite");
        var guides = await AddAsync(new DocPage { Heading = "How-to guides" }, "how-to", docs);
        var guide = await AddAsync(new DocPage { Heading = "Keep a small site", Summary = "In one file.", Subject = DocSubject.DeployAndOperate, Tags = [sqlite] }, "small", guides);
        await AddAsync(new DocPage { Heading = "Less common cases" }, "cases", guide);
        var compare = await AddAsync(new ComparisonsIndex { Heading = "Comparisons" }, "compare", docs);
        await AddAsync(new ComparisonPage { Heading = "Aronia and Other", OtherCms = "Other", CheckedOn = new DateOnly(2026, 12, 20) }, "other", compare);
        await AddAsync(new Release { Version = "0.1.0-preview.1", ReleasedOn = new DateOnly(2026, 12, 8), Headline = "The first" }, "0-1-0-preview-1");
        await AddAsync(new Release { Version = "0.1.0-preview.2", ReleasedOn = new DateOnly(2026, 12, 10), Headline = "The second" }, "0-1-0-preview-2");
        var author = await AddAsync(new Author { Name = "Olav", Role = "Creator of Aronia", Bio = "Writes here.", Url = "https://github.com/oal" });
        var blog = await AddAsync(new BlogIndex { Heading = "Blog" }, "blog", home);
        await AddAsync(new BlogPost { Heading = "A post", Summary = "About it.", PublishedOn = new DateOnly(2026, 12, 31), Author = author }, "a-post", blog);

        await AddAsync(new BlogPost { Heading = "No author", PublishedOn = new DateOnly(2026, 12, 30) }, "no-author", blog);
        var linked = await AddAsync(new Author { Name = "李小龍", Url = "https://example.org/li" });
        await AddAsync(new BlogPost { Heading = "No bio", PublishedOn = new DateOnly(2026, 12, 29), Author = linked }, "no-bio", blog);

        // An MP4's first box, which is enough to upload it as one.
        using var form = new MultipartFormDataContent { { new ByteArrayContent([0, 0, 0, 24, .. "ftypisom"u8, 0, 0, 2, 0, .. "isommp41"u8]), "file", "editors.mp4" } };
        using var uploaded = await host.Authoring.PostAsync(new Uri("uploads", UriKind.Relative), form, Ct);
        Assert.True(uploaded.IsSuccessStatusCode, await uploaded.Content.ReadAsStringAsync(Ct));
        var sha = (string)JsonNode.Parse(await uploaded.Content.ReadAsStringAsync(Ct))!["blob"]!["sha256"]!;
        var file = await host.CreateAsync(new Aronia.Assets.Video { Blob = new AssetBlob(sha), Title = "For editors" });
        await host.PublishAsync(file.Entry.Id);
        await AddAsync(new FrontVideos { Editors = file.Entry.Id });

        using var client = new HttpClient(host.CreateHandler());
        async Task<Graph> ReadAsync(string path)
        {
            var html = await client.GetStringAsync(new Uri(Origin + path), Ct);
            Assert.Contains("property=\"og:title\"", html, StringComparison.Ordinal);
            Assert.Contains($"property=\"og:image\" content=\"{Origin}/", html, StringComparison.Ordinal);
            var graph = new Graph(path, JsonNode.Parse(Script().Match(html).Groups[1].Value)!["@graph"]!.AsArray());
            graph.Check();
            return graph;
        }

        var front = await ReadAsync("/");
        var software = front.Of("SoftwareApplication");
        Assert.Equal($"{Origin}/#software", (string?)software["@id"]);
        Assert.Equal("0.1.0-preview.2", (string?)software["softwareVersion"]);
        Assert.Equal($"{Origin}/release-notes/0-1-0-preview-2", (string?)software["releaseNotes"]);
        Assert.Equal(["Tests: Run them."], software["featureList"]!.AsArray().Select(feature => (string?)feature));
        Assert.Equal(0, (int?)software["offers"]!["price"]);
        Assert.Equal($"{Origin}/", (string?)software["mainEntityOfPage"]!["@id"]);
        Assert.Equal($"{Origin}/", (string?)front.Of("Organization")["url"]);
        Assert.Equal($"{Origin}/search?q={{search_term_string}}", (string?)front.Of("WebSite")["potentialAction"]!["target"]!["urlTemplate"]);

        var video = front.Of("VideoObject");
        Assert.Equal("Aronia: For editors", (string?)video["name"]);
        Assert.Equal("PT1M53S", (string?)video["duration"]);
        Assert.Equal($"{Origin}/video/editors.webp", (string?)video["thumbnailUrl"]);
        Assert.Contains("editors.mp4", (string?)video["contentUrl"], StringComparison.Ordinal);
        Assert.NotNull(video["uploadDate"]);

        var dataset = (await ReadAsync("/performance")).Of("Dataset");
        Assert.Equal(Origin + ReleaseResults.Path, (string?)dataset["distribution"]!["contentUrl"]);
        Assert.Equal(Measures.All.Count, dataset["variableMeasured"]!.AsArray().Count);

        // A kind's page lists its guides; a guide is an article.
        Assert.Equal(["Keep a small site"], (await ReadAsync("/docs/how-to")).Listed("CollectionPage"));
        var article = (await ReadAsync("/docs/how-to/small")).Of("TechArticle");
        Assert.Equal("Deploy and operate", (string?)article["articleSection"]);
        Assert.Equal(["SQLite"], article["keywords"]!.AsArray().Select(keyword => (string?)keyword));
        Assert.Equal($"{Origin}/docs/how-to", (string?)article["isPartOf"]!["@id"]);
        Assert.Equal($"{Origin}/docs/how-to/small/cases", (string?)article["hasPart"]![0]!["@id"]);
        Assert.Equal($"{Origin}/#software", (string?)article["about"]!["@id"]);

        Assert.Contains("How-to guides", (await ReadAsync("/docs")).Listed("CollectionPage"));
        Assert.Equal(["Keep a small site"], (await ReadAsync("/docs/tags/sqlite")).Listed("CollectionPage"));
        var term = (await ReadAsync("/docs/tags")).Of("DefinedTermSet")["hasDefinedTerm"]![0]!;
        Assert.Equal((string?)term["@id"], (string?)(await ReadAsync("/docs/tags/sqlite")).Of("DefinedTerm")["@id"]);

        Assert.Equal(["Aronia and Other"], (await ReadAsync("/docs/compare")).Listed("CollectionPage"));
        var comparison = await ReadAsync("/docs/compare/other");
        Assert.Equal(["Aronia", "Other"], comparison.Of("TechArticle")["about"]!.AsArray().Select(about => (string?)about!["name"]));
        // Modified when it was last changed, which isn't the day its facts were checked.
        var compared = comparison.Of("TechArticle");
        Assert.True(DateTimeOffset.Parse((string)compared["dateModified"]!) >= DateTimeOffset.Parse((string)compared["datePublished"]!));
        Assert.Equal("2026-12-20", (string?)comparison.Of("WebPage")["lastReviewed"]);

        // The day the page shows, not the day the notes were published in the CMS.
        Assert.Equal(["Aronia 0.1.0-preview.2", "Aronia 0.1.0-preview.1"], (await ReadAsync("/release-notes")).Listed("CollectionPage"));
        var release = await ReadAsync("/release-notes/0-1-0-preview-1");
        Assert.Equal("2026-12-08", (string?)release.Of("TechArticle")["datePublished"]);
        Assert.Equal("2026-12-08", (string?)release.Of("WebPage")["datePublished"]);

        var post = (await ReadAsync("/blog/a-post")).Of("BlogPosting");
        Assert.Equal("2026-12-31", (string?)post["datePublished"]);
        Assert.Equal("https://github.com/oal", (string?)post["author"]!["url"]);
        Assert.Equal($"{Origin}/#person-{author}", (string?)post["author"]!["@id"]);
        Assert.Equal($"{Origin}/#organization", (string?)(await ReadAsync("/blog/no-author")).Of("BlogPosting")["author"]!["@id"]);
        // An address without a bio is still shown, and a name without Latin letters is still its own person.
        Assert.Equal($"{Origin}/#person-{linked}", (string?)(await ReadAsync("/blog/no-bio")).Of("BlogPosting")["author"]!["@id"]);
        Assert.Contains("<a href=\"https://example.org/li\" rel=\"author\">", await client.GetStringAsync(new Uri(Origin + "/blog/no-bio"), Ct), StringComparison.Ordinal);
        var listed = (await ReadAsync("/blog")).Of("Blog")["blogPost"]![0]!;
        Assert.Equal((string?)post["@id"], (string?)listed["@id"]);
        Directory.Delete(blobs, recursive: true);
    }

    [Theory]
    [InlineData("1:53", "PT1M53S")]
    [InlineData("12:05", "PT12M5S")]
    [InlineData("two minutes", null)]
    public void A_videos_length_is_written_as_schema_org_writes_one(string shown, string? expected) =>
        Assert.Equal(expected, StructuredData.Duration(shown));

    [GeneratedRegex("<script type=\"application/ld\\+json\">(.*?)</script>", RegexOptions.Singleline)]
    private static partial Regex Script();

    private sealed record Graph(string Path, JsonArray Nodes)
    {
        public JsonObject Of(string type) => Assert.Single(Nodes.OfType<JsonObject>(), node => (string?)node["@type"] == type);

        public IEnumerable<string?> Listed(string page)
        {
            Of(page);
            return Of("ItemList")["itemListElement"]!.AsArray().Select(item => (string?)item!["name"]);
        }

        /// <summary>Every address is absolute, and every reference by id alone is to something this page describes.</summary>
        public void Check()
        {
            var objects = Walk(Nodes).ToList();
            var described = objects.Where(node => node.Count > 1).Select(node => (string?)node["@id"]).ToHashSet();
            Assert.All(objects, node =>
            {
                if (node.Count == 1 && node["@id"] is { } id)
                {
                    Assert.True(described.Contains((string?)id), $"{Path}: nothing has the id {id}");
                }
                foreach (var key in new[] { "@id", "url", "image", "contentUrl", "releaseNotes" })
                {
                    if (node[key] is JsonValue value)
                    {
                        Assert.StartsWith("https://", (string?)value, StringComparison.Ordinal);
                    }
                }
            });
        }

        private static IEnumerable<JsonObject> Walk(JsonNode? node) => node switch
        {
            JsonObject item => item.SelectMany(property => Walk(property.Value)).Prepend(item),
            JsonArray list => list.SelectMany(Walk),
            _ => [],
        };
    }
}
