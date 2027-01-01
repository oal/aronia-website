This page lists the npm packages for JavaScript and TypeScript front ends, their entry points, and their public API. For how they fit into a site, read [Headless front ends](aronia:$headless) first; for the HTTP endpoints underneath, see the [Query API reference](aronia:$query-api) and the [GraphQL reference](aronia:$graphql).

The packages are ES modules with TypeScript types. The framework-free ones (`@aronia-cms/client`, `@aronia-cms/richtext`, `@aronia-cms/preview`, and the root entry of `@aronia-cms/forms`) have no runtime dependencies beyond each other and run wherever `fetch` does: Node, Bun, Deno, workers, and edge runtimes.

## Packages

| Package | What it is | Entry points | Needs |
|---|---|---|---|
| `@aronia-cms/client` | The Query API client, typed by the generated schema, and helpers for SEO, images, navigation, search, revalidation, and a page cache. The Authoring API client. | `@aronia-cms/client`, `@aronia-cms/client/authoring`, `@aronia-cms/client/statistics`, `@aronia-cms/client/statistics-element`, `@aronia-cms/client/collector` | `@aronia-cms/richtext` (optional peer, for rich-text types) |
| `@aronia-cms/richtext` | The rich-text document types, `toHtml`, `toPlainText`, and Markdown in both directions. | `@aronia-cms/richtext` | Nothing |
| `@aronia-cms/preview` | Preview without a framework: the preview routes, stega marks, editable attributes, the bridge, and the overlay. | `@aronia-cms/preview` | `@aronia-cms/client` |
| `@aronia-cms/react` | React components and hooks for components, rich text, images, templates, and preview. | `@aronia-cms/react` | `react` 19 or later |
| `@aronia-cms/forms` | Forms that editors build: the framework-free contract of `POST /__aronia/form`, React and Astro components that draw a form, and the server request scope. | `@aronia-cms/forms`, `@aronia-cms/forms/react`, `@aronia-cms/forms/server`, `@aronia-cms/forms/astro` | `@aronia-cms/richtext`; `react` 19 or later for the React entry (an optional peer); `astro` 7 or later for the Astro entry |
| `@aronia-cms/astro` | The Astro adapter: middleware (preview, revalidation, forms), page resolution, templates, components, and a content layer loader. | `@aronia-cms/astro`, `@aronia-cms/astro/integration`, `@aronia-cms/astro/loader`, and one per component (`@aronia-cms/astro/ComponentList.astro`, `ComponentItem.astro`, `RichText.astro`, `Image.astro`, `FieldHint.astro`, `PageTemplate.astro`, `AroniaPreview.astro`, `AroniaStatistics.astro`, `SearchStatistics.astro`, `SeoHead.astro`) | `astro` 7 or later |
| `@aronia-cms/tanstack-start` | The TanStack Start adapter: the client-safe half re-exports `@aronia-cms/react` and `@aronia-cms/forms/react`; the server half mounts preview, revalidation, forms, and the page cache. | `@aronia-cms/tanstack-start`, `@aronia-cms/tanstack-start/server` | `react` 19, `@tanstack/react-router`, and `@tanstack/react-start` 1.160 or later |
| `@aronia-cms/testing` | Typed seed plans and Playwright fixtures for end-to-end tests. | `@aronia-cms/testing`, `@aronia-cms/testing/playwright` | `@playwright/test` 1.50 or later |
| `aronia-cms` | The `aronia` CLI for JavaScript projects (`npx aronia-cms`). | The `aronia` binary | Node 18 or later |

`dotnet new aronia --frontend astro` and `--frontend tanstack` scaffold a front end with these packages, pinned to the release the template came from.

:::callout{tone=note title="Keep every @aronia-cms package at one version"}
The packages are released together at one version.
:::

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

These generated type names are reserved and cannot be used as content type names (refused with `nameCollision`): `Schema`, `PageType`, `EntryType`, `TypeKey`, `AnyComponent`, `AnyStandaloneComponent`, `AnyEmbeddedComponent`, `SiteId`, `Locale`, `ResolveResult`, `Aronia`, and `AroniaRichText`, plus the runtime constants `schema` and `manifestHash`. TypeScript reserved words (for example `class`) are refused with `nameCollision` too. Declared names (`…Fields`, `…Entry`, types, and plain objects) must also be unique. Property names and enum members may be reserved words.

In the runtime `schema`, every image preset includes `width` and `height` typed as `number | null` (`null` when the model omits that dimension), so width-only and height-only presets type-check.

```ts
import { aroniaUrl, createClient } from "@aronia-cms/client";
import { schema, type Schema } from "./aronia.gen";

export const cms = createClient<Schema>({
  baseUrl: aroniaUrl("http://localhost:5180"),
  schema,
  token: process.env.ARONIA_READ_TOKEN,
});

const result = await cms.resolve("/about");
const articles = await cms.entries("article", { sort: ["-publishedAt"], limit: 10 });
```

`aroniaUrl(development)` returns `ARONIA_URL`. Under a development server and in Vitest, it falls back to the address you pass (`http://localhost:5180` by default). Anywhere else it throws when the variable is missing, so a deployment that forgot it says so instead of looking for a CMS on its own machine. `cms.baseUrl` is the address the client uses.

:::callout{tone=warning title="A read token must never reach a browser"}
The client is server-side code. Keep the read token on the server, or anyone who sees it can read with its visibility groups.
:::

### `createClient` options

```ts
function createClient<S extends SchemaShape, const TSite extends SiteOf<S> = SiteOf<S>>(
  options: ClientOptions<S, TSite>,
): AroniaClient<S, [TSite] extends [never] ? string : SiteLocaleOf<S, TSite>>;
```

Entry, route, and breadcrumb locales are typed from the schema's sites. Call `forSite(site)` to bind a client to one site and narrow those locale types to that site's locales, or pass the site name as `createClient`'s second type argument alongside the `site` option.

| Option | Default | What it does |
|---|---|---|
| `baseUrl` | (required) | The host's base URL, such as `https://cms.example.com`. Without one, `createClient` throws a `TypeError`. |
| `site` | The schema's only site, when `schema` is given | The default site for queries that do not specify one (`cms.siteId`). Without it and without a single-site `schema`, a query without a site throws a `TypeError` pointing to `forSite`. Omit this option in an app that serves [several sites](aronia:$sites) so the adapters select each request's site. |
| `token` | none | A read token (`arr_…`). Optional for a public site. |
| `visitor` | none | Visitor context for reads: `{ groups: [...] }` for a signed-in visitor, or `null` for a signed-out visitor. Sent as `Aronia-Visitor-Groups` only when `token` is set; omitted, the token reads with all its groups. Invalid group names (`public`, `signedIn`, or containing a comma or space) throw a `TypeError`. |
| `schema` | none | The generated `schema` constant. A typed `select` needs it; without it, a `select` throws a `TypeError`. |
| `fetch` | The global `fetch` | A `fetch` implementation. |
| `timeoutMs` | `10000` | The timeout of each attempt, in milliseconds. A timeout is not retried, also in a static build or the Astro content layer loader, which use the same client. |
| `retries` | `1` | How often a GET is retried after a network failure (a refused or dropped connection, not a timeout) or a `502`, `503`, or `504`, waiting 100 ms, then 200 ms, and so on, within `deadlineMs`. A POST is never retried. |
| `deadlineMs` | none | The most a read may take in all, in milliseconds, from when it is sent to its answer: every attempt and every retry, and a slow body too. When it runs out the read throws a `DeadlineError` (`unavailable`, reason `deadline`, status `0`) and late reads fail at once instead of starting. `0` means no limit; a value too large for a timer is capped to about 24.8 days. The framework adapters set one deadline for each page view (10 000 ms by default); when it runs out during a `site()` or `sites()` refresh and a good answer is within its day, that answer is returned, and a late answer fills the entry unless a newer read has answered. `feed()` is not limited by it. |
| `headers` | `{}` | Extra request headers. |
| `cacheTagHeader` | `Cache-Tag` | The response header the host sends cache tags in (`Aronia:Cache:TagHeader`: `Cache-Tag`, or `Surrogate-Key` for Fastly). Tags are also read from the body's `meta.cacheTags`. |
| `batchGetLimit` | `4000` | The longest URL sent as a GET. A longer query is sent as a `POST` batch of one, which returns the same response but isn't cached by shared caches or retried. |
| `documents` | none | The trusted documents `dotnet aronia codegen --graphql-documents` writes (`documents` from `aronia.documents.gen.ts`), for `graphql`. |
| `trustedDocuments` | `true` when `NODE_ENV` is `production` | Whether `graphql` sends a document by its trusted-document ID (`GET /graphql?id=`) or as text. |

Identical GETs in flight at the same time share one request, unless a caller passes its own `signal`.

### Reading

Every method accepts the query's options alongside the request options: `signal`, `token` (for this request only, such as a preview token), `visitor`, and `deadlineMs` (the most this read may take, in milliseconds from now). Omitted options use the Query API's defaults.

