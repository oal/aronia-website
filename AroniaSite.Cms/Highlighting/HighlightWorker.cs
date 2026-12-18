using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Channels;

namespace AroniaSite.Cms.Highlighting;

/// <summary>
/// Highlights the blocks pages asked for and didn't find (<see cref="HighlightedCode"/>), in a child process of this program
/// (<see cref="HighlightBatch"/>), one language per run so a run's memory stays small, one run at a time. A block a run
/// couldn't write (the run failed, was stopped, or ran out of memory) is shown plain, and cached as such, until the host restarts.
/// </summary>
public sealed class HighlightWorker(HighlightOptions options, ILogger<HighlightWorker> logger) : BackgroundService
{
    private readonly Channel<HighlightBatch.Block> _queue = Channel.CreateUnbounded<HighlightBatch.Block>(new() { SingleReader = true });
    private readonly ConcurrentDictionary<string, byte> _waiting = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, byte> _failed = new(StringComparer.Ordinal);

    /// <summary>
    /// Asks for a block to be highlighted. Returns whether it will be: false for one a run already failed on, which stays
    /// plain until a restart.
    /// </summary>
    public bool Queue(HighlightBatch.Block block)
    {
        ArgumentNullException.ThrowIfNull(block);
        if (_failed.ContainsKey(block.Key))
        {
            return false;
        }
        if (_waiting.TryAdd(block.Key, 0))
        {
            _queue.Writer.TryWrite(block);
        }
        return true;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Off the startup path: nothing here may keep the host from starting.
        await Task.Yield();
        RemoveLeftovers();
        while (await _queue.Reader.WaitToReadAsync(stoppingToken).ConfigureAwait(false))
        {
            // The rest of the page's blocks come within the same render.
            await Task.Delay(options.Gather, stoppingToken).ConfigureAwait(false);
            await RunQueuedAsync(stoppingToken).ConfigureAwait(false);
        }
    }

    /// <summary>Runs what is queued now, a run per language. The background loop calls it; tests call it to wait for a run.</summary>
    public async Task RunQueuedAsync(CancellationToken cancellationToken)
    {
        var blocks = new List<HighlightBatch.Block>();
        while (_queue.Reader.TryRead(out var block))
        {
            blocks.Add(block);
        }
        foreach (var language in blocks.GroupBy(b => b.Language, StringComparer.Ordinal))
        {
            await RunAsync([.. language], cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RunAsync(IReadOnlyList<HighlightBatch.Block> blocks, CancellationToken cancellationToken)
    {
        // Nothing here may end the loop (a hosted service that throws stops the host): a folder that can't be written is a
        // failed run, and its blocks are shown plain.
        var batch = Path.Combine(options.Folder, $"batch-{Guid.NewGuid():N}.json");
        var started = Stopwatch.GetTimestamp();
        try
        {
            Directory.CreateDirectory(options.Folder);
            HighlightBatch.Write(batch, blocks);
            var start = new ProcessStartInfo(options.Command[0])
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            // A startup hook or a profiler (an APM agent) is for the host: in the child it would start a second copy of itself,
            // and one that listens on a port fails the run.
            foreach (var agent in (string[])["DOTNET_STARTUP_HOOKS", "CORECLR_ENABLE_PROFILING", "DOTNET_ENABLE_PROFILING"])
            {
                start.Environment.Remove(agent);
            }
            foreach (var argument in options.Command.Skip(1).Append(HighlightBatch.Command).Append(batch).Append(options.Folder))
            {
                start.ArgumentList.Add(argument);
            }
            using var process = Process.Start(start) ?? throw new InvalidOperationException($"{options.Command[0]} didn't start.");
            var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errors = process.StandardError.ReadToEndAsync(cancellationToken);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(options.Timeout);
            try
            {
                await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                if (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                logger.LogWarning("Highlighting {Count} block(s) in {Language} took longer than {Timeout}; they are shown as plain text.", blocks.Count, blocks[0].Language, options.Timeout);
            }
            var said = (await output.ConfigureAwait(false)) + (await errors.ConfigureAwait(false));
            if (process.HasExited && process.ExitCode != 0)
            {
                logger.LogWarning("Highlighting {Count} block(s) in {Language} failed (exit code {ExitCode}): {Output}", blocks.Count, blocks[0].Language, process.ExitCode, said);
            }
            else if (said.Length > 0)
            {
                logger.LogInformation("Highlighting in {Language}: {Output}", blocks[0].Language, said);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Highlighting {Count} block(s) in {Language} failed.", blocks.Count, blocks[0].Language);
        }
        finally
        {
            try
            {
                File.Delete(batch);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
            }
            foreach (var block in blocks)
            {
                if (!File.Exists(HighlightBatch.PathOf(options.Folder, block.Key)))
                {
                    _failed.TryAdd(block.Key, 0);
                }
                _waiting.TryRemove(block.Key, out _);
            }
        }
        logger.LogDebug("Highlighted {Count} block(s) in {Language} in {Elapsed}.", blocks.Count, blocks[0].Language, Stopwatch.GetElapsedTime(started));
    }

    /// <summary>
    /// Blocks kept for other grammars, themes or HTML are never read again, and a run or host that was killed leaves its batch
    /// and half-written blocks behind. What can't be removed (a folder another user owns) is logged and left.
    /// </summary>
    private void RemoveLeftovers()
    {
        try
        {
            if (!Directory.Exists(options.Directory))
            {
                return;
            }
            foreach (var folder in Directory.EnumerateDirectories(options.Directory).Where(f => Path.GetFileName(f) != CodeHighlighter.Version))
            {
                Remove(folder, () => Directory.Delete(folder, recursive: true));
            }
            if (Directory.Exists(options.Folder))
            {
                foreach (var file in Directory.EnumerateFiles(options.Folder, "batch-*.json")
                    .Concat(Directory.EnumerateFiles(options.Folder, "*.part", SearchOption.AllDirectories)))
                {
                    Remove(file, () => File.Delete(file));
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Couldn't look for leftovers in {Directory}.", options.Directory);
        }
    }

    private void Remove(string path, Action remove)
    {
        try
        {
            remove();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Couldn't remove {Path}, left from an earlier version or run.", path);
        }
    }
}
