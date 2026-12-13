using Aronia.Razor;

namespace AroniaSite.Cms.Templates;

/// <summary>The document's title.</summary>
public static class Titles
{
    /// <summary>A page's title as the browser tab shows it: the front page's alone, any other's followed by the site's name.</summary>
    public static string Of(SiteRequest request, string title)
    {
        ArgumentNullException.ThrowIfNull(request);
        return request.Page is { Breadcrumbs.Count: 0 } ? title : $"{title} · Aronia";
    }
}
