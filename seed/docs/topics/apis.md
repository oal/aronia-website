Aronia separates reading published content from authoring it into two APIs, each with its own endpoints, authentication, caching rules, and database connections.

## The Query API

The **Query API** (`/api/query/v1`) delivers published content to [headless front ends](aronia:$headless) and external clients. In-process Razor sites read the same typed model directly. The API resolves paths, lists and counts entries, and searches them. It exposes both REST and read-only [GraphQL](aronia:$graphql) over one query engine, with strong `ETag` headers, cache headers, and tag-based invalidation.

Published reads do not require a token unless a site is listed in `Aronia:Query:PrivateSites`, or the request reads signed-in or group-restricted entries. Both cases require a read token (`arr_…`). Passing a preview token (`arp_…`) overlays drafts for preview sessions, including on private sites, and disables public caching. See the [Query API reference](aronia:$query-api).

## The Authoring API

The **Authoring API** (`/api/authoring/v1`) backs every tool that creates, edits, reviews, or publishes content: the admin UI, the [CLI](aronia:$cli), [MCP](aronia:$agents), and your own scripts. Every action is defined once in an **operation catalog** (`entries.create`, `changesets.publish`, `plans.apply`, and so on). From that catalog, Aronia generates HTTP routes, an OpenAPI 3.1 document (`/api/authoring/v1/openapi.json`), CLI commands, and MCP tools. Enforcing a rule once in the catalog enforces it everywhere.

Each operation describes its effect (`read`, `write`, `publish`, `destructive`, or `external`), required scope, input schema, possible problems, and usage examples:

```sh
dotnet aronia ops                         # list the operation catalog
dotnet aronia ops entries.update          # inspect one operation's input schema
dotnet aronia op entries.update --input '{…}'
```

Callers authenticate with bearer tokens: personal access tokens, OAuth access tokens from a sign-in or a service client, service tokens, and the admin's session-bound tokens. The Authoring API does not accept the Query API's read or preview tokens. A token's permissions are the user's grants narrowed by the token's scopes (see [Security](aronia:$security)).

The API supports safe retries and previewable writes:

| Mechanism | What it does |
|---|---|
| **Field patches** | Change single fields, components by key, and list items, and merge with concurrent edits to other fields. |
| **Idempotency keys** | Make a retried write return the first result instead of running twice. |
| **Dry runs** | Execute the operation inside a rolled-back database transaction so you see exact results without side effects. Publishing, destructive, and external operations return a single-use **confirm token** bound to what the dry run showed, so what runs matches what you inspected. |
| **Runs** | Execute large [plans](aronia:$plans) and content migrations by returning `202 Accepted` and applying work in resumable transactional chunks. |

The [Authoring API reference](aronia:$authoring-api) documents tokens and scopes, request conventions, every endpoint, patches, idempotency, dry runs and confirmations, and rate limits.

## Structured errors

Both APIs return RFC 9457 `application/problem+json` responses with these extensions:

- `code`: a stable category (`validation`, `conflict`, `refused`, …).
- `reason`: a typed cause (`invariantNotPublished`, `fieldConflict`, …).
- `hint`: a human-readable explanation of what to do next.
- `errors`: field-level errors with JSON Pointers.
- `fix` (when available): a machine-executable operation and input that resolves the problem.

The CLI's exit codes and MCP tool errors return the same codes and reasons, so a client can switch on them instead of message text. The [Authoring API reference](aronia:$authoring-api) lists every code and reason.
