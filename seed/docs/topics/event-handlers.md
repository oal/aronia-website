Your application code can react to lifecycle events in Aronia, such as an article being published, an entry being deleted, or a changeset being scheduled. Keep handlers fast and focused on reacting to the event. Put slow or outbound work into a [job](aronia:$jobs), which provides retries, a timeout, and a run record.

## Event handlers

An **event handler** runs asynchronously on the background worker after a transaction commits. It cannot block or change the write that triggered it, because validation rules belong in the domain core. Each handler declares the event types it subscribes to and can filter by site, content type or kind, or locale:

```csharp
public sealed class OnArticlePublished : IEventHandler
{
    public static EventHandlerDefinition Definition =>
        new("articles.published", ["entry.published"]) { Types = ["article"] };

    public async Task HandleAsync(EventHandlerContext context, LoggedEvent e, CancellationToken ct)
    {
        var published = e.Payload<EntryPublishedPayload>();
        var paths = published.Routes.Select(r => r.Path).ToList();
        await context.Jobs.QueueAsync<AnnounceArticle, AnnounceInput>(
            new(e.Event.EntryId!.Value, paths), new() { ConcurrencyKey = $"article:{e.Event.EntryId}" }, ct);
    }
}
```

`AnnounceArticle` is the job from [Background jobs](aronia:$jobs). Register both in your CMS host startup:

```csharp
builder.AddAronia(cms => cms
    // …
    .AddEventHandler<OnArticlePublished>()
    .AddJob<AnnounceArticle, AnnounceInput>());
```

A handler and a job cannot share a name because both act as `system:{name}`. The [events reference](aronia:$events) lists every event type and its payload record. In this example, the payload is `EntryPublishedPayload`, read with `e.Payload<T>()`.

Each handler tracks its own cursor in the event log, so a slow or failing handler does not stall any other handler.

## Definition options

`EventHandlerDefinition(Name, Events)` takes:

| Option | Default | What it does |
|---|---|---|
| `Name` | (required) | 1 to 100 characters, with no whitespace or control characters. Its cursor is stored under the name, so renaming a handler makes a new one. |
| `Events` | (required) | Event types: exact (`entry.published`), a prefix (`entry.*`), or `*`. |
| `Sites`, `Types`, `Kinds`, `Locales` | empty (all) | Filters. `Types` matches content type keys; `Kinds` matches manifest kinds (`page`, `entry`, `component`, `asset`). Events without a site, content type, or locale pass the corresponding filter; setting both `Types` and `Kinds` requires a match on both. See the [events reference](aronia:$events). |
| `StartAt` | `HandlerStart.End` | Where a new handler starts reading the log (below). |
| `MaxAttempts` | 5 | Attempts at a failing event before it is parked. |
| `OnFailure` | `HandlerFailureMode.Park` | `Park` moves on after the last attempt; `Block` retries until the event succeeds or is skipped. |
| `Timeout` | 30 seconds | How long handling one event can take. |
| `IncludeOwnEvents` | `false` | Whether the handler gets events its own writes caused (below). |
| `RunsWhenRestored` | `false` | Whether it runs on a restored database before it is adopted (below). |
| `Description` | `""` | Shown in the admin and in `handlers.list` JSON output, not in the `handlers ls` text listing. |

`Kinds` is resolved against the current schema at match time, so new types added later are matched automatically. For example, the starter's page handler uses `Kinds = ["page"]` to cover every page type, including ones added later. At startup, the host logs a warning for any `Types` key that matches neither a current key nor a `[RenamedFrom]`/earlier name in the current or stored schema, and still starts, so an older host can run against a newer model. `handlers.list` and the admin's event handler cards display each handler's kinds.

You can configure the event-handler loop under `Aronia:EventHandlers` in [Configuration](aronia:$configuration). Its settings are `Enabled`, `Interval` (how often it checks for events when nothing wakes it, 5 seconds by default), `BatchSize` (100, clamped to 1–1000), and `SlowAfter` (5 seconds).

## Event types from modules

Modules can register custom event types with `cms.AddEventTypes(…)` and emit them in the same database transaction as their writes. Handlers match module events just like core events using exact names (`order.placed`), prefixes (`order.*`), or `*`:

