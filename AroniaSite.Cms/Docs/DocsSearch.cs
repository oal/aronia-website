using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Aronia;
using Aronia.Problems;
using Aronia.Reading;
using AroniaSite.Model;

namespace AroniaSite.Cms.Docs;

/// <summary>A search result: the page, where it is in the docs, the heading the match is under, and an excerpt.</summary>
/// <param name="Title">The page's heading.</param>
/// <param name="Url">The page's address, with the heading's anchor when the match is under one.</param>
/// <param name="Kind">Where the page is: the guides above it ("Topic guides › Routes"), "Release notes", or "Docs".</param>
/// <param name="Section">The heading above the match, or null when it is above the page's first heading.</param>
/// <param name="Snippet">An excerpt around the matches, as text.</param>
/// <param name="Matches">Where the matches are in <paramref name="Snippet"/>.</param>
public sealed record DocsSearchResult(string Title, string Url, string Kind, string? Section, string? Snippet, IReadOnlyList<Range> Matches)
{
    /// <summary>The snippet as runs of text, each marked when it is a match: render them as text, the matches in <c>&lt;mark&gt;</c>.</summary>
    public IEnumerable<(string Text, bool Match)> Parts()
    {
        if (Snippet is null)
        {
            yield break;
        }
        var at = 0;
        foreach (var match in Matches)
        {
            var (start, length) = match.GetOffsetAndLength(Snippet.Length);
            if (start < at || length == 0)
            {
                continue;
            }
            if (start > at)
            {
                yield return (Snippet[at..start], false);
            }
            yield return (Snippet.Substring(start, length), true);
            at = start + length;
        }
        if (at < Snippet.Length)
        {
            yield return (Snippet[at..], false);
        }
    }

    /// <summary>The result as <c>/search.json</c> answers it.</summary>
    public JsonObject ToJson() => new()
    {
        ["title"] = Title,
        ["url"] = Url,
        ["kind"] = Kind,
        ["section"] = Section,
        ["snippet"] = new JsonArray([.. Parts().Select(part => (JsonNode)new JsonArray(part.Text, part.Match))]),
    };
}

/// <summary>
/// The docs search: Aronia's full-text search over the docs and the release notes (<see cref="IDocsText"/>), as you type,
/// with each result linked to the heading its match is under.
/// </summary>
public static class DocsSearch
{
    /// <summary>The longest query searched; the rest is cut (Aronia takes up to 256 characters).</summary>
    public const int MaxLength = 200;

    /// <summary>The most results a search returns.</summary>
    public const int MaxResults = 50;

    /// <summary>The query as it is searched: trimmed at the start, cut at <see cref="MaxLength"/>, and without control characters.</summary>
    public static string Clean(string? query)
    {
        var text = new string([.. (query ?? "").TrimStart().Where(c => !char.IsControl(c))]);
        if (text.Length <= MaxLength)
        {
            return text;
        }
        // Not between the two halves of a character outside the BMP (an emoji): half of one can't be sent to Postgres.
        var end = char.IsHighSurrogate(text[MaxLength - 1]) ? MaxLength - 1 : MaxLength;
        return text[..end];
    }

    /// <summary>
    /// The results for a query, best first; none for an empty one. The last word also finds the words it begins, so the box
    /// finds something while a word is half typed, and the results page finds the same when Enter is pressed then.
    /// </summary>
    public static async Task<IReadOnlyList<DocsSearchResult>> FindAsync(SiteReader site, string? query, int limit, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(site);
        var text = Clean(query);
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }
        IReadOnlyList<SearchHit<IDocsText>> hits;
        try
        {
            hits = await site.Search<IDocsText>(text).AsYouType().WithSnippets().Take(Math.Clamp(limit, 1, MaxResults)).ToListAsync(cancellationToken);
        }
        catch (ProblemException problem) when (problem.Problem.Code == ProblemCode.Usage)
        {
            // Text Aronia can't search for (no words at all, say): nothing found.
            return [];
        }
        if (hits.Count == 0)
        {
            return [];
        }
        var places = await PlacesAsync(site, cancellationToken);
        return [.. hits.Where(hit => hit.Entry.Url is not null).Select(hit => Result(hit, places))];
    }

    private static DocsSearchResult Result(SearchHit<IDocsText> hit, IReadOnlyDictionary<Guid, string> places)
    {
        var entry = hit.Entry;
        var body = entry.Entry switch
        {
            DocPage page => page.Body,
            Release release => release.Body,
            BlogPost post => post.Body,
            _ => null,
        };
        string? anchor = null;
        if (hit.Section is { } section && body is not null && section.Field == "body")
        {
            var headings = DocsReading.Headings(body).Headings;
            anchor = section.Index < headings.Count ? headings[section.Index].Id : null;
        }
        var kind = entry.Entry switch
        {
            Release => "Release notes",
            BlogPost => "Blog",
            _ => places.GetValueOrDefault(entry.Id) is { Length: > 0 } place ? place : "Docs",
        };
        return new DocsSearchResult(entry.Title ?? "", anchor is null ? entry.Url! : $"{entry.Url}#{anchor}", kind, anchor is null ? null : hit.Section!.Heading,
            hit.Snippet, hit.Matches);
    }

    // The docs tree, read once per reader (one per request), for the results page's navigation and the results' places.
    private static readonly ConditionalWeakTable<SiteReader, Task<DocsNode?>> Trees = new();

    /// <summary>The docs tree from the site's docs index, as the docs pages' navigation shows it; null when there is no docs index.</summary>
    public static Task<DocsNode?> TreeAsync(SiteReader site, CancellationToken cancellationToken = default) =>
        Trees.GetValue(site, reader => ReadTreeAsync(reader, cancellationToken));

    private static async Task<DocsNode?> ReadTreeAsync(SiteReader site, CancellationToken cancellationToken) =>
        await site.Query<DocsIndex>().Take(1).ToListAsync(cancellationToken) is [{ } index]
            ? await DocsReading.TreeAsync(site, index.Id, index.Title, index.Url, cancellationToken)
            : null;

    /// <summary>Each docs page's place: the titles of the pages between it and the docs index ("Topic guides › Routes").</summary>
    private static async Task<IReadOnlyDictionary<Guid, string>> PlacesAsync(SiteReader site, CancellationToken cancellationToken)
    {
        var places = new Dictionary<Guid, string>();
        if (await TreeAsync(site, cancellationToken) is not { } tree)
        {
            return places;
        }
        void Walk(DocsNode node, string? above)
        {
            places[node.Id] = above ?? "";
            foreach (var child in node.Children)
            {
                Walk(child, node == tree ? null : above is null ? node.Title : $"{above} › {node.Title}");
            }
        }
        Walk(tree, null);
        return places;
    }
}
