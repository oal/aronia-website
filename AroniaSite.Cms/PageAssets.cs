using System.Text.Json.Nodes;
using Aronia.Razor;

namespace AroniaSite.Cms;

/// <summary>
/// Which stylesheets and scripts a page needs: the shared core plus only the parts its type or sections use.
/// The docs pages use the docs shell, and the release notes releases.css with it; the front page's sections use home.css and home.js, and its videos front.css and front.js; the role switcher uses
/// demos.css and the demo scripts. Everything else (including the berry) is loaded by site.js when it is needed.
/// </summary>
public static class PageAssets
{
    /// <summary>The assets a section type adds to the page. Every section type in <c>SiteModel</c> has an entry here.</summary>
    internal static readonly IReadOnlyDictionary<string, SectionAssets> SectionAssetsByType =
        new Dictionary<string, SectionAssets>(StringComparer.Ordinal)
        {
            ["hero"] = new([], []),
            ["videoHero"] = new(["styles/home.css", "styles/front.css"], ["scripts/front.js"]),
            ["speed"] = new(["styles/home.css"], []),
            ["roleSwitcher"] = new(["styles/demos.css"], ["scripts/devdemo.js", "scripts/demos.js", "scripts/switcher.js"]),
            ["steps"] = new([], []),
            ["figures"] = new([], []),
            ["featureHalves"] = new(["styles/home.css"], []),
            ["featureGroups"] = new(["styles/home.css"], []),
            ["getStarted"] = new([], []),
            ["adminTour"] = new(["styles/home.css"], ["scripts/home.js"]),
            ["recordDemo"] = new(["styles/home.css"], ["scripts/home.js"]),
            ["operations"] = new(["styles/home.css"], []),
            ["benchmarks"] = new(["styles/performance.css"], ["scripts/performance.js"]),
            ["projectBuilder"] = new(["styles/home.css"], ["scripts/home.js"]),
        };

    public static IReadOnlyList<string> Stylesheets(SiteRequest request) =>
        Stylesheets(request.Page?.Page.Type, SectionTypes(request), request.HttpContext.Request.Path.StartsWithSegments("/search"));

    public static IReadOnlyList<string> Scripts(SiteRequest request) =>
        Scripts(request.Page?.Page.Type, SectionTypes(request), request.HttpContext.Request.Path.StartsWithSegments("/search"));

    internal static IReadOnlyList<string> Stylesheets(string? pageType, IEnumerable<string> sections, bool isSearch = false)
    {
        var assets = AssetsFor(sections);
        var sheets = new List<string> { "styles/site.css" };
        if (IsDocs(pageType, isSearch))
        {
            sheets.Add("styles/docs.css");
        }
        if (pageType is "changelogPage" or "release")
        {
            sheets.Add("styles/releases.css");
        }
        if (IsBlog(pageType))
        {
            sheets.Add("styles/blog.css");
        }
        if (assets.Stylesheets.Contains("styles/home.css"))
        {
            sheets.Add("styles/home.css");
        }
        if (assets.Stylesheets.Contains("styles/front.css"))
        {
            sheets.Add("styles/front.css");
        }
        if (assets.Stylesheets.Contains("styles/demos.css"))
        {
            sheets.Add("styles/demos.css");
        }
        if (assets.Stylesheets.Contains("styles/performance.css"))
        {
            sheets.Add("styles/performance.css");
        }
        sheets.Add("styles/search.css");
        return sheets;
    }

    internal static IReadOnlyList<string> Scripts(string? pageType, IEnumerable<string> sections, bool isSearch = false)
    {
        var assets = AssetsFor(sections);
        var scripts = new List<string>();
        foreach (var script in new[] { "scripts/devdemo.js", "scripts/demos.js", "scripts/switcher.js" })
        {
            if (assets.Scripts.Contains(script))
            {
                scripts.Add(script);
            }
        }
        scripts.Add("scripts/site.js");
        if (assets.Scripts.Contains("scripts/home.js"))
        {
            scripts.Add("scripts/home.js");
        }
        if (assets.Scripts.Contains("scripts/front.js"))
        {
            scripts.Add("scripts/front.js");
        }
        if (assets.Scripts.Contains("scripts/performance.js"))
        {
            scripts.Add("scripts/performance.js");
        }
        if (UsesDocsContent(pageType))
        {
            scripts.Add("scripts/tables.js");
            scripts.Add("scripts/diagrams.js");
        }
        scripts.Add("scripts/search.js");
        if (UsesDocsContent(pageType))
        {
            scripts.Add("scripts/peeks.js");
        }
        return scripts;
    }

    internal sealed record SectionAssets(IReadOnlyList<string> Stylesheets, IReadOnlyList<string> Scripts);

    private sealed record AssetSet(HashSet<string> Stylesheets, HashSet<string> Scripts);

    private static AssetSet AssetsFor(IEnumerable<string> sections)
    {
        var styles = new HashSet<string>(StringComparer.Ordinal);
        var scripts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var section in sections)
        {
            if (SectionAssetsByType.TryGetValue(section, out var assets))
            {
                styles.UnionWith(assets.Stylesheets);
                scripts.UnionWith(assets.Scripts);
            }
        }
        return new(styles, scripts);
    }

    private static bool IsDocs(string? pageType, bool isSearch) =>
        pageType is "docPage" or "docTagsPage" or "docTag" or "docsIndex" or "comparisonsIndex" or "comparisonPage" or "changelogPage" or "release" or "blogIndex" or "blogPost" || isSearch;

    private static bool IsBlog(string? pageType) =>
        pageType is "blogIndex" or "blogPost";

    private static bool UsesDocsContent(string? pageType) =>
        pageType is "docPage" or "docTagsPage" or "docTag" or "docsIndex" or "comparisonsIndex" or "comparisonPage" or "release" or "blogPost";

    private static IEnumerable<string> SectionTypes(SiteRequest request)
    {
        if (request.Page?.Page.Document["fields"]?["sections"] is not JsonArray sections)
        {
            return [];
        }
        return sections.OfType<JsonObject>()
            .Select(section => (string?)section["type"])
            .Where(type => !string.IsNullOrEmpty(type))!;
    }
}
