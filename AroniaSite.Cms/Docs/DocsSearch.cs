using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Aronia;
using Aronia.Problems;
using Aronia.Reading;
using AroniaSite.Model;

namespace AroniaSite.Cms.Docs;

/// <summary>A search result: the page, where it is in the docs, the heading the match is under, and an excerpt.</summary>
/// <param name="Id">The page's id, which the statistics count an opened result by.</param>
/// <param name="Title">The page's heading.</param>
/// <param name="Url">The page's address, with the heading's anchor when the match is under one.</param>
/// <param name="Kind">Where the page is: the guides above it ("Topic guides › Routes"), "Release notes", or "Docs".</param>
/// <param name="Section">The heading above the match, or null when it is above the page's first heading.</param>
/// <param name="Snippet">An excerpt around the matches, as text.</param>
/// <param name="Matches">Where the matches are in <paramref name="Snippet"/>.</param>
/// <param name="FrontEnds">The front ends whose variant of the text has the match (<see cref="VariantText"/>); none when every reader sees it. <paramref name="Url"/> then asks for the first.</param>
public sealed record DocsSearchResult(Guid Id, string Title, string Url, string Kind, string? Section, string? Snippet, IReadOnlyList<Range> Matches, IReadOnlyList<string> FrontEnds)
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
        ["id"] = Id.ToString(),
        ["title"] = Title,
        ["url"] = Url,
        ["kind"] = Kind,
        ["section"] = Section,
        ["frontEnds"] = new JsonArray([.. FrontEnds.Select(key => (JsonNode)key)]),
        ["snippet"] = new JsonArray([.. Parts().Select(part => (JsonNode)new JsonArray(part.Text, part.Match))]),
    };
}

/// <summary>A kind or a tag a search result can be filtered by, with how many results have it.</summary>
/// <param name="Slug">Its address form, as the <c>kind</c> or <c>tag</c> of <c>/search</c> takes it ("how-to-guides").</param>
/// <param name="Label">Its name, as the docs show it ("How-to guides").</param>
/// <param name="Count">How many results have it: for a kind of all the query's results, for a tag of those in the chosen kinds.</param>
/// <param name="Selected">Whether the search is filtered by it.</param>
public sealed record DocsSearchFacet(string Slug, string Label, int Count, bool Selected);

