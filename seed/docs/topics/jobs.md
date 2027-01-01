A **job** runs your own code in the background on the worker. A job can run on a schedule, when code queues it (usually from an [event handler](aronia:$event-handlers)), or manually from the CLI or the admin. Each run records its input, attempts, and result or error. Failing runs are retried, runs that exceed their timeout are stopped, and two runs with the same concurrency key do not run at the same time. Slow or outbound work, such as HTTP calls, emails, and external syncs, belongs in a job.

## Defining a job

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
| `Description` | `""` | Shown in the admin and in `jobs ls`' JSON output. |

### Schedules

A schedule is either:

- a five-field cron expression in UTC: `minute hour day-of-month month day-of-week`, with `*`, lists (`1,15`), ranges (`1-5`), and steps (`*/15`). Day of week is 0 to 6 from Sunday, and 7 is Sunday too. When both day fields are restricted, either can match, as in cron. `"30 3 * * *"` is 03:30 UTC every day.
- an interval: a whole number and `s`, `m`, `h`, or `d` (`30s`, `5m`, `2h`, `1d`), counted from when the previous slot was taken.

Each due slot queues one run, regardless of how many worker replicas are running. The first replica to take the slot queues it. A worker that was down queues one run for the slots it missed, rather than one for each slot.

A scheduled job skips a slot while an earlier scheduled run of the same job is still waiting for its first attempt. The skip advances `next_run_at` past the skipped slot, so the slot is dropped rather than deferred. Slots of a slow job therefore don't pile up. A run that is already running doesn't stop the next slot from being queued, runs queued from code or by hand are never skipped, and a run waiting for a retry doesn't make the schedule skip slots.

## Queuing a run from code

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

Outside event handlers, inject `IJobQueue`, which queues the run in its own transaction and wakes the worker. Call `QueueAsync<TJob, TInput>(input, options, ct)` for a job with input, or `QueueAsync<TJob>(options, ct)` for one without.

The input is checked against the job's contract first and throws an `ArgumentException` if it does not match. An unregistered job also throws. Both methods return a `QueuedJobRun` containing the run's ID (`Run`), the job's name, and `Existing` (which is `true` when an earlier run was returned instead of a new one).

`JobQueueOptions` controls the run:

| Option | What it does |
|---|---|
| `Key` | Deduplicates. While a run of the job with this key is queued and hasn't started its first attempt, queuing again returns that run (`Existing` is true) and its input stays as it was. Once it has started, a new run is queued. |
| `ConcurrencyKey` | One running run per key, for this run. Overrides the definition's. |
| `NotBefore` | The run doesn't start before this time. |

Pick `Key` when the latest request is all that matters (rebuild an index once, however many changes came in meanwhile). Pick a `ConcurrencyKey` when every run must happen, in order, one at a time per thing.

## What a run gets

`RunAsync` receives a `JobContext`:

| Member | Description |
|---|---|
| `Run` | The run's record. `Run.Id` is the same on every attempt, `Run.Attempts` is the attempt number (starting at `1`), and `Run.Trigger` is `schedule`, `manual`, or `code`. Also provides `Run.Input`, `Run.Key`, `Run.ConcurrencyKey`, and `Run.NotBefore`. |
| `Clock` | The host's `TimeProvider`. |
| `Storage` | For Aronia's built-in jobs. A site's jobs change content only through `ExecuteAsync` or `ExecuteConfirmedAsync`. |
| `Services` | The dependency injection scope for this run. |
| `HeartbeatAsync(ct)` | Extends the run's lease. The scheduler sends a heartbeat automatically every third of the lease, so you only need to call this between long batches if you want an extra extension. |
| `ExecuteAsync(operation, ct, idempotencyKey)` | Runs an [operation](aronia:$apis) as the job. |
| `ExecuteConfirmedAsync(operation, ct, idempotencyKey)` | Runs an operation that needs confirming: it does the dry run, then the call with the token that gave. |

### Change content from a job

