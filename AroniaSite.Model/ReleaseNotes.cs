using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace AroniaSite.Model;

/// <summary>A heading in a text, with its anchor.</summary>
public sealed record TocItem(string Id, string Text, int Level);

/// <summary>A text's headings and their anchors, the same for the pages, the search and a release's computed lists.</summary>
public static class TextHeadings
{
    /// <summary>
    /// The top-level headings of a rich-text document, in order, each with its anchor: its own id if it has one, else one made
    /// from its text, kept unique in the text. <paramref name="clean"/> takes a preview's invisible edit marks out of the text first.
    /// </summary>
    public static IEnumerable<(JsonObject Node, TocItem Heading)> Of(JsonObject document, Func<string, string>? clean = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        var used = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var node in (document["content"] as JsonArray ?? []).OfType<JsonObject>().Where(node => (string?)node["type"] == "heading"))
        {
            var text = string.Concat((node["content"] as JsonArray ?? []).OfType<JsonObject>().Select(inline => (string?)inline["text"] ?? ""));
            text = clean?.Invoke(text) ?? text;
            var attrs = node["attrs"] as JsonObject;
            var id = attrs?["id"] is JsonValue own && own.TryGetValue<string>(out var given) ? given : Slugify(text);
            var seen = used.GetValueOrDefault(id);
            used[id] = seen + 1;
            var level = attrs?["level"] is JsonValue value && value.TryGetValue<int>(out var number) ? number : 0;
            yield return (node, new TocItem(seen == 0 ? id : $"{id}-{seen + 1}", text, level));
        }
    }

    /// <summary>A heading's anchor: lower case, words joined by hyphens ("Shared drafts and changesets" → "shared-drafts-and-changesets").</summary>
    public static string Slugify(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var slug = new StringBuilder();
        var gap = false;
        foreach (var ch in text.Normalize(NormalizationForm.FormKD).Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark).Select(char.ToLowerInvariant))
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
}

/// <summary>One change in a release's notes: a third-level heading and the blocks under it, without its <see cref="Change"/>.</summary>
public sealed record NoteItem(JsonObject Title, TocItem Heading, JsonObject? Change, IReadOnlyList<JsonObject> Blocks)
{
    /// <summary>Who it is for, as <see cref="Change.For"/> says; developers when nothing does.</summary>
    public string For => (string?)Change?["for"] is { Length: > 0 } reader ? reader : "developers";
}

/// <summary>A second-level heading of a release's notes: the blocks before its first change, and its changes.</summary>
public sealed record NoteSection(TocItem Heading, IReadOnlyList<JsonObject> Blocks, IReadOnlyList<NoteItem> Items);

/// <summary>A release's notes taken apart, so that the page can set each change among the others for the same reader.</summary>
public sealed record ReleaseNotes(IReadOnlyList<JsonObject> Intro, IReadOnlyList<NoteSection> Sections)
{
    /// <summary>The anchors of the sections that have a place of their own on the page. The other sections are set as they come.</summary>
    public const string NewId = "new", BreakingId = "breaking-changes";

    public IReadOnlyList<NoteItem> New => Section(NewId)?.Items ?? [];

    public IReadOnlyList<NoteItem> Breaking => Section(BreakingId)?.Items ?? [];

    public NoteSection? Section(string id) => Sections.FirstOrDefault(section => section.Heading.Id == id);

    /// <summary>The new things for a reader ("editors", "developers" or "operations"), in the order they are written.</summary>
    public IEnumerable<NoteItem> For(string reader) => New.Where(item => item.For == reader);

    /// <summary>Takes a release's text apart. The blocks are copies, and every heading among them has its anchor as its id.</summary>
    public static ReleaseNotes Read(JsonObject document, Func<string, string>? clean = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        var copy = (JsonObject)document.DeepClone();
        var headings = TextHeadings.Of(copy, clean).ToDictionary(heading => heading.Node, heading => heading.Heading);
        var intro = new List<JsonObject>();
        var sections = new List<(TocItem Heading, List<JsonObject> Blocks, List<(JsonObject Title, TocItem Heading, List<JsonObject> Blocks)> Items)>();
        foreach (var node in (copy["content"] as JsonArray ?? []).OfType<JsonObject>())
        {
            var heading = headings.GetValueOrDefault(node);
            if (heading is not null)
            {
                (node["attrs"] as JsonObject)?["id"] = heading.Id;
            }
            if (heading?.Level == 2)
            {
                sections.Add((heading, [], []));
            }
            else if (sections.Count == 0)
            {
                intro.Add(node);
            }
            else if (heading?.Level == 3)
            {
                sections[^1].Items.Add((node, heading, []));
            }
            else
            {
                (sections[^1].Items is [.., var item] ? item.Blocks : sections[^1].Blocks).Add(node);
            }
        }
        return new(intro, [.. sections.Select(section => new NoteSection(section.Heading, section.Blocks, [.. section.Items.Select(item => Item(item.Title, item.Heading, item.Blocks))]))]);
    }

    private static NoteItem Item(JsonObject title, TocItem heading, List<JsonObject> blocks)
    {
        var change = blocks.Find(block => (string?)block["type"] == "component" && (string?)block["attrs"]?["componentType"] == "change");
        return new(title, heading, change?["attrs"]?["fields"] as JsonObject, [.. blocks.Where(block => block != change)]);
    }
}
