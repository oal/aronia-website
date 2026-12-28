Putting a CDN in front of your site serves most requests from the edge so the host and database only handle cache misses. Every public Aronia content response (pages, Query API reads, and assets) includes `Cache-Control` and, when it read content, cache tags, and every publish sends a webhook listing the changed tags when a `revalidate` webhook is configured, so the CDN can purge only affected pages.

A Razor site on one server may not need one: the host can [keep finished pages in its own memory](aronia:$configuration#razor-page-cache-aronia-pagecache), and publishing clears them without a webhook. The page cache is off until `Aronia:PageCache:Megabytes` is set above 0 (the default is 0). A CDN helps when visitors are far from your server, when traffic is more than the server can answer, or when pages should stay up while it restarts.

This guide covers the cache headers Aronia sends, which paths and cookies to bypass, tag-based purging on publish, and preserving visitor IP addresses. Examples use Cloudflare, though the same steps apply to any CDN that supports tag purging.

## What Aronia sends

Every response built from published content includes headers specifying cache lifetime and the content items it depends on.

### `Aronia.Razor` pages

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

Finished 200 `GET`/`HEAD` pages (not page endpoints) also carry a weak `W/"…"` ETag, computed from the finished HTML. A request whose `If-None-Match` matches it gets a `304` instead of the page. No ETag is set when the response already has one, sets a cookie, or is `no-store` (which covers previews).

### Query API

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

Successful responses written by the Query API send a strong `ETag` (`If-None-Match` returns `304`) and `Vary: Authorization`. Problem responses send `Vary: Authorization` but no `ETag`. Configure shared cache lifetimes in seconds using `Aronia:Cache:SharedMaxAge` and `Aronia:Cache:StaleWhileRevalidate`.

### Assets

Asset URLs under `/api/query/v1/assets/…` return `public, max-age=31536000, immutable` only when the asset is public, the URL has no `access` parameter, and its version parameter (`?v=`) is at least 8 characters and a prefix of the current blob's SHA-256. A signed transform URL (`sig=`) is `immutable` too when `?v=` matches. A `v` that does not match returns `404`. Every asset URL Aronia generates includes `?v=`.

Other asset requests use shorter or private lifetimes:

- Restricted asset: `private, max-age=<seconds left on its signed URL>`.
- Public asset with an `access` parameter: `private, max-age=3600`, even with `?v=`.
- Request without `v`: `public, max-age=60, s-maxage=300`.
- Preview asset: `private, no-store`.
- AVIF render not ready yet: serves WebP with `no-store` so the CDN does not cache WebP in place of AVIF.

### CMS pages and APIs

The admin UI pages, Authoring API, and sign-in and OAuth pages (`/auth`, `/oauth`) return `no-store`; preview routes under `/__aronia/preview` return `private, no-store`.

The catalog reads `GET /api/authoring/v1/operations` and `GET /api/authoring/v1/operations/{name}`, and `openapi.json` under `/api/authoring/v1` and `/api/query/v1`, send no `Cache-Control` on success.

The bare `/admin` → `/admin/` redirect sets no `Cache-Control`. Versioned static files and blob downloads are exceptions and return `immutable` or `private`. So are `/__aronia/preview/overlay.js` (`public, max-age=31536000, immutable` when its `?v=` matches, else `no-cache`), the `/auth/assets/*` files (`public, max-age=604800`) and the identity stylesheet (`immutable` or `no-cache` by `?v=`), and `/.well-known/*` metadata (`public, max-age=300` or `3600`).

### Cache tags

Responses list their cache tags as a comma-separated string in the tag header. A page reading an entry includes `e:{id}`, a listing includes `l:{site}:{type}:{locale}`, and so on (see [Query API](aronia:$query-api) for the full list).

A response over `Aronia:Cache:MaxTags` tags (200 by default) sends `s:{site}` and `x:{site}` instead of the full list. Both are purgeable tags, but they differ in scope:

- `s:{site}` is the site-wide catch-all tag. Treat it as purging every page of that site.
- `x:{site}` is an exact tag that names a response whose tags were collapsed over the budget. Every publish, visibility change, schema change, and `content.reset` that can change the site's content emits `x:{site}`, so purging `x:{site}` removes collapsed pages without purging the rest of the site.

Keeping `x:{site}` as an ordinary tag rather than expanding it to `purge_everything` lets a CDN with tag limits still purge a large page. If your purge API counts tags, keep both tags in the request.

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

## 1. Choose a lifetime

:::callout{tone=warning title="Set up purging before putting a CDN in front"}
Razor pages default to a one-year edge lifetime (`s-maxage=31536000`), which assumes your CDN purges pages on publish. Set up tag purging (step 3) before putting a CDN in front.
:::

Until purging is configured, or if your CDN cannot purge by tag, shorten `s-maxage` so edits appear within a few minutes:

```csharp
builder.AddAronia(cms => cms
    // …
    .AddRazorSite<App>(site => site.CacheControl = "public, max-age=0, s-maxage=300, stale-while-revalidate=60"));
```

Keep `max-age=0` so browsers always revalidate with the CDN and see purged updates immediately.

### Shorten one page's lifetime

A publish purges a page when what it reads from Aronia changes. A poll's numbers, stock, or "events this week" change without a publish, so a page that renders them needs a shorter lifetime than the rest of the site. Say so in the code that renders the changing thing.

In a Razor template or component view:

```razor
@inherits PageTemplate<Article>

@code {
    protected override void OnInitialized() => CacheAtMost(TimeSpan.FromMinutes(5));
}
```

A layout, another component, or a page endpoint calls `Request.CacheAtMost(…)` on the injected `SiteRequest`.

In an Astro page, layout, or component:

```astro
---
// The page or component that shows the poll.
Astro.locals.aronia.cacheAtMost(300);
---
```

In TanStack Start, call it in the loader's server function, where the page is known and the response headers aren't sent yet:

```ts
import { createServerFn } from "@tanstack/react-start";
import { cacheAtMost, loadPage, pathInput } from "@aronia-cms/tanstack-start/server";
import { cms } from "./cms";

export const resolvePage = createServerFn({ method: "GET" })
  .validator(pathInput)
  .handler(async ({ data: path }) => {
    const loaded = await loadPage(cms, path);
    if (loaded.page.entry.type === "article") cacheAtMost(300);
    return loaded;
  });
```

- The shortest limit on the page wins, in any order. It never lengthens the site's lifetime.
- A limit of 300 turns the default header into `public, max-age=0, s-maxage=300, stale-while-revalidate=0`, so a CDN waits for a fresh page after five minutes instead of serving an old one. Publishing still purges at once.
- `private` and `no-store` win over it, so previews, signed-in visitors, and restricted pages are cached as before.
- Aronia's page caches keep the page no longer than the limit, and send an `Age` header so the CDN doesn't start counting again. The limit holds behind a CDN that counts `Age` (RFC 9111). A CDN that ignores it can keep a page up to twice as long.
- A copy made before a page had a limit stays for the lifetime it was sent with, up to a year with the default header. Purge the page when you first give it a limit.
- Zero, a negative number and less than one second mean don't cache: the page is sent with `no-store`. So a computed limit, such as the time left until an event, needs no check of its own.
- Set it before the response starts. A later call fails in development and is ignored in production.
- A prerendered Astro page is a file, which no limit reaches. The build warns: set `export const prerender = false`, or rebuild on a schedule.

In development, the response's `X-Aronia-Cache-Limit` header names the limit and what set it. A call in a layout shortens every page that uses it, so check that header if pages are cached shorter than you expect.

## 2. Pass private requests through

A CDN that respects `Cache-Control` will not store `private` or `no-store` responses. Even so, relying on `Cache-Control` alone can fail in two ways:

- A CDN rule that overrides origin lifetimes (such as "cache everything for an hour") will also cache admin and sign-in pages.
- Many CDNs, including Cloudflare, ignore `Vary: Cookie` and `Vary: Authorization`. A page cached for an anonymous visitor could then be served to a signed-in user or a preview session.

Configure the CDN to honor origin `Cache-Control` headers and bypass the cache completely for:

- **CMS paths:** `/admin`, `/api/authoring`, `/auth`, `/oauth`, `/mcp`, `/.well-known`, and `/__aronia`. Alternatively, host the CMS on its own hostname (such as `cms.example.com`) and exclude that hostname from the CDN.
- **Preview requests:** Any request carrying a cookie starting with `aronia_preview` or an `aronia_slot` query parameter.
- **Signed-in visitors:** Any request with your application's sign-in cookie, if your site serves members-only content.
- **Authenticated Query API requests:** Any Query API request with an `Authorization` header, if the CDN sits in front of the Query API.

Match each CMS path either exactly or with a trailing slash (`/admin` and `/admin/...`). Matching a bare prefix like `/admin` would accidentally bypass caching for unrelated pages such as `/administration`.

On a Razor site, images are served under `/__aronia/api/query/v1/assets/`. Exclude that path from the bypass rule so the CDN can cache images. Restricted images already send [cache headers](#assets) that keep them out of shared caches, and each image response carries its entry's cache tag so updates purge it automatically.

On Cloudflare, use two Cache Rules. The first enables caching on site pages and respects origin lifetimes. The second bypasses the cache for the paths and cookies listed above, except images. The example bypasses all of `/api`, for a Razor site where no public traffic calls it; if a front end or asset hostname goes through your CDN, match `/api/authoring` instead. Because Cloudflare applies the last matching rule, place the bypass rule second:

```text
(http.request.uri.path in {"/admin" "/api" "/auth" "/oauth" "/mcp" "/.well-known" "/__aronia"})
or starts_with(http.request.uri.path, "/admin/")
or starts_with(http.request.uri.path, "/api/")
or starts_with(http.request.uri.path, "/auth/")
or starts_with(http.request.uri.path, "/oauth/")
or starts_with(http.request.uri.path, "/mcp/")
or starts_with(http.request.uri.path, "/.well-known/")
or (starts_with(http.request.uri.path, "/__aronia/")
    and not starts_with(http.request.uri.path, "/__aronia/api/query/v1/assets/"))
or http.cookie contains "aronia_preview"
or http.request.headers["authorization"] ne ""
```

Add a matching `http.cookie contains "<your sign-in cookie>"` clause for your application's sign-in cookie, and bypass requests carrying an `aronia_slot` query parameter as well: the expression above cannot name either.

To verify the rule, request an image twice with `curl -sD - -o /dev/null "<url>"`. The second response should return `cf-cache-status: HIT`, while `/admin/` should never return `HIT`.

## 3. Purge by tag on publish

Publishing changes, updating the schema, or running `content.reset` sends a signed [revalidate webhook](aronia:$webhooks) containing the affected cache tags (see [Events and webhook payloads](aronia:$events) for the payload schema):

```json
{
  "type": "aronia.revalidate",
  "timestamp": "2027-03-01T09:30:00Z",
  "data": {
    "tags": [ "e:0195…", "l:main:page:en", "r:main:en", "x:main" ],
    "event": { "id": "0195…", "type": "changeset.published", "at": "2027-03-01T09:30:00Z" },
    "part": 1,
    "parts": 1
  }
}
```

Each publish produces one message, though publishes affecting more than `Aronia:Webhooks:MaxTagsPerDelivery` tags (250 by default) are split across multiple parts. Your receiver verifies the Standard Webhooks signature (`webhook-id`, `webhook-timestamp`, `webhook-signature`), purges those tags at the CDN, and returns `2xx`. Any non-`2xx` response triggers retries with backoff, so return an error if the CDN purge fails or hits a rate limit.

Where you handle the webhook depends on your architecture. The diagram below shows a Razor site. For a headless front end, the front end itself receives the webhook, and the CDN fetches pages from the front end rather than directly from Aronia.

```mermaid
sequenceDiagram
    accTitle: A publish purges the CDN
    accDescr: After a publish, Aronia sends a signed webhook with the changed tags to the receiver, which verifies it and purges the tags at the CDN. If the purge works, the receiver answers 2xx, and the next visit makes the CDN fetch the new page from Aronia. If it fails, the receiver answers an error, Aronia sends the webhook again later, and the CDN keeps the old page until then.
    participant A as Aronia
    participant R as Receiver
    participant C as CDN
    Note over A: Publish
    A->>R: Signed webhook
    R->>R: Verify signature
    R->>C: Purge tags
    alt Purged
        R-->>A: 2xx
        Note over C: Next visit
        C->>A: Fetch the page
        A-->>C: New page
    else Failed
        R-->>A: Error, retried later
    end
```

### A Razor site

In a Razor site, the Aronia host renders pages directly, so your app has no separate front-end server to receive webhooks. Point the webhook at a small receiver that calls your CDN's purge API. On Cloudflare, a small Worker can do it ([`deploy/cloudflare/purge-worker.js`](https://github.com/oal/aronia-website/blob/main/deploy/cloudflare/purge-worker.js)):

```js
export default {
  async fetch(request, env) {
    if (request.method !== "POST") return new Response("Method not allowed", { status: 405 });
    const body = await request.text();
    if (!(await verify(request.headers, body, env.WEBHOOK_SECRET))) {
      return new Response("Bad signature", { status: 401 });
    }

    const message = JSON.parse(body);
    const tags = message?.data?.tags ?? [];
    // webhook.test and anything else without tags: nothing to purge.
    if (message.type !== "aronia.revalidate" || tags.length === 0) return new Response("ok");

    // Cloudflare purges at most 100 tags per request on some plans; s:{site} means the whole site, and x:{site} is
    // an ordinary exact tag that purges only pages whose tags were collapsed over the budget.
    const everything = tags.length > 100 || tags.some((tag) => tag.startsWith("s:"));
    const response = await fetch(`https://api.cloudflare.com/client/v4/zones/${env.ZONE_ID}/purge_cache`, {
      method: "POST",
      headers: { Authorization: `Bearer ${env.CF_API_TOKEN}`, "Content-Type": "application/json" },
      body: JSON.stringify(everything ? { purge_everything: true } : { tags }),
    });
    const result = await response.json().catch(() => null);
    // Aronia retries anything that isn't 2xx.
    if (!response.ok || !result?.success) return new Response("Purge failed", { status: 503 });
    return new Response("purged");
  },
};
```

The `verify` helper (included in the full file) validates the Standard Webhooks signature using the Web Crypto API. The Worker requires the webhook secret, a Cloudflare API token with Cache Purge permission for the zone, and the zone ID.

Declare the webhook in the host's configuration using a secret you generate (`echo "whsec_$(openssl rand -base64 32)"`) and store the same secret in the Worker:

```text
Aronia__Webhooks__Endpoints__cdn__Url=https://aronia-purge.example.workers.dev
Aronia__Webhooks__Endpoints__cdn__Kind=revalidate
Aronia__Webhooks__Endpoints__cdn__Secret=whsec_…
```

Or create it with the CLI, which prints the secret once:

```sh
dotnet aronia webhooks create cdn --kind revalidate --url https://aronia-purge.example.workers.dev
```

Publish a change and inspect the delivery log with `dotnet aronia webhooks deliveries <id>`. Each delivery record stores the first 2 KB of the receiver's response.

### A headless front end

In a headless setup, the front end renders pages and sets `Cache-Control` and `Cache-Tag` headers from Query API responses. The Aronia adapter already handles the revalidate webhook at `/__aronia/revalidate` (see [Deploy Aronia to production](aronia:$deploy)). Pass a `purge` callback to call your CDN's purge API, and disable the adapter's in-memory cache with `cache: null` since the CDN is handling caching. Set `revalidateSecret` (or `ARONIA_REVALIDATE_SECRET`).

:::callout{tone=warning title="Without a secret, revalidation answers 404"}
If `revalidateSecret` (or `ARONIA_REVALIDATE_SECRET`) is unset, `/__aronia/revalidate` answers `404` and `purge` never runs.
:::

```ts
// src/middleware.ts (Astro)
import { aroniaMiddleware } from "@aronia-cms/astro";
import { cms } from "./cms";

