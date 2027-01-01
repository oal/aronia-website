using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AroniaSite.Model;

namespace AroniaSite.Cms.Performance;

/// <summary>How a benchmark's numbers are written. <c>frontend/scripts/performance.js</c> writes them the same way on the charts.</summary>
public enum MeasureUnit
{
    Time,
    Count,
    Megabytes,
}

/// <summary>A benchmark as the performance page shows it: its name, a line about it, and where its number is in a release's results.</summary>
public sealed record Measure(BenchmarkMeasure Id, string Name, string About, MeasureUnit Unit, Func<StorageResult, double?> Of)
{
    /// <summary>The name placeholders, notes and scripts use, such as "openArticle".</summary>
    public string Key { get; } = JsonNamingPolicy.CamelCase.ConvertName(Id.ToString());

    public double? On(ReleaseResult release, string storage) => release.On(storage) is { } result ? Of(result) : null;

    public string Show(double value) => Unit switch
    {
        MeasureUnit.Time => ReleaseResults.Time(value),
        MeasureUnit.Megabytes => string.Create(CultureInfo.InvariantCulture, $"{value:0} MB"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{value:0}"),
    };
}

/// <summary>The benchmarks of the performance page, by who waits for them.</summary>
public static partial class Measures
{
    private static readonly IReadOnlyDictionary<BenchmarkView, Measure[]> Views = new Dictionary<BenchmarkView, Measure[]>
    {
        [BenchmarkView.Visitors] =
        [
            Timed(BenchmarkMeasure.OpenArticle, "Open an article", "Full page, server-rendered, not cached", "site: a page"),
            new(BenchmarkMeasure.PagesPerSecond, "Pages per second", "16 readers at once, nothing cached", MeasureUnit.Count, r => 1_000_000 / r.Time("site: 1 000 pages, 16 at once")),
            Timed(BenchmarkMeasure.FirstPage, "First page after a start", "The first visitor after a deploy", "site: first page after a start"),
            Timed(BenchmarkMeasure.SearchSnippets, "Search with snippets", "Excerpts from long texts", "api: search with snippets"),
            Timed(BenchmarkMeasure.SearchAsYouType, "Search as you type", "Live suggestions", "api: search as you type"),
            Timed(BenchmarkMeasure.ResizePhoto, "Resize a 12 MP photo", "The first request for a new size", "image: first rendering"),
        ],
        [BenchmarkView.Editors] =
        [
            Timed(BenchmarkMeasure.PublishMany, "Publish 50 pages", "One changeset, all or nothing", "publish 50 pages"),
            Timed(BenchmarkMeasure.ContentList, "Open the content list", "50 entries", "admin: a list"),
            Timed(BenchmarkMeasure.OpenEditor, "Open an article to edit", "The entry and its edit lease", "editor: open"),
            Timed(BenchmarkMeasure.Autosave, "Autosave an edit", "One field", "editor: autosave"),
            Timed(BenchmarkMeasure.Publish, "Publish a page", "Live for the next visitor", "editor: publish"),
            Timed(BenchmarkMeasure.AdminSearch, "Search in the admin", "Titles and article text", "admin: search"),
        ],
        [BenchmarkView.Developers] =
        [
            Timed(BenchmarkMeasure.CheckPlan, "Check a content plan", "About 100 steps, nothing changed", "seed, nothing changed"),
            Timed(BenchmarkMeasure.FirstSeed, "First seed", "The same plan on an empty database", "seed, first"),
            Timed(BenchmarkMeasure.Export, "Export the site", "All content, with aronia export", "export"),
            Timed(BenchmarkMeasure.Start, "Start the host", "Until it is ready for traffic", "start"),
            Timed(BenchmarkMeasure.ResolvePage, "Resolve a page", "Query API, for a headless front end", "api: resolve a page"),
        ],
        // Before preview.4 there was no website to do the work of, so those releases' memory doesn't compare.
        [BenchmarkView.Server] = [new(BenchmarkMeasure.PeakMemory, "Peak memory", "CMS, admin and website in one process", MeasureUnit.Megabytes, r => r.Time("site: a page") is null ? null : r.Busiest[0])],
    };

    public static IReadOnlyList<Measure> All { get; } =
        [.. Views.Values.SelectMany(m => m), Timed(BenchmarkMeasure.CachedArticle, "Open a cached article", "From the page cache", "site: a page, cached")];

    public static IReadOnlyList<Measure> In(BenchmarkView view) => Views.TryGetValue(view, out var measures) ? measures : [];

    /// <summary>
    /// Replaces {openArticle} with the latest release's number and {openArticle:preview.9} with that release's. A number that wasn't
    /// measured stays a placeholder.
    /// </summary>
    public static string Fill(string text, string storage) => Placeholder().Replace(text, match =>
    {
        var measure = All.FirstOrDefault(m => m.Key == match.Groups["key"].Value);
        var release = match.Groups["release"] is { Success: true } name ? ReleaseResults.All.FirstOrDefault(r => r.Name == name.Value) : ReleaseResults.Latest;
        // With a no-break space, so that the number and its unit stay on one line.
        return measure is not null && release is not null && measure.On(release, storage) is { } value ? measure.Show(value).Replace(' ', '\u00a0') : match.Value;
    });

    [GeneratedRegex(@"\{(?<key>[a-zA-Z]+)(?::(?<release>[\w.-]+))?\}")]
    private static partial Regex Placeholder();

    private static Measure Timed(BenchmarkMeasure id, string name, string about, string action) => new(id, name, about, MeasureUnit.Time, r => r.Time(action));
}
