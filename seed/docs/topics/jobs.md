A **job** is your own code that the worker runs in the background: on a schedule, when code queues it (usually an [event handler](aronia:$event-handlers)), or manually from the CLI or the admin. Each run is recorded with its input, attempts, and result or error. A failing run is retried, a run that takes too long is stopped, and two runs with the same concurrency key never run at once. Slow or outbound work belongs in a job: HTTP calls, emails, syncs with other systems.

## Define a job

A job implements `IJob` and declares itself in a static `Definition`. `RunAsync` returns a small JSON summary, recorded with the run, or null:

```csharp
using System.Text.Json.Nodes;
using Aronia.Jobs;

public sealed class PingSearchEngines(IHttpClientFactory http) : IJob
{
    public static JobDefinition Definition => new("sitemap.ping", "0 6 * * *")
    {
        Description = "Tells search engines the sitemap changed.",
        Timeout = TimeSpan.FromMinutes(1),
    };

    public async Task<JsonNode?> RunAsync(JobContext context, CancellationToken cancellationToken)
    {
        using var response = await http.CreateClient().GetAsync(
            "https://search.example.com/ping?sitemap=https://www.example.com/sitemap.xml", cancellationToken);
        response.EnsureSuccessStatusCode();
        return new JsonObject { ["status"] = (int)response.StatusCode };
    }
}
```

A job that takes input implements `IJob<TInput>` instead. The input is a record in a source-generated JSON serializer context, named by `InputType`. It is stored on the run, and its JSON schema is what input from the CLI and the admin is checked against:

```csharp
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Aronia.Jobs;

public sealed record AnnounceInput(Guid Entry, IReadOnlyList<string> Paths);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(AnnounceInput))]
public sealed partial class SiteJson : JsonSerializerContext;

public sealed class AnnounceArticle(IHttpClientFactory http) : IJob<AnnounceInput>
{
    public static JobDefinition Definition => new("articles.announce", null) { Description = "Posts a published article to the team chat." };

    public static JsonTypeInfo<AnnounceInput> InputType => SiteJson.Default.AnnounceInput;

    public async Task<JsonNode?> RunAsync(JobContext context, AnnounceInput? input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        using var response = await http.CreateClient().PostAsJsonAsync("https://chat.example.com/hooks/news",
            new { text = $"New article: https://www.example.com{input.Paths[0]}" }, cancellationToken);
        response.EnsureSuccessStatusCode();
        return null;
    }
}
```

Register jobs in the CMS host. A job is resolved from dependency injection for each run, so its constructor takes services:

```csharp
builder.Services.AddHttpClient();
builder.AddAronia(cms => cms
    // …
    .AddJob<PingSearchEngines>()
    .AddJob<AnnounceArticle, AnnounceInput>());
```

Each job's name is unique in the host. A job and an event handler can't share a name either, because both act as `system:{name}`.

## Definition options

`JobDefinition(Name, Schedule)` takes:

| Option | Default | What it does |
|---|---|---|
| `Name` | (required) | The job's name: what the CLI, the admin, and its runs call it. |
| `Schedule` | (required, can be null) | When it runs automatically: a cron expression or an interval (below). Null runs it only when queued or triggered manually. |
| `Timeout` | 10 minutes | How long one attempt can take. Its cancellation token is canceled when the timeout expires, and the attempt fails. |
| `MaxAttempts` | 3 | Attempts a run gets before it fails for good. |
| `ConcurrencyKey` | the job's name | Runs with the same key run one at a time. By default, a job never runs twice at once. |
| `Destructive` | `false` | The job removes data, so running it manually needs `--allow-destructive` (below). Its scheduled runs aren't affected. |
| `InputOptional` | `false` | For an `IJob<TInput>`: it runs without input too (`input` is null then). A scheduled run passes none, so a job with input and a schedule must set it; registration fails otherwise. |
| `Description` | `""` | Shown by `dotnet aronia jobs ls` and in the admin. |

### Schedules

A schedule is either:

- a five-field cron expression in UTC: `minute hour day-of-month month day-of-week`, with `*`, lists (`1,15`), ranges (`1-5`), and steps (`*/15`). Day of week is 0 to 6 from Sunday, and 7 is Sunday too. When both day fields are restricted, either can match, as in cron. `"30 3 * * *"` is 03:30 UTC every day.
- an interval: a whole number and `s`, `m`, `h`, or `d` (`30s`, `5m`, `2h`, `1d`), counted from when the previous slot was taken.

