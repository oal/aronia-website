using System.Collections.Concurrent;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using TextMateSharp.Grammars;
using TextMateSharp.Internal.Grammars;
using TextMateSharp.Internal.Grammars.Reader;
using TextMateSharp.Internal.Themes.Reader;
using TextMateSharp.Internal.Types;
using TextMateSharp.Registry;
using TextMateSharp.Themes;

namespace AroniaSite.Cms.Highlighting;

/// <summary>
/// Highlights code blocks as Shiki did in the Astro front end: the same TextMate grammars
/// (Grammars/, exported from Shiki), the same engine (Oniguruma) and the same markup, in the demos' code colours
/// (<see cref="Theme"/>). A block in a language that isn't listed is plain text in the theme's colour.
/// <para>
/// Its grammars become native memory (Oniguruma's regexes) that is never given back, about 200 MB for the docs' languages, and
/// loading them again takes as much more. So the host never makes one: <see cref="HighlightWorker"/> runs it in a child process
/// that exits when its blocks are done (<see cref="HighlightBatch"/>), and pages read what it wrote (<see cref="HighlightedCode"/>).
/// </para>
/// </summary>
public sealed class CodeHighlighter(ILogger<CodeHighlighter> logger)
{
    /// <summary>The languages the docs highlight, by every name a code block may give them, and their grammars' scopes.</summary>
    private static readonly Dictionary<string, string> Languages = new(StringComparer.Ordinal)
    {
        ["sh"] = "source.shell",
        ["bash"] = "source.shell",
        ["shell"] = "source.shell",
        ["powershell"] = "source.powershell",
        ["csharp"] = "source.cs",
        ["cs"] = "source.cs",
        ["ts"] = "source.ts",
        ["typescript"] = "source.ts",
        ["tsx"] = "source.tsx",
        ["js"] = "source.js",
        ["javascript"] = "source.js",
        ["json"] = "source.json",
        ["yaml"] = "source.yaml",
        ["yml"] = "source.yaml",
        ["astro"] = "source.astro",
        ["razor"] = "text.aspnetcorerazor",
        ["http"] = "source.http",
        ["graphql"] = "source.graphql",
        ["html"] = "text.html.basic",
        ["css"] = "source.css",
        ["xml"] = "text.xml",
        ["sql"] = "source.sql",
        ["diff"] = "source.diff",
    };

    /// <summary>
    /// The docs' syntax colours: the code-window tokens the demos use (<c>--code-*</c> and <c>--c-*</c> in demos.css), so a code
    /// block in a guide reads like the code in the developer demo. A VS Code theme, as Shiki takes one.
    /// </summary>
    private const string Theme = """
        {
          "name": "aronia-code",
          "settings": [
            { "settings": { "foreground": "#eceefa", "background": "#120f29" } },
            { "scope": ["comment", "punctuation.definition.comment"], "settings": { "foreground": "#8f93bb", "fontStyle": "italic" } },
            { "scope": ["keyword", "storage", "storage.type", "storage.modifier", "keyword.operator.new", "keyword.control"], "settings": { "foreground": "#ff8fc8" } },
            { "scope": ["entity.name.type", "entity.name.class", "support.type", "support.class", "entity.other.attribute-name", "entity.name.tag", "meta.attribute"], "settings": { "foreground": "#b9a5ff" } },
            { "scope": ["string", "string.quoted", "markup.inline.raw", "support.type.property-name.json"], "settings": { "foreground": "#9fe0b5" } },
            { "scope": ["constant.numeric", "constant.language", "constant.other", "variable.other.enummember"], "settings": { "foreground": "#ffc98a" } },
            { "scope": ["punctuation", "meta.brace", "keyword.operator"], "settings": { "foreground": "#b6badc" } }
          ]
        }
        """;

    private const string Background = "#120f29";
    private const string Foreground = "#eceefa";

    /// <summary>A grammar isn't safe to tokenize with from two threads at once, and the registry loads grammars as they are asked for.</summary>
    private readonly Lock _lock = new();
    private readonly Registry _registry = new(new Grammars());
    private readonly Dictionary<string, IGrammar?> _grammars = new(StringComparer.Ordinal);
    private TextMateSharp.Themes.Theme? _theme;

    /// <summary>What a block came to, by its language and code: published text is the same each time it is shown.</summary>
    private readonly ConcurrentDictionary<(string, string), string> _cache = new();

