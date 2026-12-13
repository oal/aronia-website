using System.Text.Json.Nodes;
using Aronia;
using Aronia.Content;
using Aronia.Razor;
using AroniaSite.Model;
using Microsoft.AspNetCore.Components;

namespace AroniaSite.Cms.Components.Sections;

/// <summary>
/// A section of a page (<see cref="ISection"/>): a component view that also knows where on the page it is, for its heading's
/// id and whether it opens the page, and can make an item of one of its lists editable on its own.
/// </summary>
public abstract class SectionView<T> : ComponentView<T> where T : ISection
{
    /// <summary>The page's sections, which <c>SitePageTemplate</c> cascades around its <see cref="ComponentList"/>.</summary>
    [CascadingParameter(Name = "Sections")]
    public Components<ISection>? Sections { get; set; }

    /// <summary>Where on the page this section is, from 0.</summary>
    protected int Index
    {
        get
        {
            for (var i = 0; i < (Sections?.Count ?? 0); i++)
            {
                if (Sections![i].Key == Key)
                {
                    return i;
                }
            }
            return 0;
        }
    }

    /// <summary>The id of the section's heading, which the section is labelled by.</summary>
    protected string HeadingId => $"s{Index}-h";

    /// <summary>
    /// The attributes that make one item of a list field (<c>items</c>, <c>groups</c>, <c>roles</c>) open that item in the admin's
    /// preview pane, by the item's key; null outside a preview.
    /// </summary>
    protected IReadOnlyDictionary<string, object>? EditItem(string field, int index)
    {
        if (Request.Preview is null || Page is not { } page || Key is null)
        {
            return null;
        }
        var section = (page.Page.Document["fields"]?["sections"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault(s => (string?)s["key"] == Key);
        var items = section?["fields"]?[field] as JsonArray;
        return index < items?.Count && (string?)items[index]?["key"] is { } itemKey
            ? new Dictionary<string, object>(StringComparer.Ordinal) { ["data-aronia"] = Stega.Address(page.Page.Id, page.Page.Locale, $"sections[k:{Key}].{field}[k:{itemKey}]") }
            : null;
    }
}
