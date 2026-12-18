Your application code can react to lifecycle events in Aronia, such as an article being published, an entry being deleted, or a changeset being scheduled. Keep one principle in mind: **handlers decide, jobs do the work.** A handler looks at an event and decides what should happen; slow or outbound work goes into a [job](aronia:$jobs), which has retries, a timeout, and a run record.

## Event handlers

An **event handler** runs asynchronously on the background worker after a transaction commits. It cannot block or change the write that triggered it, because validation rules belong in the domain core. Each handler declares the event types it subscribes to and can filter by site, content type, or locale:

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

A handler and a job can't share a name, since both act as `system:{name}`. The [events reference](aronia:$events) lists every event type and its payload record (`EntryPublishedPayload` here, read with `e.Payload<T>()`).

Each handler tracks its own cursor in the event log, so a slow or failing handler never stalls any other handler.

## Definition options

`EventHandlerDefinition(Name, Events)` takes:

| Option | Default | What it does |
|---|---|---|
| `Name` | (required) | 1 to 100 characters without spaces. Its cursor is stored under the name, so renaming a handler makes a new one. |
| `Events` | (required) | Event types: exact (`entry.published`), a prefix (`entry.*`), or `*`. |
| `Sites`, `Types`, `Locales` | empty (all) | Filters. An event that names no site, content type, or locale passes them (see the [events reference](aronia:$events)). |
| `StartAt` | `HandlerStart.End` | Where a new handler starts reading the log (below). |
| `MaxAttempts` | 5 | Attempts at a failing event before it is parked. |
| `OnFailure` | `HandlerFailureMode.Park` | `Park` moves on after the last attempt; `Block` retries until the event succeeds or is skipped. |
| `Timeout` | 30 seconds | How long handling one event can take. |
| `IncludeOwnEvents` | `false` | Whether the handler gets events its own writes caused (below). |
| `RunsWhenRestored` | `false` | Whether it runs on a restored database before it is adopted (below). |
| `Description` | `""` | Shown by `dotnet aronia handlers ls` and in the admin. |

The loop itself is configured under `Aronia:EventHandlers` (see [Configuration](aronia:$configuration)): `Enabled`, `Interval` (how often it looks for events when nothing wakes it, 5 seconds), `BatchSize` (100), and `SlowAfter` (5 seconds).

## Where a handler starts

A handler gets its cursor the first time a host that declares it starts. With `StartAt = HandlerStart.End`, the default, it starts at the end of the log and handles only events from then on.

With `StartAt = HandlerStart.Beginning`, it starts at the beginning instead: a backfill over every event still in the log, then on to new ones. Use it for a handler that builds something from the whole history, such as a feed or a custom search index:

```csharp
public static EventHandlerDefinition Definition => new("feed.build", ["entry.published", "entry.unpublished"])
{
    StartAt = HandlerStart.Beginning,
};
```

Audit-class events are retained permanently, while draft-class events (such as `entry.draftSaved`) are deleted after 90 days, so a backfill doesn't see older ones. `StartAt` applies only to a handler without a cursor: changing it later does nothing, and renaming the handler starts a new one from where `StartAt` says.

## What a handler gets

`HandleAsync` gets the event (`LoggedEvent e`, the record as `e.Event`) and an `EventHandlerContext`:

- `Event` and `Definition`: the event and the handler's declaration.
- `Jobs`: an `IJobQueue` that queues job runs in the handler's transaction.
- `Session`: that transaction. Whatever is written in it commits together with the cursor moving past the event, or not at all. After its first write, it holds back every consumer of the event log until it commits, so keep what follows short.
- `Services`: the services of this event's scope. The handler itself is resolved from it, so its constructor can take services.
- `Clock`: the host's `TimeProvider`.
- `Attempt`: which attempt at this event this is, 1 the first time.
- `IdempotencyKey`: `{handler name}:{event id}` (the ID without hyphens), the same on every attempt.
- `ExecuteAsync(operation, ct, idempotencyKey)`: runs an operation as the handler (below).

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

When a handler queues a job, the job insert commits in the same database transaction that advances the handler's event-log cursor. If the process crashes mid-flight, both roll back and the event is handled again, so the job is queued **exactly once**. A handler itself runs **at least once** per event: side effects performed directly inside it have no transactional guarantee, and an HTTP call could fire twice.

Keep handlers fast. A handler running longer than 5 seconds logs a warning, and one that reaches its timeout fails with a message telling you to move the work into a job.

## Writing content from handlers

A handler changes content only through the [operation catalog](aronia:$apis), with `context.ExecuteAsync(…)` and the operation types from `Aronia.Operations.*`. It runs as `system:{name}`, which can only read content until you grant it roles in `Aronia:Access:Grants` (see [Security](aronia:$security)). All core validation rules apply.

The operation runs and commits in its own transaction, so it isn't rolled back if the handler fails later, and a retry would run it again. Pass the context's idempotency key, and a repeat returns the first result instead of acting twice:

```csharp
public async Task HandleAsync(EventHandlerContext context, LoggedEvent e, CancellationToken ct)
{
    await context.ExecuteAsync(
        new UpdateEntry { Entry = e.Event.EntryId!.Value, Set = new JsonObject { ["reviewStatus"] = "new" } },
        ct, context.IdempotencyKey);
}
```

On [SQLite storage](aronia:$sqlite), which has one writer at a time, an operation that runs after the handler has queued a job (or written in its session) joins the handler's transaction instead. It is then rolled back if the handler fails. Later operations see what it wrote, but the site's reads (`SiteReader`, the Query API) don't until the handler is done.

A handler doesn't get the events its own writes cause, nor those of the jobs it queued: a handler that edits entries on `entry.draftSaved` would otherwise feed itself. Set `IncludeOwnEvents = true` if it should get them, and make sure it stops.

## Failure handling and parked events

When a handler throws on an event, Aronia retries it after 30 seconds, doubling with each attempt (60 s, 120 s …, at most an hour apart). Meanwhile the handler waits at that event, so its events stay in order; other handlers continue. After `MaxAttempts` attempts (5 by default) the event is **parked** and the handler moves on to newer events. Inspect and retry parked events from the [CLI](aronia:$cli) or the admin (System → Event handlers):

```sh
dotnet aronia handlers ls                           # list handlers, cursor lag, and failures
dotnet aronia handlers failures articles.published  # inspect failed events and error details
dotnet aronia handlers replay articles.published    # replay parked events
```

Replayed events are handled before the events at the handler's cursor, so they run out of order. A replay that fails is parked again with its new error.

If a handler must never skip an event, set `OnFailure = HandlerFailureMode.Block`. It retries until it succeeds or an operator explicitly skips it with `dotnet aronia handlers skip`. Running `dotnet aronia doctor` flags both parked events and orphaned handler cursors left behind after removing or renaming a handler; `dotnet aronia handlers forget` removes them.

## Restoring production databases safely

A database restored into another environment suppresses event handlers, webhooks, jobs, emails, and other outbound work until you explicitly run `dotnet aronia env adopt`, so a staging copy of production never re-announces live articles. A handler that only changes things inside the database can set `RunsWhenRestored = true` to keep running there. Outside production, adopting moves every other handler's cursor to the end of the log and drops its failures, so events from before adoption are never handled. See [Environment sync](aronia:$sync).

## Test a handler

The test host doesn't run the worker, so tests run the handlers directly, followed by the jobs they queued: see [Test your site](aronia:$testing).
