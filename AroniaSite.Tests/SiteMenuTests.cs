using AroniaSite.Cms.Layouts;

namespace AroniaSite.Tests;

/// <summary>The header's menu on narrow screens: which links it has, and which it marks as where the reader is.</summary>
public sealed class SiteMenuTests
{
    [Fact]
    public void The_menu_has_the_main_links_and_the_footers_others_once()
    {
        (string Label, string? Url)[] main = [("Docs", "/docs"), ("Blog", "/blog"), ("Unpublished", null)];
        (string Label, string? Url)[] footer = [("Documentation", "/docs"), ("Compare", "/docs/compare"), ("Gone", null)];

        Assert.Equal(["Docs", "Blog", "Compare"], SiteMenu.Links(main, footer, item => item.Url).Select(item => item.Label));
    }

    [Theory]
    [InlineData("/docs", "/docs")]
    [InlineData("/docs/topics/agents", "/docs")]
    [InlineData("/docs/compare", "/docs/compare")]
    [InlineData("/docs/compare/strapi", "/docs/compare")]
    [InlineData("/docs-index", null)]
    [InlineData("/", null)]
    public void The_closest_link_above_the_page_is_marked(string path, string? marked) =>
        Assert.Equal(marked, SiteMenu.Current(["/", "/docs", "/docs/compare", "https://github.com/oal/aronia"], path));
}
