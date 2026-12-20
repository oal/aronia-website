GraphQL is an alternate query syntax on top of the [Query API](aronia:$query-api) engine, not a separate runtime. Every GraphQL query compiles to the same execution plan as a REST request, honoring identical visibility rules, limits, and cache tags.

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
  }
}
```

## Endpoints and HTTP contract

- `GET /api/query/v1/graphql` executes queries over cacheable HTTP GET using query parameters (`id` or `documentId` for trusted documents, `query` for ad-hoc queries, plus optional `operationName`, `variables` as JSON, and `extensions` as JSON).
- `POST /api/query/v1/graphql` accepts a JSON body (`{ "documentId": "…", "variables": { … } }` or `{ "query": "…", "operationName": "…", "variables": { … } }`). `POST` responses are not cached by shared caches.
- `GET /api/query/v1/graphql/schema` serves the current schema SDL (`application/graphql`) with an `ETag` matching the applied manifest hash.

Responses use `application/graphql-response+json` (or `application/json` when the client accepts only `application/json`). Under `application/graphql-response+json`, requests that fail before execution (parse, validation, variable coercion, or complexity errors) return HTTP `400`. Field-level problems return HTTP `200` with `errors[].extensions` containing Aronia's structured `code`, `reason`, `status`, and `hint`.

## Root query fields

The generated `Query` type mirrors the REST Query API:

| Field | Return type | Purpose |
|---|---|---|
| `resolve(site, path!, locale)` | `ResolveResult` (`EntryRoute \| Redirect`) | Resolve a path to an entry, route, and breadcrumbs, or a redirect. |
| `entry(id!, site, locale)` | `Entry` | Fetch one entry by UUID (including standalone components). |
| `entries(site, locale, types, where, sort, first, after)` | `EntryConnection` | List entries across multiple types using system filters and sorts. |
| `<pluralType>(site, locale, where, sort, first, after)` | `<Type>Connection` | Per-type listing with `[Filterable]` and `[Sortable]` inputs (e.g. `posts`, `people`). |
| `<singletonType>(site, key, locale)` | `<Type>` | Fetch a site singleton. Keyed singletons such as `menu` take a required `key: String!`; unkeyed ones have no `key` argument. |
| `tree(site, root, depth, locale, first, after)` | `TreeConnection` | Walk a site's page tree (`nodes { entry depth hasChildren }`, `pageInfo`, `treeVersion`). |
| `search(site, locale, q!, types, mode, prefix, first, after)` | `SearchConnection` | Search `[Searchable]` fields (`FTS`, `SEMANTIC`, `HYBRID`); pass `prefix: true` for search-as-you-type. Select `hits { node snippet { text section matches { start end } } }` for excerpts. |
| `<type>Counts(site, locale, by!, where, first)` | `ValueCounts` | Count a type's entries by the values of one field, largest first (e.g. `postCounts`). `by` is an enum per type (`PostCountBy`) of its countable fields: `[Filterable]` references, lists, enums, and booleans. `items { count value }`, where `value` is a `CountedEntry`, `CountedString`, `CountedNumber`, or `CountedBoolean`; `more` says whether `first` (default 50, at most 500) left some out. |

Listing connections (`entries` and the per-type lists) expose `nodes`, `pageInfo { endCursor hasNextPage }`, and `totalCount`. Selecting `totalCount` runs an extra count query. `SearchConnection` has `nodes`, `hits`, and `pageInfo`, and `TreeConnection` has `nodes`, `pageInfo`, and `treeVersion`. Neither has `totalCount`.

`ValueCounts` has no paging. A count costs 1,000 plus `first` in the cost budget because it reads every entry it matches. The same counts are available at `GET /entries/counts` in the [Query API](aronia:$query-api).

## Schema generation

Building your model project writes the GraphQL SDL to `aronia.graphql` alongside `aronia.schema.json`:

- Every entry, page, and asset type implements `Entry` (`id`, `locale`, `sys`).
- Component interfaces become GraphQL unions; reference interfaces become GraphQL interfaces implementing `Entry`.
- Customize a type's plural listing field name with `Plural`: `[Entry("person", Plural = "people")]`.
- Fields renamed with `[RenamedFrom]` remain available as `@deprecated` aliases, and `[Retired]` fields are marked `@deprecated` until pruned.
- Computed values are output fields beside the type's fields and return their stored published values. They are public stored fields, not restricted by the visibility of the fields they derive from.

## Trusted documents

In production, the GraphQL endpoint accepts **trusted documents** by default. Extract query documents from your front end with [`dotnet aronia codegen`](aronia:$cli) (`--graphql-documents`), register them during deployment with [`dotnet aronia graphql register`](aronia:$cli), and execute them by their lowercase hex SHA-256 hash over cacheable HTTP GET:

```http
GET /api/query/v1/graphql?id=<sha256>&variables={"path":"/blog/hello"}
```

The endpoint accepts `id`, `documentId` (with or without a `sha256:` prefix), or Apollo's `extensions.persistedQuery.sha256Hash`. Registration is idempotent and append-only so older front-end deployments keep working during rollouts.

Run `dotnet aronia graphql ls` to validate every registered document against the host's current schema and flag any queries broken by a model change.

## Ad-hoc queries and introspection

- **Development:** Ad-hoc `query` documents and GraphQL introspection (`__schema`, `__type`) are enabled automatically.
- **Staging and production:** Introspection is always disabled (`refused`/`introspectionOff`; use the committed `aronia.graphql` or `GET /api/query/v1/graphql/schema`). Ad-hoc queries are disabled by default (`refused`/`adHocDocumentsOff`), and can be opted into per site for callers with a read or preview token via `Aronia:GraphQL:Sites:{site}:AdHoc`.

## Caching and limits

GraphQL responses follow the same caching contract as REST: strong `ETag` (`304` on `If-None-Match`), `Cache-Control`, `Vary: Authorization`, `Aronia-Schema`, and cache tags in both the configured header and `extensions.cacheTags`. Passing a preview token (`arp_…`) overlays drafts and sets `Cache-Control: private, no-store`. A listing or count whose `where`, `sort`, or `by` uses a field with a visibility is `private` for an admitted reader, as in REST.

To protect the host from abusive queries, documents are bounded before and after variable binding (defaults under `Aronia:GraphQL`): 16,384 characters, 4,000 tokens/syntax nodes, 500 fields, 64 aliases, 1,000 expanded selections, nesting depth 16, 10 root fields, and a post-variable cost budget of 10,000.

GraphQL is strictly read-only. All content writes go through the [Authoring API](aronia:$apis).
