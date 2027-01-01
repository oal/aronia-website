using System.Text.Json;

namespace AroniaSite.Cms.Docs;

/// <summary>
/// Sections that are on another page than they were: old links to them carry an anchor, which a redirect never sees, since a
/// browser doesn't send it. <c>Docs/moved-sections.json</c> (embedded) has, by the address of the page they were on, each old
/// anchor and where it leads now. The page carries its own (<c>MovedSectionsView</c>), and scripts/site.js follows them.
/// </summary>
public static class MovedSections
{
    private static readonly IReadOnlyDictionary<string, Dictionary<string, string>> ByPage = Load();

    /// <summary>The sections that were on the page at this path, as old anchor and new address.</summary>
    public static IReadOnlyDictionary<string, string> Of(string? path) =>
        path is not null && ByPage.TryGetValue(path, out var moved) ? moved : new Dictionary<string, string>();

    /// <summary>The pages sections have left.</summary>
    public static IEnumerable<string> Pages => ByPage.Keys;

    private static IReadOnlyDictionary<string, Dictionary<string, string>> Load()
    {
        using var stream = typeof(MovedSections).Assembly.GetManifestResourceStream("Docs/moved-sections.json")
            ?? throw new InvalidOperationException("The embedded Docs/moved-sections.json resource is missing.");
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream)
            ?? throw new InvalidOperationException("The embedded Docs/moved-sections.json resource is invalid.");
    }
}
