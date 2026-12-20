using AroniaSite.Cms.Components.Docs;
using AroniaSite.Cms.Highlighting;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace AroniaSite.Tests;

/// <summary>What a fenced code block is on the page: a diagram for scripts/diagrams.js to draw, or highlighted code.</summary>
public sealed class CodeBlockViewTests
{
    [Fact]
    public async Task A_mermaid_block_is_a_diagram_with_its_source_as_text()
    {
        var html = await RenderAsync("flowchart TD\n    a[One<br/>two] --> b", "mermaid");

        Assert.Contains("<figure class=\"diagram\" data-diagram", html);
        Assert.Contains("data-mermaid=\"scripts/mermaid/mermaid.tiny.js\"", html);
        Assert.DoesNotContain("<br/>", html);
        Assert.DoesNotContain("code-block", html);
    }

    [Fact]
    public async Task Another_block_is_code()
    {
        var html = await RenderAsync("dotnet aronia dev", "sh");

        Assert.Contains("class=\"code-block\"", html);
        Assert.DoesNotContain("data-diagram", html);
        Assert.DoesNotContain("code-copy", html);
    }

    [Fact]
    public async Task A_copy_button_starts_hidden_so_showing_it_moves_nothing()
    {
        var html = await RenderAsync("dotnet aronia dev", "sh", copy: true);

        Assert.Contains("<button type=\"button\" class=\"code-copy\" hidden>Copy</button>", html);
        Assert.Contains("class=\"code-lang\"", html);
    }

    private static async Task<string> RenderAsync(string code, string language, bool copy = false)
    {
        var options = new HighlightOptions { Directory = Path.Combine(Path.GetTempPath(), $"aronia-site-highlight-{Guid.NewGuid():N}") };
        await using var services = new ServiceCollection().AddSingleton(new HighlightedCode(options, NullLogger<HighlightedCode>.Instance)).BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { ["Code"] = code, ["Language"] = language, ["Copy"] = copy });
            return (await renderer.RenderComponentAsync<CodeBlockView>(parameters)).ToHtmlString();
        });
    }
}
