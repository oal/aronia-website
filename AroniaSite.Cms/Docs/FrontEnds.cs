using AroniaSite.Model;

namespace AroniaSite.Cms.Docs;

/// <summary>
/// The front ends a reader can follow the docs in, for front-end variants (<see cref="Variant"/>): their keys (as the
/// template's <c>--frontend</c> option, a page's <c>?frontend=</c> and the reader's choice in the browser name them) and
/// their names, in the order the tabs show them.
/// </summary>
public static class FrontEnds
{
    /// <summary>The key of the front end a reader who hasn't picked one sees: the template's default.</summary>
    public const string Default = "tanstack";

    /// <summary>The one they see on the docs' front page instead: the quickstart's shortest way, which needs only the .NET SDK.</summary>
    public const string Quickstart = "razor";

    /// <summary>Every front end a reader can pick, by key, in order.</summary>
    public static IReadOnlyList<(string Key, string Name)> All { get; } = [("tanstack", "TanStack Start"), ("astro", "Astro"), ("razor", "Razor")];

    /// <summary>The keys of the front ends a variant is for.</summary>
    public static IReadOnlyList<string> KeysOf(FrontEnd frontEnd) => frontEnd switch
    {
        FrontEnd.Astro => ["astro"],
        FrontEnd.Razor => ["razor"],
        FrontEnd.Headless => ["tanstack", "astro"],
        _ => ["tanstack"],
    };

    /// <summary>The keys of the front ends a variant is for, by the value its stored fields hold (<c>"headless"</c>).</summary>
    public static IReadOnlyList<string> KeysOf(string? value) =>
        Enum.TryParse<FrontEnd>(value, ignoreCase: true, out var frontEnd) ? KeysOf(frontEnd) : KeysOf(FrontEnd.Tanstack);

    /// <summary>What a variant's label says: "Razor", "TanStack Start and Astro".</summary>
    public static string NameOf(IReadOnlyList<string> keys) =>
        string.Join(" and ", All.Where(frontEnd => keys.Contains(frontEnd.Key)).Select(frontEnd => frontEnd.Name));

    /// <summary>A front end's key, or null when it isn't one: what a page's <c>?frontend=</c> may say.</summary>
    public static string? Parse(string? key) =>
        All.Select(frontEnd => frontEnd.Key).FirstOrDefault(known => string.Equals(known, key?.Trim(), StringComparison.OrdinalIgnoreCase));
}
