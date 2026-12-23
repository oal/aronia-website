using AroniaSite.Cms.Performance;

namespace AroniaSite.Tests;

/// <summary>The measurements the performance page shows (scripts/import-performance.py).</summary>
public sealed class ReleaseResultsTests
{
    [Fact]
    public void Releases_are_in_order_and_the_latest_has_what_the_page_opens_with()
    {
        var numbers = ReleaseResults.All.Select(r => int.Parse(r.Name.Split('.')[^1], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(numbers.Order(), numbers);

        foreach (var (storage, _) in ReleaseResults.Storages)
        {
            var latest = ReleaseResults.Latest.On(storage);
            Assert.NotNull(latest);
            foreach (var action in new[]
            {
                "site: a page", "site: the front page", "api: search as you type", "api: search with snippets", "admin: a list", "editor: open", "editor: autosave",
                "editor: publish", "publish 50 pages", "image: first rendering", "seed, nothing changed", "start", "site: 1 000 pages, 16 at once",
            })
            {
                Assert.True(latest.Time(action) > 0, $"{action} on {storage}");
            }
            Assert.InRange(latest.Busiest.Sum(), latest.Started.Sum(), storage == "postgres" ? 1024 : 384);
        }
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