/// <summary>The results page's answer: the results shown, the kinds to filter by, and how many results the query found.</summary>
/// <param name="Results">The results shown, best first, after filtering.</param>
/// <param name="Facets">The kinds with results, in the docs tree's order, then release notes, blog and docs.</param>
/// <param name="Tags">The docs' tags on the results, those with the most first, up to <see cref="DocsSearch.MaxTags"/> and every chosen one.</param>
/// <param name="Total">How many results the query found, before filtering, up to the scan limit.</param>
public sealed record DocsSearchPage(IReadOnlyList<DocsSearchResult> Results, IReadOnlyList<DocsSearchFacet> Facets, IReadOnlyList<DocsSearchFacet> Tags, int Total);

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

    /// <summary>How many tags the results page offers to filter by, the chosen ones first; more only when more are chosen.</summary>
    public const int MaxTags = 8;

    /// <summary>
    /// How many of a query's results the results page scans to count its kinds and to filter by them. A search returns at
    /// most one hit per entry, so this covers the whole site; a query that finds more is counted among its best results.
    /// </summary>
    public const int FacetScanLimit = 250;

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
        // The names of the places, beside the search: neither needs the other's answer.
        var places = PlacesAsync(site, cancellationToken);
        IReadOnlyList<SearchValue<bool>> hits;
        try
        {
            // Nothing of the documents: a result shows the title, the address and the excerpt, which every hit has.
            hits = await site.Search<IDocsText>(text).Select(_ => true).AsYouType().WithSnippets().Take(Math.Clamp(limit, 1, MaxResults)).ToListAsync(cancellationToken);
        }
        catch (ProblemException problem) when (problem.Problem.Code == ProblemCode.Usage)
        {
            // Text Aronia can't search for (no words at all, say): nothing found.
            hits = [];
        }
        var named = await places;
        var anchors = await AnchorsAsync(site, [.. hits.Select(hit => hit.Entry)], cancellationToken);
        return [.. hits.Where(hit => hit.Entry.Url is not null).Select(hit => Result(hit, named, anchors))];
    }

    /// <summary>
    /// The results page's answer for a query: the best results, filtered to <paramref name="kinds"/> when given, with the
    /// kinds' counts taken before filtering, so a kind that is not chosen still shows how many results it holds.
    /// With <paramref name="tags"/>, a result has every one of them, and a tag's count is of the results in the chosen kinds.
    /// The <c>kind</c> and <c>tag</c> values are slugs (see <see cref="CleanSlugs"/>); an unknown one is ignored. The search box
    /// uses <see cref="FindAsync"/> instead: it shows few results and asks as you type.
    /// </summary>
    public static async Task<DocsSearchPage> FindPageAsync(SiteReader site, string? query, int limit, IEnumerable<string?>? kinds, IEnumerable<string?>? tags = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(site);
        var text = Clean(query);
        if (string.IsNullOrWhiteSpace(text))
        {
            return new DocsSearchPage([], [], [], 0);
        }
        var facets = FacetsAsync(site, cancellationToken);
        var places = PlacesAsync(site, cancellationToken);
        var tagsOf = DocsReading.PageTagsAsync(site, cancellationToken);
        // Only hits that can be shown: a hit without an address is dropped before counting, so facet counts and the
        // total never name results the page cannot show.
        var hits = (await HitsAsync(site, text, FacetScanLimit, cancellationToken))
            .Where(hit => hit.Entry.Url is not null)
            .ToList();
        var (order, byId) = await facets;
        string[] selected = [.. CleanSlugs(kinds).Where(slug => order.Any(def => def.Slug == slug))];
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var hit in hits)
        {
            var slug = FacetOf(hit.Entry, byId).Slug;
            counts[slug] = counts.GetValueOrDefault(slug) + 1;
        }
        var (docTags, tagged) = await tagsOf;
        HashSet<Guid> chosen = [.. CleanSlugs(tags).SelectMany(slug => docTags.Where(tag => tag.Slug == slug)).Select(tag => tag.Id)];
        var inKinds = hits.Where(hit => selected.Length == 0 || selected.Contains(FacetOf(hit.Entry, byId).Slug)).ToList();
        var tagCounts = inKinds.SelectMany(hit => tagged.GetValueOrDefault(hit.Entry.Id, [])).CountBy(id => id).ToDictionary();
        IReadOnlyList<DocsSearchFacet> tagFacets = [.. docTags
            .Where(tag => tagCounts.ContainsKey(tag.Id) || chosen.Contains(tag.Id))
            .OrderByDescending(tag => chosen.Contains(tag.Id))
            .ThenByDescending(tag => tagCounts.GetValueOrDefault(tag.Id))
            .Take(Math.Max(MaxTags, chosen.Count))
            .Select(tag => new DocsSearchFacet(tag.Slug, tag.Name, tagCounts.GetValueOrDefault(tag.Id), chosen.Contains(tag.Id)))];
        var shown = inKinds
            .Where(hit => chosen.IsSubsetOf(tagged.GetValueOrDefault(hit.Entry.Id, [])))
            .Take(Math.Clamp(limit, 1, MaxResults))
            .ToList();
        var named = await places;
        var anchors = await AnchorsAsync(site, [.. shown.Select(hit => hit.Entry)], cancellationToken);
        IReadOnlyList<DocsSearchFacet> resultFacets = [.. order
            .Where(def => counts.GetValueOrDefault(def.Slug) > 0 || selected.Contains(def.Slug))
            .Select(def => new DocsSearchFacet(def.Slug, def.Label, counts.GetValueOrDefault(def.Slug), selected.Contains(def.Slug)))];
        return new DocsSearchPage([.. shown.Select(hit => Result(hit, named, anchors))], resultFacets, tagFacets, hits.Count);
    }

    /// <summary>
    /// The <c>kind</c> or <c>tag</c> values as slugs: repeated values and comma-separated ones alike, trimmed, lower case, without
    /// duplicates. Unknown slugs are left for <see cref="FindPageAsync"/> to ignore.
    /// </summary>
    public static string[] CleanSlugs(IEnumerable<string?>? values) => [.. (values ?? [])
        .SelectMany(value => (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        .Select(slug => slug.ToLowerInvariant())
        .Distinct()];

    // Up to <paramref name="max"/> hits, best first, in pages of 50: a search takes at most 50 at a time. Text Aronia
    // can't search for (no words at all, say) finds nothing.
    private static async Task<IReadOnlyList<SearchValue<bool>>> HitsAsync(SiteReader site, string text, int max, CancellationToken cancellationToken)
    {
        var hits = new List<SearchValue<bool>>();
        string? after = null;
        try
        {
            do
            {
                // Nothing of the documents: a result shows the title, the address and the excerpt, which every hit has.
                var page = await site.Search<IDocsText>(text).Select(_ => true).AsYouType().WithSnippets().Take(50).After(after).ToPageAsync(cancellationToken);
                hits.AddRange(page.Items);
                after = page.Next;
            }
            while (after is not null && hits.Count < max);
        }
        catch (ProblemException problem) when (problem.Problem.Code == ProblemCode.Usage)
        {
            return [];
        }
        return hits.Take(max).ToList();
    }

    private sealed record FacetDef(string Slug, string Label);

    // Each kind, in the docs tree's order: the kinds are the tree's first level, and every page under one belongs to it;
    // the docs index itself, releases and blog posts are kinds of their own.
    private static async Task<(IReadOnlyList<FacetDef> Order, IReadOnlyDictionary<Guid, FacetDef> ById)> FacetsAsync(SiteReader site, CancellationToken cancellationToken)
    {
        var kinds = new List<FacetDef>();
        var byId = new Dictionary<Guid, FacetDef>();
        var docs = new FacetDef("docs", "Docs");
        if (await TreeAsync(site, cancellationToken) is { } tree)
        {
            void Walk(DocsNode node, bool isKindHub, FacetDef inherited)
            {
                FacetDef def = node == tree ? docs : isKindHub && node.Title is { Length: > 0 } title
                    ? new FacetDef(DocsReading.Slugify(title), title)
                    : inherited;
                if (isKindHub && kinds.All(kind => kind.Slug != def.Slug))
                {
                    // The kind's own hub: its pages belong to it, and the hub itself is a result of its own kind.
                    // By slug, not by label: two hubs with the same slug but different casing are one facet.
                    kinds.Add(def);
                }
                byId[node.Id] = def;
                foreach (var child in node == tree ? node.Kinds : node.Children)
                {
                    Walk(child, node == tree, def);
                }
            }
            Walk(tree, false, docs);
        }
        var order = new List<FacetDef>(kinds)
        {
            new("release-notes", "Release notes"),
            new("blog", "Blog"),
            docs,
        };
        return ([.. order.DistinctBy(def => def.Slug)], byId);
    }

    private static FacetDef FacetOf(EntryValue<bool> entry, IReadOnlyDictionary<Guid, FacetDef> byId) =>
        byId.GetValueOrDefault(entry.Id) ?? entry.Type switch
        {
            "release" => new FacetDef("release-notes", "Release notes"),
            "blogPost" => new FacetDef("blog", "Blog"),
            _ => new FacetDef("docs", "Docs"),
        };

    private static DocsSearchResult Result(SearchValue<bool> hit, IReadOnlyDictionary<Guid, string> places, IReadOnlyDictionary<Guid, BodyText> anchors)
    {
        var entry = hit.Entry;
        var anchor = hit.Section is { Field: "body" } section && anchors.TryGetValue(entry.Id, out var text) && section.Index < text.Ids.Count ? text.Ids[section.Index] : null;
        var frontEnds = hit.Snippet is not null && anchors.GetValueOrDefault(entry.Id)?.Variants is { } variants ? variants.KeysFor(hit.Snippet, hit.Matches) : [];
        var url = frontEnds.Count > 0 ? $"{entry.Url}?frontend={frontEnds[0]}" : entry.Url!;
        var kind = entry.Type switch
        {
            "release" => "Release notes",
            "blogPost" => "Blog",
            _ => places.GetValueOrDefault(entry.Id) is { Length: > 0 } place ? place : "Docs",
        };
        return new DocsSearchResult(entry.Id, entry.Title ?? "", anchor is null ? url : $"{url}#{anchor}", kind, anchor is null ? null : hit.Section!.Heading,
            hit.Snippet, hit.Matches, frontEnds);
    }

    /// <summary>What a result needs of a text: its headings' anchors, and its words by front end when it has variants.</summary>
    private sealed record BodyText(IReadOnlyList<string> Ids, VariantText? Variants);

    // Of each published text, with when it was published: one per page and locale.
    private static readonly ConcurrentDictionary<(Guid Id, string Locale), (DateTimeOffset PublishedAt, BodyText Text)> KeptAnchors = new();

    /// <summary>
    /// The anchors of the headings in these results' texts, and the texts' variants. An anchor depends on the headings before it (a repeated one is
    /// numbered), so it takes the whole text: read once per publish of a page, not for every search that finds it. What isn't
    /// public is read each time.
    /// </summary>
    private static async Task<IReadOnlyDictionary<Guid, BodyText>> AnchorsAsync(SiteReader site, IReadOnlyList<EntryValue<bool>> entries, CancellationToken cancellationToken)
    {
        var anchors = new Dictionary<Guid, BodyText>();
        var unread = new List<Guid>();
        foreach (var entry in entries)
        {
            if (!site.Personal && KeptAnchors.TryGetValue((entry.Id, entry.Locale), out var kept) && kept.PublishedAt == entry.PublishedAt)
            {
                anchors[entry.Id] = kept.Text;
            }
            else
            {
                unread.Add(entry.Id);
            }
        }
        if (unread.Count == 0)
        {
            return anchors;
        }
        foreach (var read in await site.EntriesAsync<IDocsText>(unread, cancellationToken: cancellationToken))
        {
            var body = read.Entry switch
            {
                DocPage page => page.Body,
                Release release => release.Body,
                BlogPost post => post.Body,
                _ => null,
            };
            if (body is null)
            {
                continue;
            }
            var text = new BodyText([.. DocsReading.Headings(body).Headings.Select(heading => heading.Id)], VariantText.Of(body, (read.Entry as DocPage)?.Summary));
            anchors[read.Id] = text;
            if (!site.Personal && read.PublishedAt is { } publishedAt)
            {
                KeptAnchors[(read.Id, read.Locale)] = (publishedAt, text);
            }
        }
        return anchors;
    }

    // The docs tree, read once per reader (one per request), for the results page's navigation and the results' places.
    private static readonly ConditionalWeakTable<SiteReader, Task<DocsNode?>> Trees = new();

    /// <summary>The docs tree from the site's docs index, as the docs pages' navigation shows it; null when there is no docs index.</summary>
    public static Task<DocsNode?> TreeAsync(SiteReader site, CancellationToken cancellationToken = default) =>
        Trees.GetValue(site, reader => ReadTreeAsync(reader, cancellationToken));

    private static async Task<DocsNode?> ReadTreeAsync(SiteReader site, CancellationToken cancellationToken) =>
        await site.Query<DocsIndex>().Select(_ => true).Take(1).ToListAsync(cancellationToken) is [{ } index]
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
