using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Aronia;
using Aronia.Content;
using Aronia.Reading;
using AroniaSite.Model;

namespace AroniaSite.Cms.Docs;

/// <summary>A page in the docs navigation: its title, URL, summary, optional subject, and the pages under it.</summary>
public sealed record DocsNode(Guid Id, string Type, string? Title, string? Url, string? Summary, IReadOnlyList<DocsNode> Children, DocSubject? Subject = null)
{
    /// <summary>The name of the page's subject, when it has one.</summary>
    public string? Group => Subject is { } subject ? DocSubjects.NameOf(subject) : null;

    /// <summary>The kinds of page under the docs index: its children, without the list of tags.</summary>
    public IEnumerable<DocsNode> Kinds => Children.Where(child => child.Type != "docTagsPage");

    /// <summary>Every page under this one in reading order (depth first): what "previous" and "next" step through.</summary>
    public IEnumerable<DocsNode> ReadingOrder()
    {
        foreach (var child in Children)
        {
            yield return child;
            foreach (var below in child.ReadingOrder())
            {
                yield return below;
            }
        }
    }

    /// <summary>Whether this is the page, or it is under this one.</summary>
    public bool Contains(Guid id) => Id == id || Children.Any(child => child.Contains(id));
}

/// <summary>A recently updated docs page, for the docs index: what it is, where it is and when it was last updated.</summary>
public sealed record RecentDoc(string Title, string Url, string? Summary, string Kind, DateTimeOffset? UpdatedAt);

/// <summary>A docs tag: its name, slug (the end of its address, and what the search's <c>tag</c> takes) and what it covers.</summary>
public sealed record DocsTag(Guid Id, string Slug, string Name, string? Text, string Url);

/// <summary>A docs tag in the list of them: its name, address, what it covers and how many pages have it.</summary>
public sealed record TagItem(string Title, string Url, string? Text, int Count);

/// <summary>A release in the list of them: everything but its notes, whose new things are each an anchor, a space and a title.</summary>
public sealed record ReleaseItem(
    string Version, DateOnly ReleasedOn, string? Headline, string? Summary, string? UpgradeNote,
    IReadOnlyList<string> Editors, IReadOnlyList<string> Developers, IReadOnlyList<string> Operations, int BreakingChanges)
{
    /// <summary>The version as the pages show it in a list, such as "preview.16".</summary>
    public string Name => Version.StartsWith("0.1.0-", StringComparison.Ordinal) ? Version["0.1.0-".Length..] : Version;
}

/// <summary>Reading the docs: their tree with summaries, the pages under a page, and the headings of a text.</summary>
public static class DocsReading
{
    /// <summary>
    /// The docs tree under the index, three levels deep (kind, guide, part), with each page's title and summary. Its reads'
    /// cache tags join the page's, so a publish that renames or moves a guide purges every docs page.
    /// </summary>
    public static async Task<DocsNode> TreeAsync(SiteReader site, Guid root, string? title, string? url, CancellationToken cancellationToken = default)
    {
        var summaries = SummariesAsync(site, cancellationToken);
        var items = ItemsAsync(site, root, 3, cancellationToken);
        await Task.WhenAll(summaries, items);
        return Node(root, "docsIndex", title, url, null, await items, await summaries);
    }

    /// <summary>
    /// The pages directly under a page, with their summaries. Unless the request has read every page's summary already (for the
    /// tree), only the children are read, one by one: a list of docs pages carries a cache tag that every docs publish purges, and
    /// so would a Markdown view that shows no other page. What it returns depends on the children and the tree alone.
    /// </summary>
    public static async Task<IReadOnlyList<DocsNode>> ChildrenAsync(SiteReader site, Guid parent, CancellationToken cancellationToken = default)
    {
        var items = await ItemsAsync(site, parent, 1, cancellationToken);
        if (items.Count == 0)
        {
            return [];
        }
        Dictionary<Guid, DocMeta> summaries;
        if (Summaries.TryGetValue(site, out var read))
        {
            summaries = await read;
        }
        else
        {
            summaries = [];
            foreach (var item in items)
            {
                // Not EntriesAsync: it reads a list, so it adds the list's tag.
                if (await site.EntryAsync<DocPage>(item.Id, cancellationToken: cancellationToken) is { } page)
                {
                    summaries[item.Id] = new DocMeta(page.Entry.Summary, page.Entry.Subject);
                }
            }
        }
        return Node(parent, "", null, null, null, items, summaries).Children;
    }

