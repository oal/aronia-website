using System.Globalization;
using AroniaSite.Model;

namespace AroniaSite.Cms.Performance;

/// <summary>A benchmark's number in a release and in the one before it.</summary>
public sealed record MeasureChange(Measure Measure, ReleaseResult Before, ReleaseResult Now, double From, double To)
{
    /// <summary>The change as the release's page writes it, such as "12% less".</summary>
    public string Percent => string.Create(CultureInfo.InvariantCulture, $"{Math.Abs(To / From - 1) * 100:0}% {(To < From ? "less" : "more")}");

    private static readonly BenchmarkMeasure[] Compared =
    [
        BenchmarkMeasure.OpenArticle, BenchmarkMeasure.PagesPerSecond, BenchmarkMeasure.SearchSnippets, BenchmarkMeasure.OpenEditor, BenchmarkMeasure.Autosave,
        BenchmarkMeasure.Publish, BenchmarkMeasure.PublishMany, BenchmarkMeasure.ContentList, BenchmarkMeasure.CheckPlan, BenchmarkMeasure.Export, BenchmarkMeasure.Start, BenchmarkMeasure.PeakMemory,
    ];

    /// <summary>
    /// What a release changed, with PostgreSQL. Runs of the same release differ by a few percent, so a time counts from 6% and the
    /// memory from 8%, and only when the two numbers are written differently.
    /// </summary>
    public static IReadOnlyList<MeasureChange> In(string version)
    {
        var at = ReleaseResults.All.ToList().FindIndex(release => release.Version == version);
        if (at < 1)
        {
            return [];
        }
        var (before, now) = (ReleaseResults.All[at - 1], ReleaseResults.All[at]);
        return [.. Compared.Select(id => Measures.All.Single(measure => measure.Id == id))
            .Select(measure => (Measure: measure, From: measure.On(before, "postgres"), To: measure.On(now, "postgres")))
            .Where(both => both is { From: > 0, To: > 0 })
            .Select(both => new MeasureChange(both.Measure, before, now, both.From!.Value, both.To!.Value))
            .Where(change => Math.Abs(change.To / change.From - 1) >= (change.Measure.Unit == MeasureUnit.Megabytes ? .08 : .06) && change.Measure.Show(change.From) != change.Measure.Show(change.To))];
    }
}
