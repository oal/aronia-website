This page lists the npm packages for JavaScript and TypeScript front ends, their entry points, and their public API. For how they fit into a site, read [Headless front ends](aronia:$headless) first; for the HTTP endpoints underneath, see the [Query API reference](aronia:$query-api) and the [GraphQL reference](aronia:$graphql).

The packages are ES modules with TypeScript types. The framework-free ones (`@aronia-cms/client`, `@aronia-cms/richtext`, and `@aronia-cms/preview`) have no runtime dependencies beyond each other and run wherever `fetch` does: Node, Bun, Deno, workers, and edge runtimes.

## Packages

| Package | What it is | Entry points | Needs |
|---|---|---|---|
| `@aronia-cms/client` | The Query API client, typed by the generated schema, and helpers for SEO, images, navigation, search, revalidation, and a page cache. The Authoring API client. | `@aronia-cms/client`, `@aronia-cms/client/authoring` | `@aronia-cms/richtext` (optional peer, for rich-text types) |
| `@aronia-cms/richtext` | The rich-text document types, `toHtml`, `toPlainText`, and Markdown in both directions. | `@aronia-cms/richtext` | Nothing |
| `@aronia-cms/preview` | Preview without a framework: the preview routes, stega marks, editable attributes, the bridge, and the overlay. | `@aronia-cms/preview` | `@aronia-cms/client` |
| `@aronia-cms/react` | React components and hooks for components, rich text, images, templates, and preview. | `@aronia-cms/react` | `react` 19 or later |
| `@aronia-cms/astro` | The Astro adapter: middleware, page resolution, templates, components, and a content layer loader. | `@aronia-cms/astro`, `@aronia-cms/astro/loader`, and one per component (`@aronia-cms/astro/ComponentList.astro`, `ComponentItem.astro`, `RichText.astro`, `Image.astro`, `PageTemplate.astro`, `AroniaPreview.astro`, `SeoHead.astro`) | `astro` 7 or later |
| `@aronia-cms/tanstack-start` | The TanStack Start adapter: the client-safe half re-exports `@aronia-cms/react`; the server half mounts preview, revalidation, and the page cache. | `@aronia-cms/tanstack-start`, `@aronia-cms/tanstack-start/server` | `react` 19, `@tanstack/react-router`, and `@tanstack/react-start` 1.160 or later |
| `@aronia-cms/testing` | Typed seed plans and Playwright fixtures for end-to-end tests. | `@aronia-cms/testing`, `@aronia-cms/testing/playwright` | `@playwright/test` 1.50 or later |
| `aronia-cms` | The `aronia` CLI for JavaScript projects (`npx aronia-cms`). | The `aronia` binary | Node 18 or later |

`dotnet new aronia --frontend astro` and `--frontend tanstack` scaffold a front end with these packages, pinned to the release the template came from. Keep every `@aronia-cms` package at one version.

## `@aronia-cms/client`

```sh
npm install @aronia-cms/client @aronia-cms/richtext
```

[`dotnet aronia codegen`](aronia:$cli) writes `aronia.gen.ts`. It generates a fields interface and entry or component type for each content type, the page and entry unions (`PageType`, `EntryType`, `TypeKey`), the `Schema` type that parameterizes the client, and the runtime `schema` constant used to compile typed `select` queries.

After `TypeKey`, the generated module declares three component unions:

- `AnyComponent`: every component type, including the built-in `menuItem`.
- `AnyStandaloneComponent`: component types that can also exist as entries, such as shared components.
- `AnyEmbeddedComponent`: component types that exist only inside entries.

Retired component types stay in these unions while the host still serves them. Use `ComponentViews<AnyComponent>` for a shared view registry covering every component type, or `Exclude<AnyComponent, { type: "menuItem" }>` to omit the built-in menu item.

These generated type names are reserved and cannot be used as content type names (refused with `nameCollision`): `Schema`, `PageType`, `EntryType`, `TypeKey`, `AnyComponent`, `AnyStandaloneComponent`, `AnyEmbeddedComponent`, `SiteId`, `Locale`, `ResolveResult`, `Aronia`, and `AroniaRichText`. Declared names (`…Fields`, `…Entry`, types, and plain objects) must also be unique.

In the runtime `schema`, every image preset includes `width` and `height` typed as `number | null` (`null` when the model omits that dimension), so width-only and height-only presets type-check.

```ts
import { createClient } from "@aronia-cms/client";
import { schema, type Schema } from "./aronia.gen";

export const cms = createClient<Schema>({
  baseUrl: process.env.ARONIA_URL ?? "http://localhost:5180",
  schema,
  token: process.env.ARONIA_READ_TOKEN,
});

const result = await cms.resolve("/about");
const articles = await cms.entries("article", { sort: ["-publishedAt"], limit: 10 });
```

The client is server-side code: a read token must never reach a browser.

### `createClient` options

```ts
function createClient<S extends SchemaShape>(options: ClientOptions<S>): AroniaClient<S>;
```

| Option | Default | What it does |
|---|---|---|
| `baseUrl` | (required) | The host's base URL, such as `https://cms.example.com`. Without one, `createClient` throws a `TypeError`. |
| `site` | The schema's only site, when `schema` is given | The default site for queries that do not specify one (`cms.siteId`). Without it and without a single-site `schema`, a query without a site throws a `TypeError` pointing to `forSite`. Omit this option in an app that serves [several sites](aronia:$sites) so the adapters select each request's site. |
| `token` | none | A read token (`arr_…`). Optional for a public site. |
| `visitor` | none | Visitor context for reads: `{ groups: [...] }` for a signed-in visitor, or `null` for a signed-out visitor. Sent as `Aronia-Visitor-Groups`, and only when `token` is set. Without it, the token reads with all its groups. |
| `schema` | none | The generated `schema` constant. A typed `select` needs it; without it, a `select` throws a `TypeError`. |
| `fetch` | The global `fetch` | A `fetch` implementation. |
| `timeoutMs` | `10000` | The timeout of each attempt, in milliseconds. |
| `retries` | `1` | How often a GET is retried after a network failure or a `502`, `503`, or `504`, waiting 100 ms, then 200 ms, and so on. A POST is never retried. |
| `headers` | `{}` | Extra request headers. |
| `cacheTagHeader` | `Cache-Tag` | The response header the host sends cache tags in (`Aronia:Cache:TagHeader`: `Cache-Tag`, or `Surrogate-Key` for Fastly). Tags are also read from the body's `meta.cacheTags`. |
| `batchGetLimit` | `4000` | The longest URL sent as a GET. A longer query is sent as a `POST` batch of one, which returns the same response but isn't cached by shared caches or retried. |
| `documents` | none | The trusted documents `dotnet aronia codegen --graphql-documents` writes (`documents` from `aronia.documents.gen.ts`), for `graphql`. |
| `trustedDocuments` | `true` when `NODE_ENV` is `production` | Whether `graphql` sends a document by its trusted-document ID (`GET /graphql?id=`) or as text. |