A job writes content only through `ExecuteAsync` or `ExecuteConfirmedAsync`, with the operation types from `Aronia.Operations.*`. It acts as `system:{job name}`, which can read content and nothing more until you grant it roles in configuration (see [Security](aronia:$security)):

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

When an operation asks for confirmation, such as `changesets.abandon`, `ExecuteAsync` stops with `needs_confirmation` and the reason `confirmTokenRequired`. Call `ExecuteConfirmedAsync` instead. It runs the operation's dry run and then the call with the token that gave, so your code never sees either. An operation that needs no confirmation works through it too.

```csharp
await context.ExecuteConfirmedAsync(
    new AbandonChangeset { Changeset = changesetId },
    cancellationToken, idempotencyKey: context.Run.Id.ToString());
```

With an idempotency key, a retry returns the first result before the dry run. If the content changes between the dry run and the call, the call fails with `conflict`/`approvalStale` and changes nothing.

The events these writes cause name the job as their actor. When an event handler queued the run, they also include the handler's name as `origin`, so that handler doesn't receive them again (see [Event handlers](aronia:$event-handlers)).

## Retries, timeouts and leases

An attempt fails if it throws an exception or runs past `Timeout`. When attempts remain, the run is queued again with the same ID and input after a 30-second delay that doubles with each attempt (30 s, 60 s, 120 s, and so on). After `MaxAttempts` attempts, the run fails permanently and records the last error.

An [operation](aronia:$authoring-api) that waits too long for another one (`changesetBusy`, `entriesBusy` or `writeBusy`) doesn't fail the attempt. The job waits and runs it again until `Timeout`, and the error then says what it waited for. An operation that may already have acted outside Aronia, such as `webhooks.test`, is not run again.

A lease holds an active run (`Aronia:Jobs:Lease`, 1 minute by default) and is extended by heartbeats. If a worker dies mid-run, its lease expires and another worker picks up the run as its next attempt. A worker that loses its lease cancels its own attempt.

A run waits while another run with the same concurrency key is running. Each worker process runs at most `Aronia:Jobs:MaxConcurrent` runs at once (4 by default), across its worker loop and any direct scheduler calls.

The worker keeps queueing due jobs and starting queued runs while other runs are in progress. Each run runs on the thread pool, so a job that blocks synchronously doesn't stop the worker from starting others. When the host stops, it cancels its running jobs and waits for them to unwind.

:::callout{tone=warning title="Jobs can run more than once for one run"}
Because a job can execute more than once for a single run, make its side effects safe to repeat. Pass the run's ID as an idempotency key when the external system supports one.
:::

## Where jobs run

Jobs run in the `worker` role (`Aronia:Roles`), with `Aronia:Jobs:Enabled` on by default. A host with both roles (the default) runs them itself. A deployment can run them on dedicated worker replicas instead (see [Deploy to production](aronia:$deploy)), except on [SQLite storage](aronia:$sqlite), where one process does everything.

Any number of workers can run, and each run is claimed by one worker. A run queued from code wakes the others through PostgreSQL notifications. A manual `jobs.run` wakes only this process, so other replicas pick it up on their next interval check. Otherwise, a worker checks for due work every `Aronia:Jobs:Interval` (15 seconds), when a run is queued, and when one of its running runs ends. It does not wait for a run to finish before queueing other due jobs or starting other queued runs. See [Configuration](aronia:$configuration) for the settings.

A web-only host still accepts `jobs.run` and queues from code; a worker runs what it queues.

### Restored databases

Outside production, a database restored from another environment holds jobs back until it is adopted with `dotnet aronia env adopt`. Until then, no schedule comes due and queued runs wait. A production host keeps jobs running after a restore. Adoption on a production host only re-stamps the database. See [Environment sync](aronia:$sync).

:::callout{tone=warning title="Adopting a restored database fails queued runs and clears their inputs"}
Outside production, adopting marks every queued and running run as failed and clears the stored inputs of all runs, so work from the other environment does not run.
:::

## Running jobs manually

From the [CLI](aronia:$cli):

