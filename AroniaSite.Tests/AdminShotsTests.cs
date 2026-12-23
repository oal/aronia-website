using AroniaSite.Cms.Docs;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;

namespace AroniaSite.Tests;

/// <summary>What the site reads from the Aronia.Admin.Demo package's shots.json.</summary>
public sealed class AdminShotsTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("admin-shots");

    [Fact]
    public void A_shot_at_several_widths_has_a_srcset_of_their_fingerprinted_files()
    {
        var shot = Find("""
            "sources": [{ "src": "shots/any-800w.webp", "width": 800 }, { "src": "shots/any.webp", "width": 2560 }],
            """);
        var assets = new ResourceAssetCollection([Asset("shots/any-800w.webp", "shots/any-800w.a1.webp"), Asset("shots/any.webp", "shots/any.b2.webp")]);

        Assert.Equal("admin-demo/shots/any.b2.webp", shot.Url(assets));
        Assert.Equal("admin-demo/shots/any-800w.a1.webp 800w, admin-demo/shots/any.b2.webp 2560w", shot.SrcSet(assets));
    }

    [Fact]
    public void A_shot_from_a_package_without_widths_is_the_full_picture_alone()
    {
        var shot = Find("");

        Assert.Empty(shot.Sources);
        Assert.Null(shot.SrcSet(ResourceAssetCollection.Empty));
    }

    [Fact]
    public void A_source_without_a_file_or_a_width_is_left_out()
    {
        var shot = Find("""
            "sources": [null, { "width": 800 }, { "src": "shots/any-1280w.webp" }, { "src": "shots/any.webp", "width": 2560 }],
            """);

        Assert.Equal([new AdminShotSource("shots/any.webp", 2560)], shot.Sources);
    }

    private AdminShotInfo Find(string sources)
    {
        var shots = _root.CreateSubdirectory("admin-demo/shots");
        File.WriteAllText(Path.Combine(shots.FullName, "shots.json"), $$"""
            { "version": 1, "shots": { "any": { "src": "shots/any.webp", "width": 1280, "height": 800, "alt": "Any", {{sources}} "pins": {} } } }
            """);
        using var files = new PhysicalFileProvider(_root.FullName);
        var shot = new AdminShots(new Environment(files), NullLogger<AdminShots>.Instance).Find("any");
        Assert.NotNull(shot);
        return shot;
    }

    private static ResourceAsset Asset(string label, string url) =>
        new(AdminShots.Root + url, [new ResourceAssetProperty("label", AdminShots.Root + label)]);

    public void Dispose() => _root.Delete(recursive: true);

    private sealed class Environment(IFileProvider files) : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = files;
        public string ApplicationName { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = files;
        public string ContentRootPath { get; set; } = "";
        public string EnvironmentName { get; set; } = "";
    }
}
