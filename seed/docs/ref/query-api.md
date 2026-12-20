The Query API serves published content under `/api/query/v1`. Published reads require no authentication token. Passing a read token (`arr_…`) grants access to restricted sites or visitor visibility groups, and passing a preview token (`arp_…`) overlays a [changeset](aronia:$changesets) or changeset stack on top of published content.

The full OpenAPI 3.1 document for the Query API is served at `GET /api/query/v1/openapi.json`.

## Endpoints

| Endpoint | Purpose |
|---|---|
| `GET /sites/{site}/resolve` | Resolve a URL path to a page, breadcrumbs, and route metadata, or a redirect. |
| `GET /resolve?url=…` | Resolve an absolute `http`/`https` URL by configured site origin or alias. |
| `GET /sites` and `GET /sites/{site}` | List sites served by the host with locales, URL strategy, origins, and indexability. |
| `GET /entries` | List and filter published entries across one or more content types. |
| `GET /entries/counts` | Count how many entries have each value of a field. |
| `GET /entries/{id}` | Fetch a single entry by UUID (using the locale's fallback chain when needed). |
| `GET /sites/{site}/singletons/{type}` | Fetch a site singleton (pass `key` for keyed singletons such as menus). |
| `GET /sites/{site}/tree` | Walk a site's page tree in depth-first pre-order, paged. |
| `GET /sites/{site}/routes` | List canonical routes with `lastModified` and alternates for sitemaps and static builds. |
| `GET /feed` | Poll incremental published changes (`upsert` / `remove`) by cursor. |
| `GET /search` | Full-text, semantic, or hybrid search with optional highlighted snippets. |
| `GET` / `POST /batch` | Execute up to 10 named queries in a single round trip. |
| `GET` / `POST /graphql` | Execute read-only [GraphQL](aronia:$graphql) queries on the same engine (`GET /graphql/schema` serves SDL). |
| `GET` / `HEAD /assets/{id}/{name}` | Stream a published asset file or an on-the-fly image transform. |
| `GET /media/policy` | Inspect unsigned image transform buckets, presets, and signed transform rules. |
| `GET /preview` and `GET /preview/stream` | Validate a preview token and stream live draft change events (SSE). |
| `GET /schema` and `GET /health` | Read the applied schema manifest and readiness status (`ready` or `schemaPending`). |

## Resolve a path or URL

Rendering a page takes a single call that resolves a URL path to either an entry or a [redirect](aronia:$routes):

```http
GET /api/query/v1/sites/main/resolve?path=/blog
```

The response is `{ "kind": "entry", "entry": { … }, "route": { … }, "breadcrumbs": [ … ] }` or `{ "kind": "redirect", "location": "…", "status": 301 }`. Redirects are returned as data rather than followed via HTTP, leaving the front end in control of the response. On a site using `HostPerLocale`, pass `locale` because the path does not include a locale prefix.

To resolve by hostname across multi-site or host-per-locale setups, pass the full URL to `GET /api/query/v1/resolve`:

```http
GET /api/query/v1/resolve?url=https://www.example.com/blog
```

Requests matching a configured site alias (`Aronia:Sites:{site}:Aliases`) return `{ "kind": "redirect", "location": "…", "status": 308 }` pointing at the canonical origin.

## Listings, filtering, and sorting

Query published entries with `GET /api/query/v1/entries`:

```http
GET /api/query/v1/entries?site=main&type=post&sort=-publishedOn&limit=3&select=heading,summary,publishedOn,authors{name}
```

- `site` is optional when the host serves a single site. `type` accepts one content type key or a comma-separated list. When you list several types, `where` and `sort` accept only fields that every listed type filters or sorts as the same kind.
- `locale` selects the locale to read (defaulting to the site's default locale). With a fallback chain, the listing also includes entries that exist only in a later locale of the chain, served in that locale (their `locale` says so). Add `where[locale]=nb` to keep only entries with content in `nb` itself.
- `where` uses bracket syntax on system fields (`id`, `type`, `parent`, `ancestor`, `publishedAt`, `updatedAt`, `createdAt`, `firstPublishedAt`, `locale`) and fields marked [`[Filterable]`](aronia:$content-model):
  ```http
  GET /api/query/v1/entries?type=post&where[publishedOn][gte]=2026-01-01&where[tags][contains]=0195…
  ```
  Supported operators: `eq`, `ne`, `in`, `nin`, `gt`, `gte`, `lt`, `lte`, `exists`, `contains`, `startsWith`, and `match` (at most 256 characters). Combine predicates with `and`, `or`, and `not` (for example, `where[or][0][type]=post`). Filtering on a non-filterable field returns a `400` usage error listing allowed fields.

  In JSON (a batch, or a webhook's `where`), a value must have the field's type: a number or a boolean for a text, slug, or time field returns `badInput` with a pointer to the value. `id` accepts `eq`, `ne`, `in`, and `nin`, so `where[id][in]=…` reads up to 100 entries by ID.
- `sort` orders by system fields (`publishedAt`, `updatedAt`, `createdAt`, `firstPublishedAt`, `title`) and `[Sortable]` fields, using a leading `-` for descending order (default `-publishedAt`, with entry ID breaking ties). `publishedAt` and `firstPublishedAt` are when the entry was published, except for imported content that kept its original publish date (see [Plans](aronia:$plans)). To pick up new content, follow the change feed rather than polling `where[publishedAt][gt]=…`.
- `limit` returns between 1 and 500 items (default 50). Cursor pagination returns `{ "items": [ … ], "next": "<cursor>" | null }`. Pass `count=exact` to include `total` (adds a count query).

## Field selection (`select`)

`select` controls the exact response shape across `resolve`, `entries`, `tree`, `singletons`, and `search`:

```text
select=heading,summary,hero:card,authors{name,photo},sections{...hero{headline},...faq{items}}
```

- `*` selects all own fields (the default when `select` is omitted).
- Unselected references come back as compact **stubs** (`id`, `type`, `sys.title`, `sys.url`, `sys.locale`). Expand them inline with curly braces (`authors{name}`), up to 3 levels deep.
- Embedded and shared components resolve inline automatically. Narrow polymorphic component lists or multi-type queries with `...typeKey{…}` fragments (`sections{...hero{headline}}` or `...post{heading}`).
- Request named image presets on asset fields with colons (`hero:card:wide`), adding a `presets` map to the asset stub.
- Inside a component field or rich text, `*` keeps the component types you don't name whole: `sections{*,...hero{headline}}` returns every section, with only `headline` for heroes. Rich text that embeds components takes the same fragments (`body{...factBox{source{name}}}`): the document comes back whole, with each embedded component's fields as selected.
- Select `sys` to return system metadata only.
- A computed value's key can be selected like a field key and returns its stored published value. Computed values are public stored fields, not restricted by the visibility of the fields they derive from. When the computed value is stored, selecting it reads its stored value without reading its inputs.
- When `select` names fields (rather than `*`), the host parses only those fields' stored keys and the type's computed values. Unselected fields are dropped before the response; the response shape is unchanged.
- Where the type is only known once the entry is read (`resolve` by path or URL, or an entry by ID), `select` is checked against every type the read can return: fields missing from the found entry's type are omitted, and a field no candidate type has returns `badSelect`. This lets a catch-all route select `heading,author{name}` regardless of which page it resolves to.

## Trees, singletons, routes, and feed

### Trees

`GET /api/query/v1/sites/main/tree?root=<id>&depth=2` traverses the page tree depth-first in sibling sort order. It returns `{ "items": [ … ], "next": … }`, where each entry includes `depth`, `hasChildren`, and `sys.parent`. `depth` accepts 0–64 (default all levels). `meta.treeVersion` changes whenever the locale's tree structure changes. The JavaScript client's `cms.tree` pages through the response and assembles a nested tree structure.

### Singletons

`GET /api/query/v1/sites/main/singletons/{type}` returns the site's singleton entry. Pass `?key=main` for keyed singletons such as navigation menus.

### Routes

`GET /api/query/v1/sites/main/routes` lists every canonical route with `lastModified` and locale alternates, paged by cursor, for sitemaps and static generation.

### Change feed

`GET /api/query/v1/feed?site=main&since=<cursor>` streams published `upsert` and `remove` events since the last cursor. A cursor read before a test environment reset returns `badCursor` so consumers perform a full resync.

## Search

`GET /api/query/v1/search?site=main&q=changesets&snippet=true` searches published content in a single locale (no fallback), returning `{ "items": [ … ], "next": … }` ranked best match first:

- `q` accepts web-search syntax (words, `"phrases"`, `or`, `-word`; 1–256 characters) over the entry title (weight A) and `[Searchable]` fields.
- `prefix=true` enables search-as-you-type prefix matching on the last term.
- `type` restricts results to one or more comma-separated content types.
- `mode` selects `fts` (default), `semantic`, or `hybrid` (reciprocal-rank fusion of full-text and vector similarity). `semantic` and `hybrid` require `Aronia.Search.Vector`; if query embedding budgets are exhausted, the host falls back to `fts` with `Aronia-Search-Fallback: fts`.
- `snippet=true` attaches `meta.snippet` (`{ "text", "section", "matches": [{ "start", "end" }] }` as UTF-16 offsets) to each item.

## Counts by a field

`GET /api/query/v1/entries/counts?site=main&type=post&by=tags` says how many entries have each value of one field, for a tag cloud or a category menu with numbers:

```json
{
  "items": [
    { "value": { "id": "0195…", "type": "tag", "sys": { "title": "Hiking", "url": "/tags/hiking", "locale": "en" } }, "count": 12 }
  ],
  "more": false
}
```

- It counts what `GET /entries` lists for the same `site`, `type` (required), `locale`, and `where`. An entry counts once for each of its values, and one without a value isn't counted.
- `by` (required) is one `[Filterable]` reference, reference list, list, enum, or boolean, of the same kind in every queried type. Other fields return `400` with reason `notFilterable`.
- A reference's value is a stub of its target. A target that isn't live, or that the reader cannot read, is omitted.
- The largest counts come first. `limit` returns between 1 and 500 (default 50), and `more` indicates whether values were omitted. There are no further pages.
- It reads every entry the query matches. On a type with a hundred thousand entries, keep it behind a cache.

## Batching

`batch` executes up to 10 named sub-queries (`resolve`, `resolveUrl`, `entries`, `counts`, `entry`, `tree`, `singleton`, `routes`, or `search`) in a single round trip with shared reference expansion:

```http
GET /api/query/v1/batch?q={"menu":{"singleton":{"key":"main","site":"main","type":"menu"}},"page":{"resolve":{"path":"/","site":"main"}}}
```

Send canonical JSON (sorted object keys, no extra whitespace) on `GET /api/query/v1/batch?q=…` so identical batches share CDN cache entries. For batches too large for a URL, send `POST /api/query/v1/batch` with the JSON body (not cached by shared caches). Each key in the response holds its sub-query result or its own problem object; one failing sub-query does not fail the batch.

`resolveUrl` (`{"page":{"resolveUrl":{"url":"https://www.example.com/blog"}}}`, with no `site`) resolves an absolute URL as `GET /resolve?url=` does. A batch of one is also how to send any query too long for a URL: its item is identical to what the single endpoint would have returned. `@aronia-cms/client` does this automatically when a query's URL exceeds `batchGetLimit` (4,000 characters by default). Because shared caches do not cache `POST` requests, keep any query you want cached at the CDN under that limit.

## Assets and image transforms

`GET /api/query/v1/assets/{id}/{name}` (and `HEAD`) streams published asset files with range requests, `X-Content-Type-Options: nosniff`, `Content-Security-Policy: sandbox`, and `Cache-Control: immutable` when `v` matches the current blob's SHA-256 prefix.

- **Unsigned image transforms** allow a named `preset` (with optional `w` bucket and `fmt` from the preset's formats) or a configured width bucket `w` (with `fmt=avif`, `webp`, or `jpeg`) and `dpr` up to `2`, never enlarging the source. When the AVIF encoding budget is full, WebP is served with `Aronia-Transform-Fallback: webp`.
- **Signed transforms** (`sig`, created server-side) enable arbitrary `h`, `fit` (`cover`, `contain`, `fill`, `inside`), `fmt=png`, `q` (1–100), `dpr=3`, and focal-point overrides (`fp=x,y`).
- **Restricted assets** (`access` signature parameter) are served with a short-lived signed grant when the asset belongs to a members-only entry; responses are `private, no-store`.
- Inspect the active rules at `GET /api/query/v1/media/policy`. In preview sessions, asset URLs include a scoped `preview` grant so unpublished uploads render privately (`private, no-store`) while the preview token is active.

## Preview endpoints

- `GET /api/query/v1/preview` (with `Authorization: Bearer arp_…`) validates a preview token and returns its site, changeset stack, whether shared drafts are included, whether it reads what is published now (`published`), the published changeset and side it compares (`versions`, or `null`), expiration time, and admin origin (`private, no-store`). A token that reads a version overlay built for a model that is no longer applied is refused with `conflict`/`previewOutdated`; make a new one.
- `GET /api/query/v1/preview/stream` streams Server-Sent Events (`ready`, `change`, `expired`) whenever shared drafts, publishing, or a changeset in the stack changes.
- Sending `Aronia-Stega: 1` alongside a preview token embeds invisible stega field addresses into text values for click-to-edit in the admin preview pane.

## Caching and limits

Public responses include a strong `ETag` (`If-None-Match` returns `304`), `Cache-Control`, `Vary: Authorization`, and `Aronia-Schema` (the applied manifest hash). Preview responses are always `private, no-store`.

Every response emits **cache tags** in the configured header (`Cache-Tag` by default) and in `meta.cacheTags`:

- `e:{id}` for entries whose fields were returned (including expanded references and shared components)
- `l:{site}:{type}:{locale}` for listings and search
- `r:{site}:{locale}` for route sets, trees, and resolve misses
- `a:{anchorId}` for pages mounted under a route anchor
- `s:{site}` for singletons, or as a fallback when a response exceeds the tag budget (`Aronia:Cache:MaxTags`, default 200)

Query statements enforce a default 5-second timeout (`Aronia:Query:StatementTimeout`), at most 1,000 `where` terms (`Aronia:Query:MaxWhereTerms`), and a 64 KiB POST body limit (`Aronia:Query:MaxRequestBytes`). See [Headless front ends](aronia:$headless) for how adapters purge pages by tag on publish.

To read members-only entries or `[Visibility]`-restricted fields, pass a read token (`arr_…`) carrying the visitor's groups (or send `Aronia-Visitor-Groups` when authenticated as a front end). Hidden fields are omitted from responses and flagged in `meta` as restricted. Restricted responses are sent `private` rather than publicly cached. A listing or count whose `where`, `sort`, or `by` uses a field with a visibility is `private` for an admitted reader, even when the response returns only public fields, because the result depends on a value not every reader gets. See [Members-only content](aronia:$visibility).

Default rate limits per minute (`Aronia:RateLimits`): Query API 6,000 per actor and 3,000 per network; GraphQL 3,000 per actor and 1,200 per network; Search 300 per actor and 30 per network. Exceeded limits return `429` `rate_limited`/`tooManyRequests` with `Retry-After`.
