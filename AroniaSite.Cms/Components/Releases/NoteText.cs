using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Aronia;
using Aronia.Content;
using Aronia.Reading;
using AroniaSite.Model;

namespace AroniaSite.Cms.Components.Releases;

/// <summary>Reads what the release pages show out of a release's notes, which are the page's document as it was read, with its links and pictures resolved.</summary>
public static partial class NoteText
{
    /// <summary>The notes of a release that was resolved as a page.</summary>
    public static ReleaseNotes Of(JsonObject? document) =>
        document?["fields"]?["body"] is JsonObject body ? ReleaseNotes.Read(body, Stega.Clean) : new([], []);

    /// <summary>Blocks as a text of their own.</summary>
    public static RichText Document(IEnumerable<JsonObject> blocks) => RichText.FromJson(new JsonObject
    {
        ["type"] = "doc",
        ["attrs"] = new JsonObject { ["schemaVersion"] = RichText.SchemaVersion },
        ["content"] = new JsonArray([.. blocks.Select(block => block.DeepClone())]),
    });

    public static bool IsParagraph(JsonObject? block) => (string?)block?["type"] == "paragraph";

    /// <summary>The words in a block, without an embedded component's.</summary>
    public static string Plain(JsonNode? node) => node switch
    {
        JsonObject { } text when text["text"] is JsonValue value => Stega.Clean((string?)value ?? ""),
        JsonObject block when (string?)block["type"] is not "component" => string.Concat((block["content"] as JsonArray ?? []).Select(Plain)),
        _ => "",
    };

    /// <summary>
    /// A change in one line: the first sentence of its first paragraph, or of its first list item when that paragraph only leads
    /// up to the list. A breaking change says who it affects there, so its line starts at "If".
    /// </summary>
    public static string Line(NoteItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var text = item.Blocks.FirstOrDefault(IsParagraph) is { } first ? Sentence(Plain(first)) : "";
        if (text.Length == 0 || text.EndsWith(':'))
        {
            var list = item.Blocks.FirstOrDefault(block => (string?)block["type"] is "bulletList" or "orderedList");
            text = Sentence(Plain((list?["content"] as JsonArray)?.FirstOrDefault()));
        }
        const string affects = "Affects you if ";
        return text.StartsWith(affects, StringComparison.Ordinal) ? "If " + text[affects.Length..] : text;
    }

    private static string Sentence(string text)
    {
        text = text.Trim();
        return FirstSentence().Match(text) is { Success: true } sentence ? sentence.Value : text;
    }

    // At least 25 characters, so that "See 2.1. Then" and the like don't end it.
    [GeneratedRegex(@"^.{25,}?\.(?=\s+[A-Z`]|$)", RegexOptions.Singleline)]
    private static partial Regex FirstSentence();
}

/// <summary>What is shown large beside a change: a picture of the admin, with the one before it, or the code.</summary>
public sealed record ChangeProof(IAssetReference? Picture, IAssetReference? Earlier, string? Caption, IReadOnlyList<CodeSample> Samples, RichText Result)
{
    public bool IsEmpty => Picture is null && Samples.Count == 0;

    public static ChangeProof Of(Change change)
    {
        ArgumentNullException.ThrowIfNull(change);
        return Of(change.Picture, change.Earlier, change.Caption, change.Text.ToJson());
    }

    /// <summary>From a change's fields in a document that was read.</summary>
    public static ChangeProof Of(JsonObject? fields) =>
        Of(ReadPicture(fields?["picture"]), ReadPicture(fields?["earlier"]), (string?)fields?["caption"], fields?["text"] as JsonObject);

    private static ChangeProof Of(IAssetReference? picture, IAssetReference? earlier, string? caption, JsonObject? text)
    {
        var samples = new List<CodeSample>();
        var rest = new List<JsonObject>();
        foreach (var block in (text?["content"] as JsonArray ?? []).OfType<JsonObject>())
        {
            if ((string?)block["type"] != "codeBlock")
            {
                rest.Add(block);
                continue;
            }
            // The paragraph over a code block is its file's name.
            var file = "";
            if (rest is [.., var name] && NoteText.IsParagraph(name))
            {
                file = NoteText.Plain(name);
                rest.RemoveAt(rest.Count - 1);
            }
            samples.Add(new CodeSample { File = file, Language = (string?)block["attrs"]?["language"], Code = NoteText.Plain(block) });
        }
        return new(picture, earlier, caption, samples, NoteText.Document(rest));
    }

    private static ReadAsset? ReadPicture(JsonNode? stub) =>
        stub is JsonObject && (string?)stub["url"] is { Length: > 0 } url && Guid.TryParse((string?)stub["id"], out var id)
            ? new(id, new AssetFile
            {
                Url = url,
                MediaType = (string?)stub["mediaType"],
                Width = (int?)stub["width"],
                Height = (int?)stub["height"],
                Alt = (string?)stub["alt"],
                Placeholder = (string?)stub["placeholder"],
            })
            : null;

    /// <summary>An image in a document, which <c>Picture</c> draws as it does a field's.</summary>
    private sealed record ReadAsset(Guid Id, AssetFile? File) : IAssetReference;
}
