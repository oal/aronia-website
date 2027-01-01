namespace AroniaSite.Cms.Performance;

/// <summary>Puts a release's measured times into the front page's speed section.</summary>
public static class SpeedText
{
    /// <summary>
    /// Replaces {release}, {time} (opening an article, with PostgreSQL) and {cached} (the same from the page cache). A time
    /// the release doesn't have stays a placeholder.
    /// </summary>
    public static string Fill(string text, ReleaseResult release) => text
        .Replace("{release}", release.Name, StringComparison.Ordinal)
        .Replace("{time}", Time(release, "site: a page") ?? "{time}", StringComparison.Ordinal)
        .Replace("{cached}", Time(release, "site: a page, cached") ?? "{cached}", StringComparison.Ordinal);

    /// <summary>With a no-break space, so that the number and its unit stay on one line.</summary>
    private static string? Time(ReleaseResult release, string action) =>
        release.Postgres?.Time(action) is { } ms ? ReleaseResults.Time(ms).Replace(' ', '\u00a0') : null;
}
