using System.Text.Json;

namespace AroniaSite.Cms.Docs;

/// <summary>
/// The admin screenshots the docs show (<see cref="Model.AdminShot"/>): what the Aronia.Admin.Demo package's
/// <c>admin-demo/shots/shots.json</c> lists, read once from the static web assets. Aronia captures them from the admin
/// demo at its own version, with each pin the box of an element found when the picture was taken. A package packed
/// without them (a local build without <c>-p:AdminDemoShots=true</c>) has none, and the docs link to the live demo instead.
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

    /// <summary>The live demo opened at a scene, relative to the site's root.</summary>
    public static string SceneUrl(string scene) => $"/{Root}index.html?scene={Uri.EscapeDataString(scene)}";

    private static IReadOnlyDictionary<string, AdminShotInfo> Load(IWebHostEnvironment environment, ILogger logger)
    {
        var file = environment.WebRootFileProvider.GetFileInfo(ManifestPath);
        if (!file.Exists)
        {
            logger.LogWarning("The admin demo has no screenshots ({Path}): the docs link to the live demo instead.", ManifestPath);
            return new Dictionary<string, AdminShotInfo>();
        }
        using var stream = file.CreateReadStream();
        var manifest = JsonSerializer.Deserialize<Manifest>(stream, Json);
        if (manifest is not { Version: 1, Shots: { } shots })
        {
            logger.LogWarning("The admin demo's {Path} isn't a version 1 manifest: the docs link to the live demo instead.", ManifestPath);
            return new Dictionary<string, AdminShotInfo>();
        }
        return shots;
    }

    private sealed record Manifest(int Version, Dictionary<string, AdminShotInfo>? Shots);
}

/// <summary>One screenshot: its file (relative to the demo), the scene it shows, its size in CSS pixels, its alt text and its pins.</summary>
public sealed record AdminShotInfo(string Src, string Scene, int Width, int Height, string Alt, IReadOnlyDictionary<string, AdminShotPin> Pins);

/// <summary>A pin: its element's box, as fractions of the picture's width and height.</summary>
public sealed record AdminShotPin(double X, double Y, double Width, double Height);
