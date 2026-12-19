An Aronia deployment keeps its state in two places: the database and the blob store. This guide covers what to back up, how to restore it, and how to make a copy of production for staging, either from a backup or with environment sync.

The commands here are for PostgreSQL. A site on SQLite makes its own copies of the database, and restores them another way: see [Keep a small site in SQLite](aronia:$sqlite). The blob store, restored mode, and staging copies work the same for both.

## What to back up

| What | Where it lives | Why |
|---|---|---|
| The PostgreSQL database | Your database server | Content, drafts, history, changesets, the schema, users, passkeys, tokens, webhooks, jobs, the event log, and the search index. |
| The blob store | The S3 bucket, Azure container, or folder you configured | Uploaded files and cached image transforms. The database refers to them but doesn't contain them. |
| Configuration secrets | Your deployment's environment or secret store | Values Aronia reads from configuration and never writes to the database. |

The database holds more than content. Everything Aronia keeps lives in one PostgreSQL schema, `aronia` by default, including keys you might expect to find elsewhere:

- The ASP.NET Core Data Protection key ring (`data_protection_keys`), which protects sign-in cookies and form tokens. If you moved it elsewhere with a `PersistKeysTo…` call, back that up too.
- The keys that sign pagination cursors and image transform URLs (`system_keys`), unless you set `Aronia:Query:CursorKey` or `Aronia:Media:SigningKey`.
- The signing secrets of webhooks created through the API or CLI.

