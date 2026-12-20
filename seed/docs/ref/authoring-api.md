The Authoring API is the HTTP API every tool that changes content goes through: the admin, the [CLI](aronia:$cli), the stdio [MCP server](aronia:$mcp-tools), and your own scripts. This page covers authentication, how a request is formed, every endpoint, field patches, idempotency keys, dry runs and confirm tokens, the problem format with its codes and reasons, paging, and rate limits. For how it relates to the Query API, read [APIs](aronia:$apis) first.

## Base path and discovery

Every endpoint is under `/api/authoring/v1`. Each one is an operation of the **operation catalog**, the list of actions the domain core defines (`entries.update`, `changesets.publish`, …). The HTTP routes, the OpenAPI document, the CLI's commands, and the MCP tools are generated from it, and every request runs through the same operation executor with the same checks. The catalog includes operations the host declares itself.

| Endpoint | Token | Returns |
|---|---|---|
| `GET /api/authoring/v1/openapi.json` | None | The OpenAPI 3.1 document of the host's catalog. |
| `GET /api/authoring/v1/operations` | Any | `{ "items": [ … ], "next": null }`: every operation, described as below. |
| `GET /api/authoring/v1/operations/{name}` | Any | One operation (`not_found`/`operation` for an unknown name). |
| `GET /api/authoring/v1/meta` | Any | The host and the caller: `version`, `environment`, `catalogHash`, `schemaHash`, `schemaApplied`, `schemaPending`, `restored`, the `actor` (`kind`, `id`, `name`, `client`, `agent`, `token`), its `scopes` and effective `permissions`, and `features`. |
| `POST /api/authoring/v1/auth/local` | None | The local developer's personal access token, in a `development` environment over loopback only (see [Security](aronia:$security)). |

An operation's description contains:

- `name`, `summary`, `scope`, and `permissions`
- `effect` (`read`, `write`, `publish`, `destructive`, or `external`)
- Flags: `idempotent`, `dryRun`, `destructive`, and `longRunning`
- `http`: `method`, `path`, and `successStatus`
- `input` and `result` as JSON Schema
- `examples`
- `reasons` it can return (each with `code`, `reason`, `description`, and `hint`, including common reasons)
- `mcpTool`, when the operation is also an MCP tool

The OpenAPI document includes the same metadata as `x-aronia-effect`, `x-aronia-scope`, `x-aronia-permissions`, `x-aronia-idempotent`, `x-aronia-dry-run`, `x-aronia-destructive`, `x-aronia-long-running`, `x-aronia-reasons`, and `x-aronia-examples` on each operation. It also adds `x-aronia-catalog-hash` in `info` and every reason under the `Problem` schema's `x-aronia-reasons`.

```sh
dotnet aronia ops                                 # the catalog
dotnet aronia ops entries.update                  # one operation's input schema
dotnet aronia op entries.update --input '{…}'     # run any operation
```

## Authentication

Every endpoint but `openapi.json` and `auth/local` needs a bearer token:

```http
Authorization: Bearer aru_…
```

