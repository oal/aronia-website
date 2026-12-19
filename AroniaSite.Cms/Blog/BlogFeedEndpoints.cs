using System.Text;
using System.Xml.Linq;
using Aronia.AspNetCore;
using Aronia.Query;
using Aronia.RateLimits;
using Aronia.Razor;
using Aronia.Reading;
using AroniaSite.Model;

namespace AroniaSite.Cms.Blog;

/// <summary>Atom 1.0 feed for the blog at <c>/blog/feed.xml</c>, carrying its reads' cache tags like pages do.</summary>
public static class BlogFeedEndpoints
{
    private const string AtomContentType = "application/atom+xml; charset=utf-8";
    private const string Locale = "en";
    private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";

    public static IEndpointRouteBuilder MapBlogFeed(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.MapMethods("/blog/feed.xml", ["GET", "HEAD"], FeedAsync)
            .RequireRateLimit(RateLimitPolicies.Query);
        return app;
    }

    private static async Task<IResult> FeedAsync(HttpContext context, SiteReaders sites, IConfiguration configuration, CancellationToken cancellationToken)
    {
        var site = await sites.OpenAsync(new ReadRequest { Site = "main", Locale = Locale }, cancellationToken: cancellationToken);
        var blog = (await site.Query<BlogIndex>().Take(1).ToListAsync(cancellationToken)).FirstOrDefault();
        var posts = await BlogReading.PostsAsync(site, cancellationToken);
        var authors = posts.Any(p => p.Entry.Author is not null)
            ? await BlogReading.AuthorsAsync(site, cancellationToken)
            : null;

        var configuredOrigin = configuration["Aronia:Sites:main:Origin"];
        var known = !string.IsNullOrEmpty(configuredOrigin);
        var origin = new Uri((known ? configuredOrigin! : $"{context.Request.Scheme}://{context.Request.Host}").TrimEnd('/') + "/");

        var xml = BuildAtomXml(origin, blog, posts, authors);
        var headers = context.Response.Headers;
        if (known)
        {
            headers.CacheControl = context.RequestServices.GetRequiredService<RazorSiteOptions>().CacheControl;
            var query = context.RequestServices.GetRequiredService<QueryOptions>();
            headers[query.TagHeader] = string.Join(',', query.Budget(site.CacheTags, "main"));
        }
        else
        {
            headers.CacheControl = "no-store";
        }
        return Results.Text(xml, AtomContentType, Encoding.UTF8);
    }

    /// <summary>Builds a valid Atom 1.0 (RFC 4287) document for the given blog index and posts.</summary>
    internal static string BuildAtomXml(
        Uri origin,
        EntryRead<BlogIndex>? blog,
        IReadOnlyList<EntryRead<BlogPost>> posts,
        IReadOnlyDictionary<Guid, EntryRead<Author>>? authors)
    {
        var blogUrl = new Uri(origin, blog?.Url ?? "/blog").AbsoluteUri;
        var feedUrl = new Uri(origin, "/blog/feed.xml").AbsoluteUri;

        var updated = posts.Count > 0
            ? posts.Max(EntryUpdated)
            : DateTimeOffset.UnixEpoch;

        // RFC 4287 §4.1.1: a feed must carry an <author> unless every entry has one; posts may omit Author.
        var feed = new XElement(Atom + "feed",
            new XElement(Atom + "title", blog is not null ? $"Aronia — {blog.Entry.Heading}" : "Aronia — Blog"),
            new XElement(Atom + "id", blogUrl),
            new XElement(Atom + "updated", updated.ToString("O")),
            new XElement(Atom + "author", new XElement(Atom + "name", "Aronia")),
            new XElement(Atom + "link", new XAttribute("href", blogUrl), new XAttribute("rel", "alternate")),
            new XElement(Atom + "link", new XAttribute("href", feedUrl), new XAttribute("rel", "self"), new XAttribute("type", "application/atom+xml")));

        if (blog?.Entry.Intro is { Length: > 0 } intro)
        {
            feed.Add(new XElement(Atom + "subtitle", intro));
        }

        foreach (var post in posts.Where(p => p.Url is not null))
        {
            var postUrl = new Uri(origin, post.Url!).AbsoluteUri;
            var postPublished = new DateTimeOffset(post.Entry.PublishedOn.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var item = new XElement(Atom + "entry",
                new XElement(Atom + "title", post.Entry.Heading),
                new XElement(Atom + "id", postUrl),
                new XElement(Atom + "link", new XAttribute("href", postUrl), new XAttribute("rel", "alternate")),
                new XElement(Atom + "published", postPublished.ToString("O")),
                new XElement(Atom + "updated", EntryUpdated(post).ToString("O")));

            if (post.Entry.Author is { Id: var authorId } && authors is not null && authors.TryGetValue(authorId, out var author))
            {
                item.Add(new XElement(Atom + "author", new XElement(Atom + "name", author.Entry.Name)));
            }
            if (post.Entry.Summary is { Length: > 0 } summary)
            {
                item.Add(new XElement(Atom + "summary", summary));
            }
            feed.Add(item);
        }

        var doc = new XDocument(new XDeclaration("1.0", "utf-8", null), feed);
        return $"{doc.Declaration}\n{doc}";
    }

    private static DateTimeOffset EntryUpdated(EntryRead<BlogPost> post)
    {
        var published = new DateTimeOffset(post.Entry.PublishedOn.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        return post.PublishedAt is { } at && at > published ? at : published;
    }
}
