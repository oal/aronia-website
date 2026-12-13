using AroniaSite.Cms.Highlighting;
using Microsoft.Extensions.Logging.Abstractions;

namespace AroniaSite.Tests;

/// <summary>
/// The docs' code blocks: every grammar the site maps loads and colours its sample, rather than falling back to plain
/// text (some of Shiki's grammars need the load-time fixes in <see cref="CodeHighlighter"/>).
/// </summary>
public sealed class CodeHighlighterTests
{
    private static readonly CodeHighlighter Highlighter = new(NullLogger<CodeHighlighter>.Instance);

    [Theory]
    [InlineData("sh", "dotnet aronia dev --pg-port 55532 # comment")]
    [InlineData("powershell", "$env:ARONIA_AGENT = \"0\"")]
    [InlineData("csharp", "[Page(\"article\")] public sealed class Article { public string Title { get; set; } = \"\"; }")]
    [InlineData("ts", "const page: Page = await client.resolve(\"/\");")]
    [InlineData("tsx", "export const A = () => <div className=\"a\">{1}</div>;")]
    [InlineData("js", "import x from \"y\"; const n = 1;")]
    [InlineData("json", "{ \"seed\": \"seed/plan.yaml\", \"n\": 1 }")]
    [InlineData("yaml", "entries:\n  - type: page # the front page\n    slug: home")]
    [InlineData("astro", "---\nconst { page } = Astro.props;\n---\n<h1>{page.title}</h1>")]
    [InlineData("razor", "@inherits PageTemplate<BlogPost>\n\n<h1 @attributes=\"Edit(p => p.Heading)\">@Entry.Heading</h1>")]
    [InlineData("http", "GET /api/sites/main/resolve?path=/ HTTP/1.1\nAuthorization: Bearer aru_x")]
    [InlineData("graphql", "query { page(id: \"1\") { title } }")]
    [InlineData("html", "<a href=\"/docs\">Docs</a>")]
    [InlineData("css", ".a { color: #fff; }")]
    [InlineData("xml", "<Project Sdk=\"Microsoft.NET.Sdk\"><PackageReference Include=\"Aronia\" /></Project>")]
    [InlineData("sql", "select id from entries where site = 'main';")]
    [InlineData("diff", "- old\n+ new")]
    public void Highlights_each_language(string language, string code)
    {
        var html = Highlighter.ToHtml(code, language);

        Assert.StartsWith("<pre class=\"astro-code aronia-code\"", html);
        Assert.DoesNotContain("data-language=\"plaintext\"", html);
        Assert.Contains("<span style=\"color:#", html);
        Assert.Equal(code.Split('\n').Length, html.Split("<span class=\"line\">").Length - 1);
    }

    [Fact]
    public void Escapes_the_code_and_leaves_unknown_languages_plain()
    {
        var html = Highlighter.ToHtml("<b>&</b>", "brainfuck");

        Assert.Contains("data-language=\"plaintext\"", html);
        Assert.Contains("&lt;b&gt;&amp;&lt;/b&gt;", html);
        Assert.DoesNotContain("style=\"color:", html);
    }
}
