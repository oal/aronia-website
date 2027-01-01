using System.Text;
using System.Text.Json.Nodes;
using Aronia;

namespace AroniaSite.Cms.Docs;

/// <summary>
/// A text's words by the front ends they are for, without spaces: what is outside every front-end variant, and each variant's
/// own. A search result uses it to open the front end its match is in, since a page hides the others' variants.
/// </summary>
public sealed class VariantText
{
    // How much of the excerpt on each side of the match is looked up: enough to tell one place from another, then less, since
    // an excerpt can run from one variant into the next.
    private static readonly int[] Around = [24, 12, 6, 0];

    private readonly string _common;
    private readonly IReadOnlyList<(IReadOnlyList<string> Keys, string Text)> _variants;

    private VariantText(string common, IReadOnlyList<(IReadOnlyList<string> Keys, string Text)> variants) => (_common, _variants) = (common, variants);

    /// <summary>A text taken apart; null when it has no variants.</summary>
    public static VariantText? Of(RichText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var common = new StringBuilder();
        var variants = new List<(IReadOnlyList<string>, string)>();
        Walk(text.ToJson(), common);
        return variants.Count == 0 ? null : new VariantText(common.ToString(), variants);

        void Walk(JsonNode? node, StringBuilder into)
        {
            switch (node)
            {
                case JsonArray items:
                    foreach (var item in items)
                    {
                        Walk(item, into);
                    }
                    break;
                case JsonObject fields:
                    if (IsVariant(fields, out var of))
                    {
                        var own = new StringBuilder();
                        foreach (var (_, value) in fields)
                        {
                            Walk(value, own);
                        }
                        variants.Add((FrontEnds.KeysOf(of), own.ToString()));
                        break;
                    }
                    foreach (var (name, value) in fields)
                    {
                        if (name == "text" && value is JsonValue words && words.TryGetValue<string>(out var run))
                        {
                            Append(into, run);
                        }
                        else
                        {
                            Walk(value, into);
                        }
                    }
                    break;
            }
        }
    }

    /// <summary>The front ends whose variants have the excerpt's first match; none when every reader sees it.</summary>
    public IReadOnlyList<string> KeysFor(string snippet, IReadOnlyList<Range> matches)
    {
        ArgumentNullException.ThrowIfNull(snippet);
        ArgumentNullException.ThrowIfNull(matches);
        if (matches.Count == 0)
        {
            return [];
        }
        var (start, length) = matches[0].GetOffsetAndLength(snippet.Length);
        // Not past the "…" between two parts of the text.
        var first = snippet.LastIndexOf('…', Math.Max(start - 1, 0)) + 1;
        var gap = snippet.IndexOf('…', start + length);
        var last = gap < 0 ? snippet.Length : gap;
        foreach (var around in Around)
        {
            var sought = new StringBuilder();
            Append(sought, snippet[Math.Max(first, start - around)..Math.Min(last, start + length + around)]);
            var words = sought.ToString();
            if (words.Length == 0 || _common.Contains(words, StringComparison.Ordinal))
            {
                return [];
            }
            string[] keys = [.. _variants.Where(variant => variant.Text.Contains(words, StringComparison.Ordinal)).SelectMany(variant => variant.Keys).Distinct()];
            if (keys.Length > 0)
            {
                return keys.Length == FrontEnds.All.Count ? [] : keys;
            }
        }
        return [];
    }

    private static bool IsVariant(JsonObject node, out string? frontEnd)
    {
        frontEnd = null;
        if (node["componentType"] is not JsonValue type || !type.TryGetValue<string>(out var name) || name != "variant")
        {
            return false;
        }
        frontEnd = (node["fields"] as JsonObject)?["for"] is JsonValue value && value.TryGetValue<string>(out var given) ? given : null;
        return true;
    }

    private static void Append(StringBuilder into, string text)
    {
        foreach (var ch in text.Where(ch => !char.IsWhiteSpace(ch)))
        {
            into.Append(ch);
        }
    }
}
