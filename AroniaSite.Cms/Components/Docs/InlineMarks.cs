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
                return Diagnostic(mark, diagnostic.Code, diagnostic.Info);
            }
        }
        if (mark.Type == "link" && mark.Href is { } href && IsDocsPageLink(href))
        {
            return DocsLink(mark, href);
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

    /// <summary>Whether a relative link points at a docs page, which gets a peek card; the docs index itself has no excerpt.</summary>
    internal static bool IsDocsPageLink(string href)
    {
        ArgumentNullException.ThrowIfNull(href);
        if (!href.StartsWith("/docs/", StringComparison.Ordinal))
        {
            return false;
        }
        var end = href.IndexOfAny(['?', '#']);
        var path = end >= 0 ? href[..end] : href;
        return path.Length > "/docs/".Length;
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

    // The code stays as the package renders it, so it can still be selected, read as code and edited in preview; the
    // button after it carries what peeks.js shows.
    private static RenderFragment Diagnostic(RichTextMark mark, string code, DiagnosticInfo info) => builder =>
    {
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "diag-peek");
        builder.AddAttribute(2, "data-peek-code", code);
        builder.AddAttribute(3, "data-peek-severity", info.Severity);
        builder.AddAttribute(4, "data-peek-title", info.Title);
        builder.AddAttribute(5, "data-peek-meaning", info.Meaning);
        builder.AddAttribute(6, "data-peek-message", info.Message);
        builder.AddAttribute(7, "data-peek-href", Diagnostics.ReferenceHref);
        builder.AddAttribute(8, "data-peek-action", Diagnostics.ReferenceLabel);
        builder.AddContent(9, mark.Default);
        builder.OpenElement(10, "button");
        builder.AddAttribute(11, "type", "button");
        builder.AddAttribute(12, "class", "info-mark");
        builder.AddAttribute(13, "aria-label", $"Show details for {code}");
        builder.AddAttribute(14, "aria-haspopup", "dialog");
        builder.AddAttribute(15, "aria-expanded", "false");
        InfoIcon(builder);
        builder.CloseElement();
        builder.CloseElement();
    };

    // A link to a docs page keeps its anchor and content and gets the info mark inside it, so the mark travels with the
    // link's hover and focus and stays decoration for a screen reader.
    private static RenderFragment DocsLink(RichTextMark mark, string href) => builder =>
    {
        builder.OpenElement(0, "a");
        builder.AddAttribute(1, "href", href);
        if (mark.NewTab)
        {
            builder.AddAttribute(2, "target", "_blank");
            builder.AddAttribute(3, "rel", "noopener");
        }
        builder.AddAttribute(4, "title", string.IsNullOrEmpty(mark.Title) ? null : mark.Title);
        builder.AddAttribute(5, "class", "doc-peek");
        builder.AddContent(6, mark.Content);
        builder.OpenElement(7, "span");
        builder.AddAttribute(8, "class", "info-mark");
        builder.AddAttribute(9, "aria-hidden", "true");
        InfoIcon(builder);
        builder.CloseElement();
        builder.CloseElement();
    };

    private static void InfoIcon(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "svg");
        builder.AddAttribute(1, "viewBox", "0 0 16 16");
        builder.AddAttribute(2, "width", "13");
        builder.AddAttribute(3, "height", "13");
        builder.AddAttribute(4, "aria-hidden", "true");
        builder.OpenElement(5, "circle");
        builder.AddAttribute(6, "cx", "8");
        builder.AddAttribute(7, "cy", "8");
        builder.AddAttribute(8, "r", "6.25");
        builder.AddAttribute(9, "fill", "none");
        builder.AddAttribute(10, "stroke", "currentColor");
        builder.AddAttribute(11, "stroke-width", "1.4");
        builder.CloseElement();
        builder.OpenElement(12, "path");
        builder.AddAttribute(13, "d", "M8 7.3v4M8 4.7v.1");
        builder.AddAttribute(14, "stroke", "currentColor");
        builder.AddAttribute(15, "stroke-width", "1.6");
        builder.AddAttribute(16, "stroke-linecap", "round");
        builder.CloseElement();
        builder.CloseElement();
    }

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
