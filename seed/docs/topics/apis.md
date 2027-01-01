Aronia separates reading published content from authoring it into two APIs, each with its own endpoints, authentication, and caching rules. On PostgreSQL they also use separate database connections: a query pool for reads and an operations pool. SQLite hosts share one pool.

## The Query API

The **Query API** (`/api/query/v1`) delivers published content to [headless front ends](aronia:$headless) and external clients. In-process Razor sites read the same typed model directly, and other .NET code in the host can open a reader the same way: see [Read content from .NET code](aronia:$read-content-in-dotnet). The API resolves paths, lists and counts entries, and searches them. It exposes both REST and read-only [GraphQL](aronia:$graphql) over one query engine, with strong `ETag` headers, cache headers, and tag-based invalidation.

Published reads do not require a token unless a site is listed in `Aronia:Query:PrivateSites`, or the request reads signed-in or group-restricted entries. Ad-hoc GraphQL documents outside development also need a read or preview token for an `AdHoc`-enabled site, even for public published content; trusted documents by id do not. Both cases require a Query API token: a read token (`arr_…`) for published restricted content, or a preview token (`arp_…`) for its preview stack. See the [Query API reference](aronia:$query-api).

:::callout{tone=warning title="Stack preview tokens expose drafts and bypass public caching"}
A preview token that names a stack overlays its drafts for preview sessions, including on private sites. A `published: true` token reads published content only. A `versions` token reads a published changeset's stored overlay. Every preview token disables public caching.
:::

## The Authoring API

The **Authoring API** (`/api/authoring/v1`) backs every tool that creates, edits, reviews, or publishes content: the admin UI, the [CLI](aronia:$cli), [Aronia DevTools](aronia:$devtools), [MCP](aronia:$agents), and your own scripts. Every action is defined once in an **operation catalog** (`entries.create`, `changesets.publish`, `plans.apply`, and so on). From that catalog, Aronia generates HTTP routes and an OpenAPI 3.1 document (`/api/authoring/v1/openapi.json`), and drives the generic `dotnet aronia op` / `dotnet aronia ops` commands.

Catalog operations marked as MCP tools become MCP tools on both servers. The remote MCP server also adds hand-written `whoami`, `describe_schema`, and `preview_link` tools. The CLI's stdio server adds `whoami`, `describe_schema`, `preview_link`, `upload_asset`, `schema_status`, `schema_plan`, and `codegen` beside the catalog ones. The rest of the CLI is hand-written commands over the same operations. Enforcing a rule once in the catalog enforces it everywhere.

Each operation describes its effect (`read`, `write`, `publish`, `destructive`, or `external`), required scope, input schema, possible problems, and usage examples:

```sh
dotnet aronia ops                         # list the operation catalog
dotnet aronia ops entries.update          # inspect one operation's input schema
dotnet aronia op entries.update --input '{…}'
```

Operations that return a file (such as `uploads.file`) save to disk with `--output <path>` or stream to redirected standard output:

```sh
dotnet aronia op uploads.file sha256=… --output hero.jpg
```

In Windows PowerShell, use `--output` rather than `>` because older PowerShell versions alter binary output when redirecting.

Callers authenticate with bearer tokens: personal access tokens, OAuth access tokens from a sign-in or a service client, service tokens, and the admin's session-bound tokens. The Authoring API does not accept the Query API's read or preview tokens. A user token's permissions are the user's grants narrowed by the token's scopes; a service token's, or a service client's OAuth token's, permissions are its roles narrowed by its scopes (see [Security](aronia:$security)).

The API supports safe retries and previewable writes:

| Mechanism | What it does |
|---|---|
| **Field patches** | Change single fields, components by key, and list items, and merge with concurrent edits to other fields. |
| **Idempotency keys** | Make a retried write return the first result instead of running twice. |
| **Dry runs** | Execute the operation inside a rolled-back database transaction, so you see exact results without side effects. It returns a single-use **confirm token** for handler-requested confirmations and for destructive, external, or publish effects that changed published state. Agents must present it by default; people only where a handler asks. |
| **Runs** | Execute large [plans](aronia:$plans) and content migrations by returning `202 Accepted` and applying work in resumable transactional chunks. |

A dry run returns a confirm token bound to what it showed for handler-requested confirmations and for destructive, external, or publish effects that changed published state, whether or not the caller must present it; presenting it is required for agents by default, and for people only where a handler asks. Agent clients must confirm changes to published content, destructive operations, and operations that act outside Aronia.

People must confirm only cases a handler asks for, such as moving a published page, making content more public, and abandoning a changeset. Publishing operations recorded in a changeset return no token when they publish nothing, except a recorded delete for an agent client and a recorded move that makes pages more public.

The [Authoring API reference](aronia:$authoring-api) documents tokens and scopes, request conventions, every endpoint, patches, idempotency, dry runs and confirmations, and rate limits.

## Structured errors

The REST endpoints return RFC 9457 `application/problem+json` responses with these extensions. GraphQL reports the same `code`, `reason`, and `hint` values inside its `errors[].extensions` envelope instead.

- `code`: a stable category (`validation`, `conflict`, `refused`, …).
- `reason`: a typed cause (`invariantNotPublished`, `fieldConflict`, …).
- `hint`: a human-readable explanation of what to do next.
- `errors`: field-level errors with JSON Pointers.
- `fix` (when available): a machine-executable operation and input that resolves the problem.

The CLI's exit codes and MCP tool errors return the same codes and reasons, so a client can switch on them instead of message text. The [Authoring API reference](aronia:$authoring-api) lists every code and reason.
