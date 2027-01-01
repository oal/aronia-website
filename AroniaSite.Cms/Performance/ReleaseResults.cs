using System.Globalization;
using System.Text.Json;

namespace AroniaSite.Cms.Performance;

/// <summary>What one release took on the machine every release is measured on; null where the release didn't have the storage.</summary>
public sealed record ReleaseResult(string Version, StorageResult? Postgres, StorageResult? Sqlite)
{
    /// <summary>The version as the page shows it, such as "preview.16".</summary>
    public string Name => Version.StartsWith("0.1.0-", StringComparison.Ordinal) ? Version["0.1.0-".Length..] : Version;

    public StorageResult? On(string storage) => storage == "postgres" ? Postgres : Sqlite;
}

/// <summary>One storage's results: the middle time of each action in ms, and the memory of Aronia and Postgres in MB.</summary>
public sealed record StorageResult(IReadOnlyDictionary<string, double> Times, int[] Started, int[] Busiest, int[] After)
{
    public double? Time(string action) => Times.TryGetValue(action, out var time) ? time : null;
}

/// <summary>
/// The releases' measurements from the Aronia repository, which <c>scripts/import-performance.py</c> copies into
/// <c>releases.json</c> (embedded). Oldest first.
/// </summary>
public static class ReleaseResults
{
    /// <summary>The storages, in the order the page offers them.</summary>
    public static readonly IReadOnlyList<(string Key, string Name)> Storages = [("postgres", "PostgreSQL"), ("sqlite", "SQLite")];

    /// <summary>Where the site serves the measurements as a file.</summary>
    public const string Path = "/performance/releases.json";

    public static IReadOnlyList<ReleaseResult> All { get; } = Load();

    public static ReleaseResult Latest => All[^1];

    /// <summary>A time as the page shows it: "4.2 ms", "44 ms", "1.4 s", "12 s".</summary>
    public static string Time(double ms) => ms switch
    {
        >= 9950 => string.Create(CultureInfo.InvariantCulture, $"{ms / 1000:0} s"),
        >= 999.5 => string.Create(CultureInfo.InvariantCulture, $"{ms / 1000:0.0} s"),
        >= 9.95 => string.Create(CultureInfo.InvariantCulture, $"{ms:0} ms"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{ms:0.0} ms"),
    };

    public static IEndpointRouteBuilder MapReleaseResults(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.MapMethods(Path, ["GET", "HEAD"], (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "public, max-age=3600";
            return Results.Stream(Open(), "application/json");
        });
        return app;
    }

    private static Stream Open() => typeof(ReleaseResults).Assembly.GetManifestResourceStream("Performance/releases.json")!;

    private static ReleaseResult[] Load()
    {
        using var stream = Open();
        return JsonSerializer.Deserialize<ReleaseResult[]>(stream, JsonSerializerOptions.Web)!;
    }
}