Back up the whole database rather than only the `aronia` schema, so your own tables (if you keep any alongside Aronia's) are included.

Keep these configuration secrets in your secret store (see the [Configuration reference](aronia:$configuration)):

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

`pg_dump` takes a consistent snapshot while the host keeps running. The custom format is compressed and lets `pg_restore` restore it selectively:

```sh
pg_dump --format=custom --file=aronia-$(date +%F).dump "postgresql://aronia:…@db.example.com/aronia"
```

With Postgres in a container, run it there:

```sh
docker exec <postgres container> pg_dump -U aronia -d aronia --format=custom > aronia-$(date +%F).dump
```

Use the `pg_dump` of the server's major version (18) or newer. A managed database's snapshots or point-in-time recovery work just as well, since they cover the whole database.

## Back up the blob store

Copy the blob store after the database dump, not before. A file uploaded between the two is then in the copy even if the dump doesn't need it, while the other order can leave the dump referring to a file the copy lacks.

Keep blob backups at least as long as database backups. The `blobs.collect` job deletes unreferenced files older than `Aronia:Media:BlobGracePeriod` (one day by default, counted from the last time the file was uploaded). Without matching retention, an older database backup can refer to files the live store no longer has. Bucket versioning in S3, or soft delete in Azure, covers this without separate copies.

For files on disk, back up the folder you passed to `UseFileSystemBlobs` (with Docker, the volume mounted there).

## Restore

Restore into an empty database, then start the host:

```sh
createdb -h db.example.com -U postgres --owner=aronia aronia_restored
pg_restore --no-owner --role=aronia --dbname="postgresql://postgres:…@db.example.com/aronia_restored" aronia-2026-12-14.dump
```

`--owner` and `--role` assign the database and restored tables to the user the host connects as (`aronia` here). `--no-owner` drops the owners recorded in the dump, which matters when usernames differ between servers. If you use vector search, the target server needs the pgvector extension. If site-only hosts connect as a read-only user, run its grants again (see [Serve the site from site-only hosts](aronia:$site-only-hosts)).

Then restore the blob store to the location the host is configured with, and start the host. At startup it runs any system migrations the backup lacks and applies the schema plan, as on any start. If the backup came from a newer version of Aronia than the host you're starting, startup refuses it unless `Aronia:Storage:AllowNewerDatabase` is set (see [Configuration](aronia:$configuration)).

A restore into the same environment, such as production after a failure, is a recovery: the host carries on as before, webhooks and jobs included. Purge your CDN afterward, because the restored content might differ from what it cached.

## Copy production to staging from a backup

Each database remembers which environment it belongs to. The first host to start against a new database stamps it with its `Aronia:Environment` (`development`, `test`, `staging`, or `production`) and `Aronia:EnvironmentName` (lowercase letters, digits, and dashes; the kind when unset). A host whose name or kind differs from the stamp finds the database **restored** and logs a warning naming both.

So restoring a production dump into staging needs nothing special, as long as the staging host is configured as staging:

```text
Aronia__Environment=staging
Aronia__EnvironmentName=staging-eu
Aronia__Identity__Issuer=https://cms.staging.example.com
Aronia__Sites__main__Origin=https://staging.example.com
```

Site origins and the issuer come from configuration, never from the database, so nothing in the copy points to production's hostnames. Configured webhooks (`Aronia:Webhooks:Endpoints`) come from staging's configuration too.

:::callout{tone=warning title="Set the environment on every non-production host"}
A host without `Aronia:Environment`, whose ASP.NET Core environment isn't `Development`, `Staging`, `Test`, or `Testing`, counts as production. A production host never holds work back: it reports the database as restored and goes on sending webhooks and email. Check the setting before starting a host on a copy of production.
:::

### What restored mode holds back

Until you adopt the copy, a non-production host on it runs in restored mode:

- Webhooks (configured and created through the API) send nothing.
- Jobs are neither queued nor run. A job you run by hand is queued and waits.
- Event handlers wait, unless their definition sets `RunsWhenRestored = true`.
- Email isn't sent: invitations by email are refused, and recovery requests wait.
- The embedding provider isn't called, so vector searches rank by full text alone.
- Environment sync's blob fall-through fetches nothing, and `sync files` is refused.

Content, the Query API, publishing, scheduled publishing, plan runs, and the full-text search index work as usual, since they touch only this database.

Readiness turns unhealthy once a held-back event waits longer than `Aronia:Health:MaxOutboxLag` (10 minutes by default). `dotnet aronia doctor` reports it under "outbox". A load balancer that gates on `/health/ready` takes the copy out after the first publish, so adopt promptly or point the probe at `/health/live`. `dotnet aronia env status` shows the database's identity alongside the host's, and `dotnet aronia doctor` warns while the copy is restored.

Restored mode holds back outbound work, not sign-ins. Until the copy is adopted, it accepts production's tokens and sessions, so keep it where only production users can reach it.

### Sign in to the copy

Adopting needs the `settings.manage` permission (the `admin` role has it) and a token with the `admin` scope. Production's passkeys don't work on staging's domain, so the simplest way in is a recovery link printed on the staging server, with the host command from [Deploy Aronia to production](aronia:$deploy):

```sh
docker exec <staging cms container> dotnet MySite.Cms.dll recovery-link you@example.com
```

Open the link, register a passkey for the staging domain, and sign the CLI in with the admin scope:

```sh
dotnet aronia login --env staging --admin
```

You can also sign in with a personal access token from production that has the `admin` scope (`dotnet aronia login --env staging --token -`), since the copy accepts it until it is adopted. Revoke it on staging once you have signed in another way.

### Adopt the copy

`dotnet aronia env adopt` stamps the database with the host's name, kind, and a new ID, and turns outbound work on. On a non-production host, it first disables and clears what came with the copy:

- Webhooks created through the API are disabled, since their URLs were production's. Check each one, then turn it back on with `dotnet aronia webhooks update <id> --enabled true`.
- Deliveries not yet sent are dropped. The webhook consumer and every outbound handler (those without `RunsWhenRestored`) move to the end of the event log, with recorded failures cleared and queued job inputs wiped, so nothing from before adoption goes out.
- Queued and running job runs fail, and pending recovery requests are cleared.
- The credentials that came with the copy are revoked: every API token, OAuth connection, and session, every service client's secret, and every invitation and recovery link not yet used. The token making the call stays, with its connection and session, so you aren't locked out. Passkeys and passwords stay, so users can sign in again.

Pass `--keep-credentials` to keep the credentials, for a copy that the same users and services should keep using.

Adopting outside production requires confirmation. In a terminal, the CLI prompts for confirmation; in a script, run a dry run first to see the counts and get a confirmation token:

```sh
dotnet aronia env adopt --env staging --dry-run
dotnet aronia env adopt --env staging --confirm <token>
```

On a production host, adopting only stamps the database again and turns nothing off: its webhooks, jobs, and credentials are production's own.

### Personal data

A restored dump holds everything production holds, personal data included: entry fields marked `[PersonalData]`, and the user accounts with their email addresses. Aronia doesn't scrub a restored database. If staging shouldn't hold that data, don't restore a dump there; pull the content with environment sync instead.

## Or copy content with environment sync

[Environment sync](aronia:$sync) copies content rather than the database. A staging host with its own database pulls content through production's change feed:

```sh
dotnet aronia sync pull --env staging --from production --scrub
```

Compared with restoring a dump:

- `--scrub` has the source replace every `[PersonalData]` value before it leaves production. Outside development, `Aronia:Sync:RequireScrub` is on by default, and an unscrubbed read also needs the `sync.readPersonalData` permission, which `admin` doesn't include.
- Users, tokens, identity, and secrets are never part of the feed, so staging keeps its own users and nothing needs adopting.
- Files are fetched from production when first needed, rather than copied up front. `dotnet aronia sync files --env staging --from production` fetches all of them at once.
- Later pulls are incremental, from where the last one stopped.

A dump is the right tool for disaster recovery and for reproducing a problem exactly. Sync is the better tool for keeping staging's content fresh.
