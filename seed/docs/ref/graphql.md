GraphQL is a query syntax built on the [Query API](aronia:$query-api) engine. Every GraphQL query compiles to the same execution plan as a REST request and enforces the same visibility rules, limits, and cache tags.

```graphql
query Post($path: String!) {
  resolve(site: "main", path: $path) {
    __typename
    ... on EntryRoute {
      entry {
        ... on Post {
          heading
          publishedOn
          authors { name }
        }
      }
      route { path canonical }
    }
    ... on Redirect {
      location
      status
    }
    ... on Gone {
      locale
    }
  }
}
```

## Endpoints and HTTP contract

| Endpoint | Method | Behavior |
|---|---|---|
| `/api/query/v1/graphql` | `GET` | Executes queries over cacheable HTTP GET. Accepts `id` or `documentId` for trusted documents, `query` for ad-hoc queries, and optional `operationName`, `variables` (JSON), and `extensions` (JSON). |
| `/api/query/v1/graphql` | `POST` | Accepts a JSON body: `{ "documentId": "…", "variables": { … } }` or `{ "query": "…", "operationName": "…", "variables": { … } }`. Shared caches do not cache `POST` responses. |
| `/api/query/v1/graphql/schema` | `GET` | Serves the current schema SDL (`application/graphql`) with an `ETag` matching the applied manifest hash. |

Responses use `application/graphql-response+json`, or `application/json` if the client accepts only `application/json`. Under `application/graphql-response+json`, requests that fail before execution return HTTP `400`. Pre-execution failures cover parse, validation, variable coercion, and complexity errors. Field-level problems return HTTP `200` with `errors[].extensions` containing Aronia's `code`, `reason`, `status`, and `hint`.

## Root query fields

The generated `Query` type mirrors the REST Query API:

| Field | Return type | Purpose |
|---|---|---|
| `resolve(site, path!, locale)` | `ResolveResult` (`EntryRoute \| Redirect \| Gone`) | Resolve a path to an entry, route, and breadcrumbs, a redirect, or `Gone` (`410`). |
| `entry(id!, site, locale)` | `Entry` | Fetch one entry by UUID (including standalone components). |
| `entries(site, locale, types, where, sort, first, after)` | `EntryConnection` | List entries across multiple types using system filters and sorts. |
| `<pluralType>(site, locale, where, sort, first, after)` | `<Type>Connection` | Per-type listing with `[Filterable]` and `[Sortable]` inputs (e.g. `posts`, `people`). |
| `<singletonType>(site, key, locale)` | `<Type>` | Fetch a site singleton. Keyed singletons such as `menu` take a required `key: String!`; unkeyed ones have no `key` argument. |
| `tree(site, root, depth, locale, first, after)` | `TreeConnection` | Walk a site's page tree (`nodes { entry depth hasChildren }`, `pageInfo`, `treeVersion`). |
| `search(site, locale, q!, types, where, mode, prefix, first, after)` | `SearchConnection` | Search `[Searchable]` fields on entries, embedded components, and plain objects (shared components are not followed). Supports `FTS`, `SEMANTIC`, and `HYBRID` modes, `EntryWhere` system-field filtering, `prefix: true` for search-as-you-type, and `hits { node snippet { text section matches { start end } } }` for excerpts. |
| `<type>Counts(site, locale, by!, where, first)` | `ValueCounts` | Count a type's entries by one field, sorted largest first (for example, `postCounts`). `by` is a per-type enum (`PostCountBy`) of countable fields (`[Filterable]` references, lists, enums, and booleans). Returns `items { count value }`, where `value` is `CountedEntry`, `CountedString`, `CountedNumber`, or `CountedBoolean`, plus `more` indicating whether `first` (default 50, max 500) omitted any values. |

Listing connections (`entries` and the per-type lists) expose `nodes`, `pageInfo { endCursor hasNextPage }`, and `totalCount`. Selecting `totalCount` runs an extra count query, which costs 2,000 in the cost budget. Their `sort` inputs match the Query API: titles and `[Sortable]` text fields follow the language's alphabet. `SearchConnection` has `nodes`, `hits`, and `pageInfo`, and `TreeConnection` has `nodes`, `pageInfo`, and `treeVersion`. Neither has `totalCount`.

`ValueCounts` has no paging. A count costs 2,000 plus `first` in the cost budget because it reads every entry it matches. The same counts are available at `GET /entries/counts` in the [Query API](aronia:$query-api).

## Schema generation

Building the model project writes the GraphQL SDL to `aronia.graphql` alongside `aronia.schema.json`:

- Every entry, page, and asset type implements `Entry` (`id`, `locale`, `sys`).
- Component interfaces become GraphQL unions; reference interfaces become GraphQL interfaces implementing `Entry`.
- Customize a type's plural listing field name with `Plural`: `[Entry("person", Plural = "people")]`.
- Fields renamed with `[RenamedFrom]` remain available as `@deprecated` aliases, and `[Retired]` fields are marked `@deprecated` until pruned.
- Computed values become output fields beside the type's fields and return their stored published values. They do not inherit the visibility of the fields they derive from, but can have a `[Visibility]` of their own.

## Trusted documents

In production, the GraphQL endpoint accepts only **trusted documents** by default. Extract query documents from the front end with [`dotnet aronia codegen`](aronia:$cli) (`--graphql-documents`), then register them during deployment with [`dotnet aronia graphql register`](aronia:$cli). Callers execute registered documents over cacheable HTTP GET using their lowercase hex SHA-256 hash:

```http
GET /api/query/v1/graphql?id=<sha256>&variables={"path":"/blog/hello"}
```

The endpoint accepts `id`, `documentId` (with or without a `sha256:` prefix), or Apollo's `extensions.persistedQuery.sha256Hash`. Registration is idempotent and append-only so older front-end deployments keep working during rollouts.

Run `dotnet aronia graphql ls` to validate every registered document against the host's current schema and flag any queries broken by a model change.

## Ad-hoc queries and introspection

In `development`, ad-hoc `query` documents and GraphQL introspection (`__schema`, `__type`) are enabled automatically.

In `staging` and `production`, introspection is always disabled and returns `refused`/`introspectionOff`. Use the committed `aronia.graphql` or `GET /api/query/v1/graphql/schema` instead. Ad-hoc queries are also disabled by default (`refused`/`adHocDocumentsOff`), though a site can enable them for callers with a read or preview token via `Aronia:GraphQL:Sites:{site}:AdHoc`.

## Caching and limits

GraphQL responses follow the same caching contract as REST. They return a strong `ETag` (`304` on `If-None-Match`), `Cache-Control`, `Vary: Authorization`, `Aronia-Schema`, and cache tags in both the configured header and `extensions.cacheTags`. Passing a preview token (`arp_…`) overlays drafts and sets `Cache-Control: private, no-store`. As in REST, a listing or count whose `where`, `sort`, or `by` uses a field with visibility restrictions is `private` for an admitted reader.

Documents are bounded before and after variable binding using defaults under [`Aronia:GraphQL`](aronia:$configuration): 16,384 characters, 4,000 tokens, 4,000 syntax nodes, 500 fields, 64 aliases, 1,000 expanded selections, nesting depth 16, and 10 root fields. After variables are bound, the root fields together must fit the [cost budget](aronia:$query-api#cost-budget) that REST and batches use too (`Aronia:Query:CostBudget`, 20,000).

GraphQL is strictly read-only. All content writes go through the [Authoring API](aronia:$apis).
