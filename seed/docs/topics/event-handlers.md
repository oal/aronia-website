Your site's own code can react to what happens in Aronia: an article published, an entry deleted, a changeset scheduled. The rule to keep in mind: **a handler decides, a job does.**

## Event handlers

An **event handler** runs on the worker after a change commits. It can't stop or alter the write that caused it: rules stay in the core. It declares the events it handles and, optionally, the sites, content types and locales it cares about:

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

Each handler keeps its own place in the event log, so a slow or broken handler holds back only itself. A new handler starts at the end of the log: it sees what happens from now on, not the past.

## Jobs

A **job** does the work: the HTTP call, the email, the image render. Jobs have retries, a timeout and a run record you can inspect. A job can take typed input:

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

Register both in the host:

```csharp
builder.AddAronia(cms => cms
    // …
    .AddEventHandler<OnArticlePublished>()
    .AddJob<AnnounceArticle, AnnounceInput>());
```

## Why the split

When a handler queues a job, the job is queued in the same transaction that moves the handler past the event. If the process dies halfway, both roll back and the event is handled again, so the job is queued **exactly once**. Work done directly in the handler has no such guarantee: an HTTP call made there may happen twice.

So keep handlers quick. A handler that runs longer than 5 seconds logs a warning, and one that reaches its timeout (30 seconds by default) fails with a message telling you to queue a job instead.

## When a handler fails

A failing event is retried with backoff while the handler waits, so events stay in order. After the last attempt (5 by default) the event is **parked** and the handler moves on. Parked events wait for you:

```sh
dotnet aronia handlers ls                          # every handler, its lag and failures
dotnet aronia handlers failures articles.announce  # what failed, and why
dotnet aronia handlers replay articles.announce    # try the parked events again
```

A handler that must never skip an event sets `OnFailure = HandlerFailureMode.Block`: it retries until it succeeds or someone runs `aronia handlers skip`. `aronia doctor` reports parked events, and handlers you removed from code but whose place in the log remains.

## Changing content

Handlers and jobs change content only through operations, like every other tool: `context.ExecuteAsync(…)` runs one as `system:{name}`. That actor may only read until you grant it more in `Aronia:Access:Grants`, and every rule applies to it. A handler skips the events its own writes cause, so a handler that edits on publish can't loop.

## Copies of production

A database restored from another environment doesn't run handlers (or webhooks, email and other outbound work) until you adopt it with `aronia env adopt`, so a staging copy never announces production's articles twice.

You can also queue a job by hand, with its input as JSON: `dotnet aronia jobs run articles.announce --input @input.json`.
