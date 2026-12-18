using System.Text.Json;
using System.Text.Json.Serialization;

namespace AroniaSite.Cms.Highlighting;

/// <summary>
/// The child process's side (<c>AroniaSite.Cms.dll highlight &lt;batch&gt; &lt;folder&gt;</c>): highlights the blocks a batch file
/// lists and writes each one's HTML to the folder, then exits, and the memory its grammars took goes with it
/// (<see cref="CodeHighlighter"/>). A block a grammar fails on is written as plain text, so it is never tried again.
/// </summary>
public static class HighlightBatch
{
    /// <summary>The command the host runs itself with.</summary>
    public const string Command = "highlight";

    /// <summary>A block to highlight: its key (<see cref="KeyOf"/>), language and code.</summary>
    public sealed record Block(string Key, string Language, string Code);

    /// <summary>The name a block is kept under: a hash of its language and code.</summary>
    public static string KeyOf(string language, string code) =>
        Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"{language}\n{code}")));

    /// <summary>Where a block's HTML is in a folder: under the first two characters of its key, so no directory grows large.</summary>
    public static string PathOf(string folder, string key) => Path.Combine(folder, key[..2], key + ".html");

    /// <summary>Highlights a batch file's blocks into a folder. Returns the exit code.</summary>
    public static int Run(string batchFile, string folder)
    {
        // Should the server run out of memory, the kernel is to stop this run, not the host beside it.
        try
        {
            File.WriteAllText("/proc/self/oom_score_adj", "1000");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
        var blocks = JsonSerializer.Deserialize(File.ReadAllText(batchFile), BatchJson.Default.ListBlock) ?? [];
        using var logging = LoggerFactory.Create(builder => builder.AddSimpleConsole(options => options.SingleLine = true));
        var highlighter = new CodeHighlighter(logging.CreateLogger<CodeHighlighter>());
        foreach (var block in blocks)
        {
            var path = PathOf(folder, block.Key);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // Written beside and moved into place: a page never reads half a file.
            var part = $"{path}.{Environment.ProcessId}.part";
            File.WriteAllText(part, highlighter.ToHtml(block.Code, block.Language));
            File.Move(part, path, overwrite: true);
        }
        return 0;
    }

    /// <summary>Writes a batch file.</summary>
    public static void Write(string batchFile, IReadOnlyList<Block> blocks) =>
        File.WriteAllText(batchFile, JsonSerializer.Serialize([.. blocks], BatchJson.Default.ListBlock));
}

[JsonSerializable(typeof(List<HighlightBatch.Block>))]
internal sealed partial class BatchJson : JsonSerializerContext;
