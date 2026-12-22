An Aronia deployment stores its state in two places: the database and the blob store. This guide shows what to back up, how to restore a backup, and how to create a staging copy from production using either a database dump or environment sync.

The database commands below target PostgreSQL. If you use SQLite, see [Keep a small site in SQLite](aronia:$sqlite) for database backup and restore commands. Blob storage, restored mode, and staging copies work the same way on both.

## What to back up

| What | Where it lives | Why |
|---|---|---|
| The PostgreSQL database | Your database server | Content, drafts, history, changesets, the schema, users, passkeys, tokens, webhooks, jobs, the event log, and the search index. |
| The blob store | The S3 bucket, Azure container, or folder you configured | Uploaded files and cached image transforms. The database refers to them but does not contain them. |
| Configuration secrets | Your deployment's environment or secret store | Values Aronia reads from configuration and never writes to the database. |

Everything Aronia stores lives in one PostgreSQL schema (`aronia` by default), including keys you might expect to find elsewhere:

- The ASP.NET Core Data Protection key ring (`data_protection_keys`), which protects sign-in cookies and form tokens. If you configured a different store with `PersistKeysTo…`, back that up as well.
- Signing keys for pagination cursors and image transform URLs (`system_keys`), unless you set `Aronia:Query:CursorKey` or `Aronia:Media:SigningKey`.
- Signing secrets for webhooks created via the API or CLI.

