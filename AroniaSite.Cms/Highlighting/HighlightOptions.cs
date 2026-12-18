namespace AroniaSite.Cms.Highlighting;

/// <summary>Where highlighted blocks are kept and how the child process that makes them is started (<c>Highlighting</c> in configuration).</summary>
public sealed class HighlightOptions
{
    /// <summary>Off, every block is plain text and nothing is started: for a server too small for a highlighting run beside the host.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The folder blocks are kept in, in a folder per <see cref="CodeHighlighter.Version"/>. Keep it across deploys (a volume).</summary>
    public string Directory { get; set; } = "";

    /// <summary>The folder of the current version.</summary>
    public string Folder => Path.Combine(Directory, CodeHighlighter.Version);

    /// <summary>How to start this program again: its executable, or <c>dotnet</c> and its assembly.</summary>
    public IReadOnlyList<string> Command { get; set; } = Self();

    /// <summary>How long the worker waits for the rest of a page's blocks before it starts a run.</summary>
    public TimeSpan Gather { get; set; } = TimeSpan.FromMilliseconds(200);

    /// <summary>How long a run may take before it is stopped and its blocks are shown plain.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(2);

    // This assembly, not the entry one: under a test host (or any other program that loads the site) the entry assembly is
    // that program's.
    private static string[] Self()
    {
        var site = typeof(HighlightOptions).Assembly;
        var process = Environment.ProcessPath;
        if (process is not null && Path.GetFileNameWithoutExtension(process) == site.GetName().Name)
        {
            return [process];
        }

        return [process is not null && Path.GetFileNameWithoutExtension(process) == "dotnet" ? process : "dotnet", site.Location];
    }
}
