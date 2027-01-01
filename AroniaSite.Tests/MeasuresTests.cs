using AroniaSite.Cms.Performance;
using AroniaSite.Model;

namespace AroniaSite.Tests;

/// <summary>The benchmarks of the performance page, and the numbers in its texts.</summary>
public sealed class MeasuresTests
{
    [Fact]
    public void Every_benchmark_of_the_model_is_measured_and_in_one_section()
    {
        Assert.Equal(Enum.GetValues<BenchmarkMeasure>().Order(), Measures.All.Select(m => m.Id).Order());

        // The cached article is only for texts.
        var shown = Enum.GetValues<BenchmarkView>().SelectMany(Measures.In).Select(m => m.Id).ToArray();
        Assert.Equal(shown.Distinct(), shown);
        Assert.Equal([BenchmarkMeasure.CachedArticle], Enum.GetValues<BenchmarkMeasure>().Except(shown));
    }

    [Fact]
    public void Placeholders_become_numbers_of_the_storage()
    {
        var nine = ReleaseResults.All.Single(r => r.Name == "preview.9");

        Assert.Equal($"{Time(nine.Postgres)} and {Time(ReleaseResults.Latest.Postgres)}", Measures.Fill("{openArticle:preview.9} and {openArticle}", "postgres"));
        Assert.Equal($"{Time(nine.Sqlite)} and {Time(ReleaseResults.Latest.Sqlite)}", Measures.Fill("{openArticle:preview.9} and {openArticle}", "sqlite"));

        static string Time(StorageResult? result) => ReleaseResults.Time(result!.Time("site: a page")!.Value).Replace(' ', '\u00a0');
    }

    [Theory]
    [InlineData("{nothing}")]
    [InlineData("{openArticle:preview.1}")]
    [InlineData("{openArticle:preview.9999}")]
    [InlineData("{3}")]
    public void A_placeholder_without_a_number_stays(string text) => Assert.Equal(text, Measures.Fill(text, "postgres"));
}