export const onRequest = aroniaMiddleware(cms, {
  cache: null,
  purge: async (tags) => {
    const response = await fetch(`https://api.cloudflare.com/client/v4/zones/${process.env.CF_ZONE_ID}/purge_cache`, {
      method: "POST",
      headers: { Authorization: `Bearer ${process.env.CF_API_TOKEN}`, "Content-Type": "application/json" },
      body: JSON.stringify(tags.some((tag) => tag.startsWith("s:")) ? { purge_everything: true } : { tags }),
    });
    // A throw makes the webhook fail, so Aronia delivers it again later.
    if (!response.ok) throw new Error(`Purge failed: ${response.status}`);
  },
});
```

`aroniaHandler` in `@aronia-cms/tanstack-start/server` accepts `cache`, `purge`, `tagHeader`, `maxTags`, and `revalidateSecret` (default `ARONIA_REVALIDATE_SECRET`). `cacheControl` is request-only. `tagHeader` exists on both layers: on the handler for the page cache and tag budget, and on `loadPage`/`withRequest` request options for an individual page. There is no `renderPage`. See [JavaScript packages](aronia:$js-client).

## 4. Keep the visitor's real IP address

Rate limits and sign-in throttles track requests per client IP address. Because every request through a CDN arrives from a CDN edge IP, configure the host to read the visitor's real IP from `X-Forwarded-For` only from trusted hops.

If the CDN connects directly to the Aronia host, add the CDN's published IP ranges to `KnownNetworks`:

```text
Aronia__ForwardedHeaders__KnownNetworks__0=173.245.48.0/20
Aronia__ForwardedHeaders__KnownNetworks__1=103.21.244.0/22
# … every range the CDN publishes
```

If a reverse proxy sits between the CDN and the host (for example, CDN -> Traefik or nginx -> Kestrel), the proxy appends the CDN IP to `X-Forwarded-For`, and the host reads only the rightmost entry by default. Add both the proxy's network and the CDN's IP ranges to `KnownNetworks`, and set `ForwardLimit` to `2`:

```text
# the proxy
Aronia__ForwardedHeaders__KnownNetworks__0=172.20.0.0/14
# the CDN's ranges
Aronia__ForwardedHeaders__KnownNetworks__1=173.245.48.0/20
# …
```

```csharp
// Program.cs, after AddAronia
builder.Services.Configure<ForwardedHeadersOptions>(o => o.ForwardLimit = 2);
```

The host reads `X-Forwarded-For` from right to left and stops at the first untrusted address, preventing visitors from spoofing earlier headers. Keep your CDN IP list updated when the provider publishes new ranges.

:::callout{tone=warning title="Never enable forwarded headers for any caller"}
Never set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. It trusts headers from any caller, so a visitor can pick a new address per request and pass rate limits and sign-in throttles.
:::

Without this setup, the site still serves traffic, but all visitors share rate limits under the proxy or CDN IP address.

## Serve assets from their own host name (optional)

Asset URLs are relative by default (`/api/query/v1/assets/…`). To serve assets from a dedicated CDN hostname, point that hostname at the CMS through your CDN and set `Aronia:Media:BaseUrl`. If the site and CMS use separate hostnames, configure the CDN to rewrite the origin `Host` header to the CMS hostname, because unrecognized hostnames only route to the public site:

```text
Aronia__Media__BaseUrl=https://media.example.com
```

All asset URLs generated by Aronia will then start with that origin. Because versioned asset URLs are immutable, the CDN can cache them for a year without purging.

## Count bots (optional)

Bot requests served from the CDN cache never reach your origin server, so [statistics](aronia:$statistics) do not count those fetches. Views by people are counted either way, because the browser reports them.

To count bots too, have the CDN bypass its cache for them. On Cloudflare, add a third Cache Rule, after the other two, that bypasses the cache for:

```text
lower(http.user_agent) contains "bot"
or lower(http.user_agent) contains "crawler"
or lower(http.user_agent) contains "spider"
or lower(http.user_agent) contains "-user"
or lower(http.user_agent) contains "-agent"
or lower(http.user_agent) contains "mistralai-"
or lower(http.user_agent) contains "meta-"
or lower(http.user_agent) contains "google-"
or lower(http.user_agent) contains "googleother"
or lower(http.user_agent) contains "facebookexternalhit"
or lower(http.user_agent) contains "+http"
```

The match can be loose: Aronia decides which bot it was, and a wrong match only costs a request to your server. Bots then get their pages from your server, so on a Razor site turn on the [page cache](aronia:$configuration#razor-page-cache-aronia-pagecache) to keep those requests cheap.
