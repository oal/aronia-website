using System.Text.Json.Nodes;
using System.Xml.Linq;
using Aronia;
using Aronia.Reading;
using Aronia.Testing;
using AroniaSite.Cms.Blog;
using AroniaSite.Model;
using Microsoft.Extensions.DependencyInjection;

namespace AroniaSite.Tests;

/// <summary>Tests for blog reading helpers, author resolution, and Atom 1.0 feed generation.</summary>
public sealed class BlogTests
{
    private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void ReadingMinutes_returns_at_least_one_and_scales_with_word_count()
    {
        Assert.Equal(1, BlogReading.ReadingMinutes(RichText.Empty));

        var words = string.Join(' ', Enumerable.Repeat("aronia", 450));
        var doc = RichText.FromJson(new JsonObject
        {
            ["type"] = "doc",
            ["content"] = new JsonArray
            {
                new JsonObject
                {
                    ["type"] = "paragraph",
                    ["content"] = new JsonArray { new JsonObject { ["type"] = "text", ["text"] = words } },
                },
            },
        });
        Assert.Equal(3, BlogReading.ReadingMinutes(doc));
    }

    [Fact]
    public async Task Atom_feed_is_valid_RFC4287_with_or_without_authors_and_posts()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var blog = await host.CreateAsync(new BlogIndex { Heading = "Blog", Intro = "Longer essays." }, slug: "blog", parent: home.Entry.Id, site: "main");
        await host.PublishAsync(home.Entry.Id);
        await host.PublishAsync(blog.Entry.Id);

        var readers = host.Services.GetRequiredService<SiteReaders>();
        var origin = new Uri("https://getaronia.com/");

        // Empty blog still emits a valid Atom feed with declaration and feed-level author.
        var emptySite = await readers.OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
        var blogRead = Assert.Single(await emptySite.Query<BlogIndex>().Take(1).ToListAsync(Ct));
        var emptyXml = BlogFeedEndpoints.BuildAtomXml(origin, blogRead, [], null);
        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", emptyXml, StringComparison.Ordinal);
        var emptyDoc = XDocument.Parse(emptyXml);
        Assert.Equal("Aronia", emptyDoc.Root!.Element(Atom + "author")?.Element(Atom + "name")?.Value);
        Assert.Empty(emptyDoc.Root!.Elements(Atom + "entry"));

        // Publish one post with an author and one without; also create an unpublished draft author.
        var publishedAuthor = await host.CreateAsync(new Author { Name = "Olav", Role = "Creator of Aronia" }, site: "main");
        await host.PublishAsync(publishedAuthor.Entry.Id);
        var draftAuthor = await host.CreateAsync(new Author { Name = "Draft Author" }, site: "main");

        var withAuthor = await host.CreateAsync(new BlogPost
        {
            Heading = "With author",
            PublishedOn = new DateOnly(2026, 12, 18),
            Author = publishedAuthor.Entry.Id,
            Summary = "Post summary.",
        }, slug: "with-author", parent: blog.Entry.Id, site: "main");
        var withoutAuthor = await host.CreateAsync(new BlogPost
        {
            Heading = "Without author",
            PublishedOn = new DateOnly(2026, 12, 10),
        }, slug: "without-author", parent: blog.Entry.Id, site: "main");
        await host.PublishAsync(withAuthor.Entry.Id);
        await host.PublishAsync(withoutAuthor.Entry.Id);

        var site = await readers.OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
        Assert.Null(await BlogReading.AuthorOfAsync(site, null, Ct));
        Assert.Null(await BlogReading.AuthorOfAsync(site, new Ref<Author>(draftAuthor.Entry.Id), Ct));

        var posts = await BlogReading.PostsAsync(site, Ct);
        // The list that links between posts has the same posts, in the same order, without their texts.
        var items = await BlogReading.PostItemsAsync(site, Ct);
        Assert.Equal(posts.Select(post => (post.Id, post.Url, post.Entry.Heading)), items.Select(item => (item.Id, item.Url, item.Value.Heading)));
        var authors = await BlogReading.AuthorsAsync(site, Ct);
        var xml = BlogFeedEndpoints.BuildAtomXml(origin, blogRead, posts, authors);
        var doc = XDocument.Parse(xml);

        var feedUpdated = DateTimeOffset.Parse(doc.Root!.Element(Atom + "updated")!.Value);
        var entries = doc.Root!.Elements(Atom + "entry").ToList();
        Assert.Equal(2, entries.Count);
        Assert.All(entries, entry => Assert.True(feedUpdated >= DateTimeOffset.Parse(entry.Element(Atom + "updated")!.Value)));
        Assert.Equal("Olav", entries[0].Element(Atom + "author")?.Element(Atom + "name")?.Value);
        Assert.Equal("Post summary.", entries[0].Element(Atom + "summary")?.Value);
        Assert.Null(entries[1].Element(Atom + "author"));
    }
}