```sh
dotnet aronia jobs ls                                      # every job: schedule, destructive, next and latest run
dotnet aronia jobs show articles.announce                  # a job's recent runs, and its input schema
dotnet aronia jobs run sitemap.ping                        # queue a run and follow it for up to 10 minutes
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
| `retention.expired` | `5m` | Removes expired idempotency keys, confirm tokens, sign-in leftovers, lapsed edit leases, and presence. |
| `retention.prune` | `30 3 * * *` | Applies the retention table: draft-class events, webhook deliveries, job runs, and expired redirects. |
| `versions.prune` | `15 3 * * *` | Removes draft checkpoints past their retention (90 days by default), keeping the last checkpoint before each publish (a published version's parent) and a part's newest version; published versions are kept forever. Destructive. |
| `previews.pruneOverlays` | `45 3 * * *` | Removes stored version overlays no preview token needs any more. |
| `runs.prune` | `20 3 * * *` | Removes finished runs of long operations (such as applied plans), along with the plan each was given, 30 days after they finish (`Aronia:Retention:Runs`). A failed run that is removed cannot be resumed; the plan starts afresh. Destructive. |
| `assistant.usage.prune` | `45 3 * * *` | Removes admin assistant token usage rows older than 90 days (when `Aronia.Assistant` is registered). Destructive. |
| `blobs.collect` | `0 4 * * *` | Removes uploaded files nothing references anymore, after a day's grace. Destructive. |
| `transforms.cleanup` | `15 4 * * *` | Removes cached image transforms unused for 30 days. |
| `statistics.prune` | `15 4 * * *` | Removes expired [statistics](aronia:$statistics) and counts belonging to purged entries or removed sites (when `Aronia.Statistics` is registered). Destructive. |
| `forms.prune` | `25 4 * * *` | Removes [form submissions](aronia:$forms) whose time is up, and the recipients of a form a day after it was deleted when it has no submissions left (when `Aronia.Forms` is registered). Destructive. |
| `forms.email` | None (queued when a form is sent) | Emails a form submission to the form's recipients (when `Aronia.Forms` is registered). |
| `storage.backup` | `45 2 * * *` (the default when `Aronia:Storage:Sqlite:Backup:Schedule` is unset; set it to another cron or interval, or `off`) | Copies the database and checks the copy, on [SQLite storage](aronia:$sqlite) only. Off in development. |
| `transforms.avif` | `*/15 * * * *` | Generates AVIF renders in the background. |
| `users.recovery` | `5m` | Sends queued account emails: recovery links people asked for, invitations and administrator recovery links (with `Aronia.Identity`). |
| `oauth.registrations` | `1h` | Removes dynamically registered OAuth clients that expired unused or whose connections have all ended (with `Aronia.Identity`). |

## Testing jobs

By default, the test host from `Aronia.Testing` runs the `web` role only, so no job runs automatically. Pass `Aronia:Roles = web,worker` in `configuration` to run the worker loop on the fake clock instead. Run the scheduler yourself: `RunPendingAsync` runs what is queued until none is left, and `RunDueAsync` queues what came due and does the same. Both await the runs they start and share `Aronia:Jobs:MaxConcurrent`. When nothing is runnable they return without waiting for a slot, even while the worker loop holds every slot. Called from inside a running job, either throws `InvalidOperationException`: queue the run with `IJobQueue` instead.

A scheduled job's next run is first set when the scheduler first queues due jobs, using the clock at that moment, so queue once before advancing `host.Clock`:

```csharp
private static CancellationToken Ct => TestContext.Current.CancellationToken;

var scheduler = host.Services.GetRequiredService<JobScheduler>();
await scheduler.RunPendingAsync(Ct);
await scheduler.QueueDueAsync(Ct);      // sets each schedule's next run from now

host.Clock.Advance(TimeSpan.FromDays(1));
await scheduler.RunDueAsync(Ct);
```

[Test your site](aronia:$testing) shows a whole test: an event handler queuing a job, and the job's run checked through the Authoring API.
