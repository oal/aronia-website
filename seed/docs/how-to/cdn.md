A CDN in front of your site serves most visits from the edge, so the host and its database see only the requests a cache can't serve. Aronia is built for this. Every public response includes `Cache-Control` and cache tags, and every publish names the tags it changed, so the CDN can cache pages until they change and drop only those.

This guide covers what Aronia sends, which requests the CDN must pass through untouched, purging by tag when content is published, and keeping visitors' real IP addresses behind the CDN. The examples use Cloudflare, as this site does, but the same steps apply to any CDN that purges by tag.

## What Aronia sends

Every response Aronia builds from published content specifies how long a shared cache can keep it, and which content it was built from.

**Pages of an `Aronia.Razor` site:**

| Response | `Cache-Control` |
|---|---|
| A page, a redirect, a `404` or `410` that read content | `public, max-age=0, s-maxage=31536000, stale-while-revalidate=60` |
| A page in preview | `private, no-store` |
| A page read for a signed-in visitor with visibility groups, or from a private site | `private, max-age=0` |
| A members-only page the visitor isn't allowed to see | `private, no-store` |
| An error, a response that read no content, or a request to a hostname that isn't the site's | `no-store` |
| A page endpoint (`{page}/{name}`) | As its page |
| `/sitemap.xml` | `public, max-age=0, s-maxage=3600, stale-while-revalidate=60` |
| `/robots.txt` | `public, max-age=0, s-maxage=3600` |

A `private` or `no-store` that your own code or template sets is kept.

**The Query API** (`/api/query/v1`), which headless front ends read:

| Response | `Cache-Control` |
|---|---|
| Published content, read anonymously | `public, max-age=0, s-maxage=60, stale-while-revalidate=300` |
| Read with a token, from a private site, or restricted content | `private, max-age=0` |
| A preview read (a preview token) | `private, no-store` |
| The change feed | `no-store` |

It also sends a strong `ETag` (`If-None-Match` gets `304`) and `Vary: Authorization`. Set the shared lifetimes with `Aronia:Cache:SharedMaxAge` and `Aronia:Cache:StaleWhileRevalidate`, in seconds.

**Assets** (`/api/query/v1/assets/…`): an asset URL with its version (`?v=`, which every URL Aronia writes has) is `public, max-age=31536000, immutable`, because a new file gets a new URL. Without `v`, it is `public, max-age=60, s-maxage=300`. Restricted assets are `private`. When an AVIF render isn't ready, the response is WebP with `no-store`, so no cache keeps it in place of the AVIF.

**The CMS's own pages and APIs** return `no-store` (apart from versioned static files and blob downloads, which are immutable or private): the admin's pages, the Authoring API, the sign-in and OAuth pages (`/auth`, `/oauth`), and the preview routes under `/__aronia/preview`.

### Cache tags

Responses include their cache tags in the `Cache-Tag` header, separated by commas. A page that read an entry has its `e:{id}` tag, a listing has `l:{site}:{type}:{locale}`, and so on (the full list is in [Query API](aronia:$query-api)). A response with more than `Aronia:Cache:MaxTags` tags (200) includes only `s:{site}`, which represents the whole site.

Name the header your CDN reads with `Aronia:Cache:TagHeader`:

```text
# Cloudflare (the default)
Aronia__Cache__TagHeader=Cache-Tag
# Akamai
Aronia__Cache__TagHeader=Edge-Cache-Tag
# Fastly
Aronia__Cache__TagHeader=Surrogate-Key
```

Aronia always separates tags with commas. Fastly's `Surrogate-Key` expects spaces, so with Fastly, replace the commas with spaces at the edge before it reads the header.

## 1. Choose a lifetime

Razor pages default to a year at the edge (`s-maxage=31536000`), on the assumption that a publish purges them. Set up purging (step 3) before you put a CDN in front. Until then, or if your CDN can't purge by tag, shorten the lifetime so edits show up after a few minutes:

```csharp
builder.AddAronia(cms => cms
    // …
    .AddRazorSite<App>(site => site.CacheControl = "public, max-age=0, s-maxage=300, stale-while-revalidate=60"));
```

`max-age=0` keeps browsers asking the CDN, so a purge reaches visitors at once. Keep it.

## 2. Pass private requests through

A CDN that honors `Cache-Control` never stores a `private` or `no-store` response. That isn't enough on its own, for two reasons:

- A rule that overrides the origin's lifetime ("cache everything for an hour") would also cache the admin and sign-in pages.
- Many CDNs, Cloudflare included, ignore `Vary: Cookie` and `Vary: Authorization`. A page cached for an anonymous visitor would then be served to someone in preview or signed in, without asking the host.

So set the CDN to respect the origin's `Cache-Control`, and to bypass its cache entirely for:

- **The CMS's own paths:** `/admin`, `/api/authoring`, `/auth`, `/oauth`, `/mcp`, `/.well-known`, and `/__aronia`. Give the CMS its own hostname (`cms.example.com`) and exclude it from the CDN, or bypass these paths.
- **Preview:** any request with a cookie whose name starts with `aronia_preview`, or with an `aronia_slot` query parameter.
- **Signed-in visitors:** if your site shows members-only content, any request with your own sign-in cookie.
- **Token reads:** any Query API request with an `Authorization` header, if the CDN sits in front of the Query API.

