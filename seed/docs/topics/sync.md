Aronia includes built-in tools to move content between environments: pulling fresh production content down to staging, pushing prepared content upward, or restoring a database backup. Privacy scrubbing is forced by `--scrub`, by `RequireScrub` outside `development`, or when the reader lacks `sync.readPersonalData`; outbound-safety guards apply automatically.

## Environment sync (`pull` and `push`)

Entries carry permanent UUIDs: a UUIDv7 when one is generated (an explicit `Id` overrides it), and, for [plans](aronia:$plans), deterministic UUIDv5 for keyed steps without an explicit `Id`. Because IDs stay fixed across environments, Aronia syncs incrementally through its change feed instead of dumping and overwriting entire databases.

### Pulling content from a source environment

Configure trusted source environments on the target host under `Aronia:Sync:Sources` using a read-only `content:read` token of the source. The token's user must be able to read every site there: Aronia refuses a token limited to some sites, because the content it leaves out would look deleted.

```json
{
  "Aronia": {
    "Sync": {
      "Sources": {
        "production": {
          "Url": "https://cms.example.com",
          "Token": "ars_…"
        }
      }
    }
  }
}
```

Pull incremental changes since the last checkpoint into the target environment:

```sh
dotnet aronia sync pull --env staging --from production --scrub
```

Pulled changes land in a sync [changeset](aronia:$changesets) and publish when complete, or wait for human approval if the target's approval policy requires it. If a previous sync changeset is still pending and the sync actor cannot read the sites it touches, sync refuses with `syncChangesetWaiting`; someone who reads those sites must publish or abandon the pending changeset first, then sync again.

`sync.sources` reports `caughtUp: true` once the last sync read the source's feed to its end, and keeps it true after that changeset publishes; it is `false` while more pages remain, after an abandoned or failed changeset, when an empty changeset is removed, or after a reset.

:::callout{tone=note title="New parents in sync"}
A page may move under a parent that the same sync changeset creates: the new parent and the moved page arrive together and publish together. The same applies to `push`.
:::

If the target modified an entry since the last sync, Aronia flags it as a conflict and leaves the target's version untouched unless you pass `--theirs`. A pull and a push with the same environment share what was last synced, so content written by one direction isn't reported as changed by the other. Pass `--reset` to re-read from the start of the source's feed, for example after the source was restored.

:::callout{tone=note title="References to deleted entries"}
If an entry refers to one that is deleted in the target, sync keeps the reference. An optional reference reads as `null` until the entry is restored. An entry whose required reference is deleted there is left out and reported as `invalid`.
:::

Entries new to the target keep the date they were first published at the source so listings sorted by `publishedAt` match in both environments. This requires the `content.backdate` permission on the target without grant limits (the local developer has it; `admin` does not). Without `content.backdate`, copied entries are dated when they publish on the target. The same rule applies to `push`.

:::callout{tone=note title="Entries with no published language"}
An entry with no published language at the source arrives the same way: its shared fields are published and no language is. A new page like this sits at the top level of the target's tree until a language is published at the source, then moves to its place. The same applies to `push`.
:::

Referenced assets' files are not copied up front. Each file is fetched from the source the first time it is needed, checked against its SHA-256, and kept (set `ReadToken` on the source config if the source site is private). This **blob fall-through** requires the source to stay reachable.

When the source is going away (for example, when you [move a site to another database](aronia:$sqlite)), run `dotnet aronia sync files --from production` to fetch every remaining file at once. It fetches only files still used by an asset, reports fetched and failed files, and counts what remains across every source; running it again retries only what is left.

A file is first fetched directly with `ReadToken`. Only when the source answers `403` (a members-only file) does it fall back to the signed URL from the source's change feed using `Token`, so that token must be able to read it or the file is reported `refused`. Image sizes and formats are not fetched; the target renders them from the source files.

### Pushing changes to another environment

Push changes made locally or in staging to another environment as a changeset for review:

```sh
dotnet aronia sync push --env staging --to production
```

A target with a non-empty `Aronia:Sync:PushFrom` accepts pushes only from the environments it lists, by `Aronia:EnvironmentName` or by database id. With none listed, only a `development` target takes pushes, and it takes them from anyone. Set this on the target:

```json
{
  "Aronia": {
    "Sync": { "PushFrom": ["staging"] }
  }
}
```

As an environment variable, it is `Aronia__Sync__PushFrom__0=staging`. A push from any other environment is refused with `syncPushNotAccepted`. The name and id are what the sender says about itself; the token still decides whether the push is allowed.

