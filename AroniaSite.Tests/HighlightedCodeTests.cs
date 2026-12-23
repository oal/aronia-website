using System.Net;
using System.Text.Json.Nodes;
using Aronia;
using Aronia.Content;
using Aronia.Operations.Entries;
using Aronia.Razor;
using Aronia.Testing;
using AroniaSite.Cms;
using AroniaSite.Cms.Docs;
using AroniaSite.Cms.Highlighting;
using AroniaSite.Model;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace AroniaSite.Tests;

/// <summary>
/// Code blocks are highlighted by a child process of the host and read from what it wrote; until then they are plain text on a
/// page no shared cache keeps.
/// </summary>
public sealed class HighlightedCodeTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"aronia-site-highlight-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // The host's own assembly, run as the worker runs it in production: dotnet AroniaSite.Cms.dll highlight <batch> <folder>.
    private HighlightOptions Options(params string[] command) => new()
    {
        Directory = _directory,
        Command = command.Length > 0 ? command : ["dotnet", typeof(HighlightBatch).Assembly.Location],
    };

    private static (HighlightedCode Code, HighlightWorker Worker, Func<HttpResponse> Page) Start(HighlightOptions options)
    {
        var worker = new HighlightWorker(options, NullLogger<HighlightWorker>.Instance);
        var http = new HttpContextAccessor();
        var code = new HighlightedCode(options, NullLogger<HighlightedCode>.Instance, worker, http);
        return (code, worker, () => (http.HttpContext = new DefaultHttpContext()).Response);
    }

    [Fact]
    public async Task A_block_is_plain_on_an_uncached_page_until_the_child_process_has_highlighted_it()
    {
        var (code, worker, page) = Start(Options());

        var first = page();
        var plain = code.ToHtml("var page = await site.ResolveAsync(\"/\");", "csharp");
        Assert.Contains("data-language=\"plaintext\"", plain);
        Assert.Equal("no-store", first.Headers.CacheControl.ToString());

        await worker.RunQueuedAsync(Ct);

        var second = page();
        var highlighted = code.ToHtml("var page = await site.ResolveAsync(\"/\");", "csharp");
        Assert.Contains("data-language=\"csharp\"", highlighted);
        Assert.Contains("<span style=\"color:#", highlighted);
        Assert.Empty(second.Headers.CacheControl.ToString());

        // A restarted host reads what was written, and asks for nothing.
        var (again, _, next) = Start(Options());
        var third = next();
        Assert.Equal(highlighted, again.ToHtml("var page = await site.ResolveAsync(\"/\");", "csharp"));
        Assert.Empty(third.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task A_rendered_page_with_a_block_not_highlighted_yet_is_never_kept_by_a_shared_cache()
    {
        // The whole path a shared cache sees: Aronia.Razor's page, which keeps a template's no-store, then the same page highlighted.
        var options = Options();
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms =>
        {
            cms.AddSite<MainSite>().AddRazorSite<App>();
            cms.Services.AddHttpContextAccessor();
            cms.Services.AddSingleton(options);
            cms.Services.AddSingleton<HighlightWorker>();
            cms.Services.AddSingleton<HighlightedCode>();
            cms.Services.AddSingleton<AdminShots>();
        }, configuration: new Dictionary<string, string?> { ["Aronia:Sites:main:Origin"] = "https://www.example.com" });
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var guide = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(docs.Entry.Id),
            Target = "shared",
            Fields = new JsonObject { ["slug"] = "code", ["heading"] = "Code", ["body"] = new JsonObject { ["$markdown"] = "```csharp\nvar page = 1;\n```\n" } },
        });
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, guide.Entry.Id })
        {
            await host.PublishAsync(id);
        }

        async Task<(string Html, string? CacheControl)> GetAsync()
        {
            using var client = new HttpClient(host.CreateHandler());
            using var response = await client.GetAsync(new Uri("https://www.example.com/docs/code"), Ct);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadAsStringAsync(Ct), response.Headers.CacheControl?.ToString());
        }

        var (plain, before) = await GetAsync();
        Assert.Contains("var page = 1;", plain);
        Assert.DoesNotContain("data-language=\"csharp\"", plain);
        Assert.Equal("no-store", before);

        await host.Services.GetRequiredService<HighlightWorker>().RunQueuedAsync(Ct);
        var (highlighted, after) = await GetAsync();
        Assert.Contains("data-language=\"csharp\"", highlighted);
        Assert.Contains("s-maxage", after);
        Assert.DoesNotContain("no-store", after);
    }

    [Fact]
    public async Task A_block_a_run_couldnt_write_is_plain_and_may_be_cached()
    {
        // A run that fails (here: no such program) leaves its blocks plain until the host restarts, and the page cacheable as
        // it would be for a language the site doesn't list, rather than never cached.
        var (code, worker, page) = Start(Options(Path.Combine(_directory, "missing")));
        page();
        code.ToHtml("echo hi", "sh");
        await worker.RunQueuedAsync(Ct);

        var after = page();
        Assert.Contains("data-language=\"plaintext\"", code.ToHtml("echo hi", "sh"));
        Assert.Empty(after.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task A_folder_that_cant_be_written_leaves_blocks_plain_without_stopping_the_worker()
    {
        // A file where the folder should be: every write fails, and the run must say so instead of throwing out of the loop.
        Directory.CreateDirectory(_directory);
        var blocked = Path.Combine(_directory, "file");
        await File.WriteAllTextAsync(blocked, "", Ct);
        var options = Options();
        options.Directory = blocked;
        var (code, worker, page) = Start(options);
        page();
        code.ToHtml("echo hi", "sh");
        await worker.RunQueuedAsync(Ct);

        var after = page();
        Assert.Contains("data-language=\"plaintext\"", code.ToHtml("echo hi", "sh"));
        Assert.Empty(after.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task Starting_removes_other_versions_and_what_killed_runs_left()
    {
        var options = Options();
        var old = Path.Combine(_directory, "0000000000000000");
        var batch = Path.Combine(options.Folder, "batch-1.json");
        var part = Path.Combine(options.Folder, "ab", "ab12.html.7.part");
        var kept = Path.Combine(options.Folder, "ab", "ab12.html");
        Directory.CreateDirectory(old);
        Directory.CreateDirectory(Path.GetDirectoryName(part)!);
        foreach (var file in new[] { batch, part, kept })
        {
            await File.WriteAllTextAsync(file, "", Ct);
        }

        using var worker = new HighlightWorker(options, NullLogger<HighlightWorker>.Instance);
        await worker.StartAsync(Ct);
        for (var i = 0; i < 100 && (Directory.Exists(old) || File.Exists(batch) || File.Exists(part)); i++)
        {
            await Task.Delay(20, Ct);
        }
        await worker.StopAsync(Ct);

        Assert.False(Directory.Exists(old));
        Assert.False(File.Exists(batch));
        Assert.False(File.Exists(part));
        Assert.True(File.Exists(kept));
    }

    [Fact]
    public void Unknown_languages_and_switching_it_off_show_plain_text_without_asking_for_a_run()
    {
        var (code, _, page) = Start(Options());
        var response = page();
        Assert.Contains("data-language=\"plaintext\"", code.ToHtml("<b>&</b>", "brainfuck"));
        Assert.Contains("&lt;b&gt;&amp;&lt;/b&gt;", code.ToHtml("<b>&</b>", "brainfuck"));
        Assert.Empty(response.Headers.CacheControl.ToString());

        var off = Options();
        off.Enabled = false;
        var (plain, _, offPage) = Start(off);
        var offResponse = offPage();
        Assert.Contains("data-language=\"plaintext\"", plain.ToHtml("echo hi", "sh"));
        Assert.Empty(offResponse.Headers.CacheControl.ToString());
    }

    [Fact]
    public void Plain_text_is_what_the_highlighter_writes_for_a_language_it_doesnt_know()
    {
        var engine = new CodeHighlighter(NullLogger<CodeHighlighter>.Instance);
        Assert.Equal(engine.ToHtml("a < b\n\n  c", "brainfuck"), CodeHighlighter.Plain("a < b\n\n  c"));
    }
}
