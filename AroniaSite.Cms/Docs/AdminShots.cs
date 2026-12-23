using System.Text.Json;
using Microsoft.AspNetCore.Components;

namespace AroniaSite.Cms.Docs;

/// <summary>
/// The admin screenshots the docs show (<see cref="Model.AdminShot"/>): what the Aronia.Admin.Demo package's
/// <c>admin-demo/shots/shots.json</c> lists, read once from the static web assets. Aronia captures them from the admin
/// demo at its own version, with each pin the box of an element found when the picture was taken. A package packed
/// without them (a local build without <c>-p:AdminDemoShots=true</c>) has none, and the docs show their text alone.
/// </summary>
public sealed class AdminShots(IWebHostEnvironment environment, ILogger<AdminShots> logger)
{
    /// <summary>Where the demo is served: the package's static web asset base path.</summary>
    public const string Root = "admin-demo/";

    private const string ManifestPath = Root + "shots/shots.json";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Lazy<IReadOnlyDictionary<string, AdminShotInfo>> _shots = new(() => Load(environment, logger));

    /// <summary>The screenshot by its name in the package, or null when the package has none by that name.</summary>
    public AdminShotInfo? Find(string name) => _shots.Value.GetValueOrDefault(name);

    private static IReadOnlyDictionary<string, AdminShotInfo> Load(IWebHostEnvironment environment, ILogger logger)
    {
        var file = environment.WebRootFileProvider.GetFileInfo(ManifestPath);
        if (!file.Exists)
        {
            logger.LogWarning("The admin demo has no screenshots ({Path}): the docs show their text alone.", ManifestPath);
            return new Dictionary<string, AdminShotInfo>();
        }
        Manifest? manifest;
        try
        {
            using var stream = file.CreateReadStream();
            manifest = JsonSerializer.Deserialize<Manifest>(stream, Json);
        }
        catch (Exception e) when (e is JsonException or IOException)
        {
            logger.LogWarning(e, "The admin demo's {Path} can't be read: the docs show their text alone.", ManifestPath);
            return new Dictionary<string, AdminShotInfo>();
        }
        if (manifest is not { Version: 1, Shots: { } shots })
        {
            logger.LogWarning("The admin demo's {Path} isn't a version 1 manifest: the docs show their text alone.", ManifestPath);
            return new Dictionary<string, AdminShotInfo>();
        }
        // JSON can leave out what the records say is there: a shot without a file or a size is left out, and one
        // without alt text or pins gets none rather than null.
        return shots
            .Where(shot => shot.Value is { Src.Length: > 0, Width: > 0, Height: > 0 })
            .ToDictionary(shot => shot.Key, shot => shot.Value with
            {
                Alt = shot.Value.Alt ?? "",
                Pins = shot.Value.Pins ?? new Dictionary<string, AdminShotPin>(),
                Sources = [.. (shot.Value.Sources ?? []).Where(source => source is { Src.Length: > 0, Width: > 0 })],
            });
    }

    private sealed record Manifest(int Version, Dictionary<string, AdminShotInfo>? Shots);
}

/// <summary>
/// One screenshot: its file (relative to the demo), its size in CSS pixels, its alt text, its pins, and the files of it at
/// each width, the full one included (none from a package older than they are).
/// </summary>
public sealed record AdminShotInfo(string Src, int Width, int Height, string Alt, IReadOnlyDictionary<string, AdminShotPin> Pins, IReadOnlyList<AdminShotSource> Sources)
{
    /// <summary>The full picture's fingerprinted URL, which browsers and Cloudflare keep for a year.</summary>
    public string Url(ResourceAssetCollection assets) => assets[AdminShots.Root + Src];

    /// <summary>The <c>srcset</c> of every width the package has, or null when it has only the full picture.</summary>
    public string? SrcSet(ResourceAssetCollection assets) => Sources.Count == 0
        ? null
        : string.Join(", ", Sources.Select(source => FormattableString.Invariant($"{assets[AdminShots.Root + source.Src]} {source.Width}w")));
}

/// <summary>A screenshot's file at one width, in pixels of the file.</summary>
public sealed record AdminShotSource(string Src, int Width);

/// <summary>A pin: its element's box, as fractions of the picture's width and height.</summary>
public sealed record AdminShotPin(double X, double Y, double Width, double Height);
