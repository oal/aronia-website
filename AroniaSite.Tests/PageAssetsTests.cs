using System.Reflection;
using Aronia;
using AroniaSite.Cms;
using AroniaSite.Model;

namespace AroniaSite.Tests;

/// <summary>The assets each page type and section asks for: only the parts it uses.</summary>
public sealed class PageAssetsTests
{
    [Fact]
    public void Every_section_type_has_a_place_in_the_asset_table()
    {
        var sectionTypes = typeof(SiteModel).Assembly.GetTypes()
            .Where(type => typeof(ISection).IsAssignableFrom(type) && type is { IsInterface: false, IsAbstract: false });

        foreach (var type in sectionTypes)
        {
            var key = type.GetCustomAttribute<ComponentAttribute>()?.Key;
            Assert.False(string.IsNullOrEmpty(key), $"{type.Name} has no [Component] key.");
            Assert.True(PageAssets.SectionAssetsByType.ContainsKey(key!), $"{type.Name} ({key}) needs an entry in PageAssets.SectionAssetsByType.");
        }
    }

    [Fact]
    public void Docs_pages_load_only_the_shared_and_docs_assets()
    {
        Assert.Equal(["styles/site.css", "styles/docs.css", "styles/search.css"], PageAssets.Stylesheets("docPage", []));
        Assert.Equal(PageAssets.Stylesheets("docPage", []), PageAssets.Stylesheets("docTag", []));
        Assert.Equal(PageAssets.Stylesheets("docPage", []), PageAssets.Stylesheets("docTagsPage", []));
        Assert.Equal(["scripts/site.js", "scripts/tables.js", "scripts/diagrams.js", "scripts/search.js", "scripts/peeks.js"], PageAssets.Scripts("docPage", []));
        Assert.Contains("scripts/tables.js", PageAssets.Scripts("docsIndex", []));
        Assert.Contains("scripts/peeks.js", PageAssets.Scripts("docsIndex", []));
    }

    [Fact]
    public void Home_sections_load_home_assets_and_not_the_docs_assets()
    {
        var sections = new[] { "adminTour", "recordDemo", "operations", "featureGroups", "projectBuilder" };

        Assert.Equal(["styles/site.css", "styles/home.css", "styles/search.css"], PageAssets.Stylesheets("page", sections));
        Assert.Equal(["scripts/site.js", "scripts/home.js", "scripts/search.js"], PageAssets.Scripts("page", sections));
    }

    [Fact]
    public void The_front_page_adds_its_videos()
    {
        var sections = new[] { "videoHero", "adminTour", "recordDemo", "operations", "speed", "featureHalves", "featureGroups", "projectBuilder" };

        Assert.Equal(["styles/site.css", "styles/home.css", "styles/front.css", "styles/search.css"], PageAssets.Stylesheets("page", sections));
        Assert.Equal(["scripts/site.js", "scripts/home.js", "scripts/front.js", "scripts/search.js"], PageAssets.Scripts("page", sections));
    }

    [Fact]
    public void The_performance_page_loads_its_own_assets()
    {
        Assert.Equal(["styles/site.css", "styles/performance.css", "styles/search.css"], PageAssets.Stylesheets("page", ["benchmarks", "steps"]));
        Assert.Equal(["scripts/site.js", "scripts/performance.js", "scripts/search.js"], PageAssets.Scripts("page", ["benchmarks", "steps"]));
    }

    [Fact]
    public void Role_switcher_loads_the_demo_assets_once()
    {
        Assert.Equal(["styles/site.css", "styles/demos.css", "styles/search.css"], PageAssets.Stylesheets("page", ["roleSwitcher", "hero"]));
        Assert.Equal(
            ["scripts/devdemo.js", "scripts/demos.js", "scripts/switcher.js", "scripts/site.js", "scripts/search.js"],
            PageAssets.Scripts("page", ["roleSwitcher", "hero"]));
    }

    [Fact]
    public void Release_notes_and_search_load_the_docs_shell_without_diagrams()
    {
        Assert.Equal(["styles/site.css", "styles/docs.css", "styles/releases.css", "styles/search.css"], PageAssets.Stylesheets("changelogPage", []));
        Assert.Equal(["styles/site.css", "styles/docs.css", "styles/releases.css", "styles/search.css"], PageAssets.Stylesheets("release", []));
        Assert.Equal(["scripts/site.js", "scripts/search.js"], PageAssets.Scripts("changelogPage", []));
        Assert.Equal(["styles/site.css", "styles/docs.css", "styles/search.css"], PageAssets.Stylesheets(null, [], isSearch: true));
        Assert.Equal(["scripts/site.js", "scripts/search.js"], PageAssets.Scripts(null, [], isSearch: true));
    }

    [Fact]
    public void Release_loads_diagrams_but_a_plain_page_only_gets_the_core()
    {
        Assert.Contains("scripts/tables.js", PageAssets.Scripts("release", []));
        Assert.Contains("scripts/diagrams.js", PageAssets.Scripts("release", []));
        Assert.Contains("scripts/peeks.js", PageAssets.Scripts("release", []));
        Assert.Equal(["styles/site.css", "styles/search.css"], PageAssets.Stylesheets(null, []));
        Assert.Equal(["scripts/site.js", "scripts/search.js"], PageAssets.Scripts(null, []));
    }

    [Fact]
    public void Blog_pages_load_blog_and_docs_styles_and_posts_load_diagrams()
    {
        Assert.Equal(["styles/site.css", "styles/docs.css", "styles/blog.css", "styles/search.css"], PageAssets.Stylesheets("blogIndex", []));
        Assert.Equal(["scripts/site.js", "scripts/search.js"], PageAssets.Scripts("blogIndex", []));
        Assert.Equal(["styles/site.css", "styles/docs.css", "styles/blog.css", "styles/search.css"], PageAssets.Stylesheets("blogPost", []));
        Assert.Equal(["scripts/site.js", "scripts/tables.js", "scripts/diagrams.js", "scripts/search.js", "scripts/peeks.js"], PageAssets.Scripts("blogPost", []));
    }
}
