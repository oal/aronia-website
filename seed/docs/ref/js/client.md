These packages are the framework-free core of a JavaScript front end: the Query API and Authoring API clients, rich text, preview, React components, testing helpers, and the `aronia` CLI launcher. Use them directly in a framework without an adapter, or through [@aronia-cms/astro](aronia:$js-astro) or [@aronia-cms/tanstack-start](aronia:$js-tanstack-start). The package overview is in [JavaScript packages](aronia:$js-client).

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
| `deadlineMs` | none | Maximum total time in milliseconds for a read across all attempts, retries, and response body reads. Exceeding it throws `DeadlineError` (`unavailable`/`deadline`, status `0`). `0` disables the limit (capped at ~24.8 days). Adapters set a 10,000 ms per-request deadline; `site()`/`sites()` refreshes fall back to a cached answer within 24 hours. `feed()` is exempt. |
| `headers` | `{}` | Extra request headers. |
| `cacheTagHeader` | `Cache-Tag` | The response header the host sends cache tags in (`Aronia:Cache:TagHeader`: `Cache-Tag`, or `Surrogate-Key` for Fastly). Tags are also read from the body's `meta.cacheTags`. |
| `batchGetLimit` | `4000` | The longest URL sent as a GET. A longer query is sent as a `POST` batch of one, which returns the same response but isn't cached by shared caches or retried. |
| `documents` | none | The trusted documents `dotnet aronia codegen --graphql-documents` writes (`documents` from `aronia.documents.gen.ts`), for `graphql`. |
| `trustedDocuments` | `true` when `NODE_ENV` is `production` | Whether `graphql` sends a document by its trusted-document ID (`GET /graphql?id=`) or as text. |

Identical GETs in flight at the same time share one request, unless a caller passes its own `signal`. Under `deadlineMs`, reads started after the deadline fail immediately without starting.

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
| `withDeadline(deadline)` | Shares one absolute deadline (`Date.now() + ms`, or `null`/`0` to remove it) across this client and derived clients. Past-deadline reads fail immediately with `DeadlineError` (`unavailable`/`deadline`); abandoned shared reads continue for other callers while new callers start fresh reads. Preserves token, visitor, stega, and tag collector. |
| `forSite(site)` | Reads `site` in every query that names none, passes it to a GraphQL document's `$site`, and narrows the client's entry, route, and breadcrumb locale types to `site`'s locales. Keeps the token, visitor, stega, and tag collector. Throws a `TypeError` if `site` is not in the schema. The adapters bind each request's client this way. |

`client.forgetReads()` forgets this client's GETs in flight and makes its kept `site()`/`sites()` answers stale, so callers after it start new reads instead of joining old ones. The last good `site()` answer stays as the fallback for a refresh that fails or runs out of time. The exported `forgetReads()` does the same for every client made by `createClient`. In a runtime without `WeakRef` or `FinalizationRegistry`, the exported function does not reach the client: call `client.forgetReads()` instead. Callers already waiting keep their answers.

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

If you wire `createTagCache` and `handleRevalidate` manually, call `forgetReads()` from `@aronia-cms/client` inside `purge` before `cache.purge(tags)`. Otherwise, a render starting after the purge can join an in-flight read started before it and cache stale content. The framework adapters do this automatically. On runtimes without `WeakRef` or `FinalizationRegistry`, call `client.forgetReads()` directly; Astro does this automatically, and on TanStack Start call it in `aroniaHandler`'s `purge` option.

### Page cache

`createTagCache(options)` is an in-memory page cache keyed by URL and indexed by cache tag, for a front end with no CDN in front of it. The adapters create one when a revalidation secret is configured. How the page cache relates to the host cache and a CDN is explained in [Caching](aronia:$caching); the headers and tags it uses are in [Cache headers and tags](aronia:$cache-headers).

```ts
const cache = createTagCache();
const response = await cache.handle(request, (request) => render(request));
cache.purge(["e:0195f3a2-…"]); // `s:{site}` drops the whole site; `x:{site}` drops collapsed pages
```

`handle(request, render, { deadline })` also takes a page view's deadline (epoch milliseconds; `0` or `null` means no limit): a request waiting for another request's render stops waiting at it, renders the page itself, and, if its own page limit has run out, fails at once. A failed or uncacheable render is never handed to those waiting, is never kept, and the next request tries again.

`budgetTags(tags, sites, max = 200)` applies the tag budget to a tag list: unchanged up to `max`, otherwise `s:{site}` and `x:{site}` for each site named by the `r:`, `l:`, `s:`, and `x:` tags or given in `sites`. If no site is known it keeps the first `max` tags rather than collapsing a non-empty list to nothing; a `max` below 1 is treated as 1.

If a page's tag or site is purged while the page is rendering, the response is still sent to the visitor, but the cache does not store it.

The cache keeps `GET` responses that are `200`, tagged, public, set no cookie, and don't include `Vary: *`; `HEAD` requests are served from a cached `GET`. Responses include `X-Aronia-Cache: hit` or `miss`. The cache derives a page's site from its `r:`, `l:`, `s:`, and `x:` tags.

#### Cache lifetime and tag budgeting

A page is kept for `ttlMs`. A page with a [cache limit](aronia:$cdn#shorten-one-page-s-lifetime) is kept for the shortest of `ttlMs`, the limit and the shared lifetime its `Cache-Control` states, and a hit of it has an `Age` header. The cache-limit helpers are `createPageCacheLimit` (tracks the shortest limit on a page), `checkCacheLimit`, `applyCacheLimit`, and `cacheLifetimeSeconds`. `LIMITED_HEADER` is the header adapters mark a limited page with, `PAGE_CACHE_LIMIT_HEADER` carries the limit, and `MAX_CACHE_LIMIT_SECONDS` caps it. `PageCacheLimit` and `PageCacheLimitOptions` name the limit and its options.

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

The overlay styles `.aronia-hint` spans and hides them in a comparison frame (`compare=1`) or a static picture (`static=1`); see [Placeholders in empty fields](aronia:$field-placeholders#show-placeholders-on-the-previewed-page).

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
| `FieldHint` | `<FieldHint of={entry} field="heading" />` renders an empty field's placeholder hint in preview; in a component view use `of={edit}` and the component's field path. It renders nothing outside preview or when the read has no hint for the field, and published HTML is unchanged. See [Placeholders in empty fields](aronia:$field-placeholders#show-placeholders-on-the-previewed-page). |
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
