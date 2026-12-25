using System.Text;
using System.Text.RegularExpressions;
using Aronia.Razor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;

namespace AroniaSite.Cms.Components.Docs;

/// <summary>
/// The marks of the docs' text, for <see cref="RichTextView.Mark"/>. Inline code that is a keyboard shortcut (<c>`Ctrl+K`</c>,
/// <c>`⌘K`</c>) is shown as its keys, each a <c>kbd</c>; every other mark is as the package renders it. Markdown and the rich-text
/// editor have no mark for a key, so the text says which code is one: it starts with a modifier and names a key after it.
/// </summary>
public static partial class InlineMarks
{
    /// <summary>Renders a mark: <c>Mark="InlineMarks.View"</c>.</summary>
    public static RenderFragment<RichTextMark> View { get; } = mark =>
        mark.Type == "code" && TextOf(mark.Content) is { } text && KeysOf(text) is { Count: > 0 } keys ? Keys(keys) : mark.Default;

    /// <summary>The keys of a shortcut, in order; none when the text isn't one. <c>Ctrl K</c> is read as <c>Ctrl+K</c>.</summary>
    public static IReadOnlyList<string> KeysOf(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var match = Shortcut().Match(text);
        return match.Success ? [.. match.Groups["key"].Captures.Select(key => key.Value)] : [];
    }

    // The plus between the keys is for screen readers and copied text; the keys' outlines separate them for the eye.
    private static RenderFragment Keys(IReadOnlyList<string> keys) => builder =>
    {
        builder.OpenElement(0, "kbd");
        builder.AddAttribute(1, "class", "keys");
        for (var i = 0; i < keys.Count; i++)
        {
            if (i > 0)
            {
                builder.AddMarkupContent(2, "<span class=\"vh\">+</span>");
            }
            builder.OpenElement(3, "kbd");
            builder.AddContent(4, keys[i]);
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

    [GeneratedRegex(@"\A(?:(?:(?<key>Ctrl|Cmd|Alt|Option|Shift)[+ ])+|(?<key>[⌘⌥⇧⌃])+)(?<key>[A-Z0-9/]|F[0-9]{1,2}|Up|Down|Left|Right|Home|End|PageUp|PageDown|Enter|Tab|Space|Esc|Backspace|Delete)\z", RegexOptions.CultureInvariant)]
    private static partial Regex Shortcut();
}