Missing asset blobs are uploaded first. The source environment reads each file through the Authoring API, so public and restricted files follow the same path and no signed URL appears in the output. If a file cannot be read by the token or no longer exists, the push stops and reports why.

A `development` target is the only one a finished push may publish directly, and only when the actor has `content.publish` and no approval is required (or one already covers the changeset); otherwise it waits for approval like any other target. Non-development targets (staging, production, test) never publish on finish. If a previous sync changeset is still pending and the sync actor cannot read the sites it touches, sync refuses with `syncChangesetWaiting`; someone who reads those sites must publish or abandon the pending changeset first, then sync again.

References to entries deleted in the target follow the same rule as pulling: sync keeps them. An optional one reads as `null` until the entry is restored, and an entry whose required reference is deleted there is left out and reported as `invalid`.

## Scrubbing personal data (`[PersonalData]`)

Mark fields holding personal information (emails, phone numbers, contributor addresses) with `[PersonalData]` in your C# [content model](aronia:$content-model):

```csharp
[Entry("person")]
public sealed partial record Person : IEntry
{
    [Title]
    public required string Name { get; init; }

    [PersonalData(Placeholder = "user-{hash}@example.invalid"), Format(TextFormats.Email), Unique]
    public required string Email { get; init; }
}
```

When syncing with `--scrub`, the **source** replaces `[PersonalData]` values before they leave the host. A declared `Placeholder` is used first, for required and optional fields alike. Otherwise, required text or slug fields become `scrubbed-{8 hex}`. Optional fields become `null` (or empty lists), or their declared default when they can't be `null`. The `{hash}` in a placeholder expands deterministically per entry and field so `[Unique]` constraints still pass.

A computed value that reads personal data needs `[PersonalData]` too, or it is sent as it is; the build warns when it is missing (`ARN0041`).

At build time, the model analyzer (`ARN0029`) checks a declared placeholder with `{hash}` samples against `[Pattern]`, `[MinLength]`/`[MaxLength]`, and slug shape. It also checks that a `[Unique]` field's placeholder carries `{hash}`, and refuses required non-text fields without a value to scrub to. Without a placeholder, a required text or slug field with `[Pattern]` is refused. Without a placeholder, `scrubbed-{8 hex}` is only length-checked.

:::callout{tone=warning title="Scrubbing is forced outside development"}
Outside `development`, `Aronia:Sync:RequireScrub` defaults to `true`. It scrubs `sync.changes` anyway, reporting `scrubbed`, unless `RequireScrub` is explicitly off and the reader holds the explicit `sync.readPersonalData` permission (which is not implied by `*` on `admin`).
:::

## Restoring production databases safely

On first startup against an empty database, Aronia stamps the database with the host's `Aronia:Environment` and `Aronia:EnvironmentName`. When you restore a production database backup into staging or local development, the host detects the mismatch and enters **restored mode**.

Restored mode pauses outbound work so a staging restore does not email live users or trigger production webhooks. On a host other than `production`, it holds back event handlers (unless marked `RunsWhenRestored = true`), outbound webhooks, jobs, the embedding provider and vector indexer, the admin assistant, and statistics counting, and sync's blob fall-through (including `sync files`). `sync pull` is refused. Email recovery requests are held and dropped when the copy is adopted, and emailed invitations are refused.

A `production` host does enter restored mode (`restoredOutboundOn`). It logs a warning about the mismatched stamp. Its policy keeps outbound work on, so webhooks, jobs, email, and the embedding and vector work continue.

Check status with `dotnet aronia env status`. Once ready to activate the copy under its new identity, run:

```sh
dotnet aronia env adopt --env staging
```

Outside `production`, adopting stamps the new environment identity, disables restored API webhooks, drops unsent deliveries, fails queued and running job runs, clears recovery requests, and revokes copied credentials. It also clears stored job-run and finished plan-run inputs and their stored plans, service client secrets, and unused invitation and recovery links. The caller's token, its ancestry, connection, session, and client are kept. Pass `--keep-credentials` to keep copied credentials.

## Resetting test environments

On `development` or `test` hosts (`Aronia:Environment=test`), `dotnet aronia reset` deletes all content and re-applies your seed plan while keeping users, passkeys, and tokens intact. Before deleting anything, it checks the seed plan against an empty database (`plans.check` with `empty: true`): if the plan has problems, the reset stops with exit code 5 and deletes nothing. `--no-seed` skips that check. Resetting emits a `content.reset` event across all sites and locales so revalidation webhooks clear front-end caches and sync/feed cursors invalidate cleanly. `staging` and `production` hosts unconditionally refuse resets.