| Method | Returns | Notes |
|---|---|---|
| `resolve(path, { site, locale, select })` | `{ kind: "entry", entry, route, breadcrumbs }`, `{ kind: "redirect", location, status, locale }`, or `{ kind: "gone", locale }` | What is published at a path. Redirects are returned rather than followed, and paths declared gone (`410`) return `gone` so the front end can answer `410` with its not-found page. Missing paths throw `AroniaError` with code `not_found`. `locale` is required on a host-per-locale site. |
| `resolveUrl(url, { select })` | The same | Resolves a full URL; the host picks the site by its hostnames. An unknown host throws `not_found` with reason `host`. |
| `entries(type, { site, locale, where, sort, limit, offset, cursor, select, count })` | `{ items, next, total? }` | Lists one type, or several in one sort and cursor (`["article", "news"]`). `where` and `sort` accept `[Filterable]`, `[Sortable]`, and system fields; `sort` takes up to four keys (`-` for descending), with titles and `[Sortable]` text in [language order](aronia:$query-api). `limit` is 1 to 500 (default 50). `count: "exact"` adds `total`. |
| `counts(type, by, { site, locale, where, limit })` | `{ items, more }` | How many entries have each value of one `[Filterable]` field, largest first: `cms.counts("post", "tags")`. Each item is `{ value, count }`; a reference's value is a stub with its title and URL. |
| `entry(id, { site, type, locale, select })` | The entry | `type`, when known, types the result and the selection. |
| `singleton(type, { site, key, locale, select })` | The entry | A site's singleton of a type, or a keyed one (a menu) with `key`. |
| `tree({ site, root, depth, locale, select, maxNodes, pageSize })` | `{ root, truncated }` | The navigation tree, paged through and nested: each node has `depth`, `hasChildren`, and `children`. Stops at `maxNodes` pages (default 10,000) with `truncated: true`. `pageSize` (1 to 500, default 500) sets how many pages each request asks for. If the tree changes while it pages, it starts over once. |
| `routes({ site, locale, limit, cursor })` | `{ items, next }` | Every canonical route with its alternates and last change, for sitemaps and static builds. |
| `search(q, { site, type, locale, where, select, limit, offset, cursor, snippet, prefix, count })` | `{ items, next, total?, totalKind? }` | Full-text search, best match first, filtered by a listing's `where`. `offset` skips hits for numbered pages (not with `cursor`), and `count: "exact"` adds `total` and `totalKind` (`"exact"`, `"moreThan"` or `"ranked"`). `snippet: true` adds `meta.snippet` to each item; `prefix: true` also matches the start of the last word, for search as you type. |
| `feed({ site, since, limit })` | `{ items, next, more }` | The change feed since a cursor, or pass `since: "latest"` to start at the current end of the log. Never cached; cannot be batched. |
| `site(id?)` | The site | Its locales, URL strategy, `origin`, per-locale `origins`, and `indexable`. Cached 60 seconds per client, site, and token, or answered from a cached `sites()` response. On a network error, `5xx`, or `429`, the last response is reused for up to 24 hours. |
| `sites()` | `{ items }` | The served sites the request can read, cached the same way. |
| `batch(queries)` | Each name's result or problem, and `meta.cacheTags` | Up to 10 named queries from `q` in one round trip. A failed sub-query holds its problem: test it with `isProblem`, or `unwrap` it to throw. |
| `graphql(document, variables?, options?)` | `{ data, errors, cacheTags }` | See [GraphQL](#graphql). |
| `pages(query)` | `AsyncIterable` of pages | Every page of a paged query (`entries`, `search`, `routes`, `tree`), following `next`. For `entries` and `search`, it drops `offset` once it sets `cursor` for the next page. |

For `entries` and `search`, `offset` skips that many results, up to `Aronia:Query:MaxOffset` (10,000 by default), and cannot be combined with `cursor`. `count: "exact"` counts every match (for search, capped at the 1,000 ranked hits and described by `totalKind`), ignoring `offset`.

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
| `withStega(on)` | Asks for stega marks (`Aronia-Stega: 1`) when `on`. Only a preview read is marked, and the header goes only with a token. The adapters turn it on in the admin's preview. |
| `withHints(on)` | Asks for field hints (`Aronia-Hints: 1`) when `on`: a preview read's entry documents carry `sys.hints` for empty fields that declare a placeholder. Only a preview read gets them, and the header goes only with a token. The adapters turn it on in preview. |
| `withVisitor(visitor)` | Reads for a visitor: `{ groups }` for a signed-in visitor, `null` for a signed-out visitor (public content only), `undefined` for nobody in particular (the token's groups). |
| `withDeadline(deadline)` | Shares one absolute deadline (`Date.now() + ms`; `null` or `0` removes it) between every read through this client and every client made from it. Reads past it fail at once with `DeadlineError` (`unavailable`/`deadline`) without starting; a read already waiting stops waiting at it, while a shared in-flight GET goes on for the others. When a caller gives up on a shared read or a kept `site()` answer at its deadline, new callers no longer join it, while those already waiting keep it. Keeps the token, visitor, stega and tag collector. The framework adapters set a page view's deadline this way. |
| `forSite(site)` | Reads `site` in every query that names none, passes it to a GraphQL document's `$site`, and narrows the client's entry, route, and breadcrumb locale types to `site`'s locales. Keeps the token, visitor, stega, and tag collector. Throws a `TypeError` if `site` is not in the schema. The adapters bind each request's client this way. |

`client.forgetReads()` forgets this client's GETs in flight and makes its kept `site()`/`sites()` answers stale, so callers after it start new reads instead of joining old ones. The last good `site()` answer stays as the fallback for a refresh that fails or runs out of time. The exported `forgetReads()` does the same for every client made by `createClient`. In a runtime without `WeakRef` or `FinalizationRegistry`, clients aren't registered, so the exported function doesn't reach them: call the client's own `forgetReads()` instead. Callers already waiting keep their answers.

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

#### Error codes and restricted reads

- A network failure has code `unavailable` and reason `unreachable`. A timeout of one attempt has code `unavailable` and reason `timeout`, and is not retried; a timeout while reading the body is reported the same way.
- A read that runs out of its total deadline (`deadlineMs` or `withDeadline`) throws a `DeadlineError` subclass with code `unavailable`, reason `deadline` and status `0`.
- A successful (2xx) response whose body isn't JSON has code `internal` and reason `badResponse`. An error status whose body isn't JSON (such as a proxy's error page) gets the code for its status, such as `unavailable` for a 502, 503, or 504, with no reason.
- A read of live content the reader isn't admitted to throws a `RestrictedError` subclass. It adds `visibility` (what admits a reader) and `signedIn`: `false` means ask the visitor to sign in (`401`), and `true` means they are not allowed to read it (`403`).
- Calls the client can refuse before sending (no site, a `select` without the schema, a field that isn't in the type, a batch of more than 10) throw a `TypeError`.

`isAroniaError(error, code?)`, `isRestrictedError(error)` and `isDeadlineError(error)` test for them.

#### Additional exports

- Runtime values: `buildRequest`, `buildUrl`, `toBatchEntry`, `visitorHeader`, `forgetReads`, `compileSelect`, `canonicalJson`, `documentId`, `documentText`, `operationNameOf`, `resolveDocument`, `sameDocument`, `codeForStatus`, `problemError`, `toProblem`, `isDevelopment`, `ARONIA_URL_MISSING`, `checkedFrameAncestors`, `contentSecurityPolicy`, `localImages`, `policyDirectives`, `secureHeaders`, `withImagesFrom`, `isProbeHost`, `uncachedError`, `QUERY_API_PATH`, `MAX_BATCH`, `DEFAULT_TREE_NODES`, `DEFAULT_DEADLINE_MS`, `DeadlineError`, `isDeadlineError`, `ENTRY_HEADER`, `ORIGIN_HEADER`, `SITE_HEADER`, `applyCacheLimit`, `cacheLifetimeSeconds`, `checkCacheLimit`, `createPageCacheLimit`, `LIMITED_HEADER`, `MAX_CACHE_LIMIT_SECONDS`, and `PAGE_CACHE_LIMIT_HEADER`.
- Client, GraphQL, SEO, media, webhook, and cache types: `BatchableKind`, `BatchEntry`, `BatchProblem`, `BatchResult`, `ClientOptions`, `CountsOptions`, `EntriesOptions`, `EntryOptions`, `FeedOptions`, `GraphQLRequestOptions`, `PageKeyOf`, `PagedKind`, `AroniaClient`, `Query`, `QueryArgs`, `QueryBuilder`, `QueryKind`, `RequestOptions`, `ResolveQueryOptions`, `ResolveUrlOptions`, `ResolveResultOf`, `RoutesOptions`, `SearchOptions`, `SingletonKeyOf`, `SingletonOptions`, `TagCollector`, `TreeOptions`, `TreeWalkOptions`, `Visitor`, `DocumentDecoration`, `DocumentNodeLike`, `GraphQLDocument`, `GraphQLError`, `GraphQLResult`, `ResolvedDocument`, `TrustedDocument`, `TrustedDocuments`, `VariablesArgument`, `JsonLdContext`, `JsonLdGraph`, `JsonLdIds`, `JsonLdInput`, `JsonLdNode`, `JsonLdOptions`, `JsonLdPieces`, `ContentSecurity`, `PolicyOptions`, `SecureHeadersOptions`, `AlternateLink`, `BaseOptions`, `CanonicalOptions`, `SiteOrigin`, `SitemapOptions`, `JsonValue`, `ProblemCode`, `ProblemDetails`, `ProblemError`, `ProblemFix`, `ImageFormat`, `ImageSource`, `ImageUrlOptions`, `NamedPreset`, `PictureImg`, `PictureOptions`, `PresetInfo`, `PresetsOf`, `ShareImage`, `ReplayGuard`, `RevalidatePayload`, `RevalidateHandlerOptions`, `VerifyOptions`, `TagCache`, `TagCacheHandleOptions`, `TagCacheOptions`, `PageCacheLimit`, and `PageCacheLimitOptions`.

#### Re-exported types

- Re-exported from `query.js`: `TypeKeyOf`, `FieldsOf`, `FiltersOf`, `SortsOf`, `PresetOf`, `SingletonsOf`, `LocaleOf`, `OrderedFilter`, `TextFilter`, `EqualityFilter`, `ListFilter`, `FieldFilter`, `SystemWhere`, `FiltersOfEvery`, `Where`, `CountableOf`, `CountedValue`, `SystemSortField`, `SortKey`, `FieldsSelect`, `EntrySelect`, `ComponentSelect`, `FieldSelect`, `TypeFragments`, `Select`, `SelectedFields`, `SelectedEntry`, `SelectedValue`, `Selected`, and `SelectInput`.
- Re-exported from `types.js` (entry, route, site, feed, search, tree, and draft types): `IsoDate`, `IsoTime`, `IsoInstant`, `GeoPoint`, `FocalPoint`, `AssetBlob`, `Alternates`, `PublishedSys`, `Entry`, `AnyEntry`, `EntryStub`, `RefStub`, `AssetStub`, `InternalLink`, `ExternalLink`, `Link`, `Keyed`, `Component`, `ResolvedRoute`, `ResolvedEntry`, `ResolvedRedirect`, `ResolvedGone`, `SchemaShape`, `PageEntry`, `EntryOf`, `SiteOf`, `SiteLocaleOf`, `LocaleOf`, `WithLocale`, `ResolveResult`, `SchemaFieldInfo`, `SchemaInfo`, `TreeItem`, `TreePage`, `TreeNode`, `Tree`, `Site`, `SiteList`, `RouteItem`, `RouteList`, `FeedItem`, `Feed`, `AuthoringSys`, `EditLease`, `ConflictMarker`, `DraftValue`, `DraftField`, `DraftFields`, `Draft`, `FieldPatch`, `EntryList`, `ValueCounts`, `SearchList`, `SearchHit`, `SearchSnippet`, `SnippetSection`, `WhereScalar`, and `WhereInput`.

### SEO, sitemaps, and structured data

The helpers make URLs absolute on an explicit `baseUrl`, or on the site's origin for each URL's locale (`site`, from `cms.site()`).

| Function | What it returns |
|---|---|
| `canonicalUrl(page, { baseUrl, site, canonical })` | The canonical URL of a resolved page or an entry, or `null` when it has no path. `canonical` replaces the page's own URL: pass a query string (`?after=…` or `?page=2`, for an older page of a paged list) to append to the page's path, or pass a path or full URL. |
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

const visitor = cms.withVisitor(null); // public pages only
const routes: RouteItem[] = [];
for await (const page of visitor.pages(visitor.q.routes())) routes.push(...page.items);
const xml = sitemap(routes, { site: await cms.site() });
```

### Images

The image helpers build URLs within the host's unsigned transform policy: a preset or a width bucket, a format, and `dpr` up to 2. See [Media and image transforms](aronia:$media).

| Function | What it returns |
|---|---|
| `imageUrl(asset, { width, format, dpr, preset })` | The URL of a transform of an asset stub, the file itself when the host doesn't transform its type, or `null` when it has no file. |
| `imageSrcSet(asset, { widths, format, preset, presetInfo })` | A `srcset` of width buckets for one format, where each entry uses the rendered file's actual width. Pass the preset's name as `preset` and the preset object as `presetInfo`. |
| `pictureOf(asset, { sizes, preset, widths, formats, alt, priority, loading })` | What a `<picture>` is built from: `sources`, best format first, and the `<img>` with `srcset`, `sizes`, `width`, `height`, `loading`, `decoding`, `fetchpriority`, and the focal point as `objectPosition`. A decorative asset's default `alt` is empty; an explicit `alt` wins. `transformable` is `false` for an SVG and other files, which get a plain `<img>`. |
| `presetOf(schema, name)` | A named preset from the generated schema; an unknown name is a compile error. `width` and `height` are `number \| null`, so a preset that sets only one side works with `imageSize` and `pictureOf`. |
| `presetsOf(schema)` | Every preset of the generated schema by name, once: `const presets = presetsOf(schema)`, then `<Image preset={presets.card} />`. An unknown name is a compile error. |
| `shareImageOf(asset, preset?)` | `{ url, alt?, width?, height? } \| null` for a page's share image (`TemplateHead.image`): a JPEG or PNG transform of an asset, or `null` for an SVG, untransformable file, or preset allowing neither JPEG nor PNG. A decorative asset has no `alt`. |
| `srcSetWidths`, `imageSize`, `focalPosition`, `isTransformable` | The helpers `pictureOf` is built from. `imageSize(asset, preset)` returns the rendered file dimensions according to the preset's `fit`. `srcSetWidths` returns the width buckets to request (`w`). A rendered file can be narrower than its bucket when using an `inside` preset or when the source image is smaller than the preset. |

With a preset, `shareImageOf` uses the preset's JPEG or PNG format and reports its rendered size. Without a preset, it picks the largest valid width bucket up to 1200, capped by the source width, and reports the matching size (as `imageSize` and `pictureOf` compute it).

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

An app that wires `createTagCache` and `handleRevalidate` itself must call the exported `forgetReads()` from `@aronia-cms/client` in `purge` before `cache.purge(tags)`. Otherwise a render that starts after the purge can join a read that began before it, and the page cache can store the old content under a ticket from after the purge. The adapters do this in their revalidate endpoint. `forgetReads()` forgets every client's GETs in flight and makes kept `site()`/`sites()` answers stale while keeping their last good answer as the fallback; those already waiting still get their answers. In a runtime without `WeakRef` or `FinalizationRegistry`, clients aren't registered, so call `client.forgetReads()` instead. The Astro adapter does. With TanStack Start on such a runtime, call it in the `purge` option of `aroniaHandler`.

### Page cache

`createTagCache(options)` is an in-memory page cache keyed by URL and indexed by cache tag, for a front end with no CDN in front of it. The adapters create one when a revalidation secret is configured.

```ts
const cache = createTagCache();
const response = await cache.handle(request, (request) => render(request));
cache.purge(["e:0195f3a2-…"]); // `s:{site}` drops the whole site; `x:{site}` drops collapsed pages
```

`handle(request, render, { deadline })` also takes a page view's deadline (epoch milliseconds; `0` or `null` means no limit): a request waiting for another request's render stops waiting at it, renders the page itself, and, if its own page limit has run out, fails at once. A failed or uncacheable render is never handed to those waiting, is never kept, and the next request tries again.

`budgetTags(tags, sites, max = 200)` applies the tag budget to a tag list: unchanged up to `max`, otherwise `s:{site}` and `x:{site}` for each site named by the `r:`, `l:`, `s:`, and `x:` tags or given in `sites`. If no site is known it keeps the first `max` tags rather than collapsing a non-empty list to nothing; a `max` below 1 is treated as 1.

If a page's tag or site is purged while the page is rendering, the response is still sent to the visitor, but the cache does not store it.

A page is kept for `ttlMs`. A page with a [cache limit](aronia:$cdn#shorten-one-page-s-lifetime) is kept for the shortest of `ttlMs`, the limit and the shared lifetime its `Cache-Control` states, and a hit of it has an `Age` header.

The cache-limit helpers are `createPageCacheLimit` (tracks the shortest limit on a page), `checkCacheLimit`, `applyCacheLimit`, and `cacheLifetimeSeconds`. `LIMITED_HEADER` is the header adapters mark a limited page with, `PAGE_CACHE_LIMIT_HEADER` carries the limit, and `MAX_CACHE_LIMIT_SECONDS` caps it. `PageCacheLimit` and `PageCacheLimitOptions` name the limit and its options.

It keeps `GET` responses that are `200`, tagged, public, set no cookie, and don't include `Vary: *`; `HEAD` requests are served from a cached `GET`. Responses include `X-Aronia-Cache: hit` or `miss`.

The cache derives a page's site from its `r:`, `l:`, `s:`, and `x:` tags. The `site` option names the site used when applying the tag budget to tags that name none: Astro passes a function of the request; TanStack Start passes its `site` option and receives the resolved request site through `Aronia-Site`.

The cache indexes every tag a page read, while the response header it stores and sends is capped at `maxTags` (default 200) to `s:{site}` and `x:{site}`. A publish of one entry still purges a large page precisely by its underlying `e:` tags, and `x:{site}` purges a page whose header was collapsed. `s:{site}` purges every page of the site, or every page when no site is known.

| Option | Default | What it does |
|---|---|---|
| `ttlMs` | One hour | How long a page is kept without a purge. |
| `maxEntries` | `1000` | The most pages kept; the oldest go first. |
| `maxBytes` | 64 MiB | The most bytes of bodies kept; the oldest go first. A single body over a quarter of this (16 MiB by default) isn't kept. |
| `maxVariantsPerPath` | `8` | The most variants kept per path, across query strings and `Vary` headers. A further variant replaces an expired one, or the least recently used one with a query string. Variants without a query string are kept. |
| `key` | `defaultCacheKey` | The cache key of a URL: the path and the sorted query string, without tracking parameters (`utm_*`, `gclid`, `fbclid`, `msclkid`, `mc_cid`, `mc_eid`). |
| `tagHeader` | `Cache-Tag` | The response header that contains the page's cache tags; used to read, cap, and write it. The adapters pass their `tagHeader` to the default cache. |
| `maxTags` | `200` | The most tags the stored and sent header carries before collapsing to `s:{site}` and `x:{site}`. |
| `site` | none | The site used for applying the tag budget when the page's tags name none: a string or a function of the request. Astro passes a function of the request; TanStack Start passes its `site` option and receives the resolved request site through `Aronia-Site`. |
| `bypass` | none | Requests that never use the cache. |

### Statistics

Helpers for sending counts to the optional [statistics module](aronia:$statistics). Framework adapters call these automatically; use them directly only for custom search boxes or frameworks without an adapter.

`@aronia-cms/client/statistics` runs in the browser, posts to `/__aronia/collect` on the site's origin, and never throws:

- `countView({ entry, locale })` records a page view once the tab is visible.
- `countMissing()` records the current URL as a 404.
- `countSearches({ settleMs })` returns a `SearchCounter` for a search box. Call `results({ term, locale, results, settled })` whenever results update, and `clicked(entry)` when a visitor opens a result. A search is recorded after `settleMs` (default `2000`) with no new term, immediately when `settled: true`, on a click, or when leaving the page.

`@aronia-cms/client/statistics-element` defines the `<aronia-statistics>` and `<aronia-search>` custom elements for server-rendered pages.

`@aronia-cms/client/collector` runs on the server. `createCollector({ url, token, fetch })` takes functions returning the CMS URL and token, and returns a `StatisticsCollector` exposing three methods:

- `handle(request, context)` handles `/__aronia/collect` and returns `null` for other paths.
- `page(request, response, context)` records a bot fetch.
- `flush(): Promise<void>` sends buffered events immediately.

`looksAutomated(userAgent)` reports whether a user agent says it is automated.

`context` provides `publicUrl`, `site`, and `preview`. Events flush in batches of up to 100 every 10 seconds and are dropped if the CMS rejects them.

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
| `token` | (required) | A function returning the bearer token for each call, or `null` for none; may return a `Promise`. |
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

A failed call throws an `AroniaError` with the problem. A file download (`uploads.file`) returns a `Blob`.

`stream(operation, input, options)` opens an operation that answers with a live server-sent event stream (`live.stream`) and returns the open `Response` to read event by event. `options` takes `signal` and `lastEventId`, which is sent as `Last-Event-ID` to resume after the last event read. A failed stream throws `AroniaError` with the problem.

`AuthoringInput<"entries.create">` and `AuthoringResult<"entries.create">` name an operation's types, and `buildAuthoringRequest` builds a call's request without sending it. The generated catalog also exports `AUTHORING_API_PATH`, `AUTHORING_ROUTES`, `AuthoringOperations`, `AuthoringOperationName`, plus the `AuthoringRoute` type for `AUTHORING_ROUTES` entries (each with `file` and `stream` booleans) and the `Run` type, with one `*Input` and `*Result` type per operation, and the client types `AuthoringClient`, `AuthoringClientOptions`, `AuthoringCallOptions`, `AuthoringStreamOptions`, and `AuthoringRequest`.

## `@aronia-cms/richtext`

```sh
npm install @aronia-cms/richtext
```

The rich-text document types (`RichText<C>`, its nodes and marks), pure renderers, and Markdown in both directions. A rich-text field's value is a ProseMirror-shaped document; see the `richText` kind in [Field types and attributes](aronia:$field-types).

| Function | What it does |
|---|---|
| `toHtml(doc, { components, links })` | Renders a document to an HTML string without a DOM. Escapes text; unsafe link schemes render as text. `components` renders embedded component types (missing renderers render nothing). Internal links use resolved `url` (falling back to `ref.sys.url`), and `newTab: true` adds `target="_blank" rel="noopener"`. |
| `toPlainText(doc, { component })` | The text without markup: blocks separated by a blank line, list items and table rows by a line break, table cells by a tab. For meta descriptions, search, and agents. |
| `fromMarkdown(markdown, { maxNodes, keys })` | Parses Markdown into a document: `{ doc, unsupported, issues }`. |
| `toMarkdown(doc, { component, internalLinks, keyOf, warnings })` | Writes a document as Markdown that `fromMarkdown` reads back as the same document. `warnings` receives `newTab` when a link's setting was dropped. |
| `linkHref(mark, links?)`, `isSafeHref(href)` | Returns a link mark's URL (an internal link's resolved `url`, falling back to `ref.sys.url`), and checks whether a URL uses `https`, `http`, `mailto`, `tel`, or a relative path. |
| `escapeText`, `escapeAttr` | HTML escaping. |
| `emptyRichText()`, `isEmptyRichText(doc)` | An empty document, and whether one is empty. |

Additional exports from `@aronia-cms/richtext`:

- Helpers, errors, and constants: `wholeNumber`, `headingLevel`, `isMarkdownSpace`, `keyOfLink`, `isLinkableKey`, `MarkdownTooLargeError` (thrown when `fromMarkdown` exceeds `maxNodes`), `INTERNAL_LINK_SCHEME` (`aronia:`), `KEY_LINK_PREFIX` (`aronia:$`), and the Markdown limits `MARKDOWN_MAX_LENGTH` (200,000), `MARKDOWN_MAX_NESTING` (6), `MARKDOWN_MAX_OUTPUT` (4,000,000), `MARKDOWN_MAX_NODES` (50,000), and `MARKDOWN_MAX_ISSUES` (100).
- Option and result types: `ToHtmlOptions`, `ToPlainTextOptions`, `FromMarkdownOptions`, `ToMarkdownOptions`, `MarkdownResult`, `MarkdownIssue`, `MarkdownDocument`, `MarkdownComponentNode`, `ComponentHtmlRenderer`, and `LinkOrigins`.
- Document types re-exported from `types.js`: `RICH_TEXT_SCHEMA_VERSION`, marks (`BoldMark`, `ItalicMark`, `UnderlineMark`, `StrikeMark`, `CodeMark`, `SubscriptMark`, `SuperscriptMark`, `ExternalLinkAttrs`, `InternalLinkAttrs`, `LinkMark`, `Mark`, `MarkType`), and nodes (`TextNode`, `HardBreakNode`, `InlineNode`, `ParagraphNode`, `HeadingLevel`, `HeadingNode`, `BulletListNode`, `OrderedListNode`, `ListItemNode`, `BlockquoteNode`, `CodeBlockNode`, `HorizontalRuleNode`, `TableCellAttrs`, `TableHeaderNode`, `TableCellNode`, `TableRowNode`, `TableNode`, `BlockNode`, `ComponentLike`, `ComponentNode`, `RichTextNode`, `BlockType`, `BlockNodeOf`, `RichText`, `emptyRichText`, and `isEmptyRichText`).

On a site with a host per locale, pass `links` (`{ locale, origins }`, using the page's locale and `cms.site().origins`) to resolve cross-locale internal links to the target locale's origin. Both `toHtml` and `linkHref` prefer the server's resolved `url` (including query and anchor) and fall back to `ref.sys.url` for documents from older hosts. `url` is ignored on input. A link's `newTab` writes `target="_blank" rel="noopener"` in `toHtml`, React, Astro, and Razor.

Opening a new tab without warning can disorient screen-reader and keyboard users. React's `RichText` can override the link mark to add a visible indicator and screen-reader text; the override receives the link's `newTab`. Razor's `<RichTextView>` has the same hook through `<Mark>`. `toHtml` and Astro's `RichText.astro` render fixed markup: style `a[target="_blank"]` or add the note with CSS there.

```tsx
import { linkHref, type LinkOrigins } from "@aronia-cms/richtext";

const links: LinkOrigins = { locale: page.entry.locale, origins: site.origins };

<RichText
  value={entry.fields.body}
  links={links}
  marks={{
    link: ({ mark, children }) => {
      const href = linkHref(mark, links);
      if (href === null) return <>{children}</>;
      return (
        <a href={href} title={mark.attrs.title} target={mark.attrs.newTab ? "_blank" : undefined} rel={mark.attrs.newTab ? "noopener" : undefined}>
          {children}
          {mark.attrs.newTab ? <span className="visually-hidden"> (opens in a new tab)</span> : null}
        </a>
      );
    },
  }}
/>
```

### Markdown

`fromMarkdown` reads the same subset of GitHub Flavored Markdown as the host's `{ "$markdown": "…" }` input: ATX headings, paragraphs, hard breaks, nested bullet and ordered lists, block quotes, fenced code with a language, thematic breaks, pipe tables, bold, italic, strike, inline code, links with titles, and autolinks.

`[text](aronia:<id>?<query>#<anchor>)` is an internal link with an optional query and anchor. `[text](aronia:$key)` and `[text](aronia:$key#anchor)` link by plan key when `keys` maps that key to an entry ID; because plan keys may contain `?`, key links support only anchors, and links with a query must use `aronia:<id>`. An anchor or query cannot contain `#`, whitespace, control characters, `(`, `)`, `<`, or `>`. A link breaking that rule stays text and is reported as `unsafeLink`, or `keyLink` for a key link.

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

Internal links are written as URLs (using the resolved `url`, or `ref.sys.url` on older hosts). Pass `internalLinks: "ref"` to write `aronia:<id>?<query>#<anchor>` instead, or `aronia:$key` (with optional `#anchor`) when `keyOf` returns a key; links with a query stay in the ID form. Underline, subscript, superscript, heading IDs, table cell spans, and a link's `newTab` are omitted; pass `warnings` to receive `newTab` when it was dropped.

## `@aronia-cms/preview`

```sh
npm install @aronia-cms/preview
```

Preview for a server-rendered framework without an adapter. Most sites use it through `@aronia-cms/astro` or `@aronia-cms/tanstack-start`, which wire it up.

### Stega

In the admin's preview, the host marks the text of a preview read with its fields' addresses in invisible characters (stega marks), so clicking text opens its field. Marked strings render as they are, but a value used as a key, compared, cut to a length, or put in a URL must be cleaned first.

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

### Field hints

A preview read that sends `Aronia-Hints: 1` (the client's `withHints(true)`) gets `sys.hints` on its entry documents. Each key is `{entryId}:{path}` (a shared component uses its own entry and a path from its root); each value is `{ label, placeholder, kind }` with `kind` one of `text`, `richText`, `asset`, or `components`. Hints exist only for empty fields that declare a placeholder in `[Display]` or a labels file. Fields marked `[Hidden]`, `[ReadOnly]`, or `[Retired]`, and fields withheld from the reader, get none. Published reads, read and visitor tokens, and GraphQL ignore the header.

`hintFor(of, path)` returns `{ scope, hint }` for an entry or an `edit` (which carries the page's hints in `edit.hints`), or `null` when the read has no hint for that field. `FieldHintProps` types what the adapters' `FieldHint` takes: `of` and `field`. The preview package exports `FieldHint`, `FieldHintKind`, and `FieldHintMap` types.

The overlay styles `.aronia-hint` spans and hides them in a comparison frame (`compare=1`) or a static picture (`static=1`); see [Placeholders in empty fields](aronia:$preview#placeholders-in-empty-fields).

### Preview routes

`handlePreviewRequest(request, { baseUrl, basePath, secureCookie, timeoutMs, fetch })` handles preview's routes and returns `null` for any other path, so it can run first:

| Route | What it does |
|---|---|
| `GET {basePath}?path=…` | The bootstrap page. Its script posts the token from the URL fragment, which servers never see. |
| `POST {basePath}` | Checks the token with the host, sets an HttpOnly cookie that expires with it, and redirects to the path. |
| `GET {basePath}/exit` | Clears the cookie and redirects. |
| `GET {basePath}/stream` | Proxies the host's preview event stream with the cookie's token. |

`basePath` defaults to `PREVIEW_PATH` (`/__aronia/preview`). `secureCookie` (default `true`) marks the cookie `Secure`, `SameSite=None`, and `Partitioned`; browsers treat `http://localhost` as secure. `timeoutMs` (default `10000`) is how long entering a preview and starting its stream wait for the CMS before answering `503`. Every response is `private, no-store`.

`previewTokenOfRequest(request)` returns the request's preview token without validating it. `previewSessionOfRequest(request, { baseUrl })` checks the token against the host and returns `{ token, session }` or `null`. The session includes `site`, `changesets`, `shared`, `expiresAt`, and `adminOrigin` (when the page runs in the admin's pane). A compare token also sets `published` (when reading published content) or `versions` (`{ changeset, side }`, for a published changeset's version overlay). Both are optional, and adapters handle them automatically. `cursor` is an opaque stream position at the time of the check (for `startPreviewBridge`), omitted on older hosts.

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

- `startPreviewBridge({ cursor, refresh, streamUrl, onExpired, debounceMs })` listens to the preview stream and calls `refresh` when a draft in the stack changes (collapsing changes within `debounceMs`, default `150`). Pass the session's `cursor` so changes saved between page render and stream open trigger a single refresh. When the token expires, it reloads unless `onExpired` overrides it. If the stream disconnects (for example, during a host restart), the bridge reconnects with backoff (2 seconds up to 30 seconds) and refreshes once if any changes were missed. Returns a cleanup function.
- `mountPreviewOverlay({ session, exitUrl, adminOrigin })` adds the preview badge with its Exit link and the visual-editing overlay that talks to the admin. It returns a function that removes them.

### Slots

Two admin tabs can preview different stacks of the same site. Each admin tab has a slot, and every request from its frame names that slot: fetches send the `aronia-preview-slot` header, full-page loads send the `aronia_slot` query parameter, and the stream uses `?slot=`. A browser keeps cookies for at most sixteen slots (`MAX_PREVIEW_SLOTS`). The bridge and overlay configure slot transport themselves. For your own code:

- `installSlotTransport(document?)` makes the frame's same-origin fetches, links, and forms name its slot.
- `reloadPreview(document?)` reloads the page with the slot in its URL.
- `claimPreviewSlot(document?)` returns the frame's slot, or `null` outside the admin.
- `withSlotParam(url, slot)` and `withoutSlotParam(path)` add and remove the parameter.

Lower-level exports for wiring preview yourself:

- Server helpers: `addressLocale`, `bootstrapPage`, `bootstrapScript`, `checkPreviewToken`, `clearPreviewCookie`, `enterPreview`, `exitPreview`, `handlePreviewRequest`, `isPreviewToken`, `isProbeHost`, `isSameOriginPost`, `localeOfRequest`, `normalizeOrigin`, `previewCookie`, `previewSessionOf`, `previewSessionOfRequest`, `previewStream`, `previewTokenFrom`, `previewTokenOfRequest`, `readsPreviewSelector`, `redirectOfRequest`, `requestedPreviewLocale`, `requestedPreviewSlot`, `resolveOfRequest`, `safeRedirectPath`, `siteOfRequest`, and `PREVIEW_PATH`.
- Slot helpers: `isPreviewLocale`, `isPreviewSlot`, `previewSlotFrom`, `readSlotState`, `slotAdminCookieName`, `slotCookieName`, and `MAX_PREVIEW_SLOTS`.
- Editable-scope helpers: `componentScope`, `editableRef`, `entryScope`, and `parseEditableRef`. These are the scope and ref primitives `editableAttributes` and `componentEdit` are built from.
- Bridge and overlay helpers and constants: `describeStack`, `holdRefreshes`, `pathWithin`, `readHighlight`, `readOpened`, `readPatch`, `readPoint`, `anchorsAt`, `fingerprint`, `lineTarget`, `readOutline`, `readScrollTo`, `PREVIEW_ADMIN_COOKIE`, `PREVIEW_COOKIE`, `PREVIEW_LOCALE_HEADER`, `PREVIEW_LOCALE_PARAM`, `PREVIEW_SLOT_COOKIE`, `PREVIEW_SLOT_HEADER`, `PREVIEW_SLOT_PARAM`, `PREVIEW_SLOT_STORAGE`, `PREVIEW_SLOT_WINDOW_NAME`, `PREVIEW_FEATURES`, `PREVIEW_PROTOCOL_VERSION`, and `STATIC_FEATURES`.
- Types: `PreviewSession`, `PreviewVersions`, `PreviewOptions`, `RequestResolvers`, `RequestSite`, `RequestSiteChoice`, `SiteSource`, `BridgeOptions`, `OverlayOptions`, `SlotState`, `StegaSegment`, `MarkupOptions`, `ComponentField`, `ComponentIn`, `EditableAttributes`, `EditableComponent`, `EditableEntry`, `EditableScope`, `FieldHint`, `FieldHintKind`, `FieldHintMap`, `FieldPath`, `ComponentViewProps`, `Edit`, `EditPath`, `FieldHintProps`, `FieldHolding`, `HintPath`, `OutlineEntry`, `OutlineMessage`, `OutlineStyle`, `PlacedRegion`, `ScrollAnchor`, `ScrollMessage`, `ScrollToMessage`, and bridge messages (`EditMessage`, `EditMessages`, `EditableField`, `FieldsMessage`, `FocusMessage`, `HighlightMessage`, `OpenMode`, `OpenedMessage`, `PatchMessage`, `PointMessage`, `ReadyMessage`, `RegionMessage`, `RegionRect`).

## `@aronia-cms/react`

```sh
npm install @aronia-cms/react @aronia-cms/client
```

| Export | What it is |
|---|---|
| `ComponentList` | Renders a field's components (`items`) using `components`, with `of` (entry or parent `edit`) and `field`. Each view receives `ComponentViewProps<C>` (`fields`, `componentKey`, `edit`) plus optional `props`. Missing views are type errors; `null` omits a type. `children(view, item)` wraps each rendered view. |
| `ComponentItem` | The same for a field that holds one component (`value`), including `props`. Renders nothing when it is `null`. |
| `RichText` | Renders a rich-text field (`value`) as React elements with the same output as `toHtml`. `components` maps allowed embedded component types (required when the field allows components); `marks` and `nodes` override marks and blocks; `className`, `links`, `of`, and `field` configure wrapper, links, and editing. |
| `Image` | An image from an asset stub (`asset`): a `<picture>` from `pictureOf`, with its props (`sizes`, `preset`, `widths`, `formats`, `alt`, `priority`, `pictureClassName`) and any other `<img>` attribute. `className` goes on the `<img>`; `pictureClassName` goes on the `<picture>`. SVG and other files the host doesn't transform render as a plain `<img>` with no `<picture>`. |
| `FieldHint` | `<FieldHint of={entry} field="heading" />` renders an empty field's placeholder hint in preview; in a component view use `of={edit}` and the component's field path. It renders nothing outside preview or when the read has no hint for the field, and published HTML is unchanged. See [Placeholders in empty fields](aronia:$preview#placeholders-in-empty-fields). |
| `defineTemplates<Schema>()({ … })` | Declares the template registry, one component per page type; a page type without one is a type error unless the registry has a `fallback`. A template can have `head(entry)` returning `{ title?, description?, noIndex?, canonical?, image? }`, and `jsonLd(entry, context)`. |
| `PageTemplate` | Renders the template for `page.entry.type` from `templates` and provides `page` to `usePage` and nested component views. |
| `PageProvider` | Provides `page` to `usePage` when rendering templates manually (`{ page, children }`). `PageTemplate` wraps its template in `PageProvider` automatically. |
| `usePage<Schema>()` | Returns the current resolved page (`entry`, `route`, `breadcrumbs`), or `null` outside `PageTemplate` or `PageProvider`. Like `usePreview`, it is a hook, so pass needed values as props to islands that hydrate in the browser. In preview, `id`, `type`, and `locale` are safe to compare, while text fields need `stegaClean`. |
| `pageHead(templates, page)` | The page's title, description, `noIndex`, `canonical`, `image`, and `jsonLd` from its template, without stega marks. `noIndex` only ever adds: a page in preview and a site that isn't `indexable` stay `noindex`. |
| `PreviewProvider`, `usePreview()` | Provides and reads the preview session (`null` outside preview). |
| `useEditable()` | `editable(entry, "heading")` and `editable.component(entry, "sections", section, "headline")`, which return `data-aronia` in preview and nothing outside it. |
| `PreviewBridge` | Mounts the badge, the overlay, and the bridge, calling `refresh` when a draft changes. Renders nothing; does nothing outside preview. |
| `stegaClean`, `stegaSplit`, `stegaDecode`, `stegaEncode` | Re-exported from `@aronia-cms/preview`. |

In `ComponentList`, `props` is an object or a function of the item, spread after `fields`, `componentKey`, and `edit`; a view mapped to `null` is left out and not passed to `children`. In `RichText`, each component renderer receives `fields`, `componentKey`, `edit`, and `node`, a `marks.link` override receives `newTab`, `className` wraps the output in a `<div>`, and `links`, `of`, and `field` work as in `toHtml` and `ComponentList`.

`ComponentViews<C, P>` types a view map whose views also accept the extra props `P`: any object type, including a named interface. `ComponentList` and `ComponentItem` infer `P` from `props`, not from `components`, and require `props` when a view needs it. The keys `fields`, `componentKey`, and `edit`, and React's `key`, are reserved and rejected in `props` at the type level, in an object and in a function's result. `ComponentViewExtras` names the extra-props constraint, and `ComponentViewPropsOption<C, P>` names the object-or-function argument.

Also exported are the prop types `ComponentItemProps`, `ComponentListProps`, `ImageProps`, `RichTextProps`, `RichTextComponentProps`, `RichTextMarks`, `RichTextNodes`, `PageHead`, `Template`, `Templates`, `TemplateProps`, `TemplateHead`, `Edit`, `StegaSegment`, `Editable`, `ComponentViewProps`, `FieldHintProps`, and `RichTextComponents`.

`image` in a template's `head` is `{ url, alt?, width?, height? } | null`, typically from `shareImageOf(asset, preset?)`. `pageHead` cleans the head's text of stega marks and returns `noIndex`, `canonical`, and `image`; `seoHead` in the Astro and TanStack Start adapters makes the image URL absolute on the site's origin and writes `og:image` with `og:image:alt`, `og:image:width`, `og:image:height`, and `twitter:card: summary_large_image`; without an origin it omits the image. It writes no other Open Graph tags. A template's `noIndex: false` cannot turn off `noindex` for a preview page or a site that isn't indexable.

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
| `contentSecurity` | none | What pages may load beyond the site itself, sent as their `Content-Security-Policy`. Astro sends no policy under its development server, so try a change in a production build. See [`contentSecurity`](#contentsecurity). |
| `requireUrl` | `true` | Whether the built server refuses to start without `ARONIA_URL`. Set `false` if your client gets its address another way. |

The integration is optional. Without it, pages still get the [three basic headers](aronia:$security#the-site-s-own-headers) from the middleware, but no policy on what they load, and a missing address shows up at the first request rather than at startup. A build that prerenders even one page needs `ARONIA_URL` while building.

### `aroniaMiddleware` options

```ts
function aroniaMiddleware<S extends SchemaShape>(cms: AroniaClient<S>, options?: AroniaMiddlewareOptions): MiddlewareHandler;
```

The middleware handles the preview routes and the revalidate endpoint. For every other on-demand request, it puts the client (bound to the request's preview token and a tag collector) in `Astro.locals.aronia`, and sets `Cache-Tag` and `Cache-Control` from what the page read. A prerendered page gets the client only, and it reads as a signed-out visitor.

`Astro.locals.aronia.cacheAtMost(seconds, by?)` [shortens how long the page is cached](aronia:$cdn#shorten-one-page-s-lifetime). `by` names the caller in the development header; without it, the calling file is named.

#### Public URL and Host resolution

The middleware resolves the request's public URL once per request (the revalidate endpoint runs before this lookup). When `security.allowedDomains` matches `Host`, the middleware keeps Astro's validated URL.

When `security.allowedDomains` does not match `Host`, Astro's Node adapter falls back to a probe host (`localhost` or an IP address). If the `Host` header names a different host, the middleware handles it as follows:

- If `Host` is not a probe host, the middleware combines its host and port with Astro's scheme. (A `Host` header matching Astro's URL needs no origin lookup.)
- If `Host` is itself a probe host (such as `docs.localhost:3000` or `localhost:<port>`), the middleware uses it only when its host and port match a configured origin of a served site (including any locale origin). Ports are compared exactly; an origin without an explicit port uses its scheme's default (`80` or `443`, from the origin's scheme rather than Astro's behind a TLS proxy).
- If a probe `Host` matches no configured origin, the middleware keeps Astro's URL and serves the first site.

#### Origin caching and allowed hosts

Configured origins are cached for 1 minute; after that, the last known origins answer immediately while a background refresh runs. If reading origins fails, the middleware keeps Astro's URL, sends `Cache-Control: no-store`, and skips the page cache. A first lookup waits at most 1 second before taking that fallback while the read continues in the background. After a failure or timeout, later lookups take the fallback immediately for a few seconds and switch to the loaded origins if an in-flight read succeeds.

The middleware uses that resolved URL for preview routes, site selection, page cache keys, and `resolvePage`. It wraps `GET` and `HEAD` requests with the resolved URL; other methods keep their original request body and expose the URL in `Astro.locals.aronia.url`. An unknown hostname on an indexable site returns `404` with `Cache-Control: no-store`.

The starter's `astro.config.mjs` populates Astro's `security.allowedDomains` from `ARONIA_ALLOWED_HOSTS` (comma-separated public hostnames, including a port when it is not the scheme's default; empty by default and read at config load). Set `ARONIA_ALLOWED_HOSTS` to your public hostnames and configure your proxy to overwrite `Host` and `X-Forwarded-Host` with the public hostname. `security.allowedDomains` still controls Astro's `Astro.url`, same-origin checks on preview form posts, and `clientAddress` behind a proxy; the middleware's `Host` fallback only keeps site selection and previews working when Astro's URL is a probe host.

:::callout{tone=warning title="Do not set security.allowedDomains to [{}]"}
A bare `{}` trusts `X-Forwarded-Host` from any caller, which lets a visitor poison a `Host`-keyed cache with another host's page.
:::

| Option | Default | What it does |
|---|---|---|
| `baseUrl` | The client's `baseUrl` | The host's base URL, for the preview check and stream. |
| `forms` | none | Mounts `POST /__aronia/form` for [forms](aronia:$add-a-form#on-an-astro-site). `{}` uses the defaults. See [Forms middleware options](#forms-middleware-options). Without it, the site has no forms endpoint. |
| `frameAncestors` | `[]` | Who may show the site in a frame beside the site itself: `["https://partner.example.com"]`. See [the site's own headers](aronia:$security#the-site-s-own-headers). |
| `site` | none | The site to read, by ID, in an app that serves several. Without it, the client's own site, else [the request's site](#which-site-a-request-is-for) (the preview token's, else the host name's). A prerendered page reads this site, else the client's own. |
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
| `deadlineMs` | `10000` | The most a page view may take, in milliseconds, from the request to its answer: the site read, the resolve, the page's own reads, the site's own endpoint reads, and the error page Astro renders for it all share it, with every attempt and retry. A read past it fails with a `DeadlineError` (`unavailable`/`deadline`) without starting, and an error page's reads start nothing new. The answer is a `500` with `500.astro`, `Cache-Control: no-store` (also for a signed-in visitor's error page), never kept by the page cache, with the security headers. `0` turns it off; a value too large for a timer is capped. An endpoint that needs longer calls `Astro.locals.aronia.client.withDeadline(null)`. In development a cold start's first compile counts too. The `visitor` hook is always asked, also with a preview cookie; any answer to a request carrying one is never public (`private, no-store` in a valid preview, at least `private, max-age=0` otherwise). A throwing `visitor` hook renders the 500 page, no-store, with the security headers, never the cached public page. Prerendered pages, preview routes and stream, statistics and change feeds are not limited. |
| `fetch` | The global `fetch` | A `fetch` implementation for the preview check and stream. |

#### Forms middleware options

`aroniaMiddleware(cms, { forms: { ... } })` takes:

| Option | Default | What it does |
|---|---|---|
| `site` | The middleware's `site`, else `main`; the preview's site in preview | The site to submit as, or `(request, previewToken) => string \| Promise<string>`. |
| `token` | `ARONIA_FORMS_TOKEN` | The service token with the scope `forms:submit`, or a function that returns it. |
| `timeoutMs` | `10000` | The most the site waits for the CMS, in milliseconds. The default is also the maximum. |
| `messages` | English and Norwegian built in | Extra visitor messages by locale, or a function of the locale. |
| `path` | `/__aronia/form` | The address the endpoint is mounted at. |

The visitor's address is Astro's `clientAddress`, sent in `Aronia-Visitor-Address` for the rate limit and a spam check only, and never from a request header. Visitor groups come from the middleware's `visitor` hook. The service token is `forms.token` or `ARONIA_FORMS_TOKEN`. The CMS is the middleware's `baseUrl`, else the client's `baseUrl`, which in the starter reads `ARONIA_URL`.

Development means a dev server: Vite's `import.meta.env.DEV`, else `NODE_ENV=development`. Vitest sets `import.meta.env.DEV`, so tests get no default page cache. Outside development, leaving `cache` at its default without a revalidation secret logs one warning at the first request naming `ARONIA_REVALIDATE_SECRET` and `cache: null`; the secret is never logged. Pass `cache: null` when a CDN or proxy caches pages, which also silences the warning.

Declare the locals in `src/env.d.ts`:

```ts
declare namespace App {
  interface Locals {
    aronia: import("@aronia-cms/astro").AroniaLocals<import("./aronia.gen").Schema>;
  }
}
```

`AroniaLocals` holds `client` (bound to the request's site with `forSite`), `preview` (the session or `null`), `tags`, `page` (the page being rendered, or `null`), `gone` (whether the path is gone for good, `410`), and `url` (the public URL resolved by the middleware). When the app serves several sites and the site was picked per request, the response gets `Vary: Host`. If the request's host matches no site, `client` remains unbound and `unknownHost` is set, causing `resolvePage` to return `404` with `no-store`. `aroniaOf(Astro.locals)` returns these locals, or throws a `TypeError` naming the missing middleware. `pageOf(Astro.locals)` returns the current page or `null`.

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

## `@aronia-cms/forms`

```sh
npm install @aronia-cms/forms
```

Draws and sends the forms editors build. [Add a contact form](aronia:$add-a-form) sets up the content model and the CMS, and [Forms](aronia:$forms) explains what is stored.

| Entry | For |
|---|---|
| `@aronia-cms/forms` | The framework-free contract of `POST /__aronia/form`, the endpoint handler, the sent cookie and the visitor messages. |
| `@aronia-cms/forms/react` | `<Form>` for React, which `@aronia-cms/tanstack-start` re-exports. |
| `@aronia-cms/forms/server` | The server request scope for server-rendered front ends such as Astro. |
| `@aronia-cms/forms/astro` | `<Form>` for Astro. |

### Root entry

- `parseSubmission(body, contentType, options)` and `readSubmission(request, options)` read a JSON body or, with `forms: true`, an `application/x-www-form-urlencoded` body, within the contract's limits (256 KiB, field lengths, answer keys), and return a `FormSubmissionBody` (`id`, `form`, `site`, `locale`, `page`, `instance`, `answers`, `hidden`, `previewToken`). The options `forms`, `requireSite` and `requireId` are all `false` by default. A refusal throws a `FormBodyError` with `status` `400`, `413` or `415`, a `detail`, and a message that never repeats a posted value.
- `isSameOriginPost(url, headers)` checks the same-origin rule: a sent `Sec-Fetch-Site` must be `same-origin`; else a sent `Origin` must name the request's host or the first `X-Forwarded-Host`; with neither, it is a non-browser client and is allowed. `withParameter(path, name, value)` sets one query parameter on a local path.
- The sent cookie and query parameter are `SENT_COOKIE` (`aronia_form_sent`, `SENT_COOKIE_MAX_AGE` is `60` seconds) and `SENT_QUERY` (`aronia_form`). `sentCookieValue`, `sentCookieHeader`, `cookiesOf`, `hasSentCookie`, `sentCookieMatches`, `hasSentQuery`, `bypassesFormCache`, `showsSentMessage`, `normalizeInstance` and `newSentQueryValue` read and write them.
- `messagesFor(locale, extra?)` and `formatMessage(template, ...args)` give the visitor's messages. `ENGLISH_MESSAGES` and `NORWEGIAN_MESSAGES` are built in; `extra` is a `FormMessagesInput`, an object by locale with partial `FormMessages`. A locale falls back one subtag at a time, then to English; `no` and `nn` use the Norwegian messages.
- `mediaTypeOf`, `isJsonContentType`, `hasUnusableCharacters`, `isUsableText`, `pageText` and `newSubmissionId` are the body helpers: the media type of a content type, whether text holds NUL or an unpaired surrogate, the page address trimmed for spam checks, and a new submission UUID.
- `isLocalPath(value)` says whether a text is a same-origin path: one leading `/`, no `//`, backslash, control character or dot segment (also `%2e`). `safeRedirectPath(value)` returns the path when it is local and at most 2048 characters, else `/`.
- `jsonAnswer(status, value, extra?)` and `emptyAnswer(status, extra?)` write a JSON or empty answer with `no-store` and the site's protective headers. `asciiLocation(location)` encodes a `Location` header as ASCII.
- `createFormEndpoint(options)` is the handler for `POST /__aronia/form`, documented below.
- `enhanceForms()` attaches the submit listener that sends every `form[data-aronia-form]` in place as JSON. `sendForm(form)` sends one form, and `collectAnswers(form)` reads its `answers[<key>]` fields.
#### Constants and types

- Constants: `MAX_BODY_BYTES` (`256 * 1024`), `MAX_SITE_LENGTH` (`100`), `MAX_LOCALE_LENGTH` (`100`), `MAX_HIDDEN_LENGTH` (`10000`), `MAX_PREVIEW_TOKEN_LENGTH` (`1000`), `MAX_INSTANCE_LENGTH` (`100`), `MAX_KEY_LENGTH` (`200`), `MAX_PAGE_LENGTH` (`2048`), `FORM_ENDPOINT` (`/__aronia/form`), `HONEYPOT_ATTRIBUTES`, `CMS_SUBMIT_PATH` (`/api/authoring/v1/forms/submit`), `VISITOR_ADDRESS_HEADER` (`Aronia-Visitor-Address`), `VISITOR_GROUPS_HEADER` (`Aronia-Visitor-Groups`) and `MAX_CMS_TIMEOUT_MS` (`10000`).
- Form data helpers: `createFormContext(form, options)`, `isLiveForm`, `INPUT_TYPES` (`shortText`, `longText`, `email`, `phone`, `number`, `date`, `choice`, `multipleChoice`, `checkbox` and `richText`, each mapped to its `form…Input` type key), `isChoice`, `isMultipleChoice`, `isCheckbox`, `isRichText`, `isAnswerInput`, `optionsOf`, `summaryIdOf`, `summaryItemText`, `inputIdOf`, `answerValues`, `answerChecked` and `autocompleteFor`.
- Types: `FormEntry`, `FormFields`, `FormInput`, `FormInputFields`, `FormOption`, `FormContext`, `FormField`, `FormOptions`, `FormState`, `FormPost`, `FormAnswers`, `FormProblem`, `FormAttributes`, `FieldAttributes`, `HoneypotAttributes`, `FormMessages`, `FormMessagesInput`, `FormSubmissionBody`, `ParseSubmissionOptions`, `FormEndpointOptions`, `FormOutcome` and `HeaderLookup`.

#### `createFormEndpoint` options

| Option | Default | What it does |
|---|---|---|
| `cmsUrl` | (required) | The CMS's origin, or its whole submit URL, or a function that returns it. |
| `token` | (required) | The service token with the scope `forms:submit`, or a function that returns it. |
| `visitorAddress` | (required) | `(request) => address \| null \| undefined`. Used for the rate limit and a spam check only. `createFormEndpoint` throws a `TypeError` without it. |
| `site` | `main` | The site to submit as, or a function of `(request, previewToken)`. |
| `fetch` | The global `fetch` | A `fetch` implementation. |
| `visitorGroups` | none | `(request) => groups \| null \| undefined`: the visitor's visibility groups from the site's own sign-in, sent in `Aronia-Visitor-Groups`. |
| `previewToken` | none | `(request) => token \| { token, site } \| null \| undefined`: the preview the site resolved for this post. |
| `renderPage` | none | `(request, post) => Response \| Promise<Response>` draws the posted page again for a plain post that needs it (`422`, `429` or `503`). |
| `messages` | English and Norwegian built in | Extra visitor messages by locale, or a function of the locale. |
| `timeoutMs` | `10000` | The most the site waits for the CMS, in milliseconds. The default is also the maximum. |
| `path` | `/__aronia/form` | The address the endpoint answers at. |
| `tagHeader` | `Cache-Tag` | The response header a drawn-again page's cache tags are in, removed from the answer. |
| `beforeRead` | none | `(request) => boolean \| Promise<boolean>` refuses a post before its body is read when it returns true, with `429`. |

### `@aronia-cms/forms/react`

```tsx
import { Form } from "@aronia-cms/forms/react";

<Form value={form} locale={locale} page={page} preview={preview} state={state} />
```

`value` is the form entry read whole. A stub, a draft, or `null` draws nothing, so a form that is not live draws nothing.

| Prop | Default | What it does |
|---|---|---|
| `value` | none | The form entry, or a reference stub or `null`. Only a form read whole and live is drawn. |
| `locale` | The form entry's locale | The language of the form and the visitor's messages. |
| `page` | `/` | The form's page, the path a plain post goes back to. |
| `instance` | `0` | Which copy of the form on the page: `0`, `1`, … up to `999`. |
| `preview` | `false` | Whether the form is drawn in a preview. It says so and stores nothing. |
| `state` | none | Kept answers, problems, notice or sent message: `{ instance?, answers?, problems?, notice?, sent?, sentMessage? }`. A state naming another instance is ignored. A later `null` for the same form, copy, page and language keeps the state before it. |
| `messages` | English and Norwegian built in | Extra messages by locale, or a function of the locale. |
| `endpoint` | `/__aronia/form` | The address a form posts to. |
| `className` | none | An extra class on the wrapper around the form. |
| `components` | none | Replaces the markup of one input type: `{ formEmailInput: MyEmailInput }`. The component gets `{ field, context }` (`FormInputComponentProps`). |
| `children` | none | Replaces the whole form: a node or a function of `ReactFormContext`, which includes `honeypot` as a React node. |
| `renderRichText` | The rich text's HTML, from `@aronia-cms/richtext` | Draws a rich text input's text. |

It also exports `FORM_ENDPOINT`, `createFormContext`, `enhanceForms` and the types `FormEntry`, `FormField`, `FormInput`, `FormMessages`, `FormMessagesInput`, `FormState`, `FormDataContext`, `ReactFormContext`, `FormContext`, `FormInputComponentProps`, `FormInputComponents` and `FormProps`.

A custom input gets `field` (a `FormField`) and `context` (a `FormContext`). `FormField` has `input`, `key`, `index`, `id`, `name`, `label`, `helpText`, `helpId`, `required`, `requiredText`, `error`, `errorId`, `describedBy`, `values`, `text`, `checked`, `invalid`, `autocomplete`, and `options`. `FormContext` has `form`, `formId`, `instance`, `locale`, `page`, `preview`, `sent`, `sentMessage`, `notice`, `messages`, `previewText`, `errorSummaryText`, `tryAgainText`, `cannotSendText`, `requiredText`, `submitText`, `endpoint`, `inputs`, `fields`, `problems`, `answers`, `hiddenFields`, `formAttributes`, `honeypot`, `summaryId`, `labelOf`, `idOf`, `errorIdOf`, `helpIdOf`, `nameOf`, `answerOf`, `problemOf`, `fieldAttributes`, and `fieldOf`. `ReactFormContext` is the same with `honeypot` as a React node. `FormOptions` holds `locale`, `page`, `instance`, `preview`, `state`, `messages` and `endpoint` for `createFormContext`.

The markup is unstyled and accessible, with labels, required indicators, `aria-describedby`, `aria-invalid`, an error summary before the inputs that takes focus, errors beside each input, and a honeypot out of the way of screen readers and keyboards. Its classes include `aronia-form`, `aronia-form-form`, `aronia-form-field`, `aronia-form-required`, `aronia-form-help`, `aronia-form-error`, `aronia-form-errors`, `aronia-form-notice`, `aronia-form-sent`, `aronia-form-preview`, `aronia-form-choices`, `aronia-form-choice`, `aronia-form-text` and `aronia-form-protection`. Without JavaScript the form posts normally. With it, the shared script sends it in place and shows the message, the errors, or the try-again notice without loading the page again.

### `@aronia-cms/forms/server`

For server-rendered front ends such as Astro:

- `withFormRequestScope(post, run, request?)` runs `run` in a fresh scope holding the post being drawn (or `null`) and the request the visitor sent (or `null`). `currentFormPost()` and `currentFormRequest()` read it.
- `formStateOf(request, formId, instance = 0)` returns the state of one form copy on the page being rendered: the problems, kept answers or notice of a plain post, or the sent state when the request has both the sent cookie and the `aronia_form` query parameter. It returns `null` on an ordinary page.
- `bypassesPageCacheForForm(request)` says whether the request must stay out of the page cache and be `no-store`: it carries the sent cookie or the form's query parameter.
- `warnOnDuplicateForm(formId, instance = 0)` notes one drawn copy in the request scope and, in development, warns once when two copies share a form id and instance. It returns whether it warned.
- `isDevelopment()` says whether this is a development server, from `NODE_ENV`, then Vite's `import.meta.env.DEV`.
- Types: `FormRequest`, `FormRequestScope`, `FormPost`, `FormState`.

### `@aronia-cms/forms/astro`

```astro
---
import Form from "@aronia-cms/forms/astro";
---
<Form value={form} locale="en" page="/contact" preview={false} />
```

| Prop | Default | What it does |
|---|---|---|
| `value` | none | The form entry read whole. A stub, a draft, or `null` draws nothing. |
| `locale` | The form entry's locale | The language of the form and the visitor's messages. |
| `page` | `/` | The form's page, the path a plain post goes back to. |
| `instance` | `0` | Which copy of the form on the page: `0`, `1`, … up to `999`. Give each copy of one form its own. Two copies with the same form id and instance warn once in development. |
| `preview` | `false` | Whether the form is drawn in a preview. |
| `state` | Read from the request | Kept answers, problems, notice or sent message. Left out, the component reads it from the request's form scope or from the sent cookie and the `aronia_form` query parameter. A prerendered page has none. |
| `messages` | English and Norwegian built in | Extra messages by locale, or a function of the locale. |
| `endpoint` | `/__aronia/form` | The address a form posts to. |
| `class` | none | An extra class on the wrapper around the form. |
| `components` | none | Replaces the markup of one input type: `{ formEmailInput: MyEmailInput }`. The component gets `field` and `context`. |
| `form` | none | Replaces the whole form with an Astro component that gets `context`. |

The component's external module calls `enhanceForms()` and puts the posted page's address back after a plain post's `422`, `429` or `503` page. Astro bundles the script, so no inline script is needed. Put a form on a page rendered on demand: a prerendered page cannot be drawn again, so without JavaScript a post with problems answers `422` with an empty body and a sent form shows no message.

## `@aronia-cms/tanstack-start`

```sh
npm install @aronia-cms/tanstack-start @aronia-cms/client
```

The package has two entry points. `@aronia-cms/tanstack-start` is safe in the browser: it re-exports `@aronia-cms/react`'s components and hooks (all except `PreviewBridge`, including `PageProvider` and `usePage`) and most of its types, except `RichTextMarks` and `RichTextNodes`, which are not re-exported, and adds `AroniaPreview`, `AroniaStatistics`, and `seoHead`.

It re-exports `Form` and the types `FormProps`, `FormContext`, `FormInputComponentProps`, and `FormInputComponents` from `@aronia-cms/forms/react`, and the form types `FormEntry`, `FormField`, `FormInput`, `FormMessages`, and `FormState` from `@aronia-cms/forms`. It also re-exports the React prop and head types: `ComponentItemProps`, `ComponentListProps`, `ComponentViewExtras`, `ComponentViewProps`, `ComponentViewPropsOption`, `ComponentViews`, `Edit`, `Editable`, `FieldHintProps`, `ImageProps`, `RichTextComponentProps`, `RichTextComponents`, `RichTextProps`, `PageHead`, `StegaSegment`, `Template`, `TemplateHead`, `TemplateProps`, and `Templates`, plus `PreviewSession`, `AroniaHead`, `AroniaJsonLd`, and `AroniaStatisticsProps`.

`@aronia-cms/tanstack-start/server` reads cookies and sets response headers, so import it only from server functions and `src/server.ts`. The server entry also exports the types `AroniaHandlerOptions`, `FormsHandlerOptions`, `LoadedPage`, `RequestOptions`, `TagCache`, and `ContentSecurity`.

### `aroniaHandler` options

```ts
// src/server.ts
import handler, { createServerEntry } from "@tanstack/react-start/server-entry";
import { aroniaHandler } from "@aronia-cms/tanstack-start/server";

const aronia = aroniaHandler({ contentSecurity: { scripts: [] }, frameAncestors: [] });
export default createServerEntry({ fetch: (request) => aronia(request, (r) => handler.fetch(r)) });
```

`aroniaHandler(options)` wraps the app's request handler: the preview routes, the revalidate endpoint, then the page cache for everything else. Requests in preview bypass the cache.

| Option | Default | What it does |
|---|---|---|
| `baseUrl` | `ARONIA_URL`, else `http://localhost:5180` in development only | The host's base URL. Outside development, the server does not start without one. If your client gets its address another way, pass `cms.baseUrl`. |
| `forms` | none | Mounts `POST /__aronia/form` for [forms](aronia:$add-a-form#on-a-tanstack-start-site). Requires `forms.visitorAddress(request)`, which has no default. The token is `forms.token` or `ARONIA_FORMS_TOKEN`, with the scope `forms:submit`; the site is `forms.site`, else the handler's `site`, else `main`, or the preview's site in preview. `forms.messages`, `forms.timeoutMs` and `forms.path` adjust it. See [Forms handler options](#forms-handler-options). |
| `contentSecurity` | none | What pages may load beyond the site itself, sent as their `Content-Security-Policy`. See [`contentSecurity`](#contentsecurity). |
| `frameAncestors` | `[]` | Who may show the site in a frame beside the site itself: `["https://partner.example.com"]`. See [the site's own headers](aronia:$security#the-site-s-own-headers). |
| `revalidateSecret` | `ARONIA_REVALIDATE_SECRET` | The revalidation webhook's secret. Without one, the revalidate endpoint returns `404`. |
| `cache` | An in-memory `createTagCache()` when a revalidate secret is set, outside development | The page cache. `null` turns it off; a cache you pass is used in development too. The default cache receives `tagHeader`, `maxTags`, and the handler's `site`, indexes full tags, and stores and sends the capped header. |
| `purge` | none | Purges elsewhere too, after the page cache. |
| `previewPath` | `/__aronia/preview` | Where the preview routes are mounted. |
| `revalidatePath` | `/__aronia/revalidate` | Where the revalidate endpoint is mounted. |
| `secureCookie` | `true` | Marks the preview cookie `Secure`. |
| `tagHeader` | `Cache-Tag` | The response header that carries cache tags; the default cache reads, caps, and writes this header too. |
| `maxTags` | `200` | The most tags a page's `tagHeader` carries before collapsing to `s:{site}` and `x:{site}` for each site named by its tags or the resolved site. Applies with or without the page cache. The handler caps the union of the page's server functions' tags on the way out. |
| `statistics` | `true` | Handles `/__aronia/collect` for [statistics](aronia:$add-statistics) components, counts bot fetches, and forwards batches to the CMS using `ARONIA_STATISTICS_TOKEN`. Without the token, nothing is sent. Set to `false` to omit the endpoint. |
| `site` | none | The site an over-budget page belongs to when its tags name none and its server functions didn't use `withRequest`, which passes the request's resolved site in the internal `Aronia-Site` header. |
| `deadlineMs` | `10000` | The most a page view may take, in milliseconds, from the request to its answer: every `loadPage` and `withRequest` of that request shares it, with every attempt and retry. A read past it fails with a `DeadlineError` (`unavailable`/`deadline`) without starting. A server function can drop the limit for its own client with `client.withDeadline(null)`. The error answer is `no-store`, never kept by the page cache. `0` turns it off; a value too large for a timer is capped. In development a cold start's first compile counts too. The `visitor` hook is always asked, also with a preview cookie; any answer to a request carrying one is never public (`private, no-store` in a valid preview, at least `private, max-age=0` otherwise). Preview routes and stream, the revalidate endpoint, statistics and change feeds are not limited. |
| `visitor` | none | `(request) => Visitor \| null \| undefined \| Promise<…>`: the signed-in visitor's groups, from the app's own sign-in, asked once per request before the cache, also with a preview cookie (a valid preview still reads its token's stack; the hook's answer is what the page reads as when the token is refused). A signed-in visitor's request neither reads from nor fills the shared page cache; its final answer is `private, max-age=0` unless already `private` or `no-store`, whatever the page's reads or the route's headers said, and an error answer is `no-store`. Its answer reaches `loadPage` and `withRequest` of that request unless they name a visitor themselves. If the hook throws, the answer is `500` with `no-store` and the security headers, never the cached public page. Without it, every request reads as a signed-out visitor. |

Outside development, leaving `cache` at its default without a revalidation secret logs one warning at the first request naming `ARONIA_REVALIDATE_SECRET` and `cache: null`; the secret is never logged. Pass `cache: null` when a CDN or proxy caches pages, which also silences the warning.

#### Forms handler options

`aroniaHandler({ forms: { ... } })` takes:

| Option | Default | What it does |
|---|---|---|
| `visitorAddress` | (required) | `(request) => address \| null \| undefined \| Promise<…>`. The visitor's address for the rate limit and a spam check only, from the request after the proxies the site trusts, never from a header the visitor sent. Without it, `aroniaHandler` throws a `TypeError`. |
| `site` | The handler's `site`, else `main`; the preview's site in preview | The site to submit as, or `(request, previewToken) => string \| Promise<string>`. |
| `token` | `ARONIA_FORMS_TOKEN` | The service token with the scope `forms:submit`, or a function that returns it. |
| `timeoutMs` | `10000` | The most the site waits for the CMS, in milliseconds. The default is also the maximum. |
| `messages` | English and Norwegian built in | Extra visitor messages by locale, or a function of the locale. |
| `path` | `/__aronia/form` | The address the endpoint is mounted at. |

The service token is `forms.token` or `ARONIA_FORMS_TOKEN`. The CMS is the handler's `baseUrl`, else `ARONIA_URL`.

#### `contentSecurity`

`contentSecurity` accepts source lists for `scripts`, `styles`, `images`, `media`, `fonts`, `connect` (fetch targets), `frames` (`<iframe>` sources), and `forms`. Each entry can be an origin (`https://plausible.io`), a scheme (`https:`), or an inline script hash (`'sha256-…'`). Passing `{}` allows nothing beyond [the default policy](aronia:$security#the-site-s-own-headers).

A source containing a space, comma, semicolon, or non-ASCII character stops the server from starting; write internationalized hostnames in Punycode (`xn--`) form.

In TanStack Start, the router writes inline scripts, so give it its nonce. Without it, those scripts are blocked and the page doesn't hydrate:

```tsx
// src/router.tsx
import { createRouter } from "@tanstack/react-router";
import { routerNonce } from "@aronia-cms/tanstack-start";
import { routeTree } from "./routeTree.gen";

export const getRouter = () => createRouter({ routeTree, ssr: routerNonce() });
```

The handler lists the router's scripts by hash and removes the nonce from the HTML, so pages stay cacheable. To do that, it reads each page whole before sending it, so pages are not streamed. A page that reaches the handler already compressed is passed on without the policy, and the log says so once: compress after the handler.

### Server functions

- `loadPage(cms, path, options)` resolves a path for the catch-all route: `{ page, preview, site }`. A redirect is thrown as the router's `redirect`, a missing route as its `notFound`, a path gone for good (`410`) as `notFound` with the response status set to `410`, and a restricted page as the `RestrictedError` with the status set to `401` or `403`.
- `withRequest(cms, (client, preview) => …, options)` runs other reads for the current request: the client is bound to the request's preview token and a tag collector, and the response gets `Cache-Tag` (the full set until `aroniaHandler` caps it) and `Cache-Control`. Several server functions in one page load share the request's tags. It passes the request's resolved site in the internal `Aronia-Site` header, which the handler removes before the response leaves.
- `cacheAtMost(seconds, by?)` [shortens how long the page is cached](aronia:$cdn#shorten-one-page-s-lifetime). Call it in a server function. The shortest limit of the request wins over every call's `cacheControl`.
- `pathInput(path)` validates a path sent to a server function.
- `clientForRequest(cms, request, { site, visitor })` returns a client bound to a request's site outside a page server function, using the same site-resolution rules without preview. Use it in server routes such as `/sitemap.xml` and `/robots.txt` in apps that serve several sites. It reads as a signed-out visitor unless you pass `visitor`; mark an answer read for a signed-in visitor `private`.
- A request on a host that matches no site (in an app serving several, on an indexable site) returns not-found in `loadPage`.

`@aronia-cms/tanstack-start/server` also exports `formStateOf(formId, instance = 0)`, the state of one form copy on the page being rendered after a plain post or a `303` (null on an ordinary page), `currentFormPost()`, and `bypassesPageCacheForForm(request)`, with the types `FormContext`, `FormPost`, and `FormState`.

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
| `baseUrl` | The client's `baseUrl` | The host's base URL, for the preview check. |
| `site` | none | The site to read, by ID, in an app that serves several. Without it, the client's own site, else [the request's site](#which-site-a-request-is-for) (the preview token's, else the host name's). The client the function gets is bound to it, and a page whose site the request picked varies on `Host`. |
| `tagHeader` | `Cache-Tag` | The response header the cache tags go in. |
| `cacheControl` | `public, max-age=0, s-maxage=31536000, stale-while-revalidate=60` | `Cache-Control` for published pages. A failed read gets `no-store`, preview `private, no-store`, a signed-in visitor `private, max-age=0`. A `private` or `no-store` set earlier wins. |
| `stega` | `true` | Asks for stega marks in the admin's preview. |
| `visitor` | none | The signed-in visitor's groups, or `null`. When omitted, the visitor `aroniaHandler`'s `visitor` hook named for the request, else a signed-out visitor (cached publicly). |
| `deadlineMs` | none | The most the reads of this call may take, in milliseconds from now; the earliest of this and the page view's deadline applies. `0` means no limit for this call; a value too large for a timer is capped. |
| `fetch` | The global `fetch` | A `fetch` implementation for the preview check. |

TanStack Start streams the page (unless you set `contentSecurity`), and either way stega marks are not automatically stripped from attributes or `<head>`. Clean values written there with `stegaClean`.

### Components

- `AroniaPreview` takes `session` and wraps the page: it provides the session to `useEditable` and `usePreview` and, in preview, mounts the badge, the overlay, and the bridge, which calls `router.invalidate()` when a draft changes.
- `AroniaStatistics` takes `page` (from `loadPage`) and `preview`, or `missing` in the not-found component. Records page views (including client-side navigations) or 404s and renders nothing visible; a gone path (`410`) is not recorded as missing.
- `seoHead(page, options)` takes the same options as Astro's, including `image` and `noIndex`, and returns TanStack Router's `head()` shape, `{ meta, links }`, with the structured data as a `script:ld+json` entry. With an image and an origin (from `site` or `baseUrl`) it adds `og:image`, `og:image:alt`, `og:image:width`, `og:image:height`, and `twitter:card: summary_large_image`; an absolute image URL is kept as it is, and without an origin the image tags are left out. It writes no other Open Graph tags. `noIndex: false` never removes `noindex` for a preview or non-indexable page.

## `@aronia-cms/testing`

```sh
npm install -D @aronia-cms/testing @playwright/test
```

Playwright fixtures give each worker its own changeset and preview token on a running host. The fixtures reach the host at `ARONIA_URL` (default `http://localhost:5180`) with the Authoring API token in `ARONIA_TOKEN`.

- `@aronia-cms/testing` exports `definePlan` and `deterministicId`. Type a seed plan with `as const satisfies Plan<Schema>` using the generated `Schema`; each key's entry ID is in `refs`. It also exports the framework-free session helpers `Cms`, `AroniaSession`, `Sandbox`, `WorkerSpace`, and `PREVIEW_COOKIE`, and the types `DefinedPlan`, `Plan`, `PlanKeys`, `PlanStep`, `PlanTarget`, `PlanValue`, `AroniaTestingOptions`, `CreateOptions`, `Created`, `LeftoverOptions`, `Leftovers`, and `SandboxOptions`.
- `@aronia-cms/testing/playwright` exports `aroniaTest`, `aroniaGlobalSetup`, and `expect`, and the fixture types `AroniaFixtureOptions`, `AroniaTestFixtures`, and `AroniaWorkerFixtures`.

See [Test your site](aronia:$testing) for a walkthrough.

## `aronia-cms`

```sh
npx aronia-cms codegen
```

`aronia-cms` runs the native `aronia` [CLI](aronia:$cli) binary in a JavaScript project with no .NET SDK, with the same arguments, standard streams, and exit code. Each platform's binary is an optional dependency (`@aronia-cms/cli-linux-x64`, `@aronia-cms/cli-linux-arm64`, `@aronia-cms/cli-darwin-arm64`, `@aronia-cms/cli-win32-x64`), so the package manager installs only the one that fits. Installing with `--omit=optional` omits it.

Importing `aronia-cms` as a module exports the launcher's platform lookup: `PLATFORMS`, `PlatformKey`, `platformPackage`, `resolveBinary`, `binaryEnvironment`, `ResolveOptions`, and `Resolved`.

| Variable | Effect |
|---|---|
| `ARONIA_CLI_PATH` | An `aronia` binary to run instead of the installed one. |
| `ARONIA_COMMAND` | How the CLI writes its own command line in hints and fixes. The launcher sets it to `npx aronia-cms` unless it is already set. |

On another platform, install the CLI with `dotnet tool install -g Aronia.Cli` or from the GitHub release.
