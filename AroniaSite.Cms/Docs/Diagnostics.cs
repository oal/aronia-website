using System.Text.Json;

namespace AroniaSite.Cms.Docs;

/// <summary>A model or host diagnostic, as the docs' name peeks show it.</summary>
/// <param name="Severity">The descriptor's default severity: Error, Warning or Info.</param>
/// <param name="Title">The descriptor's title.</param>
/// <param name="Meaning">What the diagnostic catches, in a sentence.</param>
/// <param name="Message">The descriptor's message template, with its placeholders.</param>
public sealed record DiagnosticInfo(string Severity, string Title, string Meaning, string Message);

/// <summary>
/// The diagnostics from the Aronia repository, which <c>scripts/import-diagnostics.py</c> copies into
/// <c>Docs/diagnostics.json</c> (embedded). They are looked up by inline code such as <c>ARN0021</c>.
/// </summary>
public static class Diagnostics
{
    /// <summary>Where the diagnostics are listed in the docs: the table on the field types reference page.</summary>
    public const string ReferenceHref = "/docs/ref/field-types#diagnostics";

    /// <summary>The action link's words under a diagnostic's peek card.</summary>
    public const string ReferenceLabel = "Diagnostics in Field types and attributes";

    public static IReadOnlyDictionary<string, DiagnosticInfo> All { get; } = Load();

    public static bool TryGet(string code, out DiagnosticInfo info) => All.TryGetValue(code, out info!);

    private static IReadOnlyDictionary<string, DiagnosticInfo> Load()
    {
        using var stream = typeof(Diagnostics).Assembly.GetManifestResourceStream("Docs/diagnostics.json")
            ?? throw new InvalidOperationException("The embedded Docs/diagnostics.json resource is missing.");
        var loaded = JsonSerializer.Deserialize<Dictionary<string, DiagnosticInfo>>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException("The embedded Docs/diagnostics.json resource is invalid.");
        return new Dictionary<string, DiagnosticInfo>(loaded, StringComparer.Ordinal);
    }
}
