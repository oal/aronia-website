using AroniaSite.Cms.Performance;

namespace AroniaSite.Tests;

/// <summary>The front page's measured numbers.</summary>
public sealed class SpeedTextTests
{
    private static ReleaseResult Release(params (string Action, double Ms)[] times) =>
        new("0.1.0-preview.27", new StorageResult(times.ToDictionary(t => t.Action, t => t.Ms), [0, 0], [0, 0], [0, 0]), null);

    [Fact]
    public void Placeholders_become_the_releases_numbers()
    {
        var release = Release(("site: a page", 13.6), ("site: a page, cached", 0.7));

        Assert.Equal("preview.27: 14\u00a0ms, cached 0.7\u00a0ms", SpeedText.Fill("{release}: {time}, cached {cached}", release));
    }

    [Fact]
    public void A_time_the_release_lacks_stays_a_placeholder() =>
        Assert.Equal("14\u00a0ms, {cached}", SpeedText.Fill("{time}, {cached}", Release(("site: a page", 13.6))));

    [Fact]
    public void The_latest_release_has_both_times() =>
        Assert.DoesNotContain("{", SpeedText.Fill("{release} {time} {cached}", ReleaseResults.Latest), StringComparison.Ordinal);
}
