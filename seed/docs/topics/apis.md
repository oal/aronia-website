Aronia intentionally splits reading published content from authoring it across two distinct APIs, with separate endpoints, authentication, caching contracts, and PostgreSQL connection pools.

## The Query API

The **Query API** (`/api/query/v1`) delivers published content to [headless front ends](aronia:$front-ends) and external clients (in-process Razor sites read the same typed model directly). It exposes both REST and read-only [GraphQL](aronia:$graphql) backed by a single query engine, with strong `ETag`s, cache headers, and tag-based invalidation.

Published reads require no authentication token unless a site is listed in `Aronia:Query:PrivateSites` (which requires a read token `arr_…`). Passing a preview token (`arp_…`) overlays drafts for preview sessions and disables public caching. See the [Query API reference](aronia:$query-api).

## The Authoring API

The **Authoring API** (`/api/authoring/v1`) powers every tool that creates, edits, reviews, or publishes content: the admin UI, the [CLI](aronia:$cli), [MCP](aronia:$agents), and the SDK. Every action is defined once in an **operation catalog** (`entries.create`, `changesets.publish`, `plans.apply`, and so on), from which HTTP routes, OpenAPI 3.1 (`/api/authoring/v1/openapi.json`), CLI subcommands, and MCP tools are generated. Enforcing a rule once in the catalog enforces it everywhere.

Every operation is self-describing, advertising its effect (`Read`, `Write`, `Publish`, `Destructive`, `External`), required scope, idempotency guarantees, and usage examples:

```sh
dotnet aronia ops                         # list the operation catalog
dotnet aronia ops entries.update          # inspect one operation's input schema
dotnet aronia op entries.update --input '{…}'
```

### Authentication and tokens

The Authoring API never accepts Query API read or preview tokens. Callers authenticate with:

- **Personal access tokens (`aru_…`)** for scripts and local tooling.
- **OAuth access tokens (`aro_…`)** from CLI browser/device sign-ins, remote MCP connections, or OAuth client credentials service clients (`arcs_…`).
- **Service tokens (`ars_…`)** for headless automation that cannot speak OAuth client credentials.
- **Session-bound tokens** exchanged by the admin UI at `/admin`.

### Concurrency, round-tripping, and idempotency

- **Values round-trip:** Anything returned by the Authoring API (reference stubs, resolved links, shared components) can be sent back unchanged; unchanged fields produce a no-op with no new version.
- **Optimistic concurrency:** Draft updates accept `If-Match` / `baseRevision` and merge cleanly on non-overlapping top-level fields; conflicting edits return `409 conflict` / `fieldConflict` naming both values. Changeset mutations check the changeset's row `version` and `contentHash`.
- **Idempotency keys:** Send an `Idempotency-Key` header on any write. Retries with the same key and body replay the stored response (`Aronia-Idempotent-Replay: true`) for 24 hours without running the operation twice.
- **Field patches:** `PATCH /api/authoring/v1/entries/{id}` supports `set`, `unset`, and ordered list `ops` (`insert`, `move`, `remove`) addressing components by stable key (`sections[k:hero].headline`).

## Dry runs and confirmations

Every write operation supports a **dry run** (`?dryRun=true` or `Aronia-Dry-Run: true`), executing the real operation inside a rolled-back PostgreSQL transaction so you see exact results without side effects. Publishing, destructive, and external operations return a single-use `Aronia-Confirm-Token` header bound to the input and observed state (valid for 10 minutes); repeating the call with that token ensures what executes matches what you inspected.

Large [plans](aronia:$plans) and content migrations exceeding `Aronia:Plans:DryRunStepLimit` (default 500 steps) execute asynchronously as resumable **runs**, returning `202 Accepted` with `Location: /api/authoring/v1/runs/{id}`. The worker processes steps in transactional chunks (100 steps by default) so interrupted runs resume cleanly from their last checkpoint.

## Structured errors

Both APIs return RFC 9457 `application/problem+json` responses extended with a stable `code`, a typed `reason`, a human-readable `hint`, field-level `errors` with JSON Pointers, and often a machine-executable `fix`:

```json
{
  "type": "urn:aronia:problem:validation",
  "title": "The changeset can't be published",
  "status": 422,
  "code": "validation",
  "reason": "invariantNotPublished",
  "detail": "The 'nb' variant of 'Hello' can't go live before the entry's shared fields are published.",
  "hint": "Add the invariant draft to this changeset, or publish it first.",
  "fix": { "operation": "changesets.addEntry", "input": { "changeset": "…", "entry": "…", "parts": ["invariant"], "from": "shared" } },
  "traceId": "00-…"
}
```