Back up the entire database rather than just the `aronia` schema so your own tables (if you keep any alongside Aronia's) are included.

Keep the following configuration secrets in your secret store (see the [Configuration reference](aronia:$configuration)):

- the connection string
- blob store credentials (`Aronia:Blobs:S3`, `Aronia:Blobs:Azure`)
- `Aronia:Email:Smtp:Password`
- OIDC providers' `ClientSecret`
- the `Secret` of webhooks declared under `Aronia:Webhooks:Endpoints`
- sync source tokens (`Aronia:Sync:Sources:{name}:Token`)
- the vector search `ApiKey`
- `Aronia:Query:CursorKey` and `Aronia:Media:SigningKey`, if you set them
- a headless front end's `ARONIA_REVALIDATE_SECRET`

## Back up the database

Use `pg_dump` to take a consistent snapshot while the host is running. The custom format compresses the dump and supports selective restores with `pg_restore`:

```sh
pg_dump --format=custom --file=aronia-$(date +%F).dump "postgresql://aronia:…@db.example.com/aronia"
```

If PostgreSQL runs in a container, run `pg_dump` inside it:

```sh
docker exec <postgres container> pg_dump -U aronia -d aronia --format=custom > aronia-$(date +%F).dump
```

Use `pg_dump` version 18 or newer to match the server's major version. Managed database snapshots and point-in-time recovery also work because they capture the entire database.

## Back up the blob store

Copy the blob store after taking the database dump, not before. That way, any file uploaded between the two steps is present in the blob copy, whereas copying blobs first can leave the database pointing to a file missing from the backup.

Keep blob backups at least as long as database backups. The `blobs.collect` job deletes unreferenced files older than `Aronia:Media:BlobGracePeriod` (one day by default, measured from the last upload). Without matching retention, restoring an older database backup can reference blobs that have since been deleted. S3 bucket versioning or Azure soft delete covers this without separate file copies.

For local disk storage, back up the directory passed to `UseFileSystemBlobs` (or the mounted volume in Docker).

## Restore

Restore the dump into an empty database before starting the host:

```sh
createdb -h db.example.com -U postgres --owner=aronia aronia_restored
pg_restore --no-owner --role=aronia --dbname="postgresql://postgres:…@db.example.com/aronia_restored" aronia-2026-12-14.dump
```

The `--owner` and `--role` flags assign the database and restored tables to the host's database user (`aronia` here), while `--no-owner` strips original ownership from the dump so restores work across servers with different usernames. If you use vector search, ensure the target database has the `pgvector` extension enabled. If site-only hosts connect as a read-only user, re-apply its grants afterward (see [Serve the site from site-only hosts](aronia:$site-only-hosts)).

Next, restore the blob store to its configured location and start the host. On startup, Aronia runs any pending system migrations and applies the schema plan. If the backup came from a newer version of Aronia than the host binary, startup fails unless `Aronia:Storage:AllowNewerDatabase` is enabled (see [Configuration](aronia:$configuration)).

Restoring into the original environment, such as recovering production after an outage, resumes normal operation immediately (including webhooks and jobs). Purge your CDN afterward so visitors do not receive stale cached pages.

### Restore on another database server

The same steps move a database to another PostgreSQL server. Stop the host before you make the final dump, so that nothing is written to the old database afterward, and keep every host stopped until `pg_restore` has finished: the first CMS host to start adjusts the event log to the new server. Webhooks, event handlers, and search then continue where they were when the dump was made. With a large event log, that first start takes a little longer (a few seconds for 500,000 events), and the host logs a warning with the number of events and consumers it adjusted.

Consumers that keep a cursor of their own must start over, because the change feed refuses cursors from the old server with `badCursor`:

- Static builds that read the [change feed](aronia:$query-api) need one full build. The Astro loader does this by itself.
- Environments that sync from this one need `dotnet aronia sync pull --reset` once.

Environments this one pushes to need `dotnet aronia sync push --reset` once. If the new server had already been in use for longer than the old one, the old cursors keep working and nobody needs to start over.

## Copy production to staging from a backup

Every database records the environment it belongs to. On first startup against a new database, the host stamps it with `Aronia:Environment` (`development`, `test`, `staging`, or `production`) and `Aronia:EnvironmentName` (lowercase letters, digits, and dashes; defaults to the environment kind). When a host starts against a database whose stamp does not match its own identity, it enters **restored** mode and logs a warning naming both identities.

You can restore a production dump directly into staging as long as the staging host is configured with a staging identity:

```text
Aronia__Environment=staging
Aronia__EnvironmentName=staging-eu
Aronia__Identity__Issuer=https://cms.staging.example.com
Aronia__Sites__main__Origin=https://staging.example.com
```

Because site origins and the identity issuer live in configuration rather than the database, nothing in the restored database points to production hostnames. Webhooks declared under `Aronia:Webhooks:Endpoints` also come from staging's configuration.

:::callout{tone=warning title="Set the environment on every non-production host"}
A host without `Aronia:Environment` whose ASP.NET Core environment is not `Development`, `Staging`, `Test`, or `Testing` is treated as production. Production hosts never enter restored mode: they log a warning about the mismatched stamp and continue sending webhooks and emails. Verify `Aronia:Environment` before starting any non-production host on a copy of production.
:::

### What restored mode holds back

Until you adopt the copy, a non-production host runs in restored mode:

- Webhooks (both configured and API-created) send nothing.
- Jobs are neither queued nor run. Any job triggered manually stays queued.
- Event handlers wait unless their definition sets `RunsWhenRestored = true`.
- Email is disabled: email invitations are rejected, and recovery requests wait.
- The embedding provider is not called, so vector searches rank by full text alone.
- Environment sync's blob fall-through fetches nothing, and `sync files` is refused.

Content reads, the Query API, publishing, scheduled publishing, plan runs, and full-text search continue working normally because they only touch the local database.

Readiness (`/health/ready`) becomes unhealthy if a held-back event waits longer than `Aronia:Health:MaxOutboxLag` (10 minutes by default), which `dotnet aronia doctor` reports under "outbox". A load balancer gating on `/health/ready` will remove the instance after its first publish, so either adopt the copy promptly or point the probe at `/health/live`. Run `dotnet aronia env status` to compare the database stamp with the host's identity, or `dotnet aronia doctor` to check for restored-mode warnings.

Restored mode blocks outbound work, not authentication. Until you adopt the copy, it still accepts production tokens and sessions, so restrict network access to authorized users.

### Sign in to the copy

Adopting a database requires the `settings.manage` permission (included in `admin`) and a token with the `admin` scope. Because production passkeys are bound to the production domain, print a recovery link on the staging server using the host command from [Deploy Aronia to production](aronia:$deploy):

```sh
docker exec <staging cms container> dotnet MySite.Cms.dll recovery-link you@example.com
```

Open the printed link, register a passkey on the staging domain, and sign in with the CLI using the admin scope:

```sh
dotnet aronia login --env staging --admin
```

Alternatively, you can sign in with a production personal access token that has the `admin` scope (`dotnet aronia login --env staging --token -`), since restored copies accept production tokens until adopted. Revoke that token on staging after signing in another way.

### Adopt the copy

Run `dotnet aronia env adopt` to stamp the database with the host's identity, generate a new environment ID, and resume outbound work. On non-production hosts, adoption first clears and disables state copied from production:

- API-created webhooks are disabled because their URLs belong to production. Review each webhook and re-enable the ones you want with `dotnet aronia webhooks update <id> --enabled true`.
- Pending webhook deliveries are dropped. The webhook consumer and all outbound handlers (those without `RunsWhenRestored`) advance to the end of the event log, recorded failures are cleared, and queued job inputs are wiped so no pre-adoption work runs.
- Queued and running job runs are marked failed, and pending recovery requests are cleared.
- Copied credentials are revoked, including API tokens, OAuth connections, sessions, service client secrets, and unused invitations or recovery links. The token, connection, and session used to run `adopt` remain active so you stay signed in. Passkeys and passwords remain intact so users can sign in again.

Pass `--keep-credentials` if the same users and services should retain their copied tokens and sessions.

Adopting outside production requires confirmation. Interactive terminals prompt directly; in scripts, run a dry run first to inspect counts and get a confirmation token:

```sh
dotnet aronia env adopt --env staging --dry-run
dotnet aronia env adopt --env staging --confirm <token>
```

Running `adopt` on a production host only updates the database stamp and leaves webhooks, jobs, and credentials untouched.

### Personal data

A database dump contains all production data, including `[PersonalData]` fields and user accounts with email addresses. Aronia does not scrub restored dumps. If staging must not contain personal data, use environment sync instead of restoring a dump.

## Copy content with environment sync

[Environment sync](aronia:$sync) copies content without copying users, secrets, or infrastructure state. A staging host with its own database pulls content from production's change feed:

```sh
dotnet aronia sync pull --env staging --from production --scrub
```

Compared with restoring a dump:

- `--scrub` instructs production to redact `[PersonalData]` values before sending them. Outside development, `Aronia:Sync:RequireScrub` is enabled by default, and unscrubbed reads also require the `sync.readPersonalData` permission (not included in `admin`).
- Users, tokens, identity records, and secrets are excluded from the feed, so staging keeps its own users and requires no adoption step.
- Blobs are downloaded on demand when first requested instead of upfront. Run `dotnet aronia sync files --env staging --from production` to fetch all files immediately.
- Subsequent pulls are incremental, resuming from where the previous pull stopped.

Use a database dump for disaster recovery and reproducing exact database state. Use environment sync to keep staging content up to date.
