using System.Text.Json.Nodes;
using Aronia.Razor;

namespace AroniaSite.Cms;

/// <summary>
/// Which stylesheets and scripts a page needs: the shared core plus only the parts its type or sections use.
/// The docs pages use the docs shell; the front page's sections use home.css and home.js; the role switcher uses
/// demos.css and the demo scripts. Everything else (including the berry) is loaded by site.js when it is needed.
/// </summary>
public static class PageAssets
{
    private static readonly string[] HomeStyleSections = ["adminTour", "recordDemo", "operations", "projectBuilder"];
    private static readonly string[] HomeScriptSections = ["adminTour", "recordDemo", "projectBuilder"];

    public static IReadOnlyList<string> Stylesheets(SiteRequest request)
    {
        var sheets = new List<string> { "styles/site.css" };
        if (IsDocs(request))
        {
            sheets.Add("styles/docs.css");
        }
        if (HasAnySection(request, HomeStyleSections))
        {
            sheets.Add("styles/home.css");
        }
        if (HasSection(request, "roleSwitcher"))
        {
            sheets.Add("styles/demos.css");
        }
        sheets.Add("styles/search.css");
        return sheets;
    }

    public static IReadOnlyList<string> Scripts(SiteRequest request)
    {
        var scripts = new List<string>();
        if (HasSection(request, "roleSwitcher"))
        {
            scripts.AddRange(["scripts/devdemo.js", "scripts/demos.js", "scripts/switcher.js"]);
        }
        scripts.Add("scripts/site.js");
        if (HasAnySection(request, HomeScriptSections))
        {
            scripts.Add("scripts/home.js");
        }
        if (UsesDocsContent(request))
        {
            scripts.Add("scripts/diagrams.js");
        }
        scripts.Add("scripts/search.js");
        return scripts;
    }

    private static bool IsDocs(SiteRequest request) =>
        request.Page?.Page.Type is "docPage" or "docsIndex" or "changelogPage" or "release"
        || request.HttpContext.Request.Path.StartsWithSegments("/search");

    private static bool UsesDocsContent(SiteRequest request) =>
        request.Page?.Page.Type is "docPage" or "docsIndex" or "release";

    private static bool HasSection(SiteRequest request, string type) =>
        SectionTypes(request).Contains(type);

    private static bool HasAnySection(SiteRequest request, params string[] types) =>
        SectionTypes(request).Any(types.Contains);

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