Identical GETs in flight at the same time share one request, unless a caller passes its own `signal`.

### Reading

Every method accepts the query's options alongside the request options: `signal`, `token` (for this request only, such as a preview token), and `visitor`. Omitted options use the Query API's defaults.

| Method | Returns | Notes |
|---|---|---|
| `resolve(path, { site, locale, select })` | `{ kind: "entry", entry, route, breadcrumbs }` or `{ kind: "redirect", location, status, locale }` | What is published at a path. Redirects are returned instead of being followed. Nothing at that path throws an `AroniaError` with code `not_found`. `locale` is required on a site with a host per locale. |
| `resolveUrl(url, { select })` | The same | Resolves a full URL; the host picks the site by its hostnames. An unknown host throws `not_found` with reason `host`. |
| `entries(type, { site, locale, where, sort, limit, cursor, select, count })` | `{ items, next, total? }` | A listing of one type, or of several in one sort and one cursor (`["article", "news"]`). `where` and `sort` take `[Filterable]` and `[Sortable]` fields and the system fields; `sort` takes up to four keys, `-` first for descending. `limit` is 1 to 500 (default 50). `count: "exact"` adds `total`. |
| `counts(type, by, { site, locale, where, limit })` | `{ items, more }` | How many entries have each value of one `[Filterable]` field, largest first: `cms.counts("post", "tags")`. Each item is `{ value, count }`; a reference's value is a stub with its title and URL. |
| `entry(id, { site, type, locale, select })` | The entry | `type`, when known, types the result and the selection. |
| `singleton(type, { site, key, locale, select })` | The entry | A site's singleton of a type, or a keyed one (a menu) with `key`. |
| `tree({ site, root, depth, locale, select, maxNodes })` | `{ root, truncated }` | The navigation tree, paged through and nested: each node has `depth`, `hasChildren`, and `children`. Stops at `maxNodes` pages (default 10,000) with `truncated: true`. If the tree changes while it pages, it starts over once. |
| `routes({ site, locale, limit, cursor })` | `{ items, next }` | Every canonical route with its alternates and last change, for sitemaps and static builds. |
| `search(q, { site, type, locale, select, limit, cursor, snippet, prefix })` | `{ items, next }` | Full-text search, best match first. `snippet: true` adds `meta.snippet` to each item; `prefix: true` also matches the start of the last word, for search as you type. |
| `feed({ site, since, limit })` | `{ items, next, more }` | The change feed since a cursor, or pass `since: "latest"` to start at the end of the log now. Never cached; can't be batched. |
| `site(id?)` | The site | Its locales, URL strategy, `origin`, `origins` per locale, and whether it is `indexable`. Cached for 60 seconds per client, site, and token; when a refresh fails with a network error, a `5xx`, or a `429`, the last response is reused for up to 24 hours. |
| `sites()` | `{ items }` | The served sites the request can read, cached the same way. |
| `batch(queries)` | Each name's result or problem, and `meta.cacheTags` | Up to 10 named queries from `q` in one round trip. A failed sub-query holds its problem: test it with `isProblem`, or `unwrap` it to throw. |
| `graphql(document, variables?, options?)` | `{ data, errors, cacheTags }` | See [GraphQL](#graphql). |
| `pages(query)` | `AsyncIterable` of pages | Every page of a paged query (`entries`, `search`, `routes`, `tree`), following `next`. |

The [Query API reference](aronia:$query-api) describes the parameters, `select`, and `where` in full. A typed `select` is an object of `true` and nested selections, compiled to the compact syntax with its keys sorted, so equal selections give equal URLs:

```ts
const posts = await cms.entries("post", {
  where: { publishedOn: { gte: "2027-01-01" } },
  sort: ["-publishedOn"],
  select: { heading: true, hero: { preset: ["card"] }, authors: { name: true } },
});
```

`"*": true` keeps the fields not named, `sys: true` adds a referenced entry's system fields, `"...post": { … }` selects per type where a query returns several types, and an asset field takes `preset` with the names of image presets. Without `select`, an entry comes back whole and references come back as stubs.

### Query descriptors

`cms.q` builds the same queries without sending them, and `cms.run(query, options?)` sends one. Use them for batches and for `pages`:

```ts
const { menu, page } = await cms.batch({
  menu: cms.q.singleton("menu", { key: "main" }),
  page: cms.q.resolve("/about"),
});

for await (const page of cms.pages(cms.q.entries("post", { limit: 100 }))) {
  // page.items
}
```

`q` has every reading method above except `tree`'s walk: `q.tree` is one page of the walk, with `limit` and `cursor`. `nestTree(items)` nests the items of a walk you paged through yourself.

### GraphQL

```ts
graphql<TResult, TVariables>(
  document: GraphQLDocument<TResult, TVariables>,
  variables?: TVariables,
  options?: GraphQLRequestOptions, // RequestOptions and `trusted`
): Promise<GraphQLResult<TResult>>;
```

`document` is a typed document from gql.tada or GraphQL Codegen, a parsed document, or its text. `variables` is required when the document declares a required variable.

With `trustedDocuments` enabled, the client looks up the document's ID in `documents` by operation name and sends the ID. If the host does not recognize the ID, the client retries once by sending the query text, which a development host runs and a production host refuses. If the `documents` module is stale (its text for an operation differs from the passed document), a trusted call throws a `TypeError`, while an ad-hoc text call warns once.

A client bound to a site (`forSite`, or `site` in `createClient`) fills in a `$site` variable when the operation declares it and the call omits it. An explicit value, including `null`, is kept. Declare `$site` and pass it to the root fields (`entry(id: $id, site: $site)`) so a document follows the request's site.

A root field's problem is in `errors` with that field `null` in `data`. A request that runs nothing (an invalid document, a refused token, an ad-hoc document refused) throws an `AroniaError`, and a restricted read throws a `RestrictedError`, as REST does.

See [Trusted documents](aronia:$graphql) for registering them with the host.

### Scoped clients

Each of these returns a new client with the same configuration, sharing in-flight requests and the cached `site()` responses:

| Method | What it does |
|---|---|
| `withTags(collector)` | Reports every response's cache tags to `collector`, failed responses included. `createTagCollector()` makes one that keeps them, de-duplicated, in `tags`. |
| `withToken(token)` | Sends `token` instead of the configured one, such as the request's preview token (`arp_…`). |
| `withStega(on)` | Asks for stega marks (`Aronia-Stega: 1`) when `on`. Only a preview read is marked, and the header goes only with a token. The adapters turn it on in the admin's preview pane. |
| `withVisitor(visitor)` | Reads for a visitor: `{ groups }` for a signed-in visitor, `null` for a signed-out visitor (public content only), `undefined` for nobody in particular (the token's groups). |
| `forSite(site)` | Reads `site` in every query that names none, and gives it to a GraphQL document's `$site`. Keeps the token, visitor, stega, and tag collector. A site the schema doesn't have throws a `TypeError`. The adapters bind each request's client this way. |

`siteId` is the site the client reads: `createClient`'s `site`, the one `forSite` bound, or the schema's only site; `null` on a schema with several sites and no site given.

### Errors

Every failed read throws an `AroniaError`. Its properties are the [problem's](aronia:$apis) members:

| Property | What it holds |
|---|---|
| `status` | The HTTP status, or `0` when the host wasn't reached. |
| `code` | `usage`, `unauthenticated`, `refused`, `not_found`, `conflict`, `validation`, `needs_confirmation`, `rate_limited`, `unavailable`, or `internal`. |
| `reason`, `title`, `detail`, `hint`, `fix` | The problem's own members. |
| `fieldErrors` | The problem's `errors`: each a JSON Pointer, a code, and a message. |
| `traceId` | The host's trace ID, or `null`. |
| `extensions` | Members beyond the documented ones (`stepUp`, `approvalPath`, `contentHash`). |
| `cacheTags` | The failed response's cache tags. A `resolve` miss is tagged `r:{site}:{locale}`, so a 404 page can be purged when the page appears. |

- A network failure has code `unavailable` and reason `unreachable`. A timeout has code `unavailable` and reason `timeout`.
- A successful (2xx) response whose body isn't JSON has code `internal` and reason `badResponse`. An error status whose body isn't JSON (such as a proxy's error page) gets the code for its status, such as `unavailable` for a 502, 503, or 504, with no reason.
- A read of live content the reader isn't admitted to throws a `RestrictedError` subclass. It adds `visibility` (what admits a reader) and `signedIn`: `false` means ask the visitor to sign in (`401`), and `true` means they are not allowed to read it (`403`).
- Calls the client can refuse before sending (no site, a `select` without the schema, a field that isn't in the type, a batch of more than 10) throw a `TypeError`.

`isAroniaError(error, code?)` and `isRestrictedError(error)` test for them.

### SEO, sitemaps, and structured data

The helpers make URLs absolute on an explicit `baseUrl`, or on the site's origin for each URL's locale (`site`, from `cms.site()`).

| Function | What it returns |
|---|---|
| `canonicalUrl(page, { baseUrl, site, canonical })` | The canonical URL of a resolved page or an entry, or `null` when it has no path. `canonical` replaces the page's own URL: pass a query string (`?after=…`, for an older page of a paged list) to append to the page's path, or pass a path or full URL. |
| `alternateLinks(entry, { baseUrl, site, xDefault })` | The `hreflang` links: the entry's own locale and every locale it has a path in, plus `x-default` when `xDefault` names one. |
| `sitemap(routes, { baseUrl, site, locale })` | A sitemaps.org XML sitemap with `xhtml:link` alternates. It needs absolute URLs: without an origin it throws a `TypeError`. With a host per locale, `locale` keeps one origin's routes. |
| `routesByLocale(routes)` | The routes grouped by locale. |
| `robots(site, { sitemap, baseUrl, locale })` | A `robots.txt`: everything disallowed when the site isn't indexable, else everything allowed, with a `Sitemap:` line when `sitemap` names one. |
| `jsonLd(page, options)` | One schema.org graph for the page: `WebSite`, the publisher (`organization`), `WebPage`, `BreadcrumbList`, and the nodes `pieces` adds. `null` when the page has no absolute URL. |
| `jsonLdText(graph)` | The graph as the text of a `<script type="application/ld+json">`, escaped so the content can't end the element. |
| `urlOf(target, { site, locale })` | The href of a reference stub, an entry, an internal link, or a breadcrumb: absolute on another locale's origin when a site has a host per locale. |
| `redirectLocation(redirect, { site, locale })` | Where a redirect `resolve` returned sends the browser, on the right origin. |
| `localeFromPath(path, site, { url })`, `localeFromHost(url, site)` | The locale of a path under the site's URL strategy, or of a request's host. |
| `siteOrigin(site, locale?)` | A locale's origin, else the site's. |

```ts
import { sitemap, type RouteItem } from "@aronia-cms/client";

const routes: RouteItem[] = [];
for await (const page of cms.pages(cms.q.routes())) routes.push(...page.items);
const xml = sitemap(routes, { site: await cms.site() });
```

### Images

The image helpers build URLs within the host's unsigned transform policy: a preset or a width bucket, a format, and `dpr` up to 2. See [Media and image transforms](aronia:$media).

| Function | What it returns |
|---|---|
| `imageUrl(asset, { width, format, dpr, preset })` | The URL of a transform of an asset stub, the file itself when the host doesn't transform its type, or `null` when it has no file. |
| `imageSrcSet(asset, { widths, format, preset, presetInfo })` | A `srcset` of width buckets for one format. |
| `pictureOf(asset, { sizes, preset, widths, formats, alt, priority, loading })` | What a `<picture>` is built from: `sources`, best format first, and the `<img>` with `srcset`, `sizes`, `width`, `height`, `loading`, `decoding`, `fetchpriority`, and the focal point as `objectPosition`. `transformable` is `false` for an SVG and other files, which get a plain `<img>`. |
| `presetOf(schema, name)` | A named preset from the generated schema; an unknown name is a compile error. `width` and `height` are `number \| null`, so a preset that sets only one side works with `imageSize` and `pictureOf`. |
| `srcSetWidths`, `imageSize`, `focalPosition`, `isTransformable` | The pieces `pictureOf` is made of. |

`DEFAULT_WIDTHS` holds the default width buckets: 64, 128, 256, 384, 640, 750, 828, 1080, 1200, 1600, 1920, 2048, 2560, and 3840. `pictureOf` offers AVIF, WebP, then JPEG by default, limited to a preset's own formats.

### Navigation and search

- `nestTree(items)` nests the items of a tree walk under their parents, keeping sort order. It omits duplicate items and items whose parent hasn't been seen.
- `snippetParts(snippet)` splits a search snippet into runs of `{ text, match }`. Render them as text and wrap the matches in `<mark>`; never render them as HTML.

### Revalidation webhooks

Handles incoming [revalidation webhooks](aronia:$webhooks) and checks Standard Webhooks signatures using Web Crypto:

| Function | What it does |
|---|---|
| `createRevalidateHandler({ secret, purge, toleranceSeconds, maxBodyBytes, replayGuard })` | A `(request: Request) => Promise<Response>` with its own replay guard. |
| `handleRevalidate(request, options)` | The same, for one request. Returns `204` once `purge` has run, `401` when verification fails, `405` for anything but `POST`, and `413` for a body over `maxBodyBytes` (default 256 KiB). Given a `replayGuard` (`createReplayGuard()`), a message ID already purged within the window returns `204` without purging again; `createRevalidateHandler` supplies one. |
| `verifyWebhook(headers, body, { secret, toleranceSeconds })` | Checks `webhook-id`, `webhook-timestamp` (within `toleranceSeconds`, default 300), and a `v1,` signature in `webhook-signature` over the raw body. Throws `WebhookVerificationError`. |
| `parseRevalidation(body)` | Reads a verified body as an `aronia.revalidate` message: its `data.tags` are the cache tags to purge. |
| `signWebhook(secret, id, timestamp, body)` | Signs a message, for tests. |

`purge` receives the tags and the payload so you can purge an in-process cache, a CDN's purge-by-tag API, or both. `secret` is the webhook's `whsec_…` value.

### Page cache

`createTagCache(options)` is an in-memory page cache keyed by URL and indexed by cache tag, for a front end with no CDN in front of it. The adapters create one when a revalidation secret is configured.

```ts
const cache = createTagCache();
const response = await cache.handle(request, (request) => render(request));
cache.purge(["e:0195f3a2-…"]); // `s:{site}` drops the whole site
```

It keeps `GET` responses that are `200`, tagged, public, set no cookie, and don't include `Vary: *`; `HEAD` requests are served from a cached `GET`. Responses include `X-Aronia-Cache: hit` or `miss`.

| Option | Default | What it does |
|---|---|---|
| `ttlMs` | One hour | How long a page is kept without a purge. |
| `maxEntries` | `1000` | The most pages kept; the oldest go first. |
| `maxBytes` | 64 MiB | The most bytes of bodies kept. A body over a quarter of it isn't kept. |
| `maxVariantsPerPath` | `8` | The most variants kept per path, across query strings and `Vary` headers. |
| `key` | `defaultCacheKey` | The cache key of a URL: the path and the sorted query string, without tracking parameters (`utm_*`, `gclid`, `fbclid`, `msclkid`, `mc_cid`, `mc_eid`). |
| `tagHeader` | `Cache-Tag` | The response header that contains the page's cache tags. |
| `bypass` | none | Requests that never use the cache. |

### The Authoring client

`@aronia-cms/client/authoring` calls the [Authoring API](aronia:$apis): one typed call per operation of the catalog, its input and result types generated from the OpenAPI document.

```ts
import { createAuthoringClient } from "@aronia-cms/client/authoring";

const authoring = createAuthoringClient({
  baseUrl: "https://cms.example.com",
  token: () => process.env.ARONIA_TOKEN ?? null,
});

const changeset = await authoring.call("changesets.create", { title: "Spring campaign" });
await authoring.call("entries.update", { entry: pageId, changeset: changeset.id, set: { heading: "Spring is here" } });
```

| Option | Default | What it does |
|---|---|---|
| `baseUrl` | `""` (the same origin) | The host's origin. |
| `token` | (required) | A function that returns the bearer token for each call, or `null` for none. |
| `onUnauthorized` | none | Called once when a call returns `401`: refresh the token and return `true` to repeat the call. |
| `fetch` | The global `fetch` | A `fetch` implementation. |
| `headers` | `{}` | Extra request headers. |

`call(operation, input, options)` takes these call options:

| Option | What it does |
|---|---|
| `dryRun` | Runs the operation in a transaction that is rolled back. |
| `onConfirmToken` | Receives the `Aronia-Confirm-Token` a dry run returns. |
| `confirmToken` | Sends a confirm token from a dry run of the same call. |
| `idempotencyKey` | Sends `Idempotency-Key`. |
| `signal` | Aborts the call. |

A failed call throws an `AroniaError` with the problem. A file download (`uploads.file`) returns a `Blob`. `AuthoringInput<"entries.create">` and `AuthoringResult<"entries.create">` name an operation's types, and `buildAuthoringRequest` builds a call's request without sending it.

## `@aronia-cms/richtext`

```sh
npm install @aronia-cms/richtext
```

The rich-text document types (`RichText<C>`, its nodes and marks), pure renderers, and Markdown in both directions. A rich-text field's value is a ProseMirror-shaped document; see the `richText` kind in [Field types and attributes](aronia:$field-types).

| Function | What it does |
|---|---|
| `toHtml(doc, { components, links })` | Renders a document to an HTML string without a DOM. Text is escaped; a link with an unsafe scheme renders as its text. `components` renders each embedded component type to HTML; a component without a renderer renders nothing. Links use their resolved `url` when present and fall back to `ref.sys.url` from an older host, and carry no `target` or `rel`. |
| `toPlainText(doc, { component })` | The text without markup: blocks separated by a blank line, list items and table rows by a line break, table cells by a tab. For meta descriptions, search, and agents. |
| `fromMarkdown(markdown, { maxNodes, keys })` | Parses Markdown into a document: `{ doc, unsupported, issues }`. |
| `toMarkdown(doc, { component, internalLinks, keyOf })` | Writes a document as Markdown that `fromMarkdown` reads back as the same document. |
| `linkHref(mark, links?)`, `isSafeHref(href)` | A link mark's URL (an internal link's resolved `url`, else `ref.sys.url`), and whether a URL is `https`, `http`, `mailto`, `tel`, or relative. |
| `escapeText`, `escapeAttr` | HTML escaping. |
| `emptyRichText()`, `isEmptyRichText(doc)` | An empty document, and whether one is empty. |

On a site with a host per locale, pass `links` (`{ locale, origins }`, using the page's locale and `cms.site().origins`) to direct internal links for another locale to that locale's origin. Both `toHtml` and `linkHref` use an internal link's resolved `url` when the server sent one (the target's URL with the link's query and anchor) and fall back to `ref.sys.url` for a document from an older host. `url` is ignored on input, and links have no `target` or `rel`; a site that wants those can replace the link mark (for example with React's `marks` option).

### Markdown

`fromMarkdown` reads the same subset of GitHub Flavored Markdown as the host's `{ "$markdown": "…" }` input: ATX headings, paragraphs, hard breaks, nested bullet and ordered lists, block quotes, fenced code with a language, thematic breaks, pipe tables, bold, italic, strike, inline code, links with titles, and autolinks. `[text](aronia:<id>?<query>#<anchor>)` is an internal link, with the query and anchor optional; `[text](aronia:$key)` or `[text](aronia:$key#anchor)` is one by a plan's key, resolved only when `keys` maps the key to an entry ID. A key link can carry an anchor only, because a key may contain `?`; queries use the `aronia:<id>` form.

What rich text can't express is kept as text and reported in `unsupported` by kind (`directive`, `html`, `image`, `keyLink`, `nesting`, `tableAlignment`, `unsafeLink`), and in `issues` with its line and column. A document over `maxNodes` (default `MARKDOWN_MAX_NODES`, 50,000) throws `MarkdownTooLargeError`.

A component is a directive at the top level of the document:

```md
:::callout{#tip1 tone=tip title="Read this first"}
The body is **Markdown** too.
:::
```

- Three or more colons and the component type open it; a line of at least as many colons closes it.
- `#tip1` is the component's key. `name=value` sets a field: quote a value with `"` or `'` (a backslash escapes the quote), or leave it bare, where `true`, `false`, and numbers are those values and anything else is a string.
- The body, the lines up to the closing colons, is parsed as Markdown into `attrs.body`. A write puts it into the component type's first rich-text field.
- A directive inside another block, or one that isn't well formed, stays text and is reported as `directive`.

`toMarkdown` writes a component as a directive when Markdown can represent it: its key, fields that are one-line strings, numbers, or booleans, and a body. Anything else (a shared component, a list, an object) is omitted unless `component` renders it.

Internal links are written by their URL (the resolved `url` beside `ref`, or `ref.sys.url` from an older host). Pass `internalLinks: "ref"` to write `aronia:<id>?<query>#<anchor>` instead, or `aronia:$key` with its `#anchor` where `keyOf` knows the entry's key; a link with a query stays an id link. Underline, subscript, superscript, heading IDs, and table cell spans are omitted.

## `@aronia-cms/preview`

```sh
npm install @aronia-cms/preview
```

Preview for a server-rendered framework without an adapter. Most sites use it through `@aronia-cms/astro` or `@aronia-cms/tanstack-start`, which wire it up.

### Stega

In the admin's preview pane, the host marks the text of a preview read with its fields' addresses in invisible characters (stega marks), so clicking text opens its field. Marked strings render as they are, but a value used as a key, compared, cut to a length, or put in a URL must be cleaned first.

| Function | What it does |
|---|---|
| `stegaClean(value)` | Removes every mark from a string, or deeply from arrays and plain objects. |
| `stegaSplit(value)` | Splits a marked string into `{ text, address, start, end }` pieces, each the text up to a mark and its address. |
| `stegaDecode(value)` | The address of the first mark, or `null`. |
| `stegaEncode(value, address)`, `stegaEncodeBefore(value, address)` | Adds a mark after or before a value. |
| `hasStega(value)` | Whether a string may hold a mark. |
| `previewWantsStega(session, enabled)` | Whether a preview's reads should ask for marks: only with a confirmed admin origin, and unless `enabled` is `false`. |
| `withMarksInTextOnly(html, { keep })` | A rendered page with marks left only in its text and in `alt`, `title`, and `aria-label`. Elements named in `keep` are left as rendered. |

The client strips marks from the path it resolves, and `jsonLd` and the adapters' head helpers clean what they write.

### Editable attributes

Structural elements (an image, a list) contain no text to mark. `editableAttributes(entry, field, active)` returns `{ "data-aronia": "{id}:{locale}:{field}" }` when `active`, and `{}` otherwise. `editableComponentAttributes(entry, field, component, path, active)` addresses a component's field: by component key in a list (`sections[k:7Hq2].headline`), without a key in a field that holds a single component (`factBox.title`), or on its own entry when the component is shared.

`componentEdit(of, field, key, sys, active)` returns the `edit` a component's view gets. `of` is the entry, or the `edit` of the component around this one; `key` is `null` for a field's only component; `sys` is the component's. `edit("headline")` returns the attributes, and `edit.scope` and `edit.active` say where the fields are addressed and whether the page is in preview.

`viewFor(components, type)` picks a view from a map. It returns `null` for a type without one, with a warning once per type unless the map says `null`. The adapters' component lists are made of `componentEdit` and `viewFor`.

The React and Astro adapters bind these to the request's preview session.

### Preview routes

`handlePreviewRequest(request, { baseUrl, basePath, secureCookie, fetch })` handles preview's routes and returns `null` for any other path, so it can run first:

| Route | What it does |
|---|---|
| `GET {basePath}?path=…` | The bootstrap page. Its script posts the token from the URL fragment, which servers never see. |
| `POST {basePath}` | Checks the token with the host, sets an HttpOnly cookie that expires with it, and redirects to the path. |
| `GET {basePath}/exit` | Clears the cookie and redirects. |
| `GET {basePath}/stream` | Proxies the host's preview event stream with the cookie's token. |

`basePath` defaults to `PREVIEW_PATH` (`/__aronia/preview`). `secureCookie` (default `true`) marks the cookie `Secure`, `SameSite=None`, and `Partitioned`; browsers treat `http://localhost` as secure. Every response is `private, no-store`.

`previewTokenOfRequest(request)` returns the request's preview token without validating it. `previewSessionOfRequest(request, { baseUrl })` checks the token against the host and returns `{ token, session }` or `null`. The session includes `site`, `changesets`, `shared`, `expiresAt`, and `adminOrigin` (when the page runs in the admin's pane). A compare token also sets `published` (when reading published content) or `versions` (`{ changeset, side }`, for a published changeset's version overlay). Both are optional, and adapters handle them automatically.

### Which site a request is for

`siteOfRequest(cms, request, { site, preview })` returns `{ site, perRequest }`, the site a request is for, by the rule `Aronia.Razor` uses too:

1. `site` (the adapter's option), else the client's own (`cms.siteId`);
2. the host's only served site;
3. in preview, the preview token's site;
4. the site one of whose origins (any locale's) is the request's host;
5. the site the host is an alias of, by what `resolve?url=` answers for the host's root (kept a minute per host);
6. on a probe host (`localhost`, an IP address), or where the first site isn't indexable, the first site.

If no site matches, it throws `not_found` with the reason `host`, which surfaces proxies that rewrite `Host`. `perRequest` is `true` when the site came from steps 3 to 6, so responses vary on `Host`. The served sites come from `cms.sites()`, which the client caches for one minute.

### Bridge and overlay

These run in the browser:

- `startPreviewBridge({ refresh, streamUrl, onExpired, debounceMs })` listens to the preview stream and calls `refresh` when a draft in the stack changes (changes within `debounceMs`, default 150, are one refresh). When the token expires it reloads, unless `onExpired` says otherwise. It returns a function that stops it.
- `mountPreviewOverlay({ session, exitUrl, adminOrigin })` adds the preview badge with its Exit link and the visual-editing overlay that talks to the admin's pane. It returns a function that removes them.

### Slots

Two admin tabs can preview different stacks of the same site. Each preview pane has a slot, and every request from its frame names that slot: fetches send the `aronia-preview-slot` header, full-page loads send the `aronia_slot` query parameter, and the stream uses `?slot=`. A browser keeps cookies for at most eight slots (`MAX_PREVIEW_SLOTS`). The bridge and overlay configure slot transport themselves. For your own code:

- `installSlotTransport(document?)` makes the frame's same-origin fetches, links, and forms name its slot.
- `reloadPreview(document?)` reloads the page with the slot in its URL.
- `claimPreviewSlot(document?)` returns the frame's slot, or `null` outside the admin's pane.
- `withSlotParam(url, slot)` and `withoutSlotParam(path)` add and remove the parameter.

## `@aronia-cms/react`

```sh
npm install @aronia-cms/react @aronia-cms/client
```

| Export | What it is |
|---|---|
| `ComponentList` | Renders a field's components (`items`), each by the view for its type in `components`. `of` is the entry the field is in, or the `edit` of the component it is in, and `field` is its name. A view gets `ComponentViewProps<C>`: `fields`, `componentKey`, and `edit`. A type without a view is a type error; `null` omits it intentionally. |
| `ComponentItem` | The same for a field that holds one component (`value`). Renders nothing when it is `null`. |
| `RichText` | Renders a rich-text field (`value`) as React elements, with the same output as `toHtml`. `components` maps each component type the field allows to a React component, which gets `fields`, `componentKey`, `edit`, and `node`; it is required, and complete, exactly when the field allows components. `marks` and `nodes` override marks and block nodes; `className` wraps the content in a `<div>`; `links` as in `toHtml`. `of` and `field`, as in `ComponentList`, let the fields of its components be edited on the page. |
| `Image` | An image from an asset stub (`asset`): a `<picture>` from `pictureOf`, with its props (`sizes`, `preset`, `widths`, `formats`, `alt`, `priority`) and any other `<img>` attribute. |
| `defineTemplates<Schema>()({ … })` | Declares the template registry, one component per page type; a page type without one is a type error unless the registry has a `fallback`. A template can have `head(entry)` and `jsonLd(entry, context)`. |
| `PageTemplate` | Renders the template for `page.entry.type` from `templates` and provides `page` to `usePage` and nested component views. |
| `PageProvider` | Provides `page` to `usePage` when rendering templates manually (`{ page, children }`). `PageTemplate` wraps its template in `PageProvider` automatically. |
| `usePage<Schema>()` | Returns the current resolved page (`entry`, `route`, `breadcrumbs`), or `null` outside `PageTemplate` or `PageProvider`. Like `usePreview`, it is a hook, so pass needed values as props to islands that hydrate in the browser. In preview, `id`, `type`, and `locale` are safe to compare, while text fields need `stegaClean`. |
| `pageHead(templates, page)` | The page's title, description, and `jsonLd` from its template, without stega marks. |
| `PreviewProvider`, `usePreview()` | Provides and reads the preview session (`null` outside preview). |
| `useEditable()` | `editable(entry, "heading")` and `editable.component(entry, "sections", section, "headline")`, which return `data-aronia` in preview and nothing outside it. |
| `PreviewBridge` | Mounts the badge, the overlay, and the bridge, calling `refresh` when a draft changes. Renders nothing; does nothing outside preview. |
| `stegaClean`, `stegaSplit`, `stegaDecode`, `stegaEncode` | Re-exported from `@aronia-cms/preview`. |

## `@aronia-cms/astro`

```sh
npm install @aronia-cms/astro @aronia-cms/client
```

```ts
// src/middleware.ts
import { aroniaMiddleware } from "@aronia-cms/astro";
import { cms } from "./cms";

export const onRequest = aroniaMiddleware(cms);
```

### `aroniaMiddleware` options

```ts
function aroniaMiddleware<S extends SchemaShape>(cms: AroniaClient<S>, options?: AroniaMiddlewareOptions): MiddlewareHandler;
```

The middleware handles the preview routes and the revalidate endpoint. For every other on-demand request, it puts the client (bound to the request's preview token and a tag collector) in `Astro.locals.aronia`, and sets `Cache-Tag` and `Cache-Control` from what the page read. A prerendered page gets the client only.

The middleware resolves the request's public URL once. If Astro's own request URL uses a probe host (`localhost` or an IP address, which the Node adapter falls back to when `security.allowedDomains` does not match `Host`) and the `Host` header names another host, the middleware combines the `Host` header's host and port with Astro's scheme. Otherwise it keeps Astro's URL, which `security.allowedDomains` has already validated.

The middleware uses that resolved URL for preview routes, site selection, page cache keys, and `resolvePage`. It wraps `GET` and `HEAD` requests with the resolved URL; other methods keep their original request body and expose the URL in `Astro.locals.aronia.url`. An unknown hostname on an indexable site returns `404` with `Cache-Control: no-store`.

The starter's `astro.config.mjs` populates Astro's `security.allowedDomains` from `ARONIA_ALLOWED_HOSTS` (comma-separated public hostnames, including a port when it is not the scheme's default; empty by default and read at config load). Set `ARONIA_ALLOWED_HOSTS` to your public hostnames and configure your proxy to overwrite `Host` and `X-Forwarded-Host` with the public hostname. Do not set `security.allowedDomains` to `[{}]`. A bare `{}` trusts `X-Forwarded-Host` from any caller, which lets a visitor poison a `Host`-keyed cache with another host's page. `security.allowedDomains` still controls Astro's `Astro.url`, same-origin checks on preview form posts, and `clientAddress` behind a proxy; the middleware's `Host` fallback only keeps site selection and previews working when Astro's URL is a probe host.

| Option | Default | What it does |
|---|---|---|
| `baseUrl` | `ARONIA_URL`, else `http://localhost:5180` | The host's base URL, for the preview check and stream. |
| `site` | none | The site to read, by ID, in an app that serves several. Without it, the client's own site, else [the request's site](#which-site-a-request-is-for) (the preview token's, else the host name's). A prerendered page reads this site, else the client's own. |
| `revalidateSecret` | `ARONIA_REVALIDATE_SECRET` | The revalidation webhook's secret (`whsec_…`). Without one, the revalidate endpoint returns `404`. |
| `cache` | An in-memory `createTagCache()` when a revalidate secret is set, outside development | The page cache. `null` turns it off, for a CDN to cache instead; a cache you pass is used in development too. |
| `purge` | none | Purges elsewhere too, after the page cache: a CDN's purge-by-tag API. |
| `previewPath` | `/__aronia/preview` | Where the preview routes are mounted. |
| `revalidatePath` | `/__aronia/revalidate` | Where the revalidate endpoint is mounted. |
| `secureCookie` | `true` | Marks the preview cookie `Secure`. |
| `tagHeader` | `Cache-Tag` | The response header the page's cache tags go in. |
| `cacheControl` | `public, max-age=0, s-maxage=31536000, stale-while-revalidate=60` | `Cache-Control` for published pages, redirects, and not-founds. Other statuses get `no-store`, preview responses `private, no-store`, and a signed-in visitor's `private, max-age=0`. A `private` or `no-store` the page sets itself wins. |
| `stream` | `false` | Streams HTML as Astro renders it. By default a page is read whole first, so reads made by components rendered after its frontmatter tag it too, and stega marks are taken out of its head and attributes. |
| `stega` | `true` | Asks for stega marks in the admin's preview pane. `false` for a front end that can't take marked strings. |
| `visitor` | none | `(context) => Visitor \| null \| undefined`: the signed-in visitor's groups, from the app's own sign-in. Their requests skip the page cache and are `private`. Without it, every request reads as a signed-out visitor. |
| `fetch` | The global `fetch` | A `fetch` implementation for the preview check and stream. |

Development means a dev server: Vite's `import.meta.env.DEV`, else `NODE_ENV=development`. Vitest sets `import.meta.env.DEV`, so tests get no default page cache.

Declare the locals in `src/env.d.ts`:

```ts
declare namespace App {
  interface Locals {
    aronia: import("@aronia-cms/astro").AroniaLocals<import("./aronia.gen").Schema>;
  }
}
```

`AroniaLocals` holds `client` (bound to the request's site with `forSite`), `preview` (the session or `null`), `tags`, `page` (the page being rendered, or `null`), and `url` (the public URL resolved by the middleware). When the app serves several sites and the site was picked per request, the response gets `Vary: Host`. If the request's host matches no site, `client` remains unbound and `unknownHost` is set, causing `resolvePage` to return `404` with `no-store`. `aroniaOf(Astro.locals)` returns these locals, or throws a `TypeError` naming the missing middleware. `pageOf(Astro.locals)` returns the current page or `null`.

### Pages and templates

`resolvePage(Astro, { path, select })` resolves the request's path through the request's client, for the catch-all page `src/pages/[...path].astro`:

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

It returns `{ kind: "page", page, preview, site, client }`, or a non-page result with a `response` to return: `redirect` (the redirect status and `Location`), `notFound` (an empty `404`, which Astro renders with `src/pages/404.astro`), or `restricted` (with the `RestrictedError` and a `401` or `403`). On a page it also sets `Astro.locals.aronia.page`; a redirect, 404, or restricted page leaves it `null`. `site` is `cms.site()`, or `null` when it could not be read.

- `defineTemplates<Schema>()({ article: { component: ArticlePage, head, jsonLd } })` declares the registry. A page type without a template is a type error unless the registry has a `fallback`. With the page's `select` as a second type argument, each template's entry is typed as that select returns it.
- `templateFor(templates, type)` returns a page type's template.
- `pageHead(templates, page)` returns the template's title, description, and `jsonLd`, without stega marks.
- `seoHead(page, { title, description, baseUrl, site, canonical, xDefault, noIndex, siteName, organization, jsonLd })` returns the head for `SeoHead.astro`: the title, description, canonical URL, `hreflang` alternates, and structured data. `canonical` replaces the page's own URL, as in `canonicalUrl`. A page is `noindex` with `noIndex`, when `site` isn't indexable, or when `site` is `null`. `jsonLd: false` writes no structured data.
- `editableFor(preview)` returns `editable(entry, "heading")` and `editable.component(…)` bound to the request.

### Components

| Component | Props |
|---|---|
| `ComponentList.astro` | `items`, `of`, `field`, `components`: as React's `ComponentList`, with Astro components as views. |
| `ComponentItem.astro` | `value`, `of`, `field`, `components`: the same for a field that holds one component. |
| `RichText.astro` | `value`, `components` (an Astro component per component type, which gets `fields`, `componentKey`, `edit`, and `node`; a type without one is omitted, with a warning), `nodes` (overrides for top-level blocks, which get `node` and `html`, the markup it would have had), `class`, `links`, and `of` and `field` as in `ComponentList.astro`. Type `components` with `RichTextComponents<C>` to require one per type. |
| `Image.astro` | `asset`, `sizes`, `preset`, `widths`, `formats`, `alt`, `priority`, `loading`, `class`, `data-aronia`. |
| `PageTemplate.astro` | `templates`, `page`. Sets `Astro.locals.aronia.page` from `page` too, so a prerendered page built by the content loader has the page for its component views. |
| `SeoHead.astro` | `head`, from `seoHead`. Put it in `<head>`. |
| `AroniaPreview.astro` | `session`, `streamUrl`, `exitUrl`. In preview, the badge, the overlay, and the bridge, which reloads the page when a draft changes. Renders nothing outside preview. |

An Astro component view can call `pageOf(Astro.locals)` to read the current page (`entry`, `route`, `breadcrumbs`) without passing a prop. `resolvePage` sets it on demand, and `PageTemplate.astro` sets it for prerendered pages. It returns `null` on redirects, 404 responses, or pages where the middleware did not run.

In preview, text fields on the entry carry stega marks like any other value. `id`, `type`, and `locale` are safe to compare directly, while text needs `stegaClean`. Pass needed values as props to components that hydrate in the browser.

The package also re-exports `createTagCache`, `pictureOf`, `pageOf`, `RestrictedError`, `isRestrictedError`, `stegaClean`, `stegaSplit`, `stegaDecode`, and `stegaEncode`.

### Content layer loader

`aroniaLoader({ client, site, types, locale, concurrency })` from `@aronia-cms/astro/loader` loads a static build's pages into a content collection. The first build asks the change feed for `since=latest` for its starting cursor, then reads every route and resolves each, `concurrency` at a time (default 8). An older host that doesn't accept `latest` falls back to draining the feed from the start. Later builds read only the change feed since the last cursor. Each entry is `{ path, locale, id, type, page }`, keyed by `pageKey(id, locale)`. It reads as a signed-out visitor.

```ts
// src/content.config.ts
import { defineCollection } from "astro:content";
import { aroniaLoader } from "@aronia-cms/astro/loader";
import { cms } from "./cms";

export const collections = { pages: defineCollection({ loader: aroniaLoader({ client: cms }) }) };
```

## `@aronia-cms/tanstack-start`

```sh
npm install @aronia-cms/tanstack-start @aronia-cms/client
```

The package has two entry points. `@aronia-cms/tanstack-start` is safe in the browser: it re-exports `@aronia-cms/react` (all except `PreviewBridge`, including `PageProvider` and `usePage`) and adds `AroniaPreview` and `seoHead`. `@aronia-cms/tanstack-start/server` reads cookies and sets response headers, so import it only from server functions and `src/server.ts`.

### `aroniaHandler` options

```ts
// src/server.ts
import handler, { createServerEntry } from "@tanstack/react-start/server-entry";
import { aroniaHandler } from "@aronia-cms/tanstack-start/server";

const aronia = aroniaHandler();
export default createServerEntry({ fetch: (request) => aronia(request, (r) => handler.fetch(r)) });
```

`aroniaHandler(options)` wraps the app's request handler: the preview routes, the revalidate endpoint, then the page cache for everything else. Requests in preview bypass the cache.

| Option | Default | What it does |
|---|---|---|
| `baseUrl` | `ARONIA_URL`, else `http://localhost:5180` | The host's base URL. |
| `revalidateSecret` | `ARONIA_REVALIDATE_SECRET` | The revalidation webhook's secret. Without one, the revalidate endpoint returns `404`. |
| `cache` | An in-memory `createTagCache()` when a revalidate secret is set, outside development | The page cache. `null` turns it off; a cache you pass is used in development too. |
| `purge` | none | Purges elsewhere too, after the page cache. |
| `previewPath` | `/__aronia/preview` | Where the preview routes are mounted. |
| `revalidatePath` | `/__aronia/revalidate` | Where the revalidate endpoint is mounted. |
| `secureCookie` | `true` | Marks the preview cookie `Secure`. |

### Server functions

- `loadPage(cms, path, options)` resolves a path for the catch-all route: `{ page, preview, site }`. A redirect is thrown as the router's `redirect`, a missing route as its `notFound`, and a restricted page as the `RestrictedError` with the status set to `401` or `403`.
- `withRequest(cms, (client, preview) => …, options)` runs other reads for the current request: the client is bound to the request's preview token and a tag collector, and the response gets `Cache-Tag` and `Cache-Control`. Several server functions in one page load share the request's tags.
- `pathInput(path)` validates a path sent to a server function.
- `clientForRequest(cms, request, { site })` returns a client bound to a request's site outside a page server function, using the same site-resolution rules without preview. Use it in server routes such as `/sitemap.xml` and `/robots.txt` in apps that serve several sites.
- A request on a host that matches no site (in an app serving several, on an indexable site) returns not-found in `loadPage`.

TanStack Start writes errors thrown in a loader into the page's HTML. In production, `loadPage` and `withRequest` log the original error on the server and throw a sanitized `AroniaError` keeping only `status`, `code`, `reason`, and a general message (omitting `detail`, `hint`, `fix`, `fieldErrors`, and `extensions`). A `RestrictedError` passes unchanged, and development builds show everything. Always `await` reads inside the function, because returning an unawaited promise skips this sanitization.

```ts
// src/server/page.ts
import { createServerFn } from "@tanstack/react-start";
import { loadPage, pathInput } from "@aronia-cms/tanstack-start/server";
import { cms } from "./cms";

export const resolvePage = createServerFn({ method: "GET" })
  .validator(pathInput)
  .handler(({ data: path }) => loadPage(cms, path));
```

Both take these options:

| Option | Default | What it does |
|---|---|---|
| `baseUrl` | `ARONIA_URL`, else `http://localhost:5180` | The host's base URL, for the preview check. |
| `site` | none | The site to read, by ID, in an app that serves several. Without it, the client's own site, else [the request's site](#which-site-a-request-is-for) (the preview token's, else the host name's). The client the function gets is bound to it, and a page whose site the request picked varies on `Host`. |
| `tagHeader` | `Cache-Tag` | The response header the cache tags go in. |
| `cacheControl` | `public, max-age=0, s-maxage=31536000, stale-while-revalidate=60` | `Cache-Control` for published pages. A failed read gets `no-store`, preview `private, no-store`, a signed-in visitor `private, max-age=0`. A `private` or `no-store` set earlier wins. |
| `stega` | `true` | Asks for stega marks in the admin's preview pane. |
| `visitor` | none | The signed-in visitor's groups, or `null`. When omitted, the page is read as a signed-out visitor and cached publicly. |
| `fetch` | The global `fetch` | A `fetch` implementation for the preview check. |

TanStack Start streams the page, so stega marks are not automatically stripped from attributes or `<head>`. Clean values written there with `stegaClean`.

### Components

- `AroniaPreview` takes `session` and wraps the page: it provides the session to `useEditable` and `usePreview` and, in preview, mounts the badge, the overlay, and the bridge, which calls `router.invalidate()` when a draft changes.
- `seoHead(page, options)` takes the same options as Astro's and returns TanStack Router's `head()` shape, `{ meta, links }`, with the structured data as a `script:ld+json` entry.

## `@aronia-cms/testing`

```sh
npm install -D @aronia-cms/testing @playwright/test
```

Playwright fixtures give each worker its own changeset and preview token on a running host. The fixtures reach the host at `ARONIA_URL` (default `http://localhost:5180`) with the Authoring API token in `ARONIA_TOKEN`.

- `@aronia-cms/testing` exports `definePlan` and `deterministicId`. Type a seed plan with `as const satisfies Plan<Schema>` using the generated `Schema`; each key's entry ID is in `refs`.
- `@aronia-cms/testing/playwright` exports `aroniaTest`, `aroniaGlobalSetup`, and `expect`.

See [Test your site](aronia:$testing) for a walkthrough.

## `aronia-cms`

```sh
npx aronia-cms codegen
```

`aronia-cms` runs the native `aronia` [CLI](aronia:$cli) binary in a JavaScript project with no .NET SDK, with the same arguments, standard streams, and exit code. Each platform's binary is an optional dependency (`@aronia-cms/cli-linux-x64`, `@aronia-cms/cli-linux-arm64`, `@aronia-cms/cli-darwin-arm64`, `@aronia-cms/cli-win32-x64`), so the package manager installs only the one that fits. Installing with `--omit=optional` omits it.

| Variable | Effect |
|---|---|
| `ARONIA_CLI_PATH` | An `aronia` binary to run instead of the installed one. |
| `ARONIA_COMMAND` | How the CLI writes its own command line in hints and fixes. The launcher sets it to `npx aronia-cms` unless it is already set. |

On another platform, install the CLI with `dotnet tool install -g Aronia.Cli` or from the GitHub release.
