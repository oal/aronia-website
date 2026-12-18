A site rendered with `Aronia.Razor` usually runs in the same host as the CMS. You can also run the same app a second time as a **site-only host**: it serves the public site and nothing of the CMS. Use one when you want to:

- keep `/admin`, sign-in, `/api`, and `/mcp` off the public network, on a hostname only editors use;
- scale the site out, or restart it, apart from the CMS;
- let the site connect as a read-only database user.

A site-only host is for Razor sites. A headless front end (Astro, TanStack Start) is already a separate process that reads the Query API, so it needs nothing here.

Site-only hosts need PostgreSQL: on [SQLite storage](aronia:$sqlite), one process does everything.

This guide assumes the CMS host is set up as in [Deploy Aronia to production](aronia:$deploy).

## What a site-only host serves

Setting `Aronia:Roles` to `site` makes a host site-only. The role stands alone: `site,worker` or `site,web` stops the host at startup.

| Serves | Doesn't serve |
|---|---|
| The site's pages, page endpoints, `sitemap.xml`, `robots.txt`, and your app's own endpoints and static files | `/admin`, sign-in and OAuth, `/mcp`, and the Authoring API |
| Previews, under `/__aronia/preview` | The Query API and health checks at `/api` and `/health`: on this host those paths belong to the site |
| The Query API, images, and health checks, under `/__aronia` | Background work: webhooks, jobs, event handlers, scheduled publishing, and search indexing |

The host also changes nothing in the database. It doesn't run the system migrations or apply the schema plan, and it writes nothing while serving:

- A read or preview token used only here doesn't get its "last used" time updated.
- An image transform that isn't in the transform cache yet is made here and kept in memory (up to 64 MB, the most recently used), not written to the cache. If there is no capacity to encode an AVIF right now, it is sent as WebP and isn't queued.

The search index, scheduled publishing, and every other background task are the CMS host's work, so you still need one host with the `worker` role.

## 1. Create a database user that may only read

A site-only host can connect as the CMS's user, but it needs only `SELECT`. Once the CMS host has started against the database at least once (so the `aronia` schema exists), connect as the user that owns Aronia's tables, the one the CMS host connects as (`aronia_owner` here), and run:

```sql
CREATE ROLE aronia_site LOGIN PASSWORD '…';
GRANT USAGE ON SCHEMA aronia TO aronia_site;
GRANT SELECT ON ALL TABLES IN SCHEMA aronia TO aronia_site;
ALTER DEFAULT PRIVILEGES FOR ROLE aronia_owner IN SCHEMA aronia GRANT SELECT ON TABLES TO aronia_site;
```

The last statement grants `SELECT` on the tables a later Aronia version adds, as long as the owner creates them, which it does when the CMS host runs the new version's migrations. Aronia's own tests run a site-only host as a user with exactly these grants and check that it serves pages, page endpoints, feeds, search, images and their transforms, read tokens, and previews.

If you passed another schema to `UsePostgres(…, o => o.Schema = …)`, use that name. If your templates read your own tables (for example, with [EF Core](aronia:$ef-core)), grant `SELECT` on those too.

## 2. Configure the site-only host

Publish one build and run it twice, from the same image. Give both hosts the same database and the same blob store: the same S3 bucket or Azure container, or for files on disk the same folder (object storage is easier across machines).

The CMS host is configured as usual, with its own hostname and the site's origin:

```text
Aronia__Environment=production
Aronia__Identity__Issuer=https://cms.example.com
Aronia__Sites__main__Origin=https://www.example.com
Aronia__Sites__main__Indexable=true
```

The site-only host adds the role, connects as the read-only user, and names where the admin is:

```text
Aronia__Environment=production
Aronia__Roles=site
ConnectionStrings__aronia=Host=db;Database=aronia;Username=aronia_site;Password=…
Aronia__Sites__main__Origin=https://www.example.com
Aronia__Sites__main__Indexable=true
Aronia__Admin__Origin=https://cms.example.com
```

`Aronia:Admin:Origin` specifies which admin can show this site's previews in its preview pane (unset, it falls back to `Aronia:Identity:Issuer`). The site-only host doesn't need `Aronia:Identity:Issuer` itself, because it doesn't sign anyone in.