    /// <summary>The language a block is highlighted in: one the site lists, else <c>plaintext</c>.</summary>
    public static string LanguageOf(string? language) => language is not null && Languages.ContainsKey(language) ? language : "plaintext";

    /// <summary>
    /// What the HTML of a block depends on besides its code and language: the grammars, the theme and how the HTML is written
    /// (raise <see cref="Format"/> when <see cref="Render"/> writes something else). Stored blocks are kept under it, so a change
    /// to any of them starts afresh.
    /// </summary>
    public static string Version { get; } = ComputeVersion();

    private const int Format = 1;

    private static string ComputeVersion()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        // The library too: a new TextMateSharp may tokenize the same grammar differently.
        hash.AppendData(Encoding.UTF8.GetBytes($"{Format}\n{Theme}\n{typeof(TextMateSharp.Registry.Registry).Assembly.GetName().Version}\n"));
        var assembly = typeof(CodeHighlighter).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("Grammars/", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            hash.AppendData(Encoding.UTF8.GetBytes(name));
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            hash.AppendData(copy.ToArray());
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset())[..16];
    }

    /// <summary>A block as plain text in the theme's colours, as a language that isn't listed is: no grammar needed.</summary>
    public static string Plain(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        var html = new StringBuilder();
        html.Append($"<pre class=\"astro-code aronia-code\" style=\"background-color:{Background};color:{Foreground}; overflow-x: auto;\" tabindex=\"0\" data-language=\"plaintext\"><code>");
        var lines = code.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0)
            {
                html.Append('\n');
            }
            html.Append("<span class=\"line\">");
            if (lines[i].Length > 0)
            {
                Token(html, lines[i], null, FontStyle.None);
            }
            html.Append("</span>");
        }
        html.Append("</code></pre>");
        return html.ToString();
    }

    /// <summary>A code block as Shiki writes it: a <c>&lt;pre&gt;</c> in the theme's colours, a span per line and per token.</summary>
    public string ToHtml(string code, string? language)
    {
        ArgumentNullException.ThrowIfNull(code);
        var lang = LanguageOf(language);
        if (_cache.TryGetValue((lang, code), out var html))
        {
            return html;
        }
        try
        {
            html = Render(code, lang);
        }
        catch (Exception exception) when (lang != "plaintext")
        {
            // A grammar that fails shows its code plain rather than failing the page.
            logger.LogWarning(exception, "Code in {Language} couldn't be highlighted; it is shown as plain text.", lang);
            html = Render(code, "plaintext");
        }
        if (_cache.Count > 4096)
        {
            // Drafts in a preview change with every keystroke; don't keep them all.
            _cache.Clear();
        }
        _cache[(lang, code)] = html;
        return html;
    }

    private string Render(string code, string lang)
    {
        if (lang == "plaintext")
        {
            return Plain(code);
        }
        var html = new StringBuilder();
        html.Append($"<pre class=\"astro-code aronia-code\" style=\"background-color:{Background};color:{Foreground}; overflow-x: auto;\" tabindex=\"0\" data-language=\"{lang}\"><code>");
        var lines = code.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        lock (_lock)
        {
            var grammar = lang == "plaintext" ? null : GrammarOf(Languages[lang]);
            IStateStack? state = null;
            for (var i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                {
                    html.Append('\n');
                }
                html.Append("<span class=\"line\">");
                var line = lines[i];
                if (grammar is null)
                {
                    if (line.Length > 0)
                    {
                        Token(html, line, null, FontStyle.None);
                    }
                }
                else
                {
                    var result = grammar.TokenizeLine2(line, state, TimeSpan.FromSeconds(1));
                    state = result.RuleStack;
                    Tokens(html, line, result.Tokens);
                }
                html.Append("</span>");
            }
        }
        html.Append("</code></pre>");
        return html.ToString();
    }

    /// <summary>A line's tokens (pairs of where each starts and what it is), with whitespace joined to the token after it as Shiki does.</summary>
    private void Tokens(StringBuilder html, string line, int[] tokens)
    {
        var pending = "";
        for (var t = 0; t < tokens.Length; t += 2)
        {
            var start = tokens[t];
            var end = t + 2 < tokens.Length ? tokens[t + 2] : line.Length;
            if (end <= start)
            {
                continue;
            }
            var text = line[start..end];
            if (string.IsNullOrWhiteSpace(text) && t + 2 < tokens.Length)
            {
                pending += text;
                continue;
            }
            var metadata = tokens[t + 1];
            var color = ColorOf(EncodedTokenAttributes.GetForeground(metadata));
            Token(html, pending + text, color, EncodedTokenAttributes.GetFontStyle(metadata));
            pending = "";
        }
    }

    /// <summary>A token; plain text (no grammar) is a bare span, as Shiki writes it.</summary>
    private static void Token(StringBuilder html, string text, string? color, FontStyle style)
    {
        if (color is null)
        {
            html.Append("<span>");
        }
        else
        {
            html.Append("<span style=\"color:").Append(color);
            if (style > FontStyle.None && style.HasFlag(FontStyle.Italic))
            {
                html.Append(";font-style:italic");
            }
            if (style > FontStyle.None && style.HasFlag(FontStyle.Bold))
            {
                html.Append(";font-weight:bold");
            }
            html.Append("\">");
        }
        foreach (var ch in text)
        {
            html.Append(ch switch
            {
                '&' => "&amp;",
                '<' => "&lt;",
                '>' => "&gt;",
                _ => ch.ToString(),
            });
        }
        html.Append("</span>");
    }

    private string ColorOf(int id) => (_theme ??= _registry.GetTheme()).GetColor(id) is { Length: > 0 } color ? color : Foreground;

    private IGrammar? GrammarOf(string scope)
    {
        if (!_grammars.TryGetValue(scope, out var grammar))
        {
            grammar = _grammars[scope] = _registry.LoadGrammar(scope);
        }
        return grammar;
    }

    /// <summary>The grammars embedded in the assembly, by scope, and the theme.</summary>
    private sealed class Grammars : IRegistryOptions
    {
        private static readonly Assembly Assembly = typeof(CodeHighlighter).Assembly;

        private readonly Dictionary<string, string> _resources = Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith("Grammars/", StringComparison.Ordinal))
            .ToDictionary(ScopeOf, name => name, StringComparer.Ordinal);

        public IRawTheme GetTheme(string scopeName) => GetDefaultTheme();

        public IRawTheme GetDefaultTheme()
        {
            using var reader = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes(Theme)));
            return ThemeReader.ReadThemeSync(reader);
        }

        public IRawGrammar? GetGrammar(string scopeName)
        {
            if (!_resources.TryGetValue(scopeName, out var name))
            {
                return null;
            }
            var grammar = JsonNode.Parse(Assembly.GetManifestResourceStream(name)!)!;
            AsVscodeTextmate(grammar);
            using var reader = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes(grammar.ToJsonString())));
            return GrammarReader.ReadGrammarSync(reader);
        }

        /// <summary>
        /// Reads two things in a grammar as vscode-textmate, which Shiki runs, does, where TextMateSharp fails on them: what a
        /// rule's captures hold besides rules is left out (the XML grammar's comment rule has a stray <c>"end"</c> and
        /// <c>"name"</c> among its captures), and a rule that begins without an end never ends (<c>\uFFFF</c>).
        /// </summary>
        private static void AsVscodeTextmate(JsonNode node)
        {
            if (node is JsonObject rule)
            {
                if (rule.ContainsKey("begin") && !rule.ContainsKey("end") && !rule.ContainsKey("while"))
                {
                    rule["end"] = "\uFFFF";
                }
                foreach (var (key, value) in rule.ToList())
                {
                    if (key is "captures" or "beginCaptures" or "endCaptures" or "whileCaptures" && value is JsonObject captures)
                    {
                        foreach (var stray in captures.Where(capture => capture.Value is not JsonObject).Select(capture => capture.Key).ToList())
                        {
                            captures.Remove(stray);
                        }
                    }
                    if (value is not null)
                    {
                        AsVscodeTextmate(value);
                    }
                }
            }
            else if (node is JsonArray items)
            {
                foreach (var item in items.OfType<JsonNode>())
                {
                    AsVscodeTextmate(item);
                }
            }
        }

        public ICollection<string>? GetInjections(string scopeName) => null;

        private static string ScopeOf(string resource)
        {
            using var stream = Assembly.GetManifestResourceStream(resource)!;
            using var json = System.Text.Json.JsonDocument.Parse(stream);
            return json.RootElement.GetProperty("scopeName").GetString()!;
        }
    }
}