    /// <summary>The docs index a page belongs to: the page itself, or its nearest ancestor of that type.</summary>
    public static Breadcrumb? IndexOf(ResolvedPage page) => page.Breadcrumbs.LastOrDefault(crumb => crumb.Type == "docsIndex");

    /// <summary>
    /// The most recently updated docs pages under <paramref name="tree"/>, newest first: guides and their parts, without
    /// the kind hubs (Tutorial, Topic guides, How-to guides, Reference). Tied timestamps are ordered by title.
    /// </summary>
    public static async Task<IReadOnlyList<RecentDoc>> RecentlyUpdatedAsync(SiteReader site, DocsNode tree, int count = 4, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(site);
        ArgumentNullException.ThrowIfNull(tree);
        if (count <= 0)
        {
            return [];
        }
        var kinds = tree.Children.Select(kind => kind.Id).ToHashSet();
        // Read only the fields the list shows, from this docs tree. At most kinds.Count of the first count + kinds.Count
        // pages can be kind hubs, so enough guides remain to fill the list.
        var pages = await site.Query<DocPage>()
            .Where("ancestor", tree.Id)
            .OrderByDescending("updatedAt")
            .OrderBy("title")
            .Select(page => new { page.Heading, page.Summary })
            .Take(count + kinds.Count)
            .ToListAsync(cancellationToken);
        return [.. pages
            .Where(page => !kinds.Contains(page.Id) && page.Url is not null)
            .Take(count)
            .Select(page => new RecentDoc(
                page.Value.Heading,
                page.Url!,
                page.Value.Summary,
                KindOf(page.Id, tree),
                page.UpdatedAt ?? page.PublishedAt))];
    }