`Program.cs` stays the same: the role decides what `MapAronia()` maps. The host must render a site, though. With `Aronia:Roles=site` and no `AddRazorSite<App>()`, it stops at startup.

Then route `www.example.com` to the site-only hosts and `cms.example.com` to the CMS host. You can run as many site-only hosts side by side as you need. The admin's preview pane and the links that MCP's `preview_link` returns go to the site's origin automatically; set `Aronia:Admin:PreviewUrl` or `Aronia:Mcp:PreviewUrl` on the CMS host only to override that.

## 3. Share the keys

Both kinds of host sign and check the same things, so they need the same keys:

- **Cursor and image URL signing keys.** The CMS host creates them at startup and keeps them in the database (`system_keys`). A site-only host reads them and never creates one. Until they exist, it treats the database as unprepared and returns `503`. If you set `Aronia:Query:CursorKey` or `Aronia:Media:SigningKey` yourself, set the same values on every host.
- **ASP.NET Core Data Protection keys.** By default the CMS host keeps the key ring in the database (`data_protection_keys`) and creates the first key at startup. A site-only host reads the ring and never creates a key. If the CMS host keeps its keys elsewhere (with a `PersistKeysTo…` call), configure the site-only host the same way. Without a key, a site-only host logs an error, and pages with a form (antiforgery tokens) and visitor sign-in fail on it.

Data Protection also isolates apps by their application name, which defaults to the app's content root path. Hosts run from the same image share it. If you run them from different folders, call `SetApplicationName(…)` with the same name on both.

## 4. Probe the right health endpoints

On a site-only host, `/health/live` and `/health/ready` are ordinary site paths. Probe these instead:

- `GET /__aronia/health/live`: the process responds.
- `GET /__aronia/health/ready`: the database responds and is ready for this build.

Keep probing the CMS host at `/health/live` and `/health/ready`.

A site-only host's readiness doesn't wait for workers or check event consumers. It reports:

| State | When | Status |
|---|---|---|
| Healthy | The database responds and has applied this host's content model. | `200` |
| Degraded | The database has applied a different content model, newer or older, during a deploy. | `200` |
| Unhealthy | The database doesn't respond, no CMS host has prepared it yet, it lacks a system migration this build needs, or it has applied a content model this build can't read. | `503` |

## 5. Deploy the CMS host first

A site-only host checks every ten seconds which content model the database has applied, so the hosts can be deployed in either order. The CMS host first is the better order, and the only one that works when the Aronia version changes:

| The site-only host's build is | Pages |
|---|---|
| The same as the CMS host's | Served as usual. |
| Newer (it was deployed first) | Read as they were stored, until the CMS host has applied the new schema plan. |
| Older (it wasn't deployed yet) | Served. A page of a type it doesn't know returns `503`, never `404`. If a field it reads was removed, its pages aren't cached. |
| Applied a content model this build can't read | `503` with `Retry-After` until the matching host is deployed. |
| Of a newer Aronia version with a system migration the database doesn't have | `503` with `Retry-After` until the CMS host has started on the new version and migrated the database. |

So on each release:

1. Deploy the CMS host and wait until `/health/ready` is healthy.
2. Deploy the site-only hosts.
3. If templates changed, purge your CDN. Publishing content needs no such purge, as described below.

See [Upgrade Aronia](aronia:$upgrading) for the rest of a version upgrade.

## Caching across replicas

A site-only host keeps no page cache in memory, so replicas never disagree about a page. The only thing each keeps in memory is the image transforms it made itself.

Pages include `Cache-Tag` and `Cache-Control` headers for a shared cache in front of them. By default, a page anyone can view sends `public, max-age=0, s-maxage=31536000, stale-while-revalidate=60`, so a CDN keeps it until a purge. To purge it on publish, register a `revalidate` [webhook](aronia:$webhooks) on the CMS host that sends the affected cache tags to something that purges your CDN by tag, such as a small worker at your CDN. The CMS host's worker sends it once per publish, however many site-only hosts there are. `Aronia.Razor` has no built-in revalidation endpoint, since it has no page cache to purge.

If nothing purges your CDN, shorten `s-maxage` with `CacheControl` in `AddRazorSite<App>(site => …)`, or the CDN serves old pages after a publish.
