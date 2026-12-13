using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using Aronia;
using Aronia.Content;
using Aronia.Reading;
using AroniaSite.Model;

namespace AroniaSite.Cms.Docs;

/// <summary>A page in the docs navigation: its title, URL and summary, and the pages under it.</summary>
public sealed record DocsNode(Guid Id, string Type, string? Title, string? Url, string? Summary, IReadOnlyList<DocsNode> Children)
{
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

/// <summary>A heading on a page, for its table of contents.</summary>
public sealed record TocItem(string Id, string Text, int Level);

/// <summary>Reading the docs: their tree with summaries, the pages under a page, and the headings of a text.</summary>
public static class DocsReading
{
    /// <summary>
    /// The docs tree under the index, three levels deep (kind, guide, part), with each page's title and summary. Its reads'
    /// cache tags join the page's, so a publish that renames or moves a guide purges every docs page.
    /// </summary>
    public static async Task<DocsNode> TreeAsync(SiteReader site, Guid root, string? title, string? url, CancellationToken cancellationToken = default)
    {
        var summaries = await SummariesAsync(site, cancellationToken);
        var items = await ItemsAsync(site, root, 3, cancellationToken);
        return Node(root, "docsIndex", title, url, null, items, summaries);
    }

    /// <summary>The pages directly under a page, with their summaries.</summary>
    public static async Task<IReadOnlyList<DocsNode>> ChildrenAsync(SiteReader site, Guid parent, CancellationToken cancellationToken = default)
    {
        var summaries = await SummariesAsync(site, cancellationToken);
        var items = await ItemsAsync(site, parent, 1, cancellationToken);
        return Node(parent, "", null, null, null, items, summaries).Children;
    }

    /// <summary>The docs index a page belongs to: the page itself, or its nearest ancestor of that type.</summary>
    public static Breadcrumb? IndexOf(ResolvedPage page) => page.Breadcrumbs.LastOrDefault(crumb => crumb.Type == "docsIndex");

    // The summaries, read once per reader (one per request), however many trees and lists the page draws.
    private static readonly ConditionalWeakTable<SiteReader, Task<Dictionary<Guid, string?>>> Summaries = new();

    private static Task<Dictionary<Guid, string?>> SummariesAsync(SiteReader site, CancellationToken cancellationToken) =>
        Summaries.GetValue(site, reader => ReadSummariesAsync(reader, cancellationToken));

    private static async Task<Dictionary<Guid, string?>> ReadSummariesAsync(SiteReader site, CancellationToken cancellationToken) =>
        (await site.Query<DocPage>().Take(500).ToListAsync(cancellationToken)).ToDictionary(page => page.Id, page => page.Entry.Summary);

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

    private static DocsNode Node(Guid id, string type, string? title, string? url, string? summary, List<TreeItem> items, Dictionary<Guid, string?> summaries) =>
        new(id, type, title, url, summary, [.. items.Where(item => item.ParentId == id)
            .Select(item => Node(item.Id, item.Type, item.Title, item.Url, summaries.GetValueOrDefault(item.Id), items, summaries))]);

    /// <summary>
    /// The anchors of a text's top-level headings, in order (its own id if it has one, else one made from its text, kept unique
    /// on the page), and its level 2 and 3 headings for the table of contents.
    /// </summary>
    public static (IReadOnlyList<TocItem> Headings, IReadOnlyList<TocItem> Toc) Headings(RichText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var used = new Dictionary<string, int>(StringComparer.Ordinal);
        var headings = new List<TocItem>();
        foreach (var node in (text.ToJson()["content"] as JsonArray ?? []).OfType<JsonObject>())
        {
            if ((string?)node["type"] != "heading")
            {
                continue;
            }
            var heading = Stega.Clean(string.Concat((node["content"] as JsonArray ?? []).OfType<JsonObject>().Select(inline => (string?)inline["text"] ?? "")));
            var attrs = node["attrs"] as JsonObject;
            var baseId = attrs?["id"] is JsonValue own && own.TryGetValue<string>(out var given) ? given : Slugify(heading);
            var seen = used.GetValueOrDefault(baseId);
            used[baseId] = seen + 1;
            var level = attrs?["level"] is JsonValue value && value.TryGetValue<int>(out var number) ? number : 0;
            headings.Add(new TocItem(seen == 0 ? baseId : $"{baseId}-{seen + 1}", heading, level));
        }
        return (headings, [.. headings.Where(heading => heading.Level is 2 or 3)]);
    }

    /// <summary>A heading's anchor: lower case, words joined by hyphens ("Shared drafts and changesets" → "shared-drafts-and-changesets").</summary>
    public static string Slugify(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var plain = new StringBuilder();
        foreach (var ch in text.Normalize(NormalizationForm.FormKD))
        {
            if (ch is < '̀' or > 'ͯ')
            {
                plain.Append(char.ToLowerInvariant(ch));
            }
        }
        var slug = new StringBuilder();
        var gap = false;
        foreach (var ch in plain.ToString())
        {
            if (ch is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
            {
                if (gap && slug.Length > 0)
                {
                    slug.Append('-');
                }
                slug.Append(ch);
                gap = false;
            }
            else
            {
                gap = true;
            }
        }
        return slug.Length > 0 ? slug.ToString() : "section";
    }

    /// <summary>A date as "8 December 2026".</summary>
    public static string FormatDate(DateOnly date) => date.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("en-GB"));
}
