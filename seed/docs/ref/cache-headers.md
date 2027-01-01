Every response built from published content includes headers that specify cache lifetime and the content items it depends on. This page lists the cache headers and tags Aronia sends, by response type, and the settings that change them. [Caching](aronia:$caching) explains the three places a page can be cached, and [Put a CDN in front](aronia:$cdn) has the CDN setup steps.

## `Aronia.Razor` pages

| Response | `Cache-Control` |
|---|---|
| A page, a redirect, a `404` or `410` that read content | `public, max-age=0, s-maxage=31536000, stale-while-revalidate=60` |
| A page, `/sitemap.xml`, or `/robots.txt` in preview | `private, no-store` |
| A page read for a signed-in visitor (with or without visibility groups), from a private site, or whose reads hit restricted content | `private, max-age=0` |
| A members-only page the visitor isn't allowed to see | `private, no-store` |
| An error, a response that read no content, or a request to a hostname that isn't the site's | `no-store` |
| A page endpoint (`{page}/{name}`) | As its page |
| `/sitemap.xml` | `public, max-age=0, s-maxage=3600, stale-while-revalidate=60` |
| `/robots.txt` | `public, max-age=0, s-maxage=3600` |

The `/sitemap.xml` and `/robots.txt` values above apply on the site's origin, with a configured origin for the locale. A private site's sitemap is `private, max-age=0`; off-origin or no-origin requests are `no-store`, because their URLs then come from the request, and a preview is `private, no-store`. When a site is served per host name or its paths don't name the locale, they also send `Vary: Host`, because each hostname has its own.

A whole-page `private` or `no-store` header set by your own code or template is preserved on allowed statuses (200, 300-308, 404, 410). A 5xx answer becomes `no-store`, and a named `private` header on a personal read is rewritten to `private, max-age=0`. Aronia doesn't look at a header meant for CDNs alone, such as `CDN-Cache-Control` or `Surrogate-Control`. If your app sets one, leave it off every response whose `Cache-Control` is `private` or `no-store`: a CDN that prefers that header would otherwise store previews and members' pages.

Finished 200 `GET`/`HEAD` pages (not page endpoints) also carry a weak `W/"…"` ETag, computed from the finished HTML. A request whose `If-None-Match` matches it gets a `304` instead of the page. No ETag is set when the response already has one, sets a cookie, or is `no-store` (which covers previews). A page kept by the Razor host's page cache replays its stored `ETag`.

