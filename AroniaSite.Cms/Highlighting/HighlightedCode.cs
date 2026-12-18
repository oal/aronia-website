using System.Collections.Concurrent;

namespace AroniaSite.Cms.Highlighting;

/// <summary>
/// The code blocks pages show: highlighted as <see cref="HighlightWorker"/>'s child process wrote them, else plain text while
/// it does. A page with a block not written yet is <c>no-store</c>, so Cloudflare never keeps the plain version: the next
/// request after the run gets the highlighted one, which is kept until a publish purges it as before.
/// </summary>
public sealed class HighlightedCode(HighlightOptions options, ILogger<HighlightedCode> logger, HighlightWorker? worker = null, IHttpContextAccessor? http = null)
{
    /// <summary>Blocks read from their files, by key. A preview's drafts change with every keystroke: it is emptied past a size.</summary>
    private readonly ConcurrentDictionary<string, string> _read = new(StringComparer.Ordinal);

    /// <summary>A code block's HTML: <c>&lt;pre&gt;</c> in the theme's colours, a span per line and, once highlighted, per token.</summary>
    public string ToHtml(string code, string? language)
    {
        ArgumentNullException.ThrowIfNull(code);
        var lang = CodeHighlighter.LanguageOf(language);
        if (lang == "plaintext" || !options.Enabled)
        {
            return CodeHighlighter.Plain(code);
        }
        var key = HighlightBatch.KeyOf(lang, code);
        if (_read.TryGetValue(key, out var html))
        {
            return html;
        }
        try
        {
            html = File.ReadAllText(HighlightBatch.PathOf(options.Folder, key));
            if (_read.Count > 4096)
            {
                _read.Clear();
            }
            _read[key] = html;
            return html;
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
        }
        catch (IOException exception)
        {
            logger.LogWarning(exception, "A highlighted block couldn't be read; it is shown as plain text.");
        }
        if (worker?.Queue(new HighlightBatch.Block(key, lang, code)) == true && http?.HttpContext?.Response is { HasStarted: false } response)
        {
            // Shown plain only until the run: keep this answer out of shared caches.
            response.Headers.CacheControl = "no-store";
        }
        return CodeHighlighter.Plain(code);
    }
}
