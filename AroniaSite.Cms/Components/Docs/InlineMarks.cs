using System.Text;
using System.Text.RegularExpressions;
using Aronia.Content;
using Aronia.Razor;
using AroniaSite.Cms.Docs;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;

namespace AroniaSite.Cms.Components.Docs;

/// <summary>
/// The marks of the docs' text, for <see cref="RichTextView.Mark"/>. Inline code that is a keyboard shortcut (<c>`Ctrl+K`</c>,
/// <c>`⌘K`</c>) is shown as its keys, each a <c>kbd</c>; inline code that is a diagnostic (<c>`ARN0021`</c>) keeps its
/// code and gets an info button for its peek card; a link to another docs page gets the same info mark. Every other mark
/// is as the package renders it. Markdown and the rich-text editor have no marks for these, so their text says what they
/// are: a shortcut starts with a modifier and names a key after it, and a diagnostic is one of Aronia's codes.
/// </summary>
public static partial class InlineMarks
{
    /// <summary>Renders a mark: <c>Mark="InlineMarks.View"</c>.</summary>
    public static RenderFragment<RichTextMark> View { get; } = mark =>
    {
        if (mark.Type == "code" && TextOf(mark.Content) is { } text)
        {
            if (Shown(text) is { } keys)
            {
                return keys;
            }
            if (DiagnosticOf(text) is { } diagnostic)
            {
                return builder =>
                {
                    builder.OpenComponent<InlineMarkView>(0);
                    builder.AddComponentParameter(1, nameof(InlineMarkView.Mark), mark);
                    builder.AddComponentParameter(2, nameof(InlineMarkView.Code), diagnostic.Code);
                    builder.AddComponentParameter(3, nameof(InlineMarkView.Info), diagnostic.Info);
                    builder.CloseComponent();
                };
            }
        }
        if (mark.Type == "link" && mark.Href is not null)
        {
            return builder =>
            {
                builder.OpenComponent<InlineMarkView>(0);
                builder.AddComponentParameter(1, nameof(InlineMarkView.Mark), mark);
                builder.CloseComponent();
            };
        }
        return mark.Default;
    };

    /// <summary>The keys of a shortcut, in order; none when the text isn't one. <c>Ctrl K</c> is read as <c>Ctrl+K</c>.</summary>
    /// <remarks>Only Ctrl and Cmd may have a space after them: "Option A" and "Shift 1" are more likely names.</remarks>
    public static IReadOnlyList<string> KeysOf(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var match = Shortcut().Match(text);
        return match.Success ? [.. match.Groups["key"].Captures.Select(key => key.Value)] : [];
    }

    /// <summary>
    /// A shortcut's text as its keys, or null when it isn't one. In preview, a block's text starts with an invisible mark that
    /// makes it editable on the page: it isn't part of the shortcut, and is kept in front of the keys.
    /// </summary>
    internal static RenderFragment? Shown(string text)
    {
        var clean = Stega.Clean(text);
        return text.EndsWith(clean, StringComparison.Ordinal) && KeysOf(clean) is { Count: > 0 } keys
            ? Keys(text[..^clean.Length], keys)
            : null;
    }

    /// <summary>A diagnostic code's text without the preview's invisible mark, and its metadata; null when it isn't one of Aronia's codes.</summary>
    internal static (string Code, DiagnosticInfo Info)? DiagnosticOf(string text)
    {
        var clean = Stega.Clean(text);
        return Diagnostics.TryGet(clean, out var info) ? (clean, info) : null;
    }

    /// <summary>Whether a link points at a docs page, which gets a peek card; the docs index itself has no excerpt.</summary>
    internal static bool IsDocsPageLink(string href) => IsDocsPageLink(href, null);

    /// <summary>
    /// Whether a link points at a docs page, root-relative or on this site's origin (with a locale prefix when the site has
    /// one), and not at the docs index itself, which has no opening excerpt.
    /// </summary>
    internal static bool IsDocsPageLink(string href, SiteRequest? request)
    {
        ArgumentNullException.ThrowIfNull(href);
        string path;
        if (href.StartsWith('/') && !href.StartsWith("//", StringComparison.Ordinal))
        {
            path = href;
        }
        else if (Uri.TryCreate(href, UriKind.Absolute, out var absolute) && absolute.Scheme is "http" or "https")
        {
            if (request is null || !IsSiteOrigin(absolute, request))
            {
                return false;
            }
            path = absolute.AbsolutePath;
        }
        else
        {
            return false;
        }
        var end = path.IndexOfAny(['?', '#']);
        if (end >= 0)
        {
            path = path[..end];
        }
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var at = Array.IndexOf(segments, "docs");
        if (at < 0 || at >= segments.Length - 1)
        {
            return false;
        }
        return at == 0 || (at == 1 && request is not null && string.Equals(segments[0], request.Locale, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsSiteOrigin(Uri uri, SiteRequest request)
    {
        static bool Matches(string? origin, Uri uri) =>
            !string.IsNullOrEmpty(origin) && Uri.TryCreate(origin, UriKind.Absolute, out var at)
            && at.Scheme == uri.Scheme && at.Authority == uri.Authority;
        return Matches(request.Address.Origin, uri) || request.Address.Locales.Values.Any(locale => Matches(locale.Origin, uri));
    }

    // The plus between the keys is for screen readers and copied text; the keys' outlines separate them for the eye. A Mac's
    // symbols are written without one.
    private static RenderFragment Keys(string mark, IReadOnlyList<string> keys) => builder =>
    {
        builder.OpenElement(0, "kbd");
        builder.AddAttribute(1, "class", "keys");
        builder.AddContent(2, mark);
        for (var i = 0; i < keys.Count; i++)
        {
            if (i > 0 && !"⌘⌥⇧⌃".Contains(keys[i - 1], StringComparison.Ordinal))
            {
                builder.AddMarkupContent(3, "<span class=\"vh\">+</span>");
            }
            builder.OpenElement(4, "kbd");
            builder.AddContent(5, keys[i]);
            builder.CloseElement();
        }
        builder.CloseElement();
    };

    /// <summary>What a mark is on, when that is text alone; null when it holds another mark's element. A mark has no text of its own to read.</summary>
    private static string? TextOf(RenderFragment content)
    {
#pragma warning disable BL0006 // The render tree's frames are the only way to read a fragment's text.
        using var builder = new RenderTreeBuilder();
        content(builder);
        var frames = builder.GetFrames();
        var text = new StringBuilder();
        for (var i = 0; i < frames.Count; i++)
        {
            ref var frame = ref frames.Array[i];
            switch (frame.FrameType)
            {
                case RenderTreeFrameType.Text:
                    text.Append(frame.TextContent);
                    break;
                case RenderTreeFrameType.Region:
                    break;
                default:
                    return null;
            }
        }
        return text.ToString();
#pragma warning restore BL0006
    }

    [GeneratedRegex(@"\A(?:(?:(?<key>Ctrl|Cmd)[+ ]|(?<key>Alt|Option|Shift)\+)+|(?<key>[⌘⌥⇧⌃])+)(?<key>[A-Z0-9,./;'\[\]\\=-]|[↑↓←→↵⏎⌫⇥]|F[0-9]{1,2}|Up|Down|Left|Right|Home|End|PageUp|PageDown|Enter|Tab|Space|Esc|Backspace|Delete)\z", RegexOptions.CultureInvariant)]
    private static partial Regex Shortcut();
}