This site uses two Cloudflare Cache Rules: one makes the site's pages eligible for cache and respects the origin's lifetime, and one bypasses the cache for the paths and cookies above.

## 3. Purge by tag on publish

Every publish (and a schema change or `content.reset`) sends a signed [revalidate webhook](aronia:$webhooks) with the tags it changed (its body is in [Events and webhook payloads](aronia:$events)):

```json
{
  "type": "aronia.revalidate",
  "timestamp": "2027-03-01T09:30:00Z",
  "data": {
    "tags": [ "e:0195…", "l:main:page:en", "r:main:en" ],
    "event": { "id": "0195…", "type": "changeset.published", "at": "2027-03-01T09:30:00Z" },
    "part": 1,
    "parts": 1
  }
}
```

One publish is one message. A publish with more than `Aronia:Webhooks:MaxTagsPerDelivery` tags (250) arrives in several parts. A receiver verifies the signature (Standard Webhooks: `webhook-id`, `webhook-timestamp`, `webhook-signature`), purges the tags at the CDN, and returns `2xx`. Anything else is retried with backoff, so a purge that fails or hits a rate limit should return an error so Aronia retries it later.

Where the webhook goes depends on what renders your pages. The diagram shows a Razor site. With a headless front end, the front end is the receiver, and the CDN fetches the page from it instead of from Aronia.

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

The host renders the pages, so nothing in your app receives the webhook. Point it at a small receiver that calls the CDN's purge API. This site runs one as a Cloudflare Worker, [`deploy/cloudflare/purge-worker.js`](https://github.com/oal/aronia-website/blob/main/deploy/cloudflare/purge-worker.js). Its core:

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

    // Cloudflare purges at most 100 tags per request on some plans; s:{site} means the whole site.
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

`verify` checks the Standard Webhooks signature with the Web Crypto API; the full file has it. The Worker needs the webhook's secret, a Cloudflare API token with the Cache Purge permission on the zone, and the zone's ID.

Then declare the webhook in the host's configuration, with a secret you generate (`echo "whsec_$(openssl rand -base64 32)"`) and also give the Worker:

```text
Aronia__Webhooks__Endpoints__cdn__Url=https://aronia-purge.example.workers.dev
Aronia__Webhooks__Endpoints__cdn__Kind=revalidate
Aronia__Webhooks__Endpoints__cdn__Secret=whsec_…
```

Or create it with the CLI, which prints the secret once:

```sh
dotnet aronia webhooks create cdn --kind revalidate --url https://aronia-purge.example.workers.dev
```

Publish something and check the delivery with `dotnet aronia webhooks deliveries <id>`. The first 2 KB of the receiver's response are stored on each delivery.

### A headless front end

The front end renders the pages and sets their `Cache-Control` and `Cache-Tag` from what they read, and its adapter already receives the revalidate webhook at `/__aronia/revalidate` (see [Deploy to production](aronia:$deploy)). Give the adapter a `purge` function that calls your CDN. With the CDN as the cache, turn off the adapter's in-memory page cache with `cache: null`:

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

`aroniaHandler` from `@aronia-cms/tanstack-start/server` takes the same `cache` and `purge` options (`tagHeader` and `cacheControl` are passed to `loadPage` / `renderPage`). See [JavaScript packages](aronia:$js-client).

## 4. Keep the visitor's real IP address

Rate limits and sign-in throttles count requests per client IP address. Behind a CDN, every request arrives from one of the CDN's addresses, so the host must take the visitor's address from `X-Forwarded-For`, and only from hops it trusts.

**If the CDN connects to the host directly,** list the CDN's published address ranges as trusted networks:

```text
Aronia__ForwardedHeaders__KnownNetworks__0=173.245.48.0/20
Aronia__ForwardedHeaders__KnownNetworks__1=103.21.244.0/22
# … every range the CDN publishes
```

**If a reverse proxy sits between the CDN and the host** (CDN, then Traefik or nginx, then Kestrel), the proxy appends the CDN's address to `X-Forwarded-For`, and the host reads only the last entry by default. Trust both hops, the proxy's network and the CDN's ranges, and let the host read two entries:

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

The host walks `X-Forwarded-For` from the right and stops at the first address it doesn't trust, so a visitor can't put a fake address in front. Keep the CDN's ranges up to date when it publishes new ones. Don't use `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, which trusts any caller (see [Deploy to production](aronia:$deploy)).

If you skip this step, the site still works, but every visitor shares the rate limits of the address the host sees.

## Serve assets from their own host name (optional)

Asset URLs are relative by default (`/api/query/v1/assets/…`). To serve them from a dedicated CDN hostname, point that hostname at the CMS through the CDN and set `Aronia:Media:BaseUrl`. Because the host routes by hostname, when the site and the CMS use separate hostnames, the CDN must send these requests to the origin with the CMS's `Host` header (an origin host header override); an unrecognized hostname reaches only the site:

```text
Aronia__Media__BaseUrl=https://media.example.com
```

Every asset URL Aronia writes then starts with that origin. Versioned asset URLs are immutable, so the CDN can keep them for a year without purging.