```csharp
builder.AddAronia(cms => cms
    .AddEventTypes(new ModuleEventType("order.placed", EventRetention.Audit, "Order placed", "Bestilling mottatt"))
    .AddEventHandler<OnOrderPlaced>());

public sealed class OnOrderPlaced : IEventHandler
{
    public static EventHandlerDefinition Definition => new("orders.placed", ["order.placed"]);

    public Task HandleAsync(EventHandlerContext context, LoggedEvent e, CancellationToken ct) => Task.CompletedTask;
}
```

See [Event types from modules](aronia:$events#event-types-from-modules) for the naming rules, how to emit one, and `events.types`.

## Where a handler starts

A handler gets its cursor the first time a host that declares it starts. With `StartAt = HandlerStart.End` (the default), it starts at the end of the log and handles only events from then on.

With `StartAt = HandlerStart.Beginning`, it starts at the beginning of the log instead. It backfills over every event still in the log, then continues to new ones. Use this for a handler that builds state from the full history, such as a feed or a custom search index:

```csharp
public static EventHandlerDefinition Definition => new("feed.build", ["entry.published", "entry.unpublished"])
{
    StartAt = HandlerStart.Beginning,
};
```

Audit-class events are retained permanently, while draft-class events (such as `entry.draftSaved`) are deleted after 90 days by default (`Aronia:Retention:DraftEvents`), so a backfill does not see older draft events.

`StartAt` applies only to a handler without a cursor. Changing it later has no effect. Renaming the handler starts a new cursor from where `StartAt` specifies.

## What a handler gets

`HandleAsync` gets the event (`LoggedEvent e`, with the record as `e.Event`) and an `EventHandlerContext`:

| Member | Description |
|---|---|
| `Event` and `Definition` | The current event and the handler's declaration. |
| `Jobs` | An `IJobQueue` that queues job runs in the handler's transaction. |
| `Session` | The handler's database transaction. Writes here commit or roll back together with the cursor moving past the event. After its first write, it holds back every consumer of the event log until it commits, so keep subsequent work short. |
| `Services` | The dependency injection scope for this event. The handler itself is resolved from this scope, so its constructor can accept services. |
| `Clock` | The host's `TimeProvider`. |
| `Attempt` | The attempt number for this event, starting at `1`. |
| `IdempotencyKey` | `{handler name}:{event id}` (with hyphens removed from the ID). Remains the same on every attempt. |
| `ExecuteAsync(operation, ct, idempotencyKey)` | Runs an operation as the handler (see [Writing content from handlers](#writing-content-from-handlers)). |
| `ExecuteConfirmedAsync(operation, ct, idempotencyKey)` | Runs an operation that needs confirming: it does the dry run, then the call with the token that gave. |

## Why separate handlers from jobs?

Queuing a job and moving past the event are one database transaction. The job runs separately afterward:

```mermaid
flowchart TD
    accTitle: From an event to an outside system
    accDescr: A handler reads an event from the event log. In one transaction it queues a job and its cursor moves past the event. The job runs afterwards and calls the outside system.
    log[(Event log)] --> handler
    subgraph tx [One transaction]
        handler[Handler]
        handler --> queued[Job queued]
        handler --> cursor[Cursor moved]
    end
    queued --> job[Job runs]
    job -->|HTTP, email| outside[Outside system]
```

When a handler queues a job, the job insert commits in the same database transaction that advances the handler's event-log cursor. If the process crashes mid-flight, both roll back and the event is handled again, so the job is queued **exactly once**.

:::callout{tone=warning title="Handlers run at least once; queue side effects as jobs"}
A handler itself runs **at least once** per event. Side effects performed directly inside a handler have no transactional guarantee, so an HTTP call could fire twice.
:::

Keep handlers fast. A handler running longer than 5 seconds logs a warning, and one that reaches its timeout fails with a message telling you to move the work into a job.

## Writing content from handlers

A handler changes content only through the [operation catalog](aronia:$apis), using `context.ExecuteAsync(…)` or `context.ExecuteConfirmedAsync(…)` and the operation types from `Aronia.Operations.*`. It runs as `system:{name}`, which can only read content until you grant it roles in `Aronia:Access:Grants` (see [Security](aronia:$security)). All core validation rules apply.

:::callout{tone=warning title="Handler writes commit independently, so retries can run them again"}
The operation runs and commits in its own transaction, so a later handler failure does not roll it back and a retry runs it again. Pass `context.IdempotencyKey` so a repeat returns the first result instead of acting twice.
:::

```csharp
public async Task HandleAsync(EventHandlerContext context, LoggedEvent e, CancellationToken ct)
{
    await context.ExecuteAsync(
        new UpdateEntry { Entry = e.Event.EntryId!.Value, Set = new JsonObject { ["reviewStatus"] = "new" } },
        ct, context.IdempotencyKey);
}
```

When an operation asks for confirmation, such as `changesets.abandon`, `ExecuteAsync` stops with `needs_confirmation` and the reason `confirmTokenRequired`. Call `ExecuteConfirmedAsync` instead. It runs the operation's dry run and then the call with the token that gave, so your code never sees either. An operation that needs no confirmation works through it too.

```csharp
await context.ExecuteConfirmedAsync(
    new AbandonChangeset { Changeset = changesetId },
    ct, context.IdempotencyKey);
```

With the idempotency key, a retry returns the first result before the dry run. If the content changes between the dry run and the call, the call fails with `conflict`/`approvalStale` and changes nothing.

On [SQLite storage](aronia:$sqlite), which has one writer at a time, an operation that runs after the handler has queued a job (or written in its session) joins the handler's transaction instead. It is then rolled back if the handler fails. The dry run of a confirmed call leaves the handler's transaction as it was. Later operations see what it wrote, but the site's reads (`SiteReader` and the Query API) do not until the handler finishes.

A handler does not receive events caused by its own writes or by the jobs it queued. Otherwise, a handler that edits entries on `entry.draftSaved` would trigger itself in a loop. Set `IncludeOwnEvents = true` if it needs to receive its own events, and make sure it stops.

## Failure handling and parked events

When a handler throws on an event, Aronia retries it after 30 seconds, doubling the delay with each attempt (60 s, 120 s, and so on, at most an hour apart). The handler waits at that event so its events stay in order, while other handlers continue. In `Park` mode (the default), after `MaxAttempts` attempts (5 by default), the event is **parked** and the handler moves on to newer events. You can inspect and retry parked events from the [CLI](aronia:$cli) or in the admin under System → Event handlers:

```sh
dotnet aronia handlers ls                           # list handlers, cursor lag, and failures
dotnet aronia handlers failures articles.published  # inspect failed events and error details
dotnet aronia handlers replay articles.published    # replay parked events
```

Replayed events are handled before the events at the handler's cursor, so they run out of order. A replay that fails is parked again with its new error.

A handler whose operation waits too long for another one (`changesetBusy`, `entriesBusy` or `writeBusy`) doesn't use an attempt, so a long write by someone else never parks an event. `handlers ls` and the admin show what it waits on, and `handlers skip` moves it on. A replay that waits too long is parked again with the busy error and the same number of attempts, and the replays after it run. Replay it again once the other operation is done.

If a handler must not skip failed events, set `OnFailure = HandlerFailureMode.Block`. It retries until it succeeds or an operator skips it with `dotnet aronia handlers skip`.

Running `dotnet aronia doctor` flags both parked events and orphaned handler cursors left behind after removing or renaming a handler. Use `dotnet aronia handlers forget` to remove orphaned cursors.

## Restoring production databases safely

Outside production, a database restored into another environment suppresses outbound work until you run `dotnet aronia env adopt`. That includes webhooks, jobs, emails, and other outbound work, plus every event handler except those with `RunsWhenRestored = true`. A production host keeps outbound work on, handlers included, since a restore there is a recovery. This prevents a staging copy of production from re-announcing live articles.

A handler that only changes things inside the database can set `RunsWhenRestored = true` to keep running there. Outside production, adopting moves every other handler's cursor to the end of the log and drops its failures, so events from before adoption are never handled. See [Environment sync](aronia:$sync).

## Testing handlers

By default the test host runs the web role only, so it does not run the background worker. Tests then run handlers directly with `RunEventHandlersAsync` and then run queued jobs separately with `JobScheduler.RunPendingAsync`. Pass `Aronia:Roles = web,worker` in the configuration to run the worker loop on the fake clock instead. See [Test your site](aronia:$testing).
