using AroniaSite.Cms.Docs;
using AroniaSite.Cms.Performance;

namespace AroniaSite.Tests;

/// <summary>The measurements the performance page shows (scripts/import-performance.py).</summary>
public sealed class ReleaseResultsTests
{
    [Fact]
    public void Releases_are_in_order_and_the_latest_has_what_the_page_opens_with()
    {
        var versions = ReleaseResults.All.Select(r => r.Version).ToArray();
        Assert.Equal(versions.Order(VersionComparer.Instance), versions);

        foreach (var (storage, _) in ReleaseResults.Storages)
        {
            var latest = ReleaseResults.Latest.On(storage);
            Assert.NotNull(latest);
            foreach (var measure in Measures.All)
            {
                Assert.True(measure.On(ReleaseResults.Latest, storage) > 0, $"{measure.Name} on {storage}");
            }
            Assert.InRange(latest.Busiest.Sum(), latest.Started.Sum(), storage == "postgres" ? 1024 : 384);
        }
    }

    /// <summary>A CDN would keep a page until its content changes, so new numbers need the page's text to change with them.</summary>
    [Fact]
    public void The_seed_names_the_latest_release_measured()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "seed", "plan.yaml")))
        {
            folder = folder.Parent;
        }
        Assert.NotNull(folder);
        Assert.Contains($"numbers from the first preview to {ReleaseResults.Latest.Version},", File.ReadAllText(Path.Combine(folder.FullName, "seed", "plan.yaml")), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(4.24, "4.2 ms")]
    [InlineData(9.96, "10 ms")]
    [InlineData(43.66, "44 ms")]
    [InlineData(999.6, "1.0 s")]
    [InlineData(1367.4, "1.4 s")]
    [InlineData(11800, "12 s")]
    public void Times_are_short(double ms, string shown) => Assert.Equal(shown, ReleaseResults.Time(ms));
}