    /// <summary>
    /// The pages a topic on the docs' front page lists: every page of its subject by kind, or the pages picked for it, where one
    /// page alone is followed by the pages under it.
    /// </summary>
    public static IReadOnlyList<DocsGroup> PagesOf(DocGroup group, DocsNode tree)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(tree);
        if (group.Subject is { } subject)
        {
            return [.. tree.Kinds
                .Select(kind => new DocsGroup(kind.Title, [.. kind.ReadingOrder().Where(page => page.Subject == subject && page.Url is not null)]))
                .Where(kind => kind.Pages.Count > 0)];
        }
        var nodes = tree.ReadingOrder().ToDictionary(node => node.Id);
        var picked = group.Links.Select(link => nodes.GetValueOrDefault(link.Id)).OfType<DocsNode>().Where(page => page.Url is not null).ToList();
        return picked switch
        {
            [] => [],
            [var only] => [new DocsGroup(null, [only, .. only.Children.Where(page => page.Url is not null)])],
            _ => [new DocsGroup(null, picked)],
        };
    }

    /// <summary>The docs' tags by name, with how many pages have each; a tag no page has is left out.</summary>
    public static async Task<IReadOnlyList<TagItem>> TagsAsync(SiteReader site, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(site);
        var (tags, ofPages) = await PageTagsAsync(site, cancellationToken);
        var counts = ofPages.Values.SelectMany(ids => ids).CountBy(id => id).ToDictionary();
        return [.. tags.Where(tag => counts.ContainsKey(tag.Id)).Select(tag => new TagItem(tag.Name, tag.Url, tag.Text, counts[tag.Id]))];
    }

    /// <summary>The docs' tags by name, and the tags of each page that has any.</summary>
    public static async Task<(IReadOnlyList<DocsTag> Tags, IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> OfPages)> PageTagsAsync(SiteReader site, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(site);
        var tags = site.Query<DocTag>().OrderBy("title").Select(tag => new { tag.Name, tag.Text }).Take(100).ToListAsync(cancellationToken);
        var pages = site.Query<DocPage>().WhereExists(page => page.Tags).Select(page => new { page.Tags }).Take(500).ToListAsync(cancellationToken);
        await Task.WhenAll(tags, pages);
        return ([.. (await tags).Where(tag => tag.Url is not null).Select(tag => new DocsTag(tag.Id, tag.Url![(tag.Url!.LastIndexOf('/') + 1)..], tag.Value.Name, tag.Value.Text, tag.Url!))],
            (await pages).ToDictionary(page => page.Id, page => (IReadOnlyList<Guid>)[.. page.Value.Tags.Select(tag => tag.Id)]));
    }

    /// <summary>The docs pages with a tag, by kind, each kind's in the navigation's order, and the docs index they are under.</summary>
    public static async Task<(DocsNode? Tree, IReadOnlyList<DocsGroup> Groups)> TaggedAsync(SiteReader site, Guid tag, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(site);
        if (await DocsSearch.TreeAsync(site, cancellationToken) is not { } tree)
        {
            return (null, []);
        }
        var tagged = (await site.Query<DocPage>().WhereContains(page => page.Tags, tag).Select(_ => true).Take(500).ToListAsync(cancellationToken))
            .Select(page => page.Id).ToHashSet();
        return (tree, [.. tree.Kinds
            .Select(kind => new DocsGroup(kind.Title, [.. kind.ReadingOrder().Prepend(kind).Where(page => tagged.Contains(page.Id))]))
            .Where(group => group.Pages.Count > 0)]);
    }

    /// <summary>A guide's kind: its hub's title, singular when the hub is plural ("How-to guides" → "How-to guide").</summary>
    private static string KindOf(Guid id, DocsNode tree)
    {
        var title = tree.Children.FirstOrDefault(child => child.Contains(id))?.Title?.Trim();
        return title switch
        {
            null or "" => "Docs",
            _ when title.EndsWith("guides", StringComparison.OrdinalIgnoreCase) => title[..^1],
            _ => title,
        };
    }

    /// <summary>The summary and optional subject of a docs page.</summary>
    internal sealed record DocMeta(string? Summary, DocSubject? Subject);

    // The metadata, read once per reader (one per request), however many trees and lists the page draws.
    private static readonly ConditionalWeakTable<SiteReader, Task<Dictionary<Guid, DocMeta>>> Summaries = new();

    internal static Task<Dictionary<Guid, DocMeta>> SummariesAsync(SiteReader site, CancellationToken cancellationToken) =>
        Summaries.GetValue(site, reader => KeptSummariesAsync(reader, cancellationToken));

    /// <summary>What the published docs pages were when their summaries were read: how many, and the last one published.</summary>
    private sealed record Stamp(int? Count, Guid? Newest, DateTimeOffset? PublishedAt);

    // The summaries of what everyone reads, by site and locale, with the stamp they were read at: reading them takes a row
    // of every docs page, though not its text.
    private static readonly ConcurrentDictionary<(string Site, string? Locale), (Stamp Stamp, Dictionary<Guid, DocMeta> Summaries)> Kept = new();

    /// <summary>
    /// The summaries, read again only when a docs page was published, unpublished or removed since they were last read. That
    /// changes the stamp, which each request reads (one page, the one published last, and the count) before it uses them, so a
    /// page made after a publish never shows a summary from before it: the page cache would keep that page until the next purge.
    /// The stamp's read is a list of docs pages as before, so a page keeps the list's cache tag; the tree's reads tag every page
    /// whose summary it shows. A preview, a visitor with groups or anything not public reads them as it always did.
    /// </summary>
    private static async Task<Dictionary<Guid, DocMeta>> KeptSummariesAsync(SiteReader site, CancellationToken cancellationToken)
    {
        if (site.Personal)
        {
            return await ReadSummariesAsync(site, cancellationToken);
        }
        var last = await site.Query<DocPage>().OrderByDescending("publishedAt").Select(_ => true).Take(1).WithTotal().ToPageAsync(cancellationToken);
        var stamp = new Stamp(last.Total, last.Items.FirstOrDefault()?.Id, last.Items.FirstOrDefault()?.PublishedAt);
        if (stamp.PublishedAt is null)
        {
            return await ReadSummariesAsync(site, cancellationToken);
        }
        var key = (site.Scope.Site.Id, site.Locale);
        if (Kept.TryGetValue(key, out var kept) && kept.Stamp == stamp)
        {
            return kept.Summaries;
        }
        // Read after the stamp: what is kept is never older than the stamp it is kept with.
        var summaries = await ReadSummariesAsync(site, cancellationToken);
        Kept[key] = (stamp, summaries);
        return summaries;
    }

    private static async Task<Dictionary<Guid, DocMeta>> ReadSummariesAsync(SiteReader site, CancellationToken cancellationToken) =>
        (await site.Query<DocPage>().Select(page => new DocMeta(page.Summary, page.Subject)).Take(500).ToListAsync(cancellationToken))
            .ToDictionary(page => page.Id, page => page.Value);

    private sealed record PageVersion(Guid Id, DateTimeOffset? UpdatedAt, DateTimeOffset? PublishedAt);

    private sealed record KeptExcerpt(string Fingerprint, Dictionary<Guid, string?> ById);

    // The opening excerpts of what everyone reads, by site and locale, kept against the versions of all docs pages.
    private static readonly ConcurrentDictionary<(string Site, string? Locale), KeptExcerpt> KeptExcerpts = new();

    /// <summary>
    /// Each docs page's opening excerpt, read for the docs index that peeks and quick jump use. All docs pages' versions
    /// are read each time (light rows), and their texts are read again only when one of those versions changed; a preview
    /// or a visitor with groups reads the texts as it always did. The full body of every docs page is never read for
    /// the normal page tree or its navigation.
    /// </summary>
    public static async Task<Dictionary<Guid, string?>> ExcerptsAsync(SiteReader site, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(site);
        var versions = new List<PageVersion>();
        string? after = null;
        do
        {
            var page = await site.Query<DocPage>().Select(_ => true).Take(500).After(after).ToPageAsync(cancellationToken);
            versions.AddRange(page.Items.Select(item => new PageVersion(item.Id, item.UpdatedAt, item.PublishedAt)));
            after = page.Next;
        }
        while (after is not null);
        versions.Sort((a, b) => a.Id.CompareTo(b.Id));
        var fingerprint = string.Join('\n', versions.Select(v => $"{v.Id:N}:{v.UpdatedAt?.UtcTicks ?? long.MinValue}:{v.PublishedAt?.UtcTicks ?? long.MinValue}"));
        var key = (site.Scope.Site.Id, site.Locale);
        if (!site.Personal && KeptExcerpts.TryGetValue(key, out var kept) && kept.Fingerprint == fingerprint)
        {
            return kept.ById;
        }
        var excerpts = new Dictionary<Guid, string?>();
        after = null;
        do
        {
            var page = await site.Query<DocPage>().Select(page => new { page.Body }).Take(500).After(after).ToPageAsync(cancellationToken);
            foreach (var item in page.Items)
            {
                excerpts[item.Id] = OpeningExcerpt(item.Value.Body);
            }
            after = page.Next;
        }
        while (after is not null);
        if (!site.Personal)
        {
            KeptExcerpts[key] = new KeptExcerpt(fingerprint, excerpts);
        }
        return excerpts;
    }

    /// <summary>The first paragraph of a docs page's text as plain words, at most 360 characters; null when there is none.</summary>
    public static string? OpeningExcerpt(RichText? body, int maxLength = 360)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, 1);
        if (body is null || body.IsEmpty)
        {
            return null;
        }
        string? text = null;
        foreach (var block in (body.ToJson()["content"] as JsonArray ?? []).OfType<JsonObject>())
        {
            if ((string?)block["type"] != "paragraph")
            {
                continue;
            }
            var paragraph = string.Concat((block["content"] as JsonArray ?? []).OfType<JsonObject>().Select(inline =>
                (string?)inline["type"] == "hardBreak" ? " " : (string?)inline["text"] ?? ""));
            paragraph = Stega.Clean(paragraph);
            if (!string.IsNullOrWhiteSpace(paragraph))
            {
                text = Regex.Replace(paragraph, @"\s+", " ").Trim();
                break;
            }
        }
        if (text is null)
        {
            return null;
        }
        if (text.Length <= maxLength)
        {
            return text;
        }
        var cut = text.LastIndexOf(' ', maxLength - 1);
        if (cut < maxLength * 3 / 5)
        {
            cut = maxLength - 1;
        }
        // End at a text element boundary, so a surrogate pair or a combining sequence is never split.
        var starts = StringInfo.ParseCombiningCharacters(text);
        var boundary = starts.LastOrDefault(index => index <= cut);
        cut = boundary == 0 ? (starts.Length > 1 ? Math.Min(starts[1], text.Length) : text.Length) : boundary;
        return text[..cut].TrimEnd(' ', ',', ';', ':', '.') + "…";
    }

    private static async Task<List<TreeItem>> ItemsAsync(SiteReader site, Guid root, int depth, CancellationToken cancellationToken)
    {
        var items = new List<TreeItem>();
        string? after = null;
        do
        {
            var page = await site.TreeAsync(root, depth, 500, after, cancellationToken);
            items.AddRange(page.Items.Where(item => item.Id != root));
            after = page.Next;
        }
        while (after is not null);
        return items;
    }

    private static DocsNode Node(Guid id, string type, string? title, string? url, string? summary, List<TreeItem> items, Dictionary<Guid, DocMeta> summaries, DocSubject? subject = null) =>
        new(id, type, title, url, summary, [.. items.Where(item => item.ParentId == id)
            .Select(item =>
            {
                var meta = summaries.GetValueOrDefault(item.Id);
                return Node(item.Id, item.Type, item.Title, item.Url, meta?.Summary, items, summaries, meta?.Subject);
            })
            // By subject, as the navigation groups them, so the links to the previous and next page follow it.
            .OrderBy(child => child.Subject is { } of ? (int)of : -1)], subject);

    /// <summary>
    /// The anchors of a text's top-level headings, in order (its own id if it has one, else one made from its text, kept unique
    /// on the page), and its level 2 and 3 headings for the table of contents.
    /// </summary>
    public static (IReadOnlyList<TocItem> Headings, IReadOnlyList<TocItem> Toc) Headings(RichText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        IReadOnlyList<TocItem> headings = [.. TextHeadings.Of(text.ToJson(), Stega.Clean).Select(heading => heading.Heading)];
        return (headings, [.. headings.Where(heading => heading.Level is 2 or 3)]);
    }

    /// <summary>A heading's anchor: lower case, words joined by hyphens ("Shared drafts and changesets" → "shared-drafts-and-changesets").</summary>
    public static string Slugify(string text) => TextHeadings.Slugify(text);

    /// <summary>A date as "8 December 2026".</summary>
    public static string FormatDate(DateOnly date) => date.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("en-GB"));

    /// <summary>
    /// The releases as a list shows them, without their notes, newest first. The date is only a day, so releases on the same day are ordered by their version:
    /// the query can't break that tie, and left alone the database returns them in any order.
    /// </summary>
    public static async Task<IReadOnlyList<EntryValue<ReleaseItem>>> ReleasesAsync(SiteReader site, CancellationToken cancellationToken = default) =>
        (await site.Query<Release>().OrderByDescending(r => r.ReleasedOn)
                .Select(r => new ReleaseItem(r.Version, r.ReleasedOn, r.Headline, r.Summary, r.UpgradeNote, r.NewForEditors, r.NewForDevelopers, r.NewForOperations, r.BreakingChanges)).Take(200).ToListAsync(cancellationToken))
            .OrderByDescending(release => release.Value.ReleasedOn)
            .ThenByDescending(release => release.Value.Version, VersionComparer.Instance)
            .ToList();
}