Each due slot queues one run, however many replicas run the worker: the first to take the slot queues it. A worker that was down queues one run for the slots it missed, not one for each.

## Queue a run from code

An event handler queues runs through `context.Jobs`. The run is inserted in the handler's transaction, which also moves its place in the event log, so it is queued exactly once per event:

```csharp
public sealed class OnArticlePublished : IEventHandler
{
    public static EventHandlerDefinition Definition =>
        new("articles.published", ["entry.published"]) { Types = ["article"] };

    public async Task HandleAsync(EventHandlerContext context, LoggedEvent e, CancellationToken ct)
    {
        var published = e.Payload<EntryPublishedPayload>();
        await context.Jobs.QueueAsync<AnnounceArticle, AnnounceInput>(
            new(e.Event.EntryId!.Value, [.. published.Routes.Select(r => r.Path)]),
            new() { ConcurrencyKey = $"article:{e.Event.EntryId}" }, ct);
    }
}
```

Anywhere else, inject `IJobQueue`: it queues the run in its own transaction and wakes the worker. `QueueAsync<TJob, TInput>(input, options, ct)` queues a job with input, `QueueAsync<TJob>(options, ct)` one without. The input is checked against the job's contract first (an `ArgumentException` when it doesn't fit), and a job that isn't registered throws. Both return a `QueuedJobRun`: the run's ID (`Run`), the job's name, and `Existing`, true when an earlier run was returned instead of a new one.

`JobQueueOptions` controls the run:

| Option | What it does |
|---|---|
| `Key` | Deduplicates. While a run of the job with this key is queued and hasn't started its first attempt, queuing again returns that run (`Existing` is true) and its input stays as it was. Once it has started, a new run is queued. |
| `ConcurrencyKey` | One running run per key, for this run. Overrides the definition's. |
| `NotBefore` | The run doesn't start before this time. |

Pick `Key` when the latest request is all that matters (rebuild an index once, however many changes came in meanwhile). Pick a `ConcurrencyKey` when every run must happen, in order, one at a time per thing.

## What a run gets

`RunAsync` gets a `JobContext`:

- `Run`: the run's record. `Run.Id` is the same on every attempt; `Run.Attempts` is this attempt's number (1 the first time); `Run.Trigger` is `schedule`, `manual`, or `code`; `Run.Input`, `Run.Key`, `Run.ConcurrencyKey`, and `Run.NotBefore` are as queued.
- `Clock`: the host's `TimeProvider`.
- `Services`: the run's scope.
- `HeartbeatAsync(ct)`: extends the run's lease. The scheduler sends a heartbeat automatically every third of the lease, so call it only between long batches if you want to.
- `ExecuteAsync(operation, ct, idempotencyKey)`: runs an [operation](aronia:$apis) as the job.

### Change content from a job

A job writes content only through `ExecuteAsync`, with the operation types from `Aronia.Operations.*`. It acts as `system:{job name}`, which can read content and nothing more until you grant it roles in configuration (see [Security](aronia:$security)):

```json
{
  "Aronia": {
    "Access": {
      "Grants": {
        "translator": { "User": "system:articles.translate", "Roles": ["editor"] }
      }
    }
  }
}
```

Every rule applies, as for any caller: validation, approvals, and grant limits. Each operation commits independently, so a retried run executes it again. Pass an idempotency key that stays the same across attempts, such as the run's ID, and a retry returns the first result instead of acting twice:

```csharp
await context.ExecuteAsync(
    new UpdateEntry { Entry = input.Entry, Locale = "nb", Set = new JsonObject { ["heading"] = translated } },
    cancellationToken, idempotencyKey: $"{context.Run.Id}:heading");
```

The events these writes cause name the job as their actor. When an event handler queued the run, they also include the handler's name as `origin`, so that handler doesn't receive them again (see [Event handlers](aronia:$event-handlers)).

## Retries, timeouts and leases

- **A failed attempt** is one that throws or runs past `Timeout`. If the run has attempts left, it is queued again after 30 seconds, doubling with each attempt (30 s, 60 s, 120 s …), with the same ID and input. After `MaxAttempts` attempts it fails, with the last error on the run.
- **A lease** holds a running run (`Aronia:Jobs:Lease`, 1 minute), extended by the heartbeats. When a worker dies mid-run, its lease expires and another worker picks up the run as its next attempt. A worker that loses its lease cancels its own attempt.
- **Concurrency:** a run waits while another run with its concurrency key is running. Each worker runs at most `Aronia:Jobs:MaxConcurrent` runs at once (4).

