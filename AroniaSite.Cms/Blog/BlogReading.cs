using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Aronia;
using Aronia.Content;
using Aronia.Reading;
using AroniaSite.Model;

namespace AroniaSite.Cms.Blog;

/// <summary>A blog post in a list of links: everything but its text, cover and author.</summary>
public sealed record PostItem(string Heading, DateOnly PublishedOn, string? Summary);

/// <summary>Reading the blog: listing posts newest first, checking whether any post is published, and estimating reading time.</summary>
public static class BlogReading
{
    private const int WordsPerMinute = 220;

    // Checked once per request (SiteReader), so the header and footer menus share one query.
    private static readonly ConditionalWeakTable<SiteReader, Task<bool>> HasPosts = new();
    private static readonly ConditionalWeakTable<SiteReader, Task<IReadOnlyDictionary<Guid, EntryRead<Author>>>> Authors = new();

    /// <summary>
    /// Whether at least one blog post is visible to this reader. Running this query attaches the <see cref="BlogPost"/> list
    /// cache tag to the response, so publishing the first post purges cached pages and reveals the menu link automatically.
    /// </summary>
    public static Task<bool> HasPostsAsync(SiteReader site, CancellationToken cancellationToken = default) =>
        HasPosts.GetValue(site, reader => CheckHasPostsAsync(reader, cancellationToken));

    private static async Task<bool> CheckHasPostsAsync(SiteReader site, CancellationToken cancellationToken) =>
        (await site.Query<BlogPost>().Select(_ => true).Take(1).ToListAsync(cancellationToken)).Count > 0;

    /// <summary>
    /// The blog index's ID while no posts are published (so menus hide the link to it), or null once at least one post is live.
    /// </summary>
    public static async Task<Guid?> HiddenBlogIndexIdAsync(SiteReader site, CancellationToken cancellationToken = default) =>
        await HasPostsAsync(site, cancellationToken)
            ? null
            : (await site.Query<BlogIndex>().Select(_ => true).Take(1).ToListAsync(cancellationToken)).FirstOrDefault()?.Id;

    /// <summary>All published authors keyed by entry ID, read once per request.</summary>
    public static Task<IReadOnlyDictionary<Guid, EntryRead<Author>>> AuthorsAsync(SiteReader site, CancellationToken cancellationToken = default) =>
        Authors.GetValue(site, reader => ReadAuthorsAsync(reader, cancellationToken));

    private static async Task<IReadOnlyDictionary<Guid, EntryRead<Author>>> ReadAuthorsAsync(SiteReader site, CancellationToken cancellationToken) =>
        (await site.Query<Author>().Take(100).ToListAsync(cancellationToken))
            .ToDictionary(author => author.Id);

    /// <summary>Resolves a post's author reference, or null when unset or not live.</summary>
    public static async Task<EntryRead<Author>?> AuthorOfAsync(SiteReader site, Ref<Author>? author, CancellationToken cancellationToken = default) =>
        author is { Id: var id } && (await AuthorsAsync(site, cancellationToken)).TryGetValue(id, out var found) ? found : null;

    /// <summary>All blog posts, newest first (same-day ties broken by publish timestamp, then heading).</summary>
    public static async Task<IReadOnlyList<EntryRead<BlogPost>>> PostsAsync(SiteReader site, CancellationToken cancellationToken = default) =>
        (await site.Query<BlogPost>().OrderByDescending(p => p.PublishedOn).Take(200).ToListAsync(cancellationToken))
            .OrderByDescending(post => post.Entry.PublishedOn)
            .ThenByDescending(post => post.PublishedAt)
            .ThenBy(post => post.Entry.Heading, StringComparer.Ordinal)
            .ToList();

    /// <summary>All blog posts as links to them show them, in the order of <see cref="PostsAsync"/>, without reading their texts.</summary>
    public static async Task<IReadOnlyList<EntryValue<PostItem>>> PostItemsAsync(SiteReader site, CancellationToken cancellationToken = default) =>
        (await site.Query<BlogPost>().OrderByDescending(p => p.PublishedOn)
                .Select(p => new PostItem(p.Heading, p.PublishedOn, p.Summary)).Take(200).ToListAsync(cancellationToken))
            .OrderByDescending(post => post.Value.PublishedOn)
            .ThenByDescending(post => post.PublishedAt)
            .ThenBy(post => post.Value.Heading, StringComparer.Ordinal)
            .ToList();

    /// <summary>Estimated reading time in minutes (at least 1).</summary>
    public static int ReadingMinutes(RichText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var words = CountWords(text.ToJson());
        return Math.Max(1, (int)Math.Ceiling(words / (double)WordsPerMinute));
    }

    /// <summary>The words of a text, without those of its embedded components.</summary>
    public static int CountWords(JsonNode? node)
    {
        if (node is not JsonObject obj)
        {
            return 0;
        }
        var count = 0;
        if (obj["text"] is JsonValue value && value.TryGetValue<string>(out var raw))
        {
            var clean = Stega.Clean(raw);
            var inWord = false;
            foreach (var ch in clean)
            {
                if (char.IsWhiteSpace(ch))
                {
                    inWord = false;
                }
                else if (!inWord)
                {
                    count++;
                    inWord = true;
                }
            }
        }
        if (obj["content"] is JsonArray children)
        {
            foreach (var child in children)
            {
                count += CountWords(child);
            }
        }
        return count;
    }
}