/// <summary>
/// Compares versions such as "0.1.0" and "0.1.0-preview.10" by semantic versioning's precedence: numbers as numbers, so
/// preview.10 comes after preview.9, and a release after its previews.
/// </summary>
public sealed class VersionComparer : IComparer<string>
{
    public static VersionComparer Instance { get; } = new();

    public int Compare(string? x, string? y)
    {
        if (x is null || y is null)
        {
            return x is null ? (y is null ? 0 : -1) : 1;
        }
        var (xCore, xPre) = Split(x);
        var (yCore, yPre) = Split(y);
        var core = ComparePart(xCore, yCore, '.');
        if (core != 0)
        {
            return core;
        }
        return (xPre, yPre) switch
        {
            (null, null) => 0,
            (null, _) => 1,
            (_, null) => -1,
            _ => ComparePart(xPre, yPre, '.'),
        };
    }

    private static (string Core, string? Pre) Split(string version)
    {
        var plus = version.IndexOf('+');
        if (plus >= 0)
        {
            version = version[..plus];
        }
        var dash = version.IndexOf('-');
        return dash < 0 ? (version, null) : (version[..dash], version[(dash + 1)..]);
    }

    private static int ComparePart(string x, string y, char separator)
    {
        var xs = x.Split(separator);
        var ys = y.Split(separator);
        for (var i = 0; i < Math.Min(xs.Length, ys.Length); i++)
        {
            var xNumber = long.TryParse(xs[i], NumberStyles.None, CultureInfo.InvariantCulture, out var xn);
            var yNumber = long.TryParse(ys[i], NumberStyles.None, CultureInfo.InvariantCulture, out var yn);
            var order = (xNumber, yNumber) switch
            {
                (true, true) => xn.CompareTo(yn),
                (true, false) => -1,
                (false, true) => 1,
                _ => string.CompareOrdinal(xs[i], ys[i]),
            };
            if (order != 0)
            {
                return order;
            }
        }
        return xs.Length.CompareTo(ys.Length);
    }
}