Because a job can execute more than once for a single run, make its side effects safe to repeat, and pass the run's ID as an idempotency key when the external system supports one.

## Where jobs run

Jobs run in the `worker` role (`Aronia:Roles`), with `Aronia:Jobs:Enabled` on by default. A host with both roles (the default) runs them itself. A deployment can run them on dedicated worker replicas instead (see [Deploy to production](aronia:$deploy)), except on [SQLite storage](aronia:$sqlite), where one process does everything.

Any number of workers can run, and each run is claimed by one worker. A run queued on one replica wakes the others through PostgreSQL notifications. Otherwise each worker checks for due work every `Aronia:Jobs:Interval` (15 seconds). See [Configuration](aronia:$configuration) for the settings.

A web-only host still accepts `jobs.run` and queues from code; a worker runs what they queue.

### Restored databases

A database restored from another environment holds jobs back until it is adopted with `dotnet aronia env adopt`: no schedule comes due, and queued runs wait. Outside production, adopting fails every queued and running run and clears the stored inputs, since they were the other environment's work. See [Environment sync](aronia:$sync).

## Run a job by hand

From the [CLI](aronia:$cli):

```sh
dotnet aronia jobs ls                                      # every job: schedule, destructive, next and latest run
dotnet aronia jobs show articles.announce                  # a job's recent runs, and its input schema
dotnet aronia jobs run sitemap.ping                        # queue a run and follow it to its end
dotnet aronia jobs run articles.announce --input @input.json
dotnet aronia jobs run blobs.collect --allow-destructive
```

`--input` takes JSON inline, `@file.json`, or `-` for standard input, checked against the job's input schema. A job whose input is required can't run without it; a job without input refuses any. `--no-wait` returns the queued run instead of following it.

In the admin, System → Jobs lists the same jobs and runs, and runs a job with input from an editor checked against the same schema. Both need the `jobs.run` permission.

A destructive job runs manually only with `--allow-destructive` (`allowDestructive: true` through the API), which nothing else implies. From the admin, it also needs a recent step-up (your passkey, or your identity provider's multi-factor sign-in), just like approvals.

### Aronia's own jobs

Aronia declares its maintenance as jobs, listed by `dotnet aronia jobs ls` alongside yours:

| Job | Schedule | What it does |
|---|---|---|
| `retention.expired` | `5m` | Removes expired idempotency keys, confirm tokens, sign-in leftovers, and lapsed edit leases. |
| `retention.prune` | `30 3 * * *` | Applies the retention table: draft-class events, webhook deliveries, job runs, and expired redirects. |
| `versions.prune` | `15 3 * * *` | Removes draft checkpoints past their retention (90 days by default). Destructive. |
| `assistant.usage.prune` | `45 3 * * *` | Removes admin assistant token usage rows older than 90 days (when `Aronia.Assistant` is registered). Destructive. |
| `blobs.collect` | `0 4 * * *` | Removes uploaded files nothing references anymore, after a day's grace. Destructive. |
| `transforms.cleanup` | `15 4 * * *` | Removes cached image transforms unused for 30 days. |
| `storage.backup` | `45 2 * * *` | Copies the database and checks the copy, on [SQLite storage](aronia:$sqlite) only. Off in development. |
| `transforms.avif` | `*/15 * * * *` | Generates AVIF renders in the background. |
| `users.recovery` | `5m` | Sends the recovery links users requested (with `Aronia.Identity`). |
| `oauth.registrations` | `1h` | Removes dynamically registered OAuth clients that expired unused (with `Aronia.Identity`). |

## Test a job

The test host from `Aronia.Testing` runs the `web` role only, so no job runs automatically. Run the scheduler yourself: `RunPendingAsync` runs what is queued, and `RunDueAsync` queues what came due and runs it. A scheduled job's next run is first set when the scheduler first queues due jobs, from the clock at that moment, so queue once before advancing `host.Clock`:

```csharp
var scheduler = host.Services.GetRequiredService<JobScheduler>();
await scheduler.RunPendingAsync(Ct);
await scheduler.QueueDueAsync(Ct);      // sets each schedule's next run from now

host.Clock.Advance(TimeSpan.FromDays(1));
await scheduler.RunDueAsync(Ct);
```

[Test your site](aronia:$testing) shows a whole test: an event handler queuing a job, and the job's run checked through the Authoring API.