The `CacheControl` option of `AddRazorSite<App>(…)` sets the public lifetime, and `CacheAtMost` shortens it for one page. See [Shorten one page's lifetime](aronia:$cdn#shorten-one-page-s-lifetime).

## Query API

Responses from `/api/query/v1`, which headless front ends read. The table covers engine content reads; standalone handlers have their own caching:

| Response | `Cache-Control` |
|---|---|
| Published content, read anonymously | `public, max-age=0, s-maxage=60, stale-while-revalidate=300` |
| Read with a token, from a private site, or restricted content | `private, max-age=0` |
| A preview read (a preview token) | `private, no-store` |
| The change feed | `no-store` |
| `/schema` | (no `Cache-Control`) |
| `/media/policy` | `public, max-age=300` |
| `/graphql/schema` | `public, max-age=0, s-maxage=60` |
| GraphQL `POST` | `no-store` |
| `/health` | `no-store` |

Content reads from the Query API send a strong `ETag` (`If-None-Match` returns `304`) and `Vary: Authorization`. Problem responses send `Vary: Authorization` but no `ETag`. The other handlers differ: `/media/policy` sets only `Cache-Control`, `/schema` and `/graphql/schema` set an `ETag` and `Aronia-Schema` without `Vary`, and `/health` sets `Aronia-Schema` without `ETag` or `Vary`. Configure shared cache lifetimes in seconds using `Aronia:Cache:SharedMaxAge` and `Aronia:Cache:StaleWhileRevalidate`.

## Assets

Asset URLs under `/api/query/v1/assets/…` return `public, max-age=31536000, immutable` only when the asset is public, the URL has no `access` parameter, and its version parameter (`?v=`) is at least 8 characters and a prefix of the current blob's SHA-256. A signed transform URL (`sig=`) is `immutable` too when `?v=` matches. A `v` that does not match returns `404`. Every asset URL Aronia generates includes `?v=`.

Other asset requests use shorter or private lifetimes:

- Restricted asset: `private, max-age=<seconds left on its signed URL>`.
- Public asset with an `access` parameter: `private, max-age=3600`, even with `?v=`.
- Request without `v`: `public, max-age=60, s-maxage=300`.
- Preview asset: `private, no-store`.
- AVIF render not ready yet: serves WebP with `no-store` so the CDN does not cache WebP in place of AVIF.

To serve asset URLs from a separate host name, set `Aronia:Media:BaseUrl`. See [Serve assets from their own host name](aronia:$cdn#serve-assets-from-their-own-host-name-optional).

## CMS pages and APIs

The admin UI pages, Authoring API, and sign-in and OAuth pages (`/auth`, `/oauth`) return `no-store`; preview routes under `/__aronia/preview` return `private, no-store`.

The catalog reads `GET /api/authoring/v1/operations` and `GET /api/authoring/v1/operations/{name}`, and `openapi.json` under `/api/authoring/v1` and `/api/query/v1`, send no `Cache-Control` on success.

The bare `/admin` → `/admin/` redirect sets no `Cache-Control`. Versioned static files and blob downloads are exceptions and return `immutable` or `private`. So are `/__aronia/preview/overlay.js` (`public, max-age=31536000, immutable` when its `?v=` matches, else `no-cache`), the `/auth/assets/*` files (`public, max-age=604800`) and the identity stylesheet (`immutable` or `no-cache` by `?v=`), and `/.well-known/*` metadata (`public, max-age=300` or `3600`).

## Cache tags

Responses list their cache tags, separated by commas. Successful Query API reads send them in the configured header (`Cache-Tag` by default, when there are any) and in `meta.cacheTags`. Problem responses and the feed's `since=latest` answer may carry no tags. Assets carry the header only, with no `meta.cacheTags`.

- `e:{id}` for entries whose fields were returned (including expanded references and shared components)
- `l:{site}:{type}:{locale}` for listings, search, and singleton reads (so a page that showed no singleton is purged when one is first published)
- `r:{site}:{locale}` for route sets, trees, and resolve misses
- `a:{anchorId}` for pages mounted under a route anchor
- `s:{site}` for singletons, and as a site catch-all tag when a response exceeds the tag budget
- `x:{site}` when a response exceeds the tag budget (`Aronia:Cache:MaxTags`, default 200), meaning its tags were collapsed

Publishing, changing, unpublishing, deleting, restoring, or rerouting a manual redirect emits `r:{site}:{locale}` for its site and for the locale its `from` path was in before and after. A page cache or CDN that keeps answers by tag drops kept redirects or misses at those addresses.

A singleton read that misses on a known singleton type carries `s:{site}` and `l:{site}:{type}:{locale}`, so the first publish of that type purges it. A typed read of a singleton whose type is not in the applied schema yet (while a schema plan is pending) carries `s:{site}` and `x:{site}` instead.

Everything a page reads adds its tags, including what was not found: a `resolve` miss is tagged `r:{site}:{locale}`, so a 404 page can be purged when the page appears. An address in the wrong letter case that matches carries the route's cache tags for every locale involved, and one that misses carries the tags of both lookups. A page endpoint reads the same way as its page, including cache tags, and `/sitemap.xml` includes its routes' cache tags, so a publish purges it.

A response over `Aronia:Cache:MaxTags` tags (200 by default) sends `s:{site}` and `x:{site}` instead of the full list. Both are purgeable tags, but they differ in scope:

- `s:{site}` is the site-wide catch-all tag. Treat it as purging every page of that site.
- `x:{site}` is an exact tag that names a response whose tags were collapsed over the budget. Every publish, visibility change, schema change, and `content.reset` that can change the site's content emits `x:{site}`, so purging `x:{site}` removes collapsed pages without purging the rest of the site.

Keeping `x:{site}` as an ordinary tag rather than expanding it to `purge_everything` lets a CDN with tag limits still purge a large page. If your purge API counts tags, keep both tags in the request.

A headless front end's page cache indexes every tag a page read, even when the response header is capped at `maxTags` (200 by default). A publish of one entry still purges a large page precisely by its underlying `e:` tags, while `x:{site}` purges a page whose header was collapsed. `s:{site}` purges every page of the site, or every page when no site is known.

A revalidate webhook carries these tags in `data.tags`. A publish with more tags than `Aronia:Webhooks:MaxTagsPerDelivery` (250 by default) is split into several deliveries. See [Webhook deliveries](aronia:$webhook-deliveries).

Name the header your CDN reads with `Aronia:Cache:TagHeader`:

```text
# Cloudflare (the default)
Aronia__Cache__TagHeader=Cache-Tag
# Akamai
Aronia__Cache__TagHeader=Edge-Cache-Tag
# Fastly
Aronia__Cache__TagHeader=Surrogate-Key
```

Aronia always separates tags with commas. Fastly's `Surrogate-Key` expects space-separated values, so configure Fastly to replace commas with spaces at the edge before reading the header.

## Settings

| Key | Default | What it changes |
|---|---|---|
| `Aronia:Cache:TagHeader` | `"Cache-Tag"` | The response header that carries cache tags. |
| `Aronia:Cache:MaxTags` | `200` | The most tags one response carries before collapsing to `s:{site}` and `x:{site}`. |
| `Aronia:Cache:SharedMaxAge` | `60` | `s-maxage` in seconds for public Query API responses. |
| `Aronia:Cache:StaleWhileRevalidate` | `300` | `stale-while-revalidate` in seconds for public Query API responses. |

[Configuration](aronia:$configuration#query-api-caching-preview-and-graphql) lists every setting and default. [Caching](aronia:$caching) explains how these headers and tags are used by the Razor host's page cache, a headless front end's page cache, and a CDN.
