Your application code can react to lifecycle events in Aronia, such as an article being published, an entry being deleted, or a changeset being scheduled. Keep one principle in mind: **handlers decide, jobs do the work.**

## Event handlers

An **event handler** runs asynchronously on the background worker after a transaction commits. It cannot block or mutate the write that triggered it, because validation rules belong in the domain core. Each handler declares the event types it subscribes to and can optionally filter by site, content type, or locale:

```csharp
public sealed class OnArticlePublished : IEventHandler
{
    public static EventHandlerDefinition Definition =>
        new("articles.announce", ["entry.published"]) { Types = ["article"] };

    public async Task HandleAsync(EventHandlerContext context, LoggedEvent e, CancellationToken ct)
    {
        var published = e.Payload<EntryPublishedPayload>();
        var paths = published.Routes.Select(r => r.Path).ToList();
        await context.Jobs.QueueAsync<AnnounceArticle, AnnounceInput>(
            new(e.Event.EntryId!.Value, paths), new() { Key = $"article:{e.Event.EntryId}" }, ct);
    }
}
```

Each handler tracks its own cursor in the event log, so a slow or failing handler never stalls any other handler. Newly registered handlers start at the tail of the log and process future events rather than replaying history.

## Jobs

A **job** executes side effects such as outbound HTTP requests, emails, or external syncs. Jobs support retries, timeouts, inspectable run logs, and strongly typed input payloads:

```csharp
public sealed record AnnounceInput(Guid Entry, IReadOnlyList<string> Paths);

public sealed class AnnounceArticle(HttpClient http) : IJob<AnnounceInput>
{
    public static JobDefinition Definition => new("articles.announce", null);
    public static JsonTypeInfo<AnnounceInput> InputType => SiteJson.Default.AnnounceInput;

    public async Task<JsonNode?> RunAsync(JobContext context, AnnounceInput? input, CancellationToken ct)
    {
        await http.PostAsJsonAsync("https://chat.example.com/hooks/news",
            new { text = $"New article: https://www.example.com{input!.Paths[0]}" }, ct);
        return null;
    }
}
```

Register both in your CMS host startup:

```csharp
builder.AddAronia(cms => cms
    // …
    .AddEventHandler<OnArticlePublished>()
    .AddJob<AnnounceArticle, AnnounceInput>());
```

## Why separate handlers from jobs?

When a handler queues a job, the job insert commits in the exact same database transaction that advances the handler's event-log cursor. If the process crashes mid-flight, both roll back and the event replays cleanly, giving you **exactly-once job enqueueing**. Side effects performed directly inside a handler have no transactional guarantee: an HTTP call could easily fire twice.

Keep handlers fast. A handler running longer than 5 seconds logs a warning, and hitting the timeout (30 seconds by default) fails with a prompt to move the work into a job instead.

## Failure handling and parked events

When a handler throws on an event, Aronia retries it with exponential backoff while pausing that handler so events stay strictly ordered. After exhausting its attempts (5 by default), the event is **parked** and the handler continues processing newer events. Inspect and retry parked events from the [CLI](aronia:$cli):

```sh
dotnet aronia handlers ls                          # list handlers, cursor lag, and failures
dotnet aronia handlers failures articles.announce  # inspect failed events and error details
dotnet aronia handlers replay articles.announce    # replay parked events
```

If a handler must never skip an event, set `OnFailure = HandlerFailureMode.Block`. It will retry until it succeeds or an operator explicitly skips it with `dotnet aronia handlers skip`. Running `dotnet aronia doctor` flags both parked events and orphaned handler cursors left behind after removing a handler from code.

## Writing content from handlers and jobs

Handlers and jobs modify content strictly through the [operation catalog](aronia:$apis) via `context.ExecuteAsync(…)`, authenticated as `system:{name}`. That system actor is read-only by default until you grant it additional permissions in `Aronia:Access:Grants`, and all core validation rules apply. Handlers automatically ignore events emitted by their own writes, preventing accidental infinite loops.

## Restoring production databases safely

A database restored into another environment suppresses event handlers, webhooks, emails, and other outbound work until you explicitly run `dotnet aronia env adopt`. That guarantees a staging copy of production never re-announces live articles.

You can also trigger a job manually with JSON input: `dotnet aronia jobs run articles.announce --input @input.json`.
