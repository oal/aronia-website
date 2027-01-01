## `@aronia-cms/astro`

The Astro package provides the integration, middleware, page resolution, templates, components, and a content layer loader for an Astro site. For the steps to build one, see [Render a site with Astro](aronia:$astro-front-end); for how the pieces fit, see [Headless front ends](aronia:$headless). The package overview is in [JavaScript packages](aronia:$js-client), the TanStack Start adapter is in [TanStack Start package](aronia:$js-tanstack-start), and caching is described in [Caching](aronia:$caching) and [Cache headers and tags](aronia:$cache-headers).

```sh
npm install @aronia-cms/astro @aronia-cms/client
```

```ts
// src/middleware.ts
import { aroniaMiddleware } from "@aronia-cms/astro";
import { cms } from "./cms";

export const onRequest = aroniaMiddleware(cms);
```

### The integration

```js
// astro.config.mjs
import { defineConfig } from "astro/config";
import { aronia } from "@aronia-cms/astro/integration";

export default defineConfig({
  output: "server",
  integrations: [aronia({ contentSecurity: { scripts: ["https://plausible.io"], connect: ["https://plausible.io"] } })],
});
```

The `aronia()` argument is an `AroniaIntegrationOptions`.

| Option | Default | What it does |
|---|---|---|
| `contentSecurity` | none | What pages may load beyond the site itself, sent as their `Content-Security-Policy`. Astro sends no policy under its development server, so try a change in a production build. See [`contentSecurity`](aronia:$js-tanstack-start#contentsecurity). |
| `requireUrl` | `true` | Whether the built server refuses to start without `ARONIA_URL`. Set `false` if your client gets its address another way. |

The integration is optional. Without it, pages still get the [three basic headers](aronia:$cms-hostname#the-site-s-own-headers) from the middleware, but no policy on what they load, and a missing address shows up at the first request rather than at startup. A build that prerenders even one page needs `ARONIA_URL` while building.

### `aroniaMiddleware` options

```ts
function aroniaMiddleware<S extends SchemaShape>(cms: AroniaClient<S>, options?: AroniaMiddlewareOptions): MiddlewareHandler;
```

The middleware handles the preview routes and the revalidate endpoint. For every other on-demand request, it puts the client (bound to the request's preview token and a tag collector) in `Astro.locals.aronia`, and sets `Cache-Tag` and `Cache-Control` from what the page read. A prerendered page gets the client only, and it reads as a signed-out visitor.

`Astro.locals.aronia.cacheAtMost(seconds, by?)` [shortens how long the page is cached](aronia:$cdn#shorten-one-page-s-lifetime). `by` names the caller in the development header; without it, the calling file is named.

| Option | Default | What it does |
|---|---|---|
| `baseUrl` | The client's `baseUrl` | The host's base URL, for the preview check and stream. |
| `forms` | none | Mounts `POST /__aronia/form` for [forms](aronia:$add-a-form#5-draw-the-form). `{}` uses the defaults. See [Forms middleware options](#forms-middleware-options). Without it, the site has no forms endpoint. |
| `frameAncestors` | `[]` | Who may show the site in a frame beside the site itself: `["https://partner.example.com"]`. See [the site's own headers](aronia:$cms-hostname#the-site-s-own-headers). |
| `site` | none | The site to read, by ID, in an app that serves several. Without it, the client's own site, else [the request's site](aronia:$js-core#which-site-a-request-is-for) (the preview token's, else the host name's). A prerendered page reads this site, else the client's own. |
| `revalidateSecret` | `ARONIA_REVALIDATE_SECRET` | The revalidation webhook's secret (`whsec_…`). Without one, the revalidate endpoint returns `404`. |
| `cache` | An in-memory `createTagCache()` when a revalidate secret is set, outside development | The page cache. `null` turns it off, for a CDN to cache instead; a cache you pass is used in development too. The default cache receives `tagHeader`, `maxTags`, and the request's resolved site, indexes full tags, and stores and sends the capped header. |
| `purge` | none | Purges elsewhere too, after the page cache: a CDN's purge-by-tag API. |
| `previewPath` | `/__aronia/preview` | Where the preview routes are mounted. |
| `revalidatePath` | `/__aronia/revalidate` | Where the revalidate endpoint is mounted. |
| `secureCookie` | `true` | Marks the preview cookie `Secure`. |
| `tagHeader` | `Cache-Tag` | The response header the page's cache tags go in; the default page cache reads, caps, and writes this header too. |
| `maxTags` | `200` | The most tags a page's `tagHeader` carries before collapsing to `s:{site}` and `x:{site}` for each site named by its tags or the request's resolved site. Applies with or without the page cache, to the header on the way out. |
| `cacheControl` | `public, max-age=0, s-maxage=31536000, stale-while-revalidate=60` | `Cache-Control` for published pages, redirects, `404`s, and `410`s. Other statuses get `no-store`, preview responses `private, no-store`, and a signed-in visitor's `private, max-age=0`. A `private` or `no-store` the page sets itself wins. |
| `stream` | `false` | Streams HTML as Astro renders it. By default a page is read whole first, so reads made by components rendered after its frontmatter tag it too, and stega marks are taken out of its head and attributes. |
| `stega` | `true` | Asks for stega marks in the admin's preview. `false` for a front end that can't take marked strings. |
| `statistics` | `true` | Handles `/__aronia/collect` for [statistics](aronia:$add-statistics) components, counts bot fetches, and forwards batches to the CMS using `ARONIA_STATISTICS_TOKEN`. Without the token, nothing is sent. Set to `false` to omit the endpoint. |
| `visitor` | none | `(context) => Visitor \| null \| undefined`: the signed-in visitor's groups, from the app's own sign-in. Their requests skip the page cache and are `private`. Without it, every request reads as a signed-out visitor. |
| `deadlineMs` | `10000` | Maximum total time in milliseconds for all reads in a request (including retries and error-page reads). Exceeding it throws `DeadlineError` and renders `500.astro` with `no-store` and security headers. Pass `0` to disable, or call `Astro.locals.aronia.client.withDeadline(null)` per endpoint. Prerendered pages, preview routes, statistics, and change feeds are exempt. |
| `fetch` | The global `fetch` | A `fetch` implementation for the preview check and stream. |

The `visitor` hook always runs on Astro requests, even with a preview cookie present (responses with a preview cookie are never public: `private, no-store` for valid previews, at least `private, max-age=0` otherwise). If `visitor` throws, Astro renders `500.astro` with `no-store` and security headers rather than a cached public page.

#### Development and page cache

Development means a dev server: Vite's `import.meta.env.DEV`, else `NODE_ENV=development`. Vitest sets `import.meta.env.DEV`, so tests get no default page cache. Outside development, leaving `cache` at its default without a revalidation secret logs one warning at the first request naming `ARONIA_REVALIDATE_SECRET` and `cache: null`; the secret is never logged. Pass `cache: null` when a CDN or proxy caches pages, which also silences the warning. How the page cache, cache limits and tag budgeting work is in [Caching](aronia:$caching) and [Cache headers and tags](aronia:$cache-headers).

#### Forms middleware options

`aroniaMiddleware(cms, { forms: { ... } })` accepts:

| Option | Default | What it does |
|---|---|---|
| `site` | Middleware's `site`, else `main` (preview's site in preview) | Target site key, or `(request, previewToken) => string \| Promise<string>`. |
| `token` | `ARONIA_FORMS_TOKEN` | Service token with the `forms:submit` scope, or a function returning it. |
| `timeoutMs` | `10000` | Maximum wait time for the CMS in milliseconds (also the upper limit). |
| `messages` | Built-in English and Norwegian | Additional localized visitor messages, or a function of the locale. |
| `path` | `/__aronia/form` | Route path for the forms endpoint. |

The visitor IP comes from Astro's `clientAddress` (sent in `Aronia-Visitor-Address` for rate limiting and spam checks only, never from a raw request header), and visitor groups come from the middleware's `visitor` hook. The CMS URL comes from the middleware's `baseUrl` or the client's `baseUrl` (`ARONIA_URL` in the starter).

#### Request locals

Declare the locals in `src/env.d.ts`:

```ts
declare namespace App {
  interface Locals {
    aronia: import("@aronia-cms/astro").AroniaLocals<import("./aronia.gen").Schema>;
  }
}
```

`AroniaLocals` holds `client` (bound to the request's site with `forSite`), `preview` (the session or `null`), `tags`, `page` (the page being rendered, or `null`), `gone` (whether the path is gone for good, `410`), and `url` (the public URL resolved by the middleware). When the app serves several sites and the site was picked per request, the response gets `Vary: Host`. If the request's host matches no site, `client` remains unbound and `unknownHost` is set, causing `resolvePage` to return `404` with `no-store`. `aroniaOf(Astro.locals)` returns these locals, or throws a `TypeError` naming the missing middleware. `pageOf(Astro.locals)` returns the current page or `null`.

#### Public URL and Host resolution

The middleware resolves the request's public URL once per request, after the revalidate endpoint. It uses that URL for preview routes, site selection, page cache keys, and `resolvePage`. It wraps `GET` and `HEAD` requests with the resolved URL; other methods keep their original request body and expose the URL in `Astro.locals.aronia.url`. An unknown hostname on an indexable site returns `404` with `Cache-Control: no-store`.

When `security.allowedDomains` matches `Host`, the middleware keeps Astro's validated URL. When it does not, Astro's Node adapter falls back to a probe host (`localhost` or an IP address):

- A `Host` header that is not a probe host is combined with Astro's scheme. A `Host` header matching Astro's URL needs no origin lookup.
- A probe `Host` (such as `docs.localhost:3000` or `localhost:<port>`) is used only when its host and port match a configured origin of a served site, including any locale origin. Ports are compared exactly, and an origin without an explicit port uses its scheme's default (`80` or `443`, from the origin's scheme rather than Astro's behind a TLS proxy).
- A probe `Host` that matches no configured origin keeps Astro's URL and serves the first site.

See [Render a site with Astro](aronia:$astro-front-end) for the proxy and `ARONIA_ALLOWED_HOSTS` setup, and [Headless front ends](aronia:$headless#astro) for how the site is chosen.

#### Origin caching and allowed hosts

Configured origins are cached for 1 minute. If reading origins fails, the middleware keeps Astro's URL, sends `Cache-Control: no-store`, and skips the page cache. For configured `security.allowedDomains` and the proxy, see [Render a site with Astro](aronia:$astro-front-end); for the origin and page caches, see [Caching](aronia:$caching) and [Cache headers and tags](aronia:$cache-headers).

### Pages and templates

`resolvePage(Astro, { path, select, shell })` resolves the request's path through the request's client, for the catch-all page `src/pages/[...path].astro`:

```astro
---
import { pageHead, resolvePage, seoHead } from "@aronia-cms/astro";
import PageTemplate from "@aronia-cms/astro/PageTemplate.astro";
import SeoHead from "@aronia-cms/astro/SeoHead.astro";
import type { Schema } from "../aronia.gen";
import { templates } from "../templates";

const result = await resolvePage(Astro);
if (result.kind !== "page") return result.response;
const { page, preview, site } = result;
const head = seoHead(page, { ...pageHead<Schema>(templates, page), site, noIndex: preview !== null });
---
<html>
  <head><SeoHead head={head} /></head>
  <body><PageTemplate templates={templates} page={page} /></body>
</html>
```

It returns `{ kind: "page", page, preview, site, client }`, or a non-page result with a `response` to return: `redirect` (redirect status and `Location`), `notFound` (an empty `404` or `410`), or `restricted` (a `RestrictedError` with status `401` or `403`). On a page, `resolvePage` sets `Astro.locals.aronia.page`; a redirect, `404`, `410`, or restricted response leaves it `null`. `site` is `cms.site()`, or `null` when it could not be read.

#### Handling 404 and 410 responses

Astro renders `404` with `src/pages/404.astro` in a second pass. The middleware carries the first pass's cache tags, its `resolvePage` response headers, and any `private` or `no-store` `Cache-Control` into that pass, so the 404 page's `Cache-Tag` holds the tags of everything read to make it, in both passes. A `404.astro` that fails is logged and answered with a short plain `404` and `Cache-Control: no-store`, without cache tags.

When `src/pages/404.astro` is prerendered, Astro serves it itself, without cache tags, and with a `Cache-Control` only in preview, for a signed-in visitor, or for a host that belongs to no site. The middleware rewrites `410` to that same page with status `410`. If `src/pages/404.astro` is prerendered, Astro does not allow rewriting an on-demand route to it, so a gone path returns a short plain HTML `410` response with its cache headers and tags intact and no error logged.

A page that fails renders `src/pages/500.astro` with status `500`, `Cache-Control: no-store` and the security headers. Keep that page and its layout free of CMS reads (reading from the CMS may be what failed) and on demand, not prerendered: the Astro starter includes one. With the page view's `deadlineMs`, the error page's reads get only what is left of the limit, never a new wait.

#### Template and head helpers

- `defineTemplates<Schema>()({ article: { component: ArticlePage, head, jsonLd } })` declares the registry. A page type without a template is a type error unless the registry has a `fallback`. With the page's `select` as a second type argument, each template's entry is typed as that select returns it. `head` returns `{ title?, description?, noIndex?, canonical?, image? }`.
- `templateFor(templates, type)` returns a page type's template.
- `pageHead(templates, page)` returns the template's title, description, `noIndex`, `canonical`, `image`, and `jsonLd`, without stega marks. `noIndex` only ever adds: a page in preview and a site that isn't indexable stay `noindex`.
- `seoHead(page, { title, description, baseUrl, site, canonical, xDefault, noIndex, image, siteName, organization, jsonLd })` returns the head for `SeoHead.astro`: the title, description, canonical URL, `hreflang` alternates, share image, and structured data. `canonical` replaces the page's own URL, as in `canonicalUrl`. A page is `noindex` with `noIndex`, when `site` isn't indexable, or when `site` is `null`. `image` (from `shareImageOf`) writes `og:image` absolute on the site's origin (left out without one), `og:image:alt`, `og:image:width`, `og:image:height`, and `twitter:card: summary_large_image`; no other Open Graph tags are written. `jsonLd: false` writes no structured data.
- `editableFor(preview)` returns `editable(entry, "heading")` and `editable.component(…)` bound to the request.

#### Page shell

`defineShell<Schema>()` declares the queries around every page, such as menus and settings. They need only the site and the locale, which the request's address already gives, so `resolvePage` can start their batch beside `resolve` instead of waiting for the layout.

```ts
// src/shell.ts
import { defineShell } from "@aronia-cms/astro";
import type { Schema } from "./aronia.gen";

export const shell = defineShell<Schema>()(({ q, site, locale }) => ({
  main: q.singleton("menu", { key: "main", locale }),
  footer: q.singleton("menu", { key: "footer", locale }),
}));
```

Pass `shell` to `resolvePage(Astro, { select, shell })`. In the layout, `readShell(Astro, shell)` returns the shell's results, typed by each query's name:

```astro
---
// src/layouts/Layout.astro
import { readShell } from "@aronia-cms/astro";
import { isAroniaError, isProblem } from "@aronia-cms/client";
import { shell } from "../shell";

// In an app serving several sites, catch not_found: a host no site has reaches its 404 page
// with readShell throwing the request's unknownHost.
const answer = await readShell(Astro, shell).catch((error: unknown) => {
  if (isAroniaError(error, "not_found")) return null;
  throw error;
});
const main = answer?.main;
const items = main === undefined || isProblem(main) ? [] : main.fields.items;
---
```

- `readShell(Astro, shell)` starts the batch itself when `resolvePage` was not given `shell`. Keep `shell` in a module so both the page and the layout use the same object.
- One batch serves every `readShell(Astro, shell)` call for a request and shell. The 404 page's second pass has the same request, so the 404 page makes one batch; a 410 page's 404 makes another. Only when the layout reads the shell do its tags enter the page's collector; a redirect that returns before the layout is not tagged by it.
- The shell's locale is the page's `route.locale`, so a page served from a fallback locale gets the menu for the address's locale. If a started batch used another locale (for example after a percent-encoded prefix), `readShell` reads it again in the right one.
- Each result is that query's result or a `BatchProblem`; test it with `isProblem`, or call `unwrap` to throw it. A query left out as `undefined` gives `undefined`, and a shell with no queries left makes no request. If the whole batch fails, `readShell` rejects and still adds the failed response's tags to the page.
- On an app serving several sites, a host that matches none gets its 404 from `resolvePage` with `Astro.locals.aronia.unknownHost` set; `readShell` throws that error, so catch `not_found` as the layout example does to render the 404 page.
- Preview tokens, visitor groups, and stega marks come from the request's client, so the batch sends the same headers as `resolve`.

### Components

| Component | Props |
|---|---|
| `ComponentList.astro` | `items`, `of`, `field`, `components`, `props`: as React's `ComponentList`, with Astro components as views. `ComponentViews<C, P>` types views that declare extra props `P`; `props` is an object or a function of the item, spread after `fields`, `componentKey`, and `edit`. |
| `ComponentItem.astro` | `value`, `of`, `field`, `components`, `props`: the same for a field that holds one component. |
| `RichText.astro` | `value`, `components` (Astro components per type receiving `fields`, `componentKey`, `edit`, and `node`; missing types are omitted with a warning; type with `RichTextComponents<C>`), `nodes` (top-level block overrides receiving `node` and `html`), `class`, `links`, `of`, and `field`. |
| `Image.astro` | `asset`, `sizes`, `preset`, `widths`, `formats`, `alt`, `priority`, `loading`, `class`, `pictureClass`, `data-aronia`. `class` goes on the `<img>`; `pictureClass` goes on the `<picture>`. SVG and other files the host doesn't transform render as a plain `<img>` with no `<picture>`. |
| `FieldHint.astro` | `of`, `field`: as React's `FieldHint`, rendered only in preview and when the read has a hint for the field. |
| `PageTemplate.astro` | `templates`, `page`. Sets `Astro.locals.aronia.page` from `page` too, so a prerendered page built by the content loader has the page for its component views. |
| `SeoHead.astro` | `head`, from `seoHead`. Put it in `<head>`. |
| `AroniaStatistics.astro` | `missing`. Records a view for the page resolved by `resolvePage`, or a 404 when `missing` is set in `404.astro` (not for a gone path, status `410`). See [Turn on statistics](aronia:$add-statistics). |
| `SearchStatistics.astro` | `term`, `locale`, `results`. Wraps search results (with `data-aronia-entry={id}` on each item) to record the search and any clicked result. |
| `AroniaPreview.astro` | `session`, `streamUrl`, `exitUrl`. In preview, the badge, the overlay, and the bridge, which reloads the page when a draft changes. Renders nothing outside preview. |

For a loop written in the template, `viewOf(components, component, of, field, key, active, extra?)` from `@aronia-cms/astro` returns `{ Component, props }` for one component, with `fields`, `componentKey`, `edit`, then `extra`. `ComponentViews<C, P>` works the same as in React: a view may declare extra props on its props type, `P` may be a named interface, and `P` is inferred from `props`, not from `components`. The keys `fields`, `componentKey`, and `edit` are reserved and rejected in `props` at the type level, in an object and in a function's result.

An Astro component view can call `pageOf(Astro.locals)` to read the current page (`entry`, `route`, `breadcrumbs`) without passing a prop. `resolvePage` sets it on demand, and `PageTemplate.astro` sets it for prerendered pages. It returns `null` on redirects, 404 responses, or pages where the middleware did not run.

In preview, text fields on the entry carry stega marks like any other value. `id`, `type`, and `locale` are safe to compare directly, while text needs `stegaClean`. Pass needed values as props to components that hydrate in the browser.

The package also re-exports `createTagCache`, `pictureOf`, `viewOf`, `pageOf`, `RestrictedError`, `isRestrictedError`, `stegaClean`, `stegaSplit`, `stegaDecode`, and `stegaEncode`, and from `@aronia-cms/forms/server`: `bypassesPageCacheForForm`, `currentFormPost`, and `formStateOf`, with the types `FormContext`, `FormPost`, and `FormState` from `@aronia-cms/forms`. It also exports `richTextSegments`, the function `RichText.astro` is built from, and the types `PageResult`, `ResolvedPage`, `PageContext`, `AroniaHead`, `AroniaHeadImage`, `RichTextSegment`, `RichTextNodes`, `RichTextComponentProps`, `RichTextComponents`, `TagCache`, `PreviewSession`, `StegaSegment`, `Edit`, `Template`, `Templates`, `TemplateProps`, `TemplateHead`, `PageHead`, `AroniaMiddlewareOptions`, `FormsMiddlewareOptions`, `Visitor`, `Editable`, `ComponentViewProps`, `ComponentViewExtras`, `ComponentViews`, `AroniaLocals`, `Shell`, `ShellContext`, and `ShellQueries`.

### Content layer loader

`aroniaLoader({ client, site, types, locale, concurrency })` from `@aronia-cms/astro/loader` loads a static build's pages into a content collection. It also exports `pageKey(id, locale)` and the types `AroniaPage` and `AroniaLoaderOptions`. Each entry is `{ path, locale, id, type, page }`, keyed by `pageKey(id, locale)`, and reads as a signed-out visitor.

The first build requests `since=latest` from the change feed to get a starting cursor, then reads every route and resolves each page, `concurrency` at a time (default 8). Against an older host that does not support `latest`, the loader falls back to draining the feed from the start. Later builds read only the change feed since the last cursor.

```ts
// src/content.config.ts
import { defineCollection } from "astro:content";
import { aroniaLoader } from "@aronia-cms/astro/loader";
import { cms } from "./cms";

export const collections = { pages: defineCollection({ loader: aroniaLoader({ client: cms }) }) };
```

