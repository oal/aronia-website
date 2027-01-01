namespace AroniaSite.Cms.Layouts;

/// <summary>The links of the header's menu on narrow screens (<c>MainLayout.razor</c>), where the header has no room for them.</summary>
internal static class SiteMenu
{
    /// <summary>
    /// The main menu's links, then the footer's that it doesn't have. A link that goes nowhere is left out, and two to the same
    /// place are one, under the first one's label.
    /// </summary>
    public static List<T> Links<T>(IEnumerable<T> main, IEnumerable<T> footer, Func<T, string?> urlOf) =>
        [.. main.Concat(footer).Where(item => urlOf(item) is not null).DistinctBy(urlOf)];

    /// <summary>
    /// The link to mark for the page at <paramref name="path"/>: the one to it, or else to the closest page above it, so a
    /// comparison marks Compare and not Docs. Null when there is none.
    /// </summary>
    public static string? Current(IEnumerable<string> urls, string path) => urls
        .Where(url => url.Length > 1 && (path == url || path.StartsWith(url + "/", StringComparison.Ordinal)))
        .MaxBy(url => url.Length);
}