| Token | Prefix | Where it comes from |
|---|---|---|
| Personal access token | `aru_` | `tokens.create`, with scopes (the creating token's when none are given) and an expiration (90 days by default, at most a year). |
| Service token | `ars_` | `tokens.create` with `kind: "service"` and roles, for automation that can't use OAuth client credentials. Needs `tokens.manage`. |
| OAuth access token | `aro_` | Aronia's OAuth server: the CLI's browser or device sign-in, a service client's client credentials (`arcs_` secret), or the admin's session (session-bound tokens valid for at most 15 minutes). A token issued for the remote MCP server (`/mcp`) isn't accepted here, or the other way around. |

The Authoring API never accepts the Query API's read (`arr_`) and preview (`arp_`) tokens: they fail with `unauthenticated`/`invalidToken`. In a `development` environment, `Aronia:Authoring:DevelopmentToken` is accepted too, from loopback only, and signs in as the local developer; with it, the `Aronia-Client` header names the client and `Aronia-Agent: true` marks it as an agent. [Security](aronia:$security) covers the sign-in flows.

What a token can do is the intersection of the user's grants and the token's scopes. Each operation needs one scope, listed in the [catalog](#operations) below, and the permissions its description lists ([Permissions and scopes](aronia:$permissions) maps one to the other):

| Scope | Covers |
|---|---|
| `content:read` | Reading content, and your own tokens, connections, passkeys, and preferences. |
| `content:write` | Writing drafts, changesets, uploads, and plans. |
| `content:publish` | Publishing, unpublishing, moving, scheduling, and approving or rejecting changesets. |
| `content:delete` | Deleting and restoring entries. |
| `schema:apply` | Applying and approving the schema plan. |
| `admin` | Users, clients, webhooks, jobs, event handlers, trusted GraphQL documents, and the environment. |

A missing scope returns `refused`/`missingScope`, and a missing permission returns `refused`/`missingPermission`. A refusal is final: the problem says so, and agents are told not to reach the same result another way.

## Requests

Each endpoint has a method and a path from the catalog. The operation's input is gathered from three places:

- **The path.** Route values (`{entry}`, `{changeset}`) bind to the input property of the same name. An entry can be identified by its ID, `id:locale`, or a page's published path or URL with its slashes escaped (`/entries/%2Fabout`).
- **The query string.** Any other input property, as `name=value`. An array takes comma-separated values or the parameter repeated; `null` is the literal `null`. `GET` endpoints take their whole input this way.
- **The body.** A JSON object with `Content-Type: application/json` (an empty body is `{}`). `POST /uploads` alone takes `multipart/form-data`.

A property given in the path and the body must have the same value, and one in the query string can't also be in the path or body; otherwise, and for a property the operation doesn't have, the call is refused (`usage`/`badInput`). `dryRun` and `confirmToken` in the query string are read by the API itself, never bound to the input.

```http
PATCH /api/authoring/v1/entries/0195f3a2-5b1c-7d2e-8f3a-4b5c6d7e8f90?dryRun=true
Authorization: Bearer aru_…
Content-Type: application/json
If-Match: "7"

{ "locale": "en", "set": { "heading": "Hello, world" } }
```

### Responses

A successful request returns the operation's success status (`200`, or `201` for one that creates something, with a `Location` header) and its result as JSON. Responses include `Cache-Control: no-store` (except `uploads.file`, which sends the file's own private cache header and a `sandbox` policy), `X-Content-Type-Options: nosniff`, `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'`, and `Referrer-Policy: no-referrer`.

| Header | When |
|---|---|
| `ETag` | An entry (`"7"`, its `sys.revision`) or a changeset (`"3"`, its row version). |
| `Location` | A `201`, naming the new resource; or a `202`, naming the run. |
| `Aronia-Dry-Run: true` | The call was a dry run. |
| `Aronia-Confirm-Token`, `Aronia-Confirm-Token-Expires` | A dry run issued a [confirm token](#dry-runs-and-confirm-tokens). |
| `Aronia-Idempotent-Replay: true` | The result was replayed for an [idempotency key](#idempotency-keys). |
| `Aronia-Repeated: true` | The confirm token was used already; this is the first call's result. |
| `RateLimit-Policy`, `RateLimit` | The [rate limits](#rate-limits) that applied. |

Values round-trip: whatever a read returns (reference stubs, resolved links, shared components) can be sent back unchanged, and a write that changes nothing makes no new version.

### Write targets

A write to an entry goes to the **shared draft** or to a [changeset](aronia:$changesets): `changeset` names a changeset (the entry's parts are forked into it on first write), and `target: "shared"` names the shared draft. Not both. With neither, a person's write goes to the shared draft and an agent's to its own per-client changeset. The result's `target` says where it went.

### Long-running operations

`plans.apply` and `migrations.run` are long-running. A plan with more steps than `Aronia:Plans:DryRunStepLimit` (500 by default) runs as a **run**. The call returns `202 Accepted` with `Location: /api/authoring/v1/runs/{id}`. A worker applies the steps in transactional chunks of `Aronia:Plans:ChunkSize` (100), so an interrupted run resumes from its last checkpoint.

Poll `GET /runs/{run}` for its state (`queued`, `running`, `succeeded`, `failed`, `cancelled`), progress, and result. Stop it with `POST /runs/{run}/cancel`. `jobs.run` also returns `202`; poll `jobs.getRun`.

### Paging

Lists return `{ "items": [ … ], "next": … }`. Pass `next` back unchanged, with the same other parameters, as `cursor` (as `after` for `changesets.list`, `clients.list`, `connections.list`, `graphql.listDocuments`, and `users.list`) to get the next page; `next` is `null` on the last one. `limit` sets the page size, up to the maximum the operation's schema gives (100 for `entries.find`, for example). A cursor that was altered or belongs to another query returns `usage`/`badCursor`. `changesets.diff` pages its entries the same way.

## Field patches

`PATCH /entries/{entry}` (`entries.update`) changes the fields of an entry's draft:

```json
{
  "locale": "nb",
  "set": { "heading": "Hei", "sections[k:7Hq2].headline": "Velkommen" },
  "unset": ["summary"],
  "ops": [
    { "op": "insert", "path": "sections", "value": { "type": "hero", "fields": { "headline": "Ny" } }, "after": "7Hq2" },
    { "op": "move", "path": "sections", "key": "Zr4k", "before": "7Hq2" },
    { "op": "remove", "path": "sections", "key": "p0Qe" }
  ],
  "baseRevision": 7
}
```

- **`set`** takes values by path: a field (`heading`), a plain object's field (`seo.title`), a component or plain-object list item by key (`sections[k:7Hq2]`, `links[k:l1]`), and that item's fields, as deep as they go (`sections[k:faq].items[k:q1].answer`). The paths a write result or a diff reports can be set back. A rich-text field takes a document or `{ "$markdown": "…" }`, a reference takes an entry ID, and a list is replaced in full.
- **`unset`** restores paths to their defaults.
- **`ops`** change one item of a list, in order, after `set`: `insert` (at the end without `after` or `before`), `move`, and `remove` by key. A list counts as one field for merging and conflicts.
- **`locale`** names the variant localized fields go to (the site's default locale when omitted); invariant fields go to the invariant part, so one patch can change both. Writing to a locale the entry has no variant in creates it. See [Localization](aronia:$localization).
- **`baseRevision`** (or `If-Match: "7"`) is the revision the caller last read. The patch still applies when the draft moved on since, unless a field it touches also changed, in which case it returns `409` `conflict`/`fieldConflict`, with both values in the problem's `fields`.

`PUT /entries/{entry}/parts/{locale}` (`entries.replacePart`) replaces an entire part (`invariant`, or a locale): omitted fields reset to their defaults, and it needs the exact current revision (`conflict`/`revisionMismatch` otherwise). Changeset operations that take `version` read `If-Match` as the changeset's row version, and approving or publishing also takes the `contentHash` you reviewed (`conflict`/`contentChanged` when the changeset's content moved on since).

## Idempotency keys

Send `Idempotency-Key` on any write, a value of 1 to 255 printable characters (a UUID per request). For 24 hours, a retry from the same actor with the same key and the same input returns the stored result without running the operation again, with `Aronia-Idempotent-Replay: true`.

The same key with another operation or input returns `409` `conflict`/`idempotencyKeyReused`. A second request with the same key while the first is still running waits for it and returns its result as a replay; if no stored result is available, it returns `conflict`/`concurrentChange`. Reads and dry runs ignore the key.

Send writes with a key when you retry them: a `503` `unavailable`/`databaseUnavailable` (with `Retry-After`) means the connection may have dropped while the write committed.

## Dry runs and confirm tokens

Every write takes `?dryRun=true` (or `?dryRun`, or the `Aronia-Dry-Run: true` header). A dry run runs the real operation inside a database transaction and rolls it back, so the result is exactly what the call would do, with nothing kept. Any value other than `true`, `1`, `false`, or `0` is refused rather than executed.

A dry run returns a **confirm token** (`Aronia-Confirm-Token`, valid 10 minutes, its expiration in `Aronia-Confirm-Token-Expires`) when the operation changes published content, is destructive or external, or requires confirmation. A publishing operation recorded in a changeset changes nothing published, so it gets no token. Repeat the call with the token in the `Aronia-Confirm-Token` header (or `?confirmToken=`) to run what you inspected:

- The token is bound to the actor, the operation, and the input. Another call, an expired token, or an unknown one returns `usage`/`badConfirmToken`.
- It is bound to the state the dry run saw. If that state has changed, the call returns `409` `conflict`/`approvalStale`: run the dry run again.
- It works once. Repeating the confirmed call returns the first call's result with `Aronia-Repeated: true`.

A call that requires a token without providing one returns `428` `needs_confirmation`/`confirmTokenRequired`.

Every client needs a confirm token to:

- move a published page outside a changeset
- abandon a changeset
- skip an event handler's failing event
- adopt a restored database
- make content more public (`entries.setVisibility`, or a move that widens visibility)
- return an invitation or recovery link in the response instead of emailing it

Agent clients also need one for every change to published content and every destructive operation, such as `entries.delete`.

Applying a schema plan with destructive steps needs `allowDestructive: true`. Outside development, it also needs a person's approval of that plan (`schema.approve`), with the apply naming its hash (`plan: "sha256:…"`). Without approval it returns `refused`/`approvalRequired`, and with an approval of another plan it returns `conflict`/`approvalStale`. (The `destructiveSteps` reason's hint below still mentions a confirm token; the approval is what the host checks.) Confirmations guard against mistakes; scopes, grants, and approvals are the boundaries.

```sh
curl -X POST "$HOST/api/authoring/v1/entries/$ID/publish?dryRun=true" -H "Authorization: Bearer $TOKEN" -i
curl -X POST "$HOST/api/authoring/v1/entries/$ID/publish" -H "Authorization: Bearer $TOKEN" -H "Aronia-Confirm-Token: $CONFIRM"
```

Where an environment needs a person's approval to publish, publishing an unapproved changeset is `refused`/`approvalRequired`; request a review and have a person approve it. See [Review and publish](aronia:$review-and-publish).

## Problems

Errors are RFC 9457 `application/problem+json`, extended with a stable `code`, a typed `reason`, a `hint`, and, where there is one, a machine-applicable `fix`:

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
  "errors": [],
  "traceId": "00-…"
}
```

- `type` is `urn:aronia:problem:` and the code. `reason`, `detail`, `hint`, and `fix` are always present, `null` when they don't apply.
- `fix` names an operation and its input: run it, often after a dry run, to resolve the problem.
- `errors` lists field-level problems, each with a JSON Pointer (`pointer`), a `code`, and a `message`; publishing's also name the `entry`, and a variant's field its `locale`.
- Some problems include extra fields, such as `fields` with both values of a `fieldConflict`.
- `traceId` matches the host's logs and traces.

The [Query API](aronia:$query-api), the CLI's exit codes, and MCP tool errors use the same codes and reasons. Clients should switch on `code` and `reason`, never on the text.

| Code | Status | Meaning |
|---|---|---|
| `usage` | 400 (405 for a method the path doesn't take) | The request is malformed: input, paths, cursors, uploads. |
| `unauthenticated` | 401 | No token, or one that isn't valid here. |
| `refused` | 403 | The caller isn't allowed to do this: scopes, permissions, or the environment's policy. |
| `not_found` | 404 | The thing named doesn't exist, or the caller can't read it. |
| `conflict` | 409 | Concurrent changes, or state that doesn't allow the call. |
| `validation` | 422 | The content would break a rule when published. |
| `needs_confirmation` | 428 | Run a dry run and confirm with its token. |
| `rate_limited` | 429 | Too many requests; wait for `Retry-After`. |
| `unavailable` | 503 | The host can't serve this now: schema pending, maintenance, the database out of reach. |
| `internal` | 500 | An unexpected error, logged with the trace ID. |

Reasons any operation can return:

- `usage`: `badInput`, `badConfirmToken`
- `unauthenticated`: `missingToken`, `invalidToken`, `tokenExpired`, `tokenRevoked`
- `refused`: `missingScope`, `missingPermission`, `environmentPolicy`
- `conflict`: `idempotencyKeyReused`, `approvalStale`, `concurrentChange`
- `needs_confirmation`: `confirmTokenRequired`
- `unavailable`: `schemaPending`, `maintenance`, `databaseUnavailable`, `lockTableFull`, `entriesBusy`

Writes are refused with `schemaPending` while the content model's schema plan waits to be applied. Each operation lists its other reasons in the catalog, and [Reasons](#reasons) below lists them all.

An unknown path returns `404` `not_found`/`endpoint`, and a path that only supports other methods returns `405` `usage`/`methodNotAllowed`, with an `Allow` header.

## Rate limits

When rate limits are on (`Aronia:RateLimits:Enabled`, on outside `development`), the Authoring API's requests count per fixed window (one minute by default) against the caller: a request with a valid Authoring API token against its actor (the user, or the token) and its client, and any other request against its network (an IPv4 address or an IPv6 /64, and the wider prefix it is in). The defaults are 1,200 requests per actor, 12,000 per client, and 300 per network in a window.

Responses include the active limits using the IETF draft's structured fields:

```http
RateLimit-Policy: "authoring.actor";q=1200;w=60
RateLimit: "authoring.actor";r=1187;t=42
```

Once a limit is exceeded, the API returns `429` `rate_limited`/`tooManyRequests` with `Retry-After` in seconds. [Configuration](aronia:$configuration) lists the settings under `Aronia:RateLimits`, including networks to exempt.

## Operations

Every operation of the built-in catalog, with its method and path under `/api/authoring/v1` and the scope it needs. `GET /operations/{name}` describes its input and result.

### Entries

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `POST /entries` | `entries.create` | `content:write` | Create an entry, with optional first field values in its draft. |
| `GET /entries` | `entries.find` | `content:read` | Find entries, drafts included, by type, site, title text, status, locale, editor, or media type. |
| `GET /entries/search` | `entries.search` | `content:read` | Full-text search over the shared drafts or a changeset. |
| `GET /entries/{entry}` | `entries.get` | `content:read` | Read an entry in a locale: the invariant part and the locale's variant. |
| `PATCH /entries/{entry}` | `entries.update` | `content:write` | Change fields of a draft with a [field patch](#field-patches). |
| `PUT /entries/{entry}/parts/{locale}` | `entries.replacePart` | `content:write` | Replace an entire draft part. |
| `POST /entries/{entry}/locales` | `entries.addLocale` | `content:write` | Add a variant in another locale, empty or copied from one. |
| `POST /entries/{entry}/publish` | `entries.publish` | `content:publish` | Publish an entry's shared drafts: the invariant part and the chosen variants. |
| `POST /entries/{entry}/unpublish` | `entries.unpublish` | `content:publish` | Unpublish an entry, or some of its variants. |
| `POST /entries/{entry}/move` | `entries.move` | `content:publish` | Move a tree page to another parent or among its siblings. |
| `POST /entries/{entry}/delete` | `entries.delete` | `content:delete` | Delete an entry: unpublish every part and mark it deleted. |
| `POST /entries/{entry}/restore` | `entries.restore` | `content:delete` | Restore a deleted entry with its drafts, unpublished. |
| `POST /entries/{entry}/duplicate` | `entries.duplicate` | `content:write` | Copy an entry into a new draft entry. |
| `POST /entries/{entry}/visibility` | `entries.setVisibility` | `content:write` | Set who can read an entry on the Query API. |
| `GET /entries/{entry}/references` | `entries.whereUsed` | `content:read` | List references to an entry, or from it. |
| `GET /entries/{entry}/diff` | `entries.diff` | `content:read` | Compare two states of an entry, field by field. |
| `GET /entries/{entry}/events` | `entries.events` | `content:read` | An entry's events, newest first. |
| `GET /entries/{entry}/versions` | `entries.versions` | `content:read` | List an entry's published versions and checkpoints. |
| `GET /entries/{entry}/versions/{version}` | `entries.getVersion` | `content:read` | Read one version. |
| `POST /entries/{entry}/versions/{version}/restore` | `entries.restoreVersion` | `content:write` | Restore an earlier version into a draft. |
| `GET /singletons/{type}` | `entries.singleton` | `content:read` | Read a site's singleton of a type, or of a type and key. |

### Drafts and components

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `GET /entries/{entry}/drafts` | `drafts.list` | `content:read` | List an entry's drafts in every layer. |
| `POST /entries/{entry}/drafts/discard` | `drafts.discard` | `content:write` | Throw away a draft in a layer, keeping a checkpoint of it. |
| `POST /entries/{entry}/checkpoints` | `drafts.checkpoint` | `content:write` | Save a checkpoint of a draft. |
| `POST /entries/{entry}/conflicts` | `drafts.resolveConflicts` | `content:write` | Resolve conflict markers: keep yours, take theirs, or set a value. |
| `POST /entries/{entry}/leases` | `drafts.lease` | `content:write` | Take or renew the edit lease on a variant, as an open form does. |
| `POST /entries/{entry}/leases/release` | `drafts.releaseLease` | `content:write` | Give up an edit lease. |
| `POST /entries/{entry}/components/{key}/extract` | `components.extract` | `content:write` | Turn an embedded component into a shared one. |
| `POST /entries/{entry}/components/{key}/inline` | `components.inline` | `content:write` | Replace a shared component with an embedded copy. |

### Changesets

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `POST /changesets` | `changesets.create` | `content:write` | Create a named changeset. |
| `GET /changesets` | `changesets.list` | `content:read` | List changesets by state, kind, owner, author, the client an author wrote through (`authorClient=aronia-assistant` for the [admin assistant](aronia:$admin-assistant)'s), or the site they touch (`site`: changesets with a draft, a structural change, or a version of an entry of that site). Each item names the sites its entries belong to in `sites`, empty when it holds only shared entries. |
| `GET /changesets/{changeset}` | `changesets.get` | `content:read` | Read a changeset: its state, version, content hash, entries, and the `sites` they belong to. |
| `PATCH /changesets/{changeset}` | `changesets.update` | `content:write` | Change a changeset's title or description. |
| `GET /changesets/{changeset}/diff` | `changesets.diff` | `content:read` | What publishing the changeset would change. |
| `GET /changesets/{changeset}/compare` | `changesets.compare` | `content:read` | What the admin's compare route reads, for an open or a published changeset, paged as `changesets.diff` is. Per entry: its `kind` (`changed`, `created`, `deleted`, `unpublished`, or `moved`), its parts with their `before`, `after`, and `current` version IDs (an open changeset's draft `revision` instead), `changedAgain` (who published a part again since, and when), `beforeMissing` (the replaced version isn't in this database), and its page (`path`, and `previousPath` after a move). A published changeset's answer names who published it (`publishedBy`) and when. An abandoned changeset is `conflict`/`changesetNotOpen`. |
| `POST /changesets/{changeset}/entries` | `changesets.addEntry` | `content:write` | Fork an entry's parts into the changeset. |
| `POST /changesets/{changeset}/entries/{entry}/remove` | `changesets.removeEntry` | `content:write` | Remove an entry's drafts from the changeset; an entry created in it is removed entirely. |
| `POST /changesets/{changeset}/validate` | `changesets.validate` | `content:read` | Validate the changeset's whole future published state. |
| `POST /changesets/{changeset}/request-review` | `changesets.requestReview` | `content:write` | Ask for a review. |
| `POST /changesets/{changeset}/approve` | `changesets.approve` | `content:publish` | Approve the changeset as it is; only a person in a session on the host's pages. |
| `POST /changesets/{changeset}/reject` | `changesets.reject` | `content:publish` | Send a changeset under review back to open, with a comment. |
| `POST /changesets/{changeset}/publish` | `changesets.publish` | `content:publish` | Publish the changeset atomically. |
| `POST /changesets/{changeset}/schedule` | `changesets.schedule` | `content:publish` | Schedule the changeset to publish at `publishAt`. |
| `POST /changesets/{changeset}/unschedule` | `changesets.unschedule` | `content:publish` | Take a scheduled or failed changeset off the schedule: back to approved if its approval still counts, otherwise to open. |
| `POST /changesets/{changeset}/abandon` | `changesets.abandon` | `content:write` | Abandon a changeset: discard its drafts and remove the entries created in it. |

### Schema, plans, and sites

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `GET /schema` | `schema.get` | `content:read` | Read the schema manifest, and whether this database has applied it. |
| `GET /schema/plan` | `schema.plan` | `content:read` | The steps applying the code's manifest would take. |
| `POST /schema/plan/approve` | `schema.approve` | `schema:apply` | Approve the schema plan as it is; only a person. |
| `POST /schema/apply` | `schema.apply` | `schema:apply` | Apply the schema plan. |
| `POST /plans/apply` | `plans.apply` | `content:write` | Apply a [plan](aronia:$plans) into one changeset, and publish it when the plan says so. |
| `POST /migrations/{migration}/run` | `migrations.run` | `content:write` | Run a registered content migration. |
| `GET /runs` | `runs.list` | `content:read` | List your runs. |
| `GET /runs/{run}` | `runs.get` | `content:read` | Read a run's state, progress, and result. |
| `POST /runs/{run}/cancel` | `runs.cancel` | `content:read` | Ask a run to stop after its current chunk. |
| `GET /sites` | `sites.list` | `content:read` | List the sites the host serves: each one's `id`, `label` (from `[Display]`) and `labels` (its translations), locales and URL strategy, and from this environment's configuration its `origin`, `aliases`, `indexable`, and `preview`, the address it is previewed at with `{token}` where the token goes (null without one; `previews` per locale with a host per locale). |
| `GET /sites/{site}/tree` | `sites.tree` | `content:read` | A site's page tree as the shared drafts or a changeset have it. |
| `POST /preview-tokens` | `preview.createToken` | `content:read` | Create a preview token (`arp_`) for the Query API, with `url`, the site's preview address with the token in it (left out when the site has no preview address). It previews `changesets` (with `shared`), or one of two other forms: `published: true` reads what is published now as a preview, and `versions: { changeset, side }` reads a published changeset's version overlay, `side` being `before` or `after`. The forms exclude each other (`usage`/`badInput`). |

### Uploads

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `POST /uploads` | `uploads.create` | `content:write` | Upload a file as `multipart/form-data`, one part named `file`. |
| `GET /uploads/{sha256}` | `uploads.get` | `content:read` | Read an uploaded blob's metadata by its SHA-256. |
| `GET /uploads/{sha256}/file` | `uploads.file` | `content:read` | An uploaded file, or an image transform within the unsigned policy. |

### Access, tokens, and users

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `GET /access` | `access.mine` | `content:read` | What you can do here: your scopes and permissions. |
| `GET /roles` | `roles.list` | `content:read` | List the built-in and configured roles. |
| `POST /tokens` | `tokens.create` | `content:read` | Create a personal access, service, or read token. |
| `GET /tokens` | `tokens.list` | `content:read` | List your tokens. |
| `POST /tokens/{token}/revoke` | `tokens.revoke` | `content:read` | Revoke a token. |
| `GET /connections` | `connections.list` | `content:read` | List the apps you signed in to (MCP hosts, the CLI). |
| `POST /connections/{connection}/revoke` | `connections.revoke` | `content:read` | Revoke a connection and its tokens. |
| `POST /clients` | `clients.create` | `admin` | Register a service client for client credentials. |
| `GET /clients` | `clients.list` | `admin` | List the registered OAuth clients. |
| `POST /clients/{client}/rotate-secret` | `clients.rotateSecret` | `admin` | Give a service client a new secret. |
| `POST /clients/{client}/delete` | `clients.delete` | `admin` | Remove a registered client. |
| `GET /passkeys` | `passkeys.list` | `content:read` | List your passkeys and other sign-in methods. |
| `POST /passkeys/options` | `passkeys.beginRegistration` | `content:read` | Start registering a passkey; only a person. |
| `POST /passkeys` | `passkeys.register` | `content:read` | Finish registering a passkey. |
| `POST /passkeys/{passkey}/delete` | `passkeys.delete` | `content:read` | Remove one of your passkeys. |
| `PUT /users/me/preferences` | `users.setPreferences` | `content:read` | Set your own preferences, such as your language. |
| `POST /users` | `users.invite` | `admin` | Invite someone by email. |
| `GET /users` | `users.list` | `admin` | List the users. |
| `GET /users/{user}` | `users.get` | `admin` | Read a user. |
| `PUT /users/{user}/roles` | `users.setRoles` | `admin` | Set the roles assigned to a user. |
| `POST /users/{user}/disable` | `users.disable` | `admin` | Disable a user and revoke their tokens. |
| `POST /users/{user}/enable` | `users.enable` | `admin` | Enable a disabled user. |
| `POST /users/{user}/recover` | `users.recover` | `admin` | Make a recovery link for a user who can't sign in. |
| `POST /users/{user}/invitation/revoke` | `users.revokeInvitation` | `admin` | Revoke a pending invitation. |
| `POST /users/{user}/delete` | `users.delete` | `admin` | Delete a user and everything that signs them in. |

### Webhooks, events, handlers, and jobs

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `POST /webhooks` | `webhooks.create` | `admin` | Register a [webhook](aronia:$webhooks). |
| `GET /webhooks` | `webhooks.list` | `admin` | List the webhooks, from the API and from configuration. |
| `GET /webhooks/{webhook}` | `webhooks.get` | `admin` | Read a webhook. |
| `PATCH /webhooks/{webhook}` | `webhooks.update` | `admin` | Change a webhook, or enable it again. |
| `POST /webhooks/{webhook}/delete` | `webhooks.delete` | `admin` | Remove a webhook and its deliveries. |
| `POST /webhooks/{webhook}/test` | `webhooks.test` | `admin` | Send a signed `webhook.test` message now. |
| `GET /webhooks/{webhook}/deliveries` | `webhooks.deliveries` | `admin` | List a webhook's deliveries. |
| `POST /webhooks/deliveries/{delivery}/redeliver` | `webhooks.redeliver` | `admin` | Send a delivery again with the same message ID. |
| `GET /events/types` | `events.types` | `admin` | List every event type. |
| `GET /handlers` | `handlers.list` | `admin` | List the [event handlers](aronia:$event-handlers) with their cursors and lag. |
| `GET /handlers/failures` | `handlers.failures` | `admin` | List the events handlers failed on. |
| `POST /handlers/{handler}/replay` | `handlers.replay` | `admin` | Replay a handler's parked events. |
| `POST /handlers/{handler}/skip` | `handlers.skip` | `admin` | Move a handler past the event it is failing on. |
| `POST /handlers/{handler}/forget` | `handlers.forget` | `admin` | Remove the cursor and parked events of a handler no longer declared. |
| `GET /jobs` | `jobs.list` | `admin` | List the declared jobs. |
| `GET /jobs/{job}` | `jobs.get` | `admin` | Read a job with its recent runs. |
| `POST /jobs/{job}/run` | `jobs.run` | `admin` | Queue a run of a job now. |
| `GET /jobs/runs/{run}` | `jobs.getRun` | `admin` | Read a job run. |
| `GET /graphql/documents` | `graphql.listDocuments` | `admin` | List the trusted [GraphQL](aronia:$graphql) documents. |
| `POST /graphql/documents` | `graphql.registerDocuments` | `admin` | Register trusted GraphQL documents. |

### Sync and the environment

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `GET /sync/changes` | `sync.changes` | `content:read` | This environment's change feed, for [sync](aronia:$sync). |
| `GET /sync/sources` | `sync.sources` | `content:read` | The environments this one has synced from. |
| `POST /sync/pull` | `sync.pull` | `content:publish` | Pull the next page of content from a configured source environment. |
| `POST /sync/push` | `sync.push` | `content:write` | Receive a page of another environment's change feed into a sync changeset. |
| `POST /sync/files` | `sync.fetchFiles` | `content:write` | Fetch the next page of files that still fall through to a sync source and that their asset still uses (`source`, `after`, `limit` 1–100, default 20). Each file's `outcome` is `fetched`, `present` (it was here already), `wouldFetch` (a dry run), `removed` (nothing used it any more by the time it arrived) or `failed` with a `reason` (`missing`, `mismatch`, `refused`, `unreachable`, `unknownSource`); `left` counts the files that still fall through from every source. An unknown `source` is `not_found`/`syncSource`. Call it with `after` set to `next` until `more` is false. On a restored database it answers `unavailable`/`restoredDatabase`. |
| `GET /status` | `system.status` | `content:read` | The host's health, as `aronia doctor` reads it, with the storage's own findings in `storage` (on SQLite: the backups, the size of the file, and the disk it is on). |
| `POST /environment/adopt` | `environment.adopt` | `admin` | Make a database restored from another environment this one's. |
| `POST /system/reset` | `system.reset` | `admin` | Delete all content, keeping the schema, sites, users, and tokens. |

## Reasons

Every reason, by code, as the catalog documents it. Some belong to the Query API or GraphQL only.

### `usage`

| Reason | Meaning | What to do |
|---|---|---|
| `badInput` | The input doesn't match the operation's schema, or a value is out of range. | Check the input against `GET /operations/{name}`; `errors[]` points at each problem. |
| `unknownField` | A field the content type doesn't have. | Use the field keys from the schema (`GET /schema`). |
| `unknownType` | A content type the model doesn't have. | Use a type key from the schema (`GET /schema`). |
| `badRef` | An entry reference in a form the operation doesn't accept here (a version ref for a write, say). | Name the entry by its ID (or id:locale). |
| `missingLocale` | The site serves each locale on its own host, so a path doesn't say its locale. | Send the locale with the path (locale=nb), or resolve the full URL with `GET /resolve?url=`, whose host names the locale. |
| `badPath` | A field path that doesn't address a field, an object's field, or a component by key. | Write paths like heading, seo.title, or sections[k:7Hq2].headline. |
| `notSupported` | The change isn't supported (a schema step that can't apply, an unsupported value). | Follow the hint: often expand/contract with a content migration. |
| `readOnlyField` | The field is retired or computed, so it can't be written. | Omit it from the input; a retired field is read-only until it is pruned. |
| `notFilterable` | A where names a field that isn't a system field or `[Filterable]`, or an operator the field doesn't take. | Filter on the fields the problem lists, or mark the field `[Filterable]` in the model. |
| `fieldHidden` | A `where`, `sort`, or count's `by` names a field whose visibility doesn't admit the reader (it is omitted from their documents). | Filter, sort, and count on fields every reader of the query gets, or read with a token (and visitor groups) the field admits. |
| `notSortable` | A sort names a field that isn't a system field or `[Sortable]`. | Sort on the fields the problem lists, or mark the field `[Sortable]` in the model. |
| `badSelect` | A select doesn't parse, names an unknown field or preset, or nests deeper than allowed. | Write select like heading,author{name},sections{...hero{headline}}; `errors[]` points at the problem. |
| `badCursor` | The cursor is malformed, was tampered with, or belongs to another query. | Send back the next value of the previous page unchanged, with the same query. |
| `badTransform` | An image transform's parameters don't parse, or ask for something the image can't give (a transform of an SVG, say). | Use w, h, fit, fmt, q, dpr, fp, or preset as documented; see `GET /media/policy`. |
| `badUpload` | An upload isn't multipart/form-data with one file part, or its detected type isn't allowed where it is used. | Send the file as the 'file' part; an image asset needs an image, a video asset a video. |
| `uploadTooLarge` | The upload is larger than the size limit for its kind. | Upload a smaller file, or raise `Aronia:Media:MaxUploadBytes` for that kind. |
| `imageTooLarge` | The image's dimensions exceed the pixel limit (read from its header, before decoding). | Scale the image down before uploading it (`Aronia:Media:MaxPixels`). |
| `badDocument` | A GraphQL document doesn't parse, isn't valid against the schema (aronia.graphql), or doesn't say which operation to run. | Check the document against the committed aronia.graphql; `errors[]` includes the locations. |
| `badVariables` | A GraphQL operation's variables don't coerce to their declared types (a missing required one, an unknown input field, a wrong type). | Send variables that match the operation's declarations; the error names the variable and the path inside it. |
| `tooComplex` | A request is over a limit: a GraphQL document's length, tokens, fields, aliases, depth, or root fields, or the cost budget of what it asks for with its variables bound; a where with too many terms; a Query API request body that is too large. | Ask for less (smaller pages, fewer expansions or conditions), or split it (`Aronia:GraphQL`, `Aronia:Query:MaxWhereTerms`, `Aronia:Query:MaxRequestBytes`). |
| `unsafeUrl` | A webhook URL isn't an absolute http(s) URL, or points to a private, loopback, or link-local address outside development. | Use a public https URL, or allow private targets in development (`Aronia:Webhooks:AllowPrivateTargets`). |
| `methodNotAllowed` | The API has the path, but not for the request's method (HTTP 405). | Use a method the Allow header lists. |
| `badConfirmToken` | The confirm token is unknown, expired, or was issued for another actor, operation, or input. | Run the operation with dryRun=true again and confirm with the token it returns. |
| `modelChanged` | An admin assistant turn names another model than the conversation's earlier messages were made with: a conversation keeps its model. | Send the model the conversation started with, or start a new conversation with the other model. |
| `conversationTooLong` | The admin assistant's conversation is longer than `Aronia:Assistant:MaxConversationTokens` allows. | Start a new conversation. |

### `unauthenticated`

| Reason | Meaning | What to do |
|---|---|---|
| `missingToken` | The request has no token. | Send `Authorization: Bearer <token>` (a personal access token, or aronia login). |
| `invalidToken` | The token isn't known here, or is a Query API token. | Check the token; read and preview tokens work only on the Query API. |
| `tokenExpired` | The token has expired. | Create a new token (`tokens.create`) or sign in again. |
| `tokenRevoked` | The token was revoked. | Create a new token, or ask whoever revoked it. |
| `restricted` | The entry is live, but only signed-in readers can read it; the request read as an anonymous visitor. | Sign the visitor in, then read with the site's read token naming their groups (Aronia-Visitor-Groups); visibility says which are needed. |

### `refused`

| Reason | Meaning | What to do |
|---|---|---|
| `missingPermission` | The actor's grants don't include a permission the operation (or a field it writes) needs. | Ask for a role that has it. A refusal is final: don't reach the same result another way. |
| `missingScope` | The token's scopes don't cover the operation. | Use a token with the scope. Don't work around the refusal. |
| `environmentPolicy` | The environment's policy doesn't allow this here (a reset in production, say). | Do it in an environment that allows it, or change the policy. |
| `configuredInCode` | The resource comes from code or configuration, so the API can't change or delete it. | Change it where it is declared (appsettings, `Aronia:Webhooks:Endpoints`). |
| `signatureRequired` | An image transform outside the transform policy needs a valid signature. | Use a preset or the policy's widths, formats, and qualities, or sign the URL on the server. |
| `destructiveNotAllowed` | The change removes data, and this environment doesn't allow that as asked. | Keep the data (retire instead of removing), or apply with allowDestructive and a confirm token. |
| `ownUser` | An administrator can't disable or delete their own user, or take roles.manage away from themselves (nobody could undo it). | Ask another administrator. |
| `lastRoleManager` | The change (new roles, disabling, or deleting) would take roles.manage from the last who can give roles back: nobody else who has signed in holds it through stored roles, and no configuration grant gives it to someone who isn't disabled. | Give a person who has signed in a role that grants roles.manage first, or grant one in configuration (`Aronia:Access:Grants`). |
| `approvalRequired` | This environment's policy needs a person's approval first: of the changeset (bound to its content hash) to publish or schedule it, or of the schema plan (bound to its hash) to apply destructive steps. | Request a review (`changesets.requestReview`) and have a person approve it on the approval page; don't look for another way to publish. |
| `personRequired` | Only the person can do this: approving (and changing passkeys) needs a first-party session on the host's pages, which a token with API scopes alone (personal, OAuth, service, or agent) isn't; an agent can't change its person's preferences. | Open the approval page in a browser (`aronia cs approve opens it`) and approve there; set preferences yourself. |
| `stepUpRequired` | Approving, changing passkeys, running a destructive job, or minting a token or a client secret from a session needs a recent step-up in the session: a passkey with user verification, or the identity provider's multi-factor sign-in. | Confirm it's you on the step-up page (the problem's stepUp link), then try again. |
| `authorCannotApprove` | Four-eyes is on: whoever wrote to the changeset (themselves or through an agent) can't approve it. | Ask a colleague who didn't write to it to approve. |
| `adHocDocumentsOff` | Ad-hoc GraphQL documents are accepted in development; elsewhere only with a read or preview token on a site that enables them (trusted documents come with M9-B2). | Send a read token for a site with `Aronia:GraphQL:Sites:{site}:AdHoc` on, or use the REST endpoints. |
| `introspectionOff` | GraphQL introspection is only enabled in development. | Read the committed `aronia.graphql` next to `aronia.schema.json` (or `GET /api/query/v1/graphql/schema`). |
| `lastSignInMethod` | Removing the passkey would leave you no way to sign in here: no other passkey, no password, and no identity provider. | Add another passkey first; or remove it anyway (allowLastSignInMethod) and sign in again through a recovery link or a new invitation. |
| `serviceClient` | A service client acting with its own access token can't create tokens or clients: they would outlive its secret's rotation and its deletion. | Sign in as a person, or use a service token, for that. |
| `userRequired` | Preferences belong to a stored user: a service token or client, Aronia itself, or an identity without a user (the local developer before it signs in on the host's pages) has none. | Set them as a person signed in to the host (the local developer: sign in on the host's pages once). |
| `draftLeased` | Someone else holds the edit lease on the part (an open form), and this environment makes edit leases blocking (`Aronia:Leases:Blocking`): only the holder writes to it. | Wait until they close it (a lease lapses two minutes after its last renewal), or take it over with `drafts.lease` and takeOver: true. |
| `outsideChangeset` | The admin assistant writes only in its conversation's changeset, and the tool would have written elsewhere or published. | Make the change in the conversation's changeset; a person makes the others, and publishes. |
| `restricted` | The entry is live, but its visibility doesn't admit the reader (the read token's groups, narrowed to the visitor's). | Show the visitor that the page is for others (visibility says who); a read token or visitor groups that include one of them read it. |
| `localIdentityNotAllowed` | The local developer identity is issued only by a development environment, over loopback. | Use a personal access token, or sign in. |
| `sessionRequired` | The admin assistant takes only a token bound to a person's session on the host's own pages (the admin's); a personal access token, an outside client's OAuth token, or a service token can't spend the host's model budget. | Use the assistant in the admin, or bring your own assistant through the MCP server. |

### `not_found`

| Reason | Meaning | What to do |
|---|---|---|
| `entry` | No entry has the ID, or the actor can't read it. | Check the ID; content the actor can't read is not found too. |
| `version` | The entry has no such version. | List the entry's versions, or read the entry without @version. |
| `route` | No route matches the path. | Check the site, the locale prefix, and the path. |
| `site` | No site has the ID. | Use a site ID from the schema. |
| `operation` | No operation has the name. | See `GET /operations` for the catalog. |
| `endpoint` | The Authoring or Query API has no endpoint at the path. | Check the path against the API's OpenAPI document (GET openapi.json under its base path). |
| `changeset` | No changeset has the ID. | List changesets with `changesets.list`. |
| `gone` | The path was published once; what was there isn't live anymore. | Remove links to it, or publish the entry again. |
| `singleton` | The site has no singleton of the type (and key) yet. | Create it with `entries.create`. |
| `run` | No run has the ID, or it belongs to another actor. | Use the run ID the long-running operation returned. |
| `token` | No token has the ID, or it belongs to another actor. | List your tokens with `tokens.list`. |
| `migration` | No content migration with the ID is registered in the host. | Register it with AddContentMigration, or check the ID. |
| `component` | The entry has no component with the key in that field. | Read the entry and use a key it returns. |
| `job` | The host declares no job with the name. | List the jobs with `jobs.list` (`aronia jobs ls`). |
| `jobRun` | There is no job run with the ID (finished runs are kept 30 days). | List a job's runs with `jobs.get`. |
| `webhook` | There is no webhook with the ID. | List the webhooks with `webhooks.list`. |
| `handler` | No event handler of the name is declared here, and none has a cursor. | List the event handlers with `handlers.list` (`aronia handlers ls`). |
| `handlerFailure` | The event handler has no parked event (or failing one) with the ID. | List its parked events with `handlers.failures` (`aronia handlers failures`). |
| `delivery` | There is no webhook delivery with the ID (deliveries are kept 30 days). | List a webhook's deliveries with `webhooks.deliveries`. |
| `blob` | No uploaded file has the SHA-256. | Upload the file first (`POST /uploads`, aronia upload). |
| `asset` | The asset isn't published, has no file, or its file changed since the URL was made. | Read the asset again for its current URL; publish it to serve it. |
| `draft` | The entry has no draft in that layer, so there is nothing to checkpoint. | Change the entry first, or name the changeset that holds its draft. |
| `user` | There is no user with the ID. | List the users with `users.list` (`aronia users ls`). |
| `passkey` | You have no passkey with the ID. | List your passkeys with `passkeys.list` (the account page). |
| `connection` | There is no connection with the ID, or it is another user's. | List your connections with `connections.list` (`aronia connections ls`). |
| `client` | There is no registered OAuth client with the ID. | List the registered clients with `clients.list` (`aronia clients ls`). |
| `syncSource` | No sync source of the name is configured. | Add it under `Aronia:Sync:Sources:{name}` (Url and Token, a read-only token of the source) on this environment's host. |
| `trustedDocument` | No trusted GraphQL document is registered with the ID (the SHA-256 of its text). | Register the front end's documents (aronia graphql register, `graphql.registerDocuments`) before deploying it. |
| `host` | No site served here is configured for the URL's host. | Use the host of a site's origin or one of its aliases (`Aronia:Sites:{site}:Origin`, :Aliases), or resolve by path with /sites/{site}/resolve. |

### `conflict`

| Reason | Meaning | What to do |
|---|---|---|
| `revisionMismatch` | The draft or changeset moved on since the revision or version sent. | Read it again and retry with the current revision (sys.revision, or the ETag). |
| `fieldConflict` | A field the patch changes was changed since the base revision. | `fields[]` has both values: merge them and patch again with the current revision. |
| `routeTaken` | Another live page has the route. | Choose another slug or parent. |
| `noRoomBetween` | No sort key fits between the two neighbors' keys: they are equal, or adjacent (as 'b' and 'b0'). | Move one of the neighbors (it gets a new key), then try again. |
| `entryExists` | An entry with the ID exists already. | Update it instead, or use another key. |
| `entryInAnotherChangeset` | The entry exists only in another changeset that isn't finished, so the plan can't create or update it in its own. | Publish or abandon that changeset (named in 'changeset'; abandoning removes the entries created in it; unschedule a scheduled one first), then apply the plan again; an open one can also take the plan (changeset.id). |
| `concurrentChange` | A concurrent change got there first (or the same idempotency key is still running). | Retry; read the current state first. |
| `variantExists` | The entry already has a variant in the locale. | Update that variant instead. |
| `changesetNotOpen` | The changeset is scheduled, published, failed, or abandoned, so it takes no writes. | Unschedule it, or write into another changeset. |
| `contentChanged` | The changeset's content changed since the content hash sent. | Review the changeset again (`changesets.diff`) and send its new contentHash. |
| `singletonExists` | The site already has the singleton. | Update the existing singleton. |
| `idempotencyKeyReused` | The Idempotency-Key was used for a different request in the last 24 hours. | Use a new key for a new request; reuse a key only to retry the same request. |
| `approvalStale` | What was confirmed or approved has changed since: the confirm token's dry run, or the changeset or plan a person approved (an edit after approval drops it). | Run the dry run again and confirm with its new token; for an approval, request a review again and have it approved as it is now. |
| `runFinished` | The run has finished, so it can't be canceled. | Read the run's result instead. |
| `schemaMismatch` | The sync source runs a different schema than this environment: sync moves content, not schema. | Deploy the same content model to both environments (apply the schema plan on the older one), then sync again. |
| `syncSourceChanged` | The sync source is a different environment or database than the one the stored cursor was read from (it was restored or replaced). | Pull again with reset: true (`aronia sync pull --reset`) to read its change feed from the start; the three-way check still protects this environment's changes. |
| `handlerDeclared` | The event handler is declared by this host, so its cursor and parked events stay. | Remove the handler from the host's code and deploy first; forget it after that. |
| `handlerNotBlocked` | The event handler isn't waiting on a failing event, so there is nothing to skip. | See `handlers.list` for where it is; parked events are replayed with `handlers.replay`. |
| `changesetNotPublished` | The changeset isn't published, so it has no versions a version overlay could read. | Preview an open changeset with `changesets` (and `shared`), or name a published one. |
| `previewOutdated` | The preview token reads a version overlay built for a model that is no longer applied. | Make a new preview token with the same `versions`: it builds the overlay again for the applied model. |
| `userExists` | The address is a user who has signed in already, or a disabled user. | Change their roles with `users.setRoles`, or enable them with `users.enable`; a user who lost their passkey recovers it by email. |
| `turnRunning` | The admin assistant is already answering the person, in this tab or another: one turn runs at a time. | Wait until it ends or stop it, then send again. A turn whose host died stops counting after half a minute. |

### `validation`

| Reason | Meaning | What to do |
|---|---|---|
| `fieldInvalid` | A field value breaks the field's rules. | `errors[]` names the field and the rule. |
| `requiredMissing` | A required field has no value, and publishing needs one. | Set the field, then publish. |
| `notAllowedChild` | The parent doesn't take children of this type. | Choose a parent whose type allows it. |
| `parentNotLive` | The page's parent isn't live in the locale. | Publish the parent first, or in the same changeset. |
| `invariantNotPublished` | A variant can't go live before the entry's invariant part is published. | Publish the invariant part first, or with it. |
| `requiredRefNotLive` | A required reference points to an entry that won't be live. | Publish the referenced entry first, or with it. |
| `referenced` | Published content requires the entry, so it can't be unpublished or deleted. | Remove the references first (`entries.whereUsed` lists them). |
| `liveChildren` | A page with live children can't stop being live in their locale. | Unpublish or move the children first. |
| `draftedChildren` | Pages created in the changeset are drafted under the page being removed from it. | Remove those pages from the changeset first, or move them elsewhere. |
| `notUnique` | Another live entry of the type has the value (`[Unique]`). | Choose another value. |
| `breaksScheduled` | The change would make a scheduled changeset fail when it comes due. | Unschedule that changeset (the fix does), or change it. |
| `entryDeleted` | The entry is deleted, so its drafts can't be published. | Restore it first. |
| `referenceRestricted` | A required reference points to an entry fewer readers can read than the referrer, so some would get null where the type promises a value. | Make the referenced entry at least as visible as the referrer, narrow the referrer, or make the reference optional. |
| `crossSite` | A reference crosses sites in a way the model doesn't allow. | Reference an entry of the same site, or a shared entry. |
| `mountNotLive` | A collection's route needs its mount page, live in the locale. | Publish the settings singleton's page reference first. |
| `mountInUse` | The mount would disappear while routes below it are live. | Move or unpublish the pages below it first. |
| `treeCycle` | The move would make a page its own ancestor. | Move it under a page outside its subtree. |
| `redirectLoop` | The redirect would lead back to itself. | Point it at a page, not a redirect chain back to it. |
| `addressReserved` | The address belongs to the CMS, which shares its hostname with the site (/admin, /api, and the rest), or to the site's front end (`/__aronia`). | Choose another address, or give the CMS its own hostname. |
| `singleton` | Singletons can't be deleted. | Change its fields instead. |

### `needs_confirmation`

| Reason | Meaning | What to do |
|---|---|---|
| `confirmTokenRequired` | The operation needs the confirm token from its dry run here (an agent publishing, say). | Run it with dryRun=true, show the result, then repeat it with the confirmToken. |
| `referencesWillBreak` | The change breaks references. | Review them in the dry run, then confirm with its token. |
| `destructiveSteps` | The schema plan removes data. | Review the steps, then apply with allowDestructive: true (and, outside development, the dry run's confirm token). |

### `unavailable`

| Reason | Meaning | What to do |
|---|---|---|
| `maintenance` | The host is in maintenance. | Retry later. |
| `schemaPending` | The content model's schema hasn't been applied to this database yet. | Run `schema.apply`, or restart the host so it applies the plan. |
| `schemaAhead` | The database runs a newer schema this host can't safely run against. | Deploy the newer model. |
| `queryTimeout` | A Query API read ran longer than the statement timeout (`Aronia:Query:StatementTimeout`). | Narrow the query: a smaller limit, a more selective where, fewer expansions. |
| `emailUnavailable` | Email can't go out here: no sender (`Aronia:Email`), no sign-in pages to link to (AddIdentity), or the send failed. | Configure `Aronia:Email` and `Aronia:Identity:Issuer`, then try again. |
| `embeddingsUnavailable` | The embedding provider vector search uses didn't respond. | Try again, or search with mode=fts; check the provider (`Aronia:Search:Vector`). |
| `syncSourceUnavailable` | The sync source didn't respond, refused the token, or returned something other than its change feed. | Check `Aronia:Sync:Sources:{name}:Url` and Token (a token of the source with content:read), and that the source runs the same Aronia version. |
| `databaseUnavailable` | The database didn't respond: it is restarting, or the connection to it was lost. Nothing was written. | Retry in a moment (Retry-After); the host reconnects automatically. |
| `blobStoreUnavailable` | The blob store didn't accept the file (a folder that isn't writable, a bucket or container out of reach). Nothing was uploaded. | Upload it again later; the host's log says why. |
| `restoredDatabase` | The database belongs to another environment (a restored copy): jobs, webhooks, email, and other outbound work are off here. | Check that nothing in it points at the other environment, then run aronia env adopt (`environment.adopt`) to make it this environment's. |
| `lockTableFull` | The database had no room for another lock, so the operation was rolled back. | Try again when less is running; if it happens again, raise `max_locks_per_transaction` on the Postgres server and restart it. |
| `entriesBusy` | Another operation was writing very many entries at once and held every entry's lock for longer than a write waits. Nothing was changed. | Try again when it is done (`Retry-After`); raising `max_locks_per_transaction` on the Postgres server lets larger operations run beside other writes. |
| `assistantOff` | The admin assistant is off on this host: no model is configured (`Aronia:Assistant:Models`), the database was restored from another environment, or this is a site-only host. | Configure a model, or adopt the database (`aronia env adopt`); `aronia doctor` says why it is off. |

### `rate_limited`

| Reason | Meaning | What to do |
|---|---|---|
| `tooManyStreams` | Too many preview streams are open for the token or on the replica. | Close another preview stream, or wait for one to end. |
| `tooManyEmails` | Too many emails went to the address in the last hour. | Wait an hour, or check the address. |
| `tooManyRequests` | Too many requests from the actor, the client, or the network in the rate limit's window. | Wait for Retry-After (RateLimit says what is left), then send fewer requests. |
| `budgetSpent` | The person has spent their admin assistant budget for the day (`Aronia:Assistant:DailyBudget`, in weighted tokens; a day in UTC). | Wait for the next day (UTC), or ask an administrator to raise the budget. |
