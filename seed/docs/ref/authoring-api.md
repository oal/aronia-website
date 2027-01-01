The Authoring API is the HTTP API used by every tool that changes content, including the admin, the [CLI](aronia:$cli), the stdio [MCP server](aronia:$mcp-tools), and custom scripts. This page covers authentication, request and response formats, endpoints, field patches, idempotency keys, dry runs and confirm tokens, error problems and reasons, paging, and rate limits. For how it compares to the Query API, see [APIs](aronia:$apis).

## Base path and discovery

Every endpoint is mounted under `/api/authoring/v1`. Each endpoint corresponds to an operation in the **operation catalog** defined by the domain core (such as `entries.update` and `changesets.publish`) plus any custom operations declared by the host. HTTP routes and the OpenAPI document are generated from this catalog. The `ops`/`op` commands read the catalog generically, and MCP tools are the `[McpTool]` subset plus hand-written composites. The other CLI commands are hand-written wrappers over catalog operations. Every request runs through the same operation executor and authorization checks.

| Endpoint | Token | Returns |
|---|---|---|
| `GET /api/authoring/v1/openapi.json` | None | The OpenAPI 3.1 document of the host's catalog. |
| `GET /api/authoring/v1/operations` | Any | `{ "items": [ … ], "next": null }`: every operation, described as below. |
| `GET /api/authoring/v1/operations/{name}` | Any | One operation (`not_found`/`operation` for an unknown name). |
| `GET /api/authoring/v1/meta` | Any | Host and caller details: `version`, `environment`, `catalogHash`, `schemaHash`, `schemaApplied`, `schemaPending`, `restored`, `actor` (`kind`, `id`, `name`, `client`, `agent`, `token`), `scopes`, effective `permissions`, and `features`. |
| `POST /api/authoring/v1/auth/local` | None | The local developer's personal access token, in a `development` environment over loopback only (see [Security](aronia:$security)). |

An operation's description contains:

- `name`, `summary`, `scope`, and `permissions`
- `effect` (`read`, `write`, `publish`, `destructive`, or `external`)
- Flags: `idempotent`, `dryRun`, `destructive`, `longRunning`, `noAgents`, `file` (true when the answer is a file, as for `uploads.file`), and `stream` (true when the answer is a live event stream, as for `live.stream`)
- `http`: `method`, `path`, and `successStatus`
- `input` and `result` as JSON Schema
- `examples`
- `reasons` it can return (each with `code`, `reason`, `description`, and `hint`, including common reasons)
- `mcpTool`, when the operation is also an MCP tool

The OpenAPI document includes `x-aronia-effect`, `x-aronia-scope`, `x-aronia-permissions`, `x-aronia-idempotent`, `x-aronia-dry-run`, `x-aronia-destructive`, `x-aronia-long-running`, `x-aronia-no-agents`, and `x-aronia-reasons` (the operation's own reasons) on each operation, and `x-aronia-examples` on operations without a body. Body operations put examples in the request body. `x-aronia-max-input-bytes` appears on body operations whose limit differs from the default, and `x-aronia-module` appears when the operation belongs to a module. It also adds `x-aronia-catalog-hash` in `info` and every reason under the `Problem` schema's `x-aronia-reasons`.

```sh
dotnet aronia ops                                 # the catalog
dotnet aronia ops entries.update                  # one operation's input schema
dotnet aronia op entries.update --input '{…}'     # run any operation
dotnet aronia op uploads.file sha256=… --output hero.jpg   # save an operation's file answer
```

## Authentication

Every endpoint except `openapi.json` and `auth/local` requires a bearer token:

```http
Authorization: Bearer aru_…
```

| Token | Prefix | Source |
|---|---|---|
| Personal access token | `aru_` | `tokens.create`, with scopes (when omitted, a `*` creator gets all scopes except `statistics:collect`, another creator gets their scopes minus `statistics:collect`, and a read token gets no scopes) and an expiration (90 days by default, at most one year). |
| Service token | `ars_` | `tokens.create` with `kind: "service"` and roles, for automation that cannot use OAuth client credentials. Requires `tokens.manage`. |
| OAuth access token | `aro_` | Issued by Aronia's OAuth server via CLI browser or device sign-in, a service client's `arcs_` secret, or an admin session. Session-bound tokens are valid for at most 15 minutes. Tokens issued for the remote MCP server (`/mcp`) are not accepted here, and vice versa. |

The Authoring API rejects Query API read (`arr_`) and preview (`arp_`) tokens with `unauthenticated`/`invalidToken`. In a `development` environment, it also accepts `Aronia:Authoring:DevelopmentToken` from loopback addresses to sign in as the local developer. When using that token, `Aronia-Client` names the client and `Aronia-Agent: true` marks it as an agent. See [Security](aronia:$security) for sign-in flows.

What a token can do is the intersection of the user's grants and the token's scopes. Each operation requires one scope, listed in the [catalog](#operations) below, and the permissions listed in its description ([Permissions and scopes](aronia:$permissions) maps permissions to scopes):

| Scope | Covers |
|---|---|
| `content:read` | Reading content, and the caller's own tokens, connections, passkeys, and preferences. |
| `content:write` | Writing drafts, changesets, uploads, and plans. Without `content:read`, results leave out field values and titles. |
| `content:publish` | Publishing, unpublishing, moving, scheduling, and approving or rejecting changesets. |
| `content:delete` | Deleting and restoring entries. |
| `schema:apply` | Applying and approving the schema plan. |
| `admin` | Users, clients, webhooks, jobs, event handlers, trusted GraphQL documents, and the environment. |
| `statistics:collect` | Sending counts to `POST /statistics/collect` (no other operations). Only a service token that explicitly names this scope can use it; neither `admin` nor `*` includes it. |

A missing scope returns `refused`/`missingScope`, and a missing permission returns `refused`/`missingPermission`. Refusals are final: the problem payload states this, and agents are instructed not to bypass them by another path.

## Requests

Each endpoint has a method and a path from the catalog. Operation inputs are bound from three sources:

| Source | How inputs bind |
|---|---|
| Path | Route parameters (`{entry}`, `{changeset}`) bind to the matching input property. Entries can be identified by ID, `id:locale`, or a page's published path or URL with escaped slashes (`/entries/%2Fabout`). |
| Query string | Other input properties bind from `name=value`. Arrays accept comma-separated values or repeated parameters, and `null` is the literal `null`. `GET` endpoints read their whole input this way. |
| Body | JSON object with `Content-Type: application/json` (`{}` for an empty body). Only `POST /uploads` accepts `multipart/form-data`. |
| Body size | At most 30 MB for `plans.apply`, `plans.check`, and `sync.push` (configurable), 16 MiB for `entries.create`, `entries.update`, `entries.replacePart`, `entries.addLocale`, `drafts.resolveConflicts`, and `graphql.registerDocuments`, and 1 MiB for every other operation. The catalog gives each operation's own limits on lists and texts too. A larger input fails with `usage`/`tooComplex`. |

If a property appears in both the path and body, its values must match; a query string property cannot duplicate one in the path or body. Mismatches, duplicates, or unknown properties fail with `usage`/`badInput`. Unknown properties are also refused inside nested objects (such as grants, list operations, and plan steps); the error names the unknown property and lists the valid ones. `dryRun` and `confirmToken` in the query string are read by the API itself and are never bound to the operation's input.

:::callout{tone=note title="sync.push accepts a page payload from a newer host"}
The only exception to refusing unknown properties inside nested objects is the page payload received by `sync.push`, which may come from a host on a newer version.
:::

```http
PATCH /api/authoring/v1/entries/0195f3a2-5b1c-7d2e-8f3a-4b5c6d7e8f90?dryRun=true
Authorization: Bearer aru_…
Content-Type: application/json
If-Match: "7"

{ "locale": "en", "set": { "heading": "Hello, world" } }
```

### Responses

A successful request returns the operation's success status (`200`, or `201` with a `Location` header when creating a resource) and a JSON body. Responses include `X-Content-Type-Options: nosniff`, `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'`, and `Referrer-Policy: no-referrer`. Catalog operations, `GET /meta`, and `POST /auth/local` also send `Cache-Control: no-store`. `GET /operations`, `GET /operations/{name}`, and `GET /openapi.json` do not. The exception is `uploads.file`, which sends the file's private cache header and a `sandbox` policy.

An operation with `file: true` in the catalog answers with the file itself in its own media type, not JSON. `dotnet aronia op` saves it with `--output <path>` or streams it to redirected standard output; the catalog's `result` schema describes only what non-file surfaces receive.

| Header | When |
|---|---|
| `ETag` | An entry (`"7"`, its `sys.revision`) or a changeset (`"3"`, its row version). |
| `Location` | A `201`, naming the new resource; or a `202`, naming the run. |
| `Aronia-Dry-Run: true` | The call was a dry run. |
| `Aronia-Confirm-Token`, `Aronia-Confirm-Token-Expires` | A dry run issued a [confirm token](#dry-runs-and-confirm-tokens). |
| `Aronia-Idempotent-Replay: true` | The result was replayed for an [idempotency key](#idempotency-keys). |
| `Aronia-Repeated: true` | The confirm token was already used; this is the first call's result. |
| `RateLimit-Policy`, `RateLimit` | The [rate limits](#rate-limits) that applied. |

Read values round-trip: reference stubs, resolved links, and shared components returned by a read can be sent back unchanged, and a write that changes nothing creates no new version.

### Write targets

An entry write goes either to the **shared draft** or to a [changeset](aronia:$changesets). Pass `changeset` to fork the entry's parts into a specific changeset on first write, or `target: "shared"` for the shared draft, but not both. When neither is given, a person writes to the shared draft and an agent writes to its own per-client changeset. The result's `target` field reports where it went.

A part the changeset hasn't written shows its published values, even when the shared draft has other values. A part that was taken down shows the version it was last published as, and a part that was never published shows its defaults at revision `0`.

Every write into a changeset, including the first, is compared with what the changeset shows:

- A write equal to that returns `unchanged: true` and saves nothing.
- Any other value is a change, so it is saved and goes live with the changeset. This includes writing a value that the shared draft already has.

The first change to an unpublished part also copies the part's other fields from the shared draft. A list operation or a nested path, such as `sections[k:7Hq2].headline`, starts from the shared draft's value of that field, so it can address items that only the shared draft has.

#### Revision tracking

The shared draft and each changeset track their own revisions of an entry. Read `sys.revision` from the same target you plan to write to: call `GET /entries/{entry}` with that `changeset`, or without a `changeset` for the shared draft.

A patch whose `baseRevision` was written in another view is refused with `conflict`/`revisionMismatch`, even if the number is no newer than the view's own or both views show the same values (for example, right after a direct publish). Two kinds of revision are exempt: a revision created by a publish (which every view may show), and a revision older than `Aronia:Retention:DraftEvents` (90 days), whose view is no longer known.

When `baseRevision` is refused, the error names the changeset or shared draft to read and includes the matching `entries.get` input in `fix`. If an agent has no open per-client changeset yet, `fix` points to `changesets.create` instead: create one changeset for the task (or reuse one you already created), read the entry there, and pass that `changeset` on every subsequent write.

A [plan](aronia:$plans) follows the same rule. If it names no changeset, sets `publish: false`, and repeats only what the shared drafts already have, its steps report `unchanged` and no changeset is left behind.

A plan large enough to run as a [run](#long-running-operations) deletes the changeset it created itself and emits `changeset.abandoned` only when that changeset is still open, at version 1, with no drafts, changes, live edit leases, saved versions (such as a discarded draft), or other unfinished runs naming it. Any other changeset stays, and the result names it unless it is empty and was published or abandoned meanwhile.

### Long-running operations

`plans.apply` and `migrations.run` are long-running. A plan with more steps than `Aronia:Plans:DryRunStepLimit` (500 by default) runs as a **run**. The call returns `202 Accepted` with `Location: /api/authoring/v1/runs/{id}`. A worker applies the steps in transactional chunks of `Aronia:Plans:ChunkSize` (100), so an interrupted run resumes from its last checkpoint. Use `plans.check` to check a plan before applying it without a transaction or run, up to `Aronia:Plans:CheckStepLimit` (50,000 steps by default) and a work budget of 1,000,000 JSON nodes plus 20 times the plan's own nodes for walked and copied values.

Poll `GET /runs/{run}` for its state (`queued`, `running`, `succeeded`, `failed`, `cancelled`), progress, and result. Stop it with `POST /runs/{run}/cancel`. `jobs.run` also returns `202`; poll `jobs.getRun`.

A stored result omits any changeset the caller cannot see, and a stored problem about one keeps only its code, reason, title, and cause without the changeset's ID, title, owner, or time. A run's visibility follows its own changeset (`changeset` in its input, or the one its result names): when unseen, any stored problem keeps only code, reason, title, and cause, and the stored result keeps counts, booleans, codes, and step outcomes without the changeset or its entries' IDs, keys, types, or titles.

### Paging

Paged list endpoints return `{ "items": [ … ], "next": … }`, where `next` is `null` on the last page, except the statistics list endpoints (`statistics.pages`, `statistics.searches`, `statistics.missing`), whose results carry a `cursor` field instead of `next`. To fetch the next page, pass `next` back unchanged with the same query parameters as `cursor`, or as `after` for `changesets.list`, `clients.list`, `connections.list`, `graphql.listDocuments`, and `users.list`. `changesets.diff` pages its entries the same way.

With `awaitingMyReview`, a page may hold fewer than `limit` items, or none: one call looks at no more than 200 changesets. Keep following `next` until it is `null`; an empty page with a `next` is not the end.

`tokens.list` and `runs.list` are unpaged: they accept `limit` (default 50, max 500) and `all` (`all=true` lists everyone's, with `tokens.manage` for `tokens.list` and `audit.read` for `runs.list`) and always return `next: null`. Other list endpoints return no `next`.

`limit` sets the page size up to the maximum in the operation's schema (`100` for `entries.find`, for example). A cursor that was altered or belongs to another query returns `usage`/`badCursor`. `entries.find` cursors from before a title sort key version return `badInput`.

## Field patches

`PATCH /entries/{entry}` (`entries.update`) updates fields of an entry's draft:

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

| Property | Behavior |
|---|---|
| `set` | Sets values by path: a top-level field (`heading`), a plain object's field (`seo.title`), a component or plain-object list item by key (`sections[k:7Hq2]`, `links[k:l1]`), or nested fields inside that item (`sections[k:faq].items[k:q1].answer`). Paths reported by a write result or diff can be sent back. |
| `unset` | Restores the listed paths to their default values. |
| `ops` | Applies list item operations in order after `set`: `insert` (appends to the end if `after` and `before` are omitted), `move`, and `remove` by key. A list counts as one field for merging and conflict detection. |
| `locale` | Names the target locale for localized fields (defaults to the site's default locale). Invariant fields in the same patch still write to the invariant part. Writing to a locale the entry does not yet have creates that variant. See [Localization](aronia:$localization). |
| `baseRevision` | Revision last read by the caller [from the write target](#write-targets) (also accepted via `If-Match: "7"`). If the draft moved on since, the patch still applies unless a field it touches also changed, in which case it returns `409` `conflict`/`fieldConflict` with both values in `fields`. |
| `restoreTexts` | For a matched-list undo: each other language changed mapped to the version holding its texts, or `null` when none was lost. Only items or objects the undo brings back take values from that version, by key and type; other nodes keep their current values. A dry run's IDs are placeholders. |
| `undoneRevision` | For a matched-list undo: the entry revision of the write being undone. Used with `restoreTexts` so a language added after that write still gets the items back, and a language changed since still warns `textsKept`, even when `baseRevision` is newer. |

For a matched list, the `undo` of a write names each changed language's version in `restoreTexts` and the undone write's revision in `undoneRevision`. Sending it back puts the items, their order, shared values, and every language's texts back in one write and one revision. Only items or objects the undo brings back take values from the named version, and a refusal names the language it is about.

A version of another language of the same entry is `badInput`. A version that is gone, not the entry's, not visible, or unreadable brings the items back without text and warns `textsNotRestored`. Later changes in other languages stay and warn `textsKept`; a language added since the undone write gets the items too. The same undo applies to `components.extract` and `components.inline`.

A renamed field's earlier key names the field when it is an entry type's own top-level field, and the value is saved under its current key. Fields inside objects and components need their current key.

In `set`, rich-text fields accept a document, `{ "$markdown": "…" }`, or `{ "$html": "…" }`, references accept an entry ID, and lists are replaced in full.

:::callout{tone=warning title="replacePart resets omitted fields to defaults"}
`PUT /entries/{entry}/parts/{locale}` (`entries.replacePart`) replaces an entire part (`invariant` or a locale). Omitted fields reset to their defaults.
:::

If a field requires a permission the caller lacks and currently holds a non-default value, omitting it fails with `missingPermission`; send the field back as read. Omitted fields inside a nested object follow the rules in [Permissions](aronia:$permissions). The request must send the exact current revision [from the write target](#write-targets) or fail with `conflict`/`revisionMismatch`. Changeset operations that take `version` read `If-Match` as the changeset's row version. Approving or publishing a changeset takes the reviewed `contentHash` and returns `conflict`/`contentChanged` if the changeset's content changed since review.

## Idempotency keys

Any write accepts an `Idempotency-Key` header of 1 to 255 printable characters, typically a UUID per request. For 24 hours, retries from the same actor with the same key and input return the stored result with `Aronia-Idempotent-Replay: true` without running the operation again.

:::callout{tone=warning title="A replay does not return a secret shown once"}
A secret that is shown once (a new token, preview token or its link, service client or webhook) isn't stored: the replayed result has `null` in its place. If you lost the first answer, revoke or delete what it made and create another; for a service client, you can rotate its secret instead.
:::

The same key with another operation or input returns `409` `conflict`/`idempotencyKeyReused`. For operations that aren't external, a second request with the same key while the first is still running runs the operation itself. It does not wait. When one of the two commits first, the other returns that call's result as a replay if a stored result is available. If no stored result is available, it returns `conflict`/`concurrentChange`. Reads and dry runs ignore the key and claim nothing.

If the input names an entry by path or URL, the key is compared with the input as you sent it. A retry returns the stored result even when the first call took the path away, or another page has taken it since. Naming the entry by its id in one call and by its path in the next counts as two different requests, and the second returns `idempotencyKeyReused`.

An external operation (such as `webhooks.test`) claims its key before it acts. If the call also has a confirm token, it claims both in the same transaction, or neither. The same key never acts again once claimed.

For an external operation, a second request with the same key while the first is still running, or one whose first call failed or died after claiming the key, returns `409` `conflict`/`concurrentChange` without acting. The answer says the operation may already have acted outside Aronia: check there (at a webhook's receiver, for example) before retrying with a new key.

A call refused before the claim (authorization, validation, bad input, an invalid or spent confirm token, or a missing required token) claims nothing. After the claim, `409` `conflict`/`approvalStale` and a missing target (such as an unknown webhook or delivery) spend the key too, as does a failure, cancellation, or crash; use a new key.

Include an idempotency key when retrying writes, because a `503` `unavailable`/`databaseUnavailable` response (with `Retry-After`) means the connection may have dropped after the write committed.

## Dry runs and confirm tokens

Every write accepts `?dryRun=true` (or `?dryRun`, or the `Aronia-Dry-Run: true` header). A dry run executes the real operation inside a database transaction and rolls it back, returning the exact result without persisting changes. Any value other than `true`, `1`, `false`, or `0` is refused instead of executed.

When an operation changes published content, is destructive or external, or requires confirmation, a dry run returns a **confirm token** in `Aronia-Confirm-Token` along with its expiration in `Aronia-Confirm-Token-Expires` (valid for 10 minutes). Publishing operations recorded in a changeset do not change published content immediately, so they do not issue a token. Repeat the request with the token in `Aronia-Confirm-Token` (or `?confirmToken=`) to execute the previewed change:

- The token is bound to the actor, the operation, and the input. Another call, an expired token, or an unknown token returns `usage`/`badConfirmToken`.
- It is bound to the state the dry run saw. If that state has changed, the call returns `409` `conflict`/`approvalStale` and requires a new dry run.
- It works once. Repeating the confirmed call returns the first call's result with `Aronia-Repeated: true`, and so does a second call with the token made while the first was still running. If the call named an entry by path or URL, repeating it as you sent it works even when the first call took the path away, or another page has taken it since.

### External operations

An operation with effect `external` (such as testing or redelivering a webhook) claims the confirm token and checks the dry run's state before its preparation or handler runs. If it also has an `Idempotency-Key`, both are claimed in that same transaction (both, or neither). If the state changed, it returns `409` `conflict`/`approvalStale` without acting and spends the key too.

A preparer sends outside the operation's transaction; a handler that sends holds its transaction while it sends. An external operation whose sending isn't in a preparer is never rerun once its handler is entered: a failure after it may have sent returns a typed problem saying so. One with a preparer may rerun its handler, because the preparer ran once.

A call that fails after the claim leaves the token spent, and the same token never acts again. While another call holds the claim without a stored result, this one returns `409` `conflict`/`concurrentChange` without acting. The answer says the operation may already have acted outside Aronia; check there (for a webhook, at its receiver) before confirming again with a new dry run. When a call fails after it may have sent, its answer says the message was sent or may have been.

### When confirm tokens are required

A call that requires a confirm token without providing one returns `428` `needs_confirmation`/`confirmTokenRequired`.

Every client needs a confirm token to:

- move a published page outside a changeset
- abandon a changeset
- skip an event handler's failing event
- adopt a restored database on a non-production host
- make content more public (`entries.setVisibility`, or a move that widens visibility)
- return an invitation or recovery link in the response instead of emailing it
- `system.reset` in a test environment

On a production host, `environment.adopt` only re-stamps the database. It needs no confirm token there.

Agent clients also need one for every change to published content and every destructive operation, such as `entries.delete`, and for every operation that acts outside Aronia, such as `webhooks.test` and `webhooks.redeliver`.

Applying a schema plan with destructive steps requires `allowDestructive: true`. Outside `development`, it also requires a person's approval of that plan (`schema.approve`), with the apply call passing its hash (`plan: "sha256:…"`). Without approval it returns `refused`/`approvalRequired`, and with an approval for another plan it returns `conflict`/`approvalStale`. Confirm tokens prevent accidental actions, while scopes, grants, and approvals enforce authorization boundaries.

:::callout{tone=note title="Destructive schema apply checks approval, not the hint's confirm token"}
While the `destructiveSteps` reason's hint below still mentions a confirm token, the host checks for this approval instead.
:::

```sh
curl -X POST "$HOST/api/authoring/v1/entries/$ID/publish?dryRun=true" -H "Authorization: Bearer $TOKEN" -i
curl -X POST "$HOST/api/authoring/v1/entries/$ID/publish" -H "Authorization: Bearer $TOKEN" -H "Aronia-Confirm-Token: $CONFIRM"
```

Where an environment requires a person's approval to publish, publishing an unapproved changeset returns `refused`/`approvalRequired`. Request a review and have a person approve it; see [Review and publish](aronia:$review-and-publish).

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

- `usage`: `badInput`, `tooComplex`, `badConfirmToken`
- `unauthenticated`: `missingToken`, `invalidToken`, `tokenExpired`, `tokenRevoked`
- `refused`: `missingScope`, `missingPermission`, `providerSignInRequired`, `environmentPolicy`, `agentNotAllowed`
- `conflict`: `idempotencyKeyReused`, `approvalStale`, `concurrentChange`
- `needs_confirmation`: `confirmTokenRequired`
- `unavailable`: `schemaPending`, `maintenance`, `databaseUnavailable`, `lockTableFull`, `entriesBusy`, `changesetBusy`, `writeBusy`

Writes are refused with `schemaPending` while the content model's schema plan waits to be applied. Each operation lists its other reasons in the catalog, and [Reasons](#reasons) below lists them all.

An unknown path returns `404` `not_found`/`endpoint`, and a path that only supports other methods returns `405` `usage`/`methodNotAllowed`, with an `Allow` header.

## Rate limits

When rate limits are enabled (`Aronia:RateLimits:Enabled`, on by default outside `development`), requests are counted per fixed window, which defaults to one minute. Requests with a valid Authoring API token count against their actor (user or token), and also against their client when the token names one. All other requests count against their network (an IPv4 address or IPv6 `/64`) and its wider prefix. The defaults are 1,200 requests per actor, 12,000 per client, and 300 per network per window.

Responses include the active limits using the IETF draft's structured fields:

```http
RateLimit-Policy: "authoring.actor";q=1200;w=60
RateLimit: "authoring.actor";r=1187;t=42
```

Once a limit is exceeded, the API returns `429` `rate_limited`/`tooManyRequests` with `Retry-After` in seconds. [Configuration](aronia:$configuration) lists the settings under `Aronia:RateLimits`, including networks to exempt.

## Operations

Every operation in the built-in catalog is listed below with its HTTP method and path under `/api/authoring/v1` and required scope. Call `GET /operations/{name}` for its input and result schemas.

### Entries

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `POST /entries` | `entries.create` | `content:write` | Create an entry, with optional initial field values in its draft. For a keyed singleton, the key field's rules are checked on create (`validation`/`fieldInvalid` on `/fields/{key}`) rather than waiting for publish. |
| `GET /entries` | `entries.find` | `content:read` | Find entries, drafts included, by type, site, words in the title or searchable text (`q`), status, locale, editor, or media type, right under a page (`parent`) or anywhere under up to 50 pages (`within`), with `publishUntilFailed=true|false` to filter by a failed takedown at an end time. |
| `GET /entries/search` | `entries.search` | `content:read` | Full-text search over the shared drafts or a changeset. Entries with the words in their title come first, marked `inTitle`. |
| `GET /entries/{entry}` | `entries.get` | `content:read` | Read an entry in a locale: the invariant part and the locale's variant, with references (and conflict markers' values) as stubs; write results' `draft.conflicts` carry the same stubs. A checkpoint of a changeset the caller doesn't see answers as an unknown version. |
| `POST /entries/get-many` | `entries.getMany` | `content:read` | Read up to 100 entries by id, each in every locale it has, from the shared draft. Each is like `entries.get`, but references name only the target's id and type, and leases, conflicts, and rights are left out. Unreadable ids are left out; those the answer had no room for are in `rest`. |
| `PATCH /entries/{entry}` | `entries.update` | `content:write` | Change fields of a draft with a [field patch](#field-patches). |
| `PUT /entries/{entry}/parts/{locale}` | `entries.replacePart` | `content:write` | Replace an entire draft part. |
| `POST /entries/{entry}/locales` | `entries.addLocale` | `content:write` | Add a variant in another locale, empty or copied from one. A copy leaves out fields the caller can't set, with a `fieldNotCopied` warning. |
| `POST /entries/approvers` | `entries.approvers` | `content:write` | Who could approve these entries' unpublished edits: up to three `names`, the `count` of people besides you, and whether `you` can. `null` when there is nothing to approve. |
| `POST /entries/{entry}/validate` | `entries.validate` | `content:read` | Validate what publishing the entry's shared drafts would put on the site, without publishing. `locales` and `invariant` choose the first entry's parts, as in `entries.publish`; `with` names up to 100 more entries to judge together, each with all its pending parts. It doesn't say who may publish. |
| `POST /entries/{entry}/publish` | `entries.publish` | `content:publish` | Publish an entry's shared drafts: the invariant part and every variant with unpublished changes, unless narrowed. `locales` picks variants (`[]`: the invariant part alone), `invariant: false` leaves out the invariant draft. `with` adds other entries in the same transaction. `publishUntil` sets an end time on the chosen `locales` or on `publishUntilLocales` (`[]`: the whole entry). |
| `POST /entries/{entry}/publish-until` | `entries.setPublishUntil` | `content:publish` | Set when an entry, or chosen locales, stops being published, or cancel it with `publishUntil: null`. Recorded in a changeset as a `publishUntil` change, or applied now through publishing. |
| `POST /entries/{entry}/unpublish` | `entries.unpublish` | `content:publish` | Unpublish an entry, or some of its variants. |
| `POST /entries/{entry}/move` | `entries.move` | `content:publish` | Move a tree page to another parent or among its siblings. |
| `POST /entries/{entry}/delete` | `entries.delete` | `content:delete` | Delete an entry: unpublish every part and mark it deleted. |
| `POST /entries/{entry}/restore` | `entries.restore` | `content:delete` | Restore a deleted entry with its drafts, unpublished. |
| `POST /entries/{entry}/duplicate` | `entries.duplicate` | `content:write` | Copy an entry into a new draft entry. |
| `POST /entries/{entry}/visibility` | `entries.setVisibility` | `content:write` | Set who can read an entry on the Query API. |
| `GET /entries/{entry}/references` | `entries.whereUsed` | `content:read` | List references to an entry, or from it. |
| `GET /entries/{entry}/diff` | `entries.diff` | `content:read` | Compare two states of an entry, field by field. |
| `GET /entries/{entry}/events` | `entries.events` | `content:read` | An entry's events, newest first. Events of changesets the caller doesn't see are left out. |
| `GET /entries/{entry}/versions` | `entries.versions` | `content:read` | List an entry's published versions and checkpoints. `together` returns one item for each save or publish. Checkpoints of changesets the caller doesn't see are left out. |
| `GET /entries/{entry}/versions/{version}` | `entries.getVersion` | `content:read` | Read one version. A checkpoint of a changeset the caller doesn't see answers as an unknown version. |
| `POST /entries/{entry}/versions/{version}/restore` | `entries.restoreVersion` | `content:write` | Restore an earlier version into a draft. `with` names a second version to restore in the same write. A checkpoint of a changeset the caller doesn't see answers as an unknown version. |
| `GET /singletons/{type}` | `entries.singleton` | `content:read` | Read a site's singleton of a type, or of a type and key. |

### Drafts and components

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `GET /entries/{entry}/drafts` | `drafts.list` | `content:read` | List an entry's drafts in every layer, and the changes unfinished changesets record about it without a draft (`changes`). Each change has `changeset`, `locale` (`null` for the whole entry) and `kind`: `move`, `unpublish`, `delete`, `restore`, `visibility` or `publishUntil`. |
| `POST /entries/{entry}/drafts/discard` | `drafts.discard` | `content:write` | Throw away a draft in a layer, keeping a checkpoint of it. |
| `POST /entries/{entry}/checkpoints` | `drafts.checkpoint` | `content:write` | Save a checkpoint of a draft. With `set`, the copy has those values and the draft stays as it is. |
| `POST /entries/{entry}/conflicts` | `drafts.resolveConflicts` | `content:write` | Resolve conflict markers: keep yours, take theirs, or set a value. |
| `POST /entries/{entry}/leases` | `drafts.lease` | `content:write` | Take or renew the caller's edit lease on a variant and its invariant part, or on one top-level `field` ([field claim](aronia:$admin-together#field-claims)), in a layer: `changeset`, `target: "shared"`, or the default. The same person's tabs and sessions share it. |
| `POST /entries/{entry}/leases/release` | `drafts.releaseLease` | `content:write` | Give up the caller's edit lease or `field` claim. Returns `entry`, `locale`, `changeset`, `field`, and `released`; `released` is `false` when someone else holds it or the caller's own lease has already lapsed. |
| `POST /entries/{entry}/components/{key}/extract` | `components.extract` | `content:write` | Turn an embedded component into a shared one. |
| `POST /entries/{entry}/components/{key}/inline` | `components.inline` | `content:write` | Replace a shared component with an embedded copy. |

### Presence and live stream

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `GET /live` | `live.stream` | `content:read` | The admin's live feed, as server-sent events when the request accepts `text/event-stream` (otherwise the JSON result `{ "since": … }`). `since` or `Last-Event-ID` resumes from a cursor; without it the stream starts now. Events are `ready`, `change`, `presence`, `claim`, `reset`, and `expired`. The CLI refuses it with `usage`/`notSupported`. |
| `GET /presence` | `presence.list` | `content:read` | Who has an entry open in an editing form, and which agents wrote to it in the last minute, where the caller may read (`entry`, `changeset`). At most 500 `items`, with `more`. Each item has `entry`, `locale`, `changeset`, `actor`, `agent`, `name`, `since`, and `expiresAt`. |
| `POST /entries/{entry}/presence` | `presence.report` | `content:write` | Report that the caller has an entry open in an editing form (`locale`, `changeset`, or `target: "shared"`). Returns `entry`, `locale`, `changeset`, `expiresAt`, and `reportAfter` in seconds. Agents are refused (`refused`/`agentNotAllowed`). |
| `POST /entries/{entry}/presence/leave` | `presence.leave` | `content:write` | Remove the caller's presence in a layer (`locale`, `changeset`, or `target: "shared"`). Returns `entry`, `locale`, `changeset`, and `left`. Agents are refused. |

#### Live stream events

| Event | `id` | `data` | Meaning |
|---|---|---|---|
| `ready` | The stream's starting cursor | `{ "changed": false }` | The stream is open. With `since` or `Last-Event-ID`, `changed` is `true` when the log moved since that cursor. |
| `change` | The event cursor | `{ "id", "type", "entry", "locale", "fields", "actor", "changeset", "at" }` | Something changed. `id` is the event's id and `fields` names the changed top-level fields. A hint carries no content. |
| `presence` | — | `{ "entry", "locale", "changeset", "field": null }` | Someone's presence started or ended. |
| `claim` | — | `{ "entry", "locale", "changeset", "field": "title" or null }` | A field claim or whole-part lease started or ended. `field` is `null` for a whole part. |
| `reset` | — | `{}` | The cursor was invalid or ahead of the log, or the stream fell more than 500 events behind. Read everything again. |
| `expired` | — | `{ "reason": "…" }` | The actor no longer passes the check. The stream ends. |

- The stream sends `retry: 3000`, an `id` on `ready` and each `change`, and a `: keep-alive` comment after 15 seconds with nothing else to send. It checks the actor again every 30 seconds and ends with `expired` when the token or permissions stop.
- Hints are filtered by readable sites and changesets. Entry, changeset, draft, presence, and claim hints need content access; other hints need the `admin` scope and `audit.read`. Entry and changeset hints follow the same rules as `entries.events`.
- Presence reports every 15 seconds and lapses 45 seconds after the last report; an agent's successful write shows it for 60 seconds, for up to the first 50 entries an operation writes. Presence writes no events. The operations refuse with `refused`/`liveOff` when `Aronia:Live:Enabled` is `false`.
- At most `Aronia:Live:StreamsPerToken` (4) live streams may be open per token and `Aronia:Live:Streams` (200) per replica; past that the host returns `rate_limited`/`tooManyStreams`.
- A cursor (`since` or `Last-Event-ID`) is at most 100 characters. A change hint lists at most 100 changed field names. A reader whose queue fills (256 messages) gets `reset` instead of the backlog, and reads everything again.

#### Edit leases and field claims

- Edit leases and field claims are live while unexpired and in a layer that can be written (the shared draft, or a changeset that is open, in review, or approved). A write that meets someone else's lease returns a `leasedBy` warning naming the holder, or is refused with `refused`/`draftLeased` when `Aronia:Leases:Blocking` is `true`, dry runs included.
- A write is warned about a claim only when it changes that field. `entries.replacePart` and a component list move meet every claim on the part.
- `drafts.lease` with `field` takes a claim, without it the whole part. An agent's lease defaults to the layer its writes go to, and `drafts.releaseLease` never creates a changeset. `takeOver: true` takes all conflicting leases over and writes `draft.leaseTakenOver` for each holder taken over from. `drafts.lease` returns `held: false` instead of failing when someone else holds a conflicting lease. `drafts.releaseLease` releases only the caller's own live lease or claim.
- The result of `drafts.lease` has `entry`, `locale`, `changeset`, `field`, `held`, `lease`, `others`, `takenOver` (true when the caller was taken over from), and `renewAfter` in seconds. The result of `drafts.releaseLease` has `entry`, `locale`, `changeset`, `field`, and `released` (`false` when someone else holds it or the caller's own lease has already lapsed).
- A `lease` in the lease answer (and each item in `others`) has `locale`, `layer`, `field` (`null` for a whole part), `actor`, `name`, `since`, and `expiresAt`.

### Changesets

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `POST /changesets` | `changesets.create` | `content:write` | Create a named changeset. |
| `GET /changesets` | `changesets.list` | `content:read` | List changesets by state, kind, owner, author, `authorClient` (`aronia-assistant` for the assistant), `awaitingMyReview` (at most 200 looked at per call; see [Paging](#paging)), or `site` (matching drafts, structural changes, or entry versions). Each item has affected `sites` (`[]` for shared entries only). Site-limited grants omit changesets in unreadable sites before paging. |
| `GET /changesets/{changeset}` | `changesets.get` | `content:read` | Read a changeset's state, version, content hash, `mayRename` (boolean for an actor with any limited grant while open for writes; `null` otherwise), entries, and `sites`. `review.approvers` says who can approve while it is open or in review, to someone who may ask for a review. Returns `not_found`/`changeset` if all entries belong to unreadable sites. |
| `PATCH /changesets/{changeset}` | `changesets.update` | `content:write` | Edit a changeset's title or description. Requires the owner or `content:write` in one of its sites. A visible changeset the caller cannot rename returns `refused`/`missingPermission`. |
| `GET /changesets/{changeset}/diff` | `changesets.diff` | `content:read` | What publishing the changeset would change. After a review, `since` in the answer names it, and each entry's `since` says what changed in it after that. |
| `GET /changesets/{changeset}/compare` | `changesets.compare` | `content:read` | Compare data for an open or published changeset, paged like `changesets.diff`. Returns each entry's `kind`, parts, `changedAgain`, `beforeMissing`, and page path; published changesets also return `publishedBy` and publish timestamp. Abandoned changesets return `conflict`/`changesetNotOpen`. |
| `POST /changesets/{changeset}/entries` | `changesets.addEntry` | `content:write` | Fork an entry's parts into the changeset. `move` takes them out of the shared draft. |
| `POST /changesets/{changeset}/entries/{entry}/remove` | `changesets.removeEntry` | `content:write` | Remove an entry's drafts from the changeset; an entry created in it is removed entirely. `move` puts the drafts in the shared draft instead of discarding them. |
| `POST /changesets/{changeset}/validate` | `changesets.validate` | `content:read` | Validate the changeset's projected published state in phases (entries, routes, scheduled changesets). Returns `valid`, `problem` (the first problem), `problems` (up to 100 `{ entry, problem }` items), `problemCount`, and `contentHash`. |
| `POST /changesets/{changeset}/request-review` | `changesets.requestReview` | `content:write` | Ask for a review. |
| `POST /changesets/{changeset}/approve` | `changesets.approve` | `content:publish` | Approve the changeset as it is. Requires a human session on the host's pages with read access to every site the changeset touches. |
| `POST /changesets/{changeset}/reject` | `changesets.reject` | `content:publish` | Send a changeset under review back to open, with a comment. `contentHash` is the content you reviewed. |
| `POST /changesets/{changeset}/publish` | `changesets.publish` | `content:publish` | Publish the changeset atomically. |
| `POST /changesets/{changeset}/schedule` | `changesets.schedule` | `content:publish` | Schedule the changeset to publish at `publishAt`. |
| `POST /changesets/{changeset}/update-scheduled` | `changesets.updateScheduled` | `content:publish` | Take newer shared drafts into a scheduled changeset and schedule it for the same time. Needs `content.write` too. Where approval is required, it moves to `in_review` and keeps the time as `wantedPublishAt`. |
| `POST /changesets/{changeset}/unschedule` | `changesets.unschedule` | `content:publish` | Take a scheduled or failed changeset off the schedule: back to approved if its approval still counts, otherwise to open. |
| `POST /changesets/{changeset}/abandon` | `changesets.abandon` | `content:write` | Abandon a changeset: discard its drafts and remove the entries created in it. |

In `changesets.compare`, each entry includes `kind` (`changed`, `created`, `deleted`, `unpublished`, or `moved`), parts (`before`, `after`, and `current` version IDs, or draft `revision` when open), `changedAgain` (who republished a part since, and when), `beforeMissing` (replaced version is not in this database), and page (`path`, plus `previousPath` after a move).

`changesets.validate` returns every problem from the first failing validation phase instead of stopping at the first error. Each item in `problems` pairs the problem with its `entry` (or `null`); the list is capped at 100 items, while `problemCount` holds the total.

Within an entry, all field problems are returned together, and route problems are collected across all pages and redirects. A path that can't be planned at all and the moves check after the route checks still stop that phase at the first, and the scheduled-changeset phase reports the first scheduled changeset the change would break, as publishing does. Personal data is withheld from every problem.

Dry runs that publish or schedule, `entries.validate`, and `changesets.validate` also warn with `pictureWithoutText` when a part going live shows a new picture that is not marked `decorative`, has no `alt` in that locale, and has no text of its own beside it, such as `heroAlt` for `hero`. The warning has the `entry`, the `path` of the reference, the `locales`, and the picture as `target`. It never refuses anything, and a real publish doesn't repeat it.

`changesets.publish` (including dry runs) still fails on the first problem. For multi-entry changesets, the error hint points to `changesets.validate`. In the CLI, `dotnet aronia cs validate` prints one line per problem with the entry's ID and type, plus the total count when truncated at 100.

### Schema, plans, and sites

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `GET /schema` | `schema.get` | `content:read` | Read the schema manifest, and whether this database has applied it. |
| `GET /schema/plan` | `schema.plan` | `content:read` | The steps applying the code's manifest would take. A site's removal names the scheduled changesets the caller sees, counts the unseen ones without naming them, and leaves unseen changesets out of `removal.changesets`. |
| `POST /schema/plan/approve` | `schema.approve` | `schema:apply` | Approve the schema plan as it is; only a person. |
| `POST /schema/apply` | `schema.apply` | `schema:apply` | Apply the schema plan. |
| `POST /plans/apply` | `plans.apply` | `content:write` | Apply a [plan](aronia:$plans) into one changeset and publish if requested. Each step has `index`, `action`, `entry`, `outcome`, and when known `type`, `key` and `title`. Non-publishing plans warn on incomplete entries; unnamed entries in a target changeset warn `unnamedEntries`; conflicting `$asset` values for one file warn `assetValueConflict` (last wins). An unreadable `changeset.id` returns `not_found`/`changeset`. |
| `POST /plans/check` | `plans.check` | `content:read` | Check a [plan](aronia:$plans) without applying it. With `empty: true`, check it as if there were no entries (what `aronia reset` does before deleting anything). Writes nothing, takes no locks, emits no events, and returns `valid`, `problems`, `warnings`, `notChecked`, `unresolvedKeys`, and `unresolvedKeyCount`. |
| `POST /migrations/{migration}/run` | `migrations.run` | `content:write` | Run a registered content migration. When already applied, `alreadyApplied` names its changeset only if the caller can see it. |
| `GET /runs` | `runs.list` | `content:read` | List the caller's runs. Stored results and problems follow changeset visibility: an unseen changeset omits changeset and entry details and reduces problems to code, reason, title, and cause. |
| `GET /runs/{run}` | `runs.get` | `content:read` | Read a run's state, progress, and result, with the same changeset visibility limits as `runs.list`. |
| `POST /runs/{run}/cancel` | `runs.cancel` | `content:read` | Ask one of your runs to stop after its current chunk, with the same changeset visibility limits as `runs.list`. |
| `GET /sites` | `sites.list` | `content:read` | List sites served by the host that the caller's grants reach (`limited: true` when some are left out), including labels, locales, URL strategy, origins, aliases, and preview templates. |
| `GET /sites/{site}/tree` | `sites.tree` | `content:read` | A site's page tree as the shared drafts or a changeset have it. |
| `GET /redirects` | `redirects.list` | `content:read` | List a site's redirects: those people made, and those that moved pages left. |
| `GET /redirects/check` | `redirects.check` | `content:read` | Check where an address leads on the published site, one redirect at a time. |
| `POST /preview-tokens` | `preview.createToken` | `content:read` | Create a preview token (`arp_`) for the Query API, returning `url` (omitted if the site has no preview address). Accepts `changesets` (optionally with `shared`), `published: true`, or `versions: { changeset, side }`. |

`plans.check` returns up to 100 `problems` with `step`, `path`, `code`, `reason`, `message`, and `publishOnly` (with `problemCount` as the total), `warnings` and `warningCount` for publishing-only findings when `publish: false` and advisory warnings that never make the plan invalid (such as `assetValueConflict`, with `publishOnly: false` and its code in `code` and `reason`), `notChecked`, and up to 100 `unresolvedKeys` (with `unresolvedKeyCount` as the total) for keys no step defines. It has no transaction or low dry-run limit, supporting up to `Aronia:Plans:CheckStepLimit` (50,000 steps by default) and a work budget of 1,000,000 JSON nodes plus 20 times the plan's own nodes.

With `empty: true`, stored content is ignored: stored entries, changesets, changes and drafts are not read, every key and id must come from the plan itself, and `notChecked` is shorter (it still lists routes and tree placement, uniqueness between the plan's own entries, permissions, approvals, blobs and runs).

Each item from `sites.list` includes `id`, `label` (from `[Display]`), `labels` (translations), locales, `defaultLocale`, URL strategy, and environment settings (`origin`, `aliases`, `indexable`, `origins`, `localeAliases`, and `preview` with `{token}`, or `null` without one). `previews` lists every locale that has a preview template, repeating the site's single template on non-`HostPerLocale` sites.

In `preview.createToken`, `changesets`, `published: true` (currently published content), and `versions: { changeset, side }` (a published changeset's version overlay, with `side` set to `before` or `after`) are mutually exclusive (`usage`/`badInput` if combined). Optional `language` (`en` or `nb`) selects the language of the preview's field hints; without it, the creator's stored language applies, else the model's own.

### Uploads

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `POST /uploads` | `uploads.create` | `content:write` | Upload a file as `multipart/form-data`, one part named `file`. |
| `GET /uploads/{sha256}` | `uploads.get` | `content:read` | Read an uploaded blob's metadata by its SHA-256. |
| `GET /uploads/{sha256}/file` | `uploads.file` | `content:read` | An uploaded file, or an image transform within the unsigned policy. |
| `GET /uploads/{sha256}/link` | `uploads.link` | `content:read` | A short-lived signed address for one uploaded file, usable without a bearer token. Returns `{ url, expiresAt }`. |

`uploads.link` needs the `content:read` scope and the `content.read` permission. Its `url` is `/api/authoring/v1/uploads/{sha256}/content?access=…`, usable without a bearer token with `GET` and `HEAD`, including `Range` (`206`, `416`, `If-Range`), until the end of the hour after it was made (at most two hours). The signature is checked before the blob row is read: missing, altered or expired access is `403` `refused`/`signatureRequired`, and an unknown blob is `404` `not_found`/`blob`. Transform parameters are ignored. The content endpoint is rate-limited under the Query policy. Signing out does not end an address already given.

### Access, tokens, and users

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `GET /access` | `access.mine` | `content:read` | Return the caller's scopes and effective permissions. Each type's `create` says where the caller may make one: `anywhere`, or `under` the listed pages. `changeset` answers for that changeset's view. |
| `GET /roles` | `roles.list` | `content:read` | List the built-in and configured roles. |
| `POST /tokens` | `tokens.create` | `content:read` | Create a personal access, service, or read token. |
| `GET /tokens` | `tokens.list` | `content:read` | List the caller's tokens. |
| `POST /tokens/{token}/revoke` | `tokens.revoke` | `content:read` | Revoke a token. |
| `GET /connections` | `connections.list` | `content:read` | List the user's connected apps (MCP hosts, the CLI). |
| `POST /connections/{connection}/revoke` | `connections.revoke` | `content:read` | Revoke a connection and its tokens. |
| `POST /clients` | `clients.create` | `admin` | Register a service client for client credentials. |
| `GET /clients` | `clients.list` | `admin` | List the registered OAuth clients. |
| `POST /clients/{client}/rotate-secret` | `clients.rotateSecret` | `admin` | Give a service client a new secret. |
| `POST /clients/{client}/delete` | `clients.delete` | `admin` | Remove a registered client. |
| `GET /passkeys` | `passkeys.list` | `content:read` | List the user's passkeys and other sign-in methods. |
| `POST /passkeys/options` | `passkeys.beginRegistration` | `content:read` | Start registering a passkey; only a person. |
| `POST /passkeys` | `passkeys.register` | `content:read` | Finish registering a passkey. |
| `POST /passkeys/{passkey}/delete` | `passkeys.delete` | `content:read` | Remove one of the user's passkeys. |
| `PUT /users/me/preferences` | `users.setPreferences` | `content:read` | Set the user's preferences, such as language. |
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
| `GET /events` | `events.list` | `admin` | The event log, newest first, paged. Filter by `type` (exact name, `prefix.*`, or `*`), `actor` (id or `me`), `client`, `entry`, `changeset`, or `since` a time. Needs `audit.read`. A site-limited reader gets unseen changesets and entries of other sites left out before paging. |
| `GET /events/types` | `events.types` | `admin` | List every event type. Needs only the `admin` scope: names, labels and retention classes are documentation. |
| `GET /handlers` | `handlers.list` | `admin` | List the [event handlers](aronia:$event-handlers) with their events, kinds, filters, cursors, and lag. |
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
| `GET /sync/sources` | `sync.sources` | `content:read` | The environments this one has synced from. A pending changeset the caller doesn't see is left out. |
| `POST /sync/pull` | `sync.pull` | `content:publish` | Pull the next page of content from a configured source environment. A waiting unseen changeset returns `conflict`/`syncChangesetWaiting` without contacting the source or writing; an ended one is settled as bookkeeping and the pull continues. |
| `POST /sync/push` | `sync.push` | `content:write` | Receive a page of another environment's change feed into a sync changeset. A waiting unseen changeset returns `conflict`/`syncChangesetWaiting` on a page or finish with nothing written; an ended one is settled as bookkeeping and the push continues. |
| `POST /sync/files` | `sync.fetchFiles` | `content:write` | Fetch the next page of files that still fall through to a sync source and are still used by their asset (`source`, `after`, `limit` 1 to 100, default 20). |
| `GET /system/has-entries` | `system.hasEntries` | `content:write` | Whether the database has any entry, whatever the caller's rights: deleted entries, drafts, entries created in a changeset and entries of other sites included. `dotnet aronia dev` and `dotnet aronia seed --if-empty` read it. |
| `GET /status` | `system.status` | `content:read` | Returns the host's health, as `aronia doctor` reads it. Includes storage findings in `storage` (on SQLite: backups, file size, and disk space) and, in `redirects`, up to 50 published manual redirects of sites the actor may read whose `from` path contains a query or fragment, with `redirectsTruncated` when there are more. |
| `POST /environment/adopt` | `environment.adopt` | `admin` | Make a database restored from another environment this one's. |
| `POST /system/reset` | `system.reset` | `admin` | Delete all content, keeping the schema, sites, users, and tokens. |

In `sync.fetchFiles`, each file's `outcome` is `fetched`, `present` (already here), `wouldFetch` (dry run), `removed` (nothing used it anymore by the time it arrived), or `failed` with a `reason` (`missing`, `mismatch`, `refused`, `unreachable`, `unknownSource`). `left` counts files that still fall through from every source. Call it with `after` set to `next` until `more` is `false`. An unknown `source` returns `not_found`/`syncSource`, and a restored database on a non-production host returns `unavailable`/`restoredDatabase`. A production host still fetches files from a restored database.

### Statistics

Available when [`Aronia.Statistics`](aronia:$add-statistics) is registered; otherwise these endpoints return `404`. Each requires `statistics.read` and `content.read`, and is tagged `x-aronia-module: "statistics"` in the OpenAPI document.

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `GET /statistics/findings` | `statistics.findings` | `content:read` | Actionable findings from the last 28 days, highest priority first (`limit` 1 to 20). `limited` is `true` when the caller's grant excludes site-wide findings. |
| `POST /statistics/findings/dismiss` | `statistics.dismiss` | `content:write` | Dismiss a finding for the site until its count doubles or 90 days pass. Pass `undo: true` to restore it. |
| `GET /statistics/site` | `statistics.site` | `content:read` | Daily views, entrances, and AI bot fetches for a site, plus `collecting` status showing active collectors and their last activity. |
| `GET /statistics/entries/{entry}` | `statistics.entry` | `content:read` | Views, publishes, bot fetches, and referring searches for one entry. Historical counts remain after unpublishing or soft-deleting. |
| `GET /statistics/pages` | `statistics.pages` | `content:read` | Published pages sorted by `views` or `fetches` (`sort`), optionally filtered by `filter`: `rising`, `falling`, `changedSinceAiSearch`, `neverFetchedByAiSearch`, `notUpdated`, or `readLess` (views down by 20% or more and AI fetches down by at most 5% against the prior period; not available with `days: 90`). |
| `GET /statistics/searches` | `statistics.searches` | `content:read` | Site search terms with result counts, clicks, and clicked entries. `filter`: `withoutResults` or `fewClicks`. |
| `GET /statistics/missing` | `statistics.missing` | `content:read` | 404 URLs requested by `people` or `bots` (`by`). URLs that now resolve are omitted unless `includeResolved` is `true`. |
| `GET /statistics/referrers` | `statistics.referrers` | `content:read` | Entrances grouped by source category and referring hostname. |
| `GET /statistics/bots` | `statistics.bots` | `content:read` | Bot fetches grouped by purpose and reported bot name. |

All endpoints except `statistics.findings` and `statistics.dismiss` accept `days`: `7`, `28` (default), or `90`, including today in UTC. Omit `site` on single-site hosts. `change` expresses the daily average change against the prior period as a fraction (`0.12` = +12%), or `null` when no full prior period exists.

`POST /statistics/collect` accepts count batches from front-end servers. It is not a catalog operation and is omitted from the OpenAPI document; the front-end adapters call it automatically.

### Forms

Available when [`Aronia.Forms`](aronia:$add-a-form) is registered; otherwise these endpoints return `404`. Agents can run `forms.list` only. The other operations require `forms.readSubmissions`.

| Method and path | Operation | Scope | Purpose |
|---|---|---|---|
| `GET /forms` | `forms.list` | `content:read` | The forms with their number of submissions, unhandled submissions, and spam. `access` says what the caller can open of each: `none`, `locales`, or `whole`. A deleted form is listed while it has submissions. |
| `GET /forms/{form}/submissions` | `forms.listSubmissions` | `forms:read` | A form's submissions, newest first, each with a summary of its first answers. Filter with `spam` and `handled`. `limit` is 1 to 100 (default 20). |
| `GET /forms/{form}/submissions/{submission}` | `forms.getSubmission` | `forms:read` | One submission with every answer and the labels as they were. |
| `GET /forms/{form}/submissions/export` | `forms.exportSubmissions` | `forms:read` | The submissions as a CSV file. Filter with `spam`. |
| `POST /forms/{form}/submissions/handled` | `forms.setHandled` | `forms:read` | Mark up to 1,000 submissions as handled, or take it back with `handled: false`. |
| `POST /forms/{form}/submissions/spam` | `forms.setSpam` | `forms:read` | Move up to 1,000 submissions into spam, or out of it with `spam: false`. |
| `POST /forms/{form}/submissions/delete` | `forms.deleteSubmissions` | `forms:read` | Delete up to 1,000 submissions for good. A dry run returns a confirm token, which the admin and the CLI send. |
| `GET /forms/{form}/recipients` | `forms.getRecipients` | `forms:read` | The email addresses that get the form's submissions. |
| `PUT /forms/{form}/recipients` | `forms.setRecipients` | `forms:read` | Replace the addresses (at most 50). With `expected`, the list you read, the call returns `conflict` if someone has changed it since. |

A caller limited to some languages cannot export a form's submissions or read and change its recipients.

`POST /forms/submit` accepts a visitor's submission from a site's server, with a service token that has the scope `forms:submit`. It is not a catalog operation; `Aronia.Forms.Razor` calls it from a site-only host.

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
| `badCursor` | The cursor is malformed, was tampered with, belongs to another query, or comes from before a language-sort key version. | Send back the next value of the previous page unchanged, with the same query; reload the first page after a key version change. |
| `badTransform` | An image transform's parameters don't parse, or ask for something the image can't give (a transform of an SVG, say). | Use w, h, fit, fmt, q, dpr, fp, or preset as documented; see `GET /media/policy`. |
| `badUpload` | The upload is not `multipart/form-data` with one file part, its detected type is not allowed in that field, or an image cannot be decoded. | Send the file as the `file` part. An image asset requires an image, and a video asset requires a video. `detail` includes the decoder error without temporary staging paths. |
| `uploadTooLarge` | The upload is larger than the size limit for its kind. | Upload a smaller file, or raise `Aronia:Media:MaxUploadBytes` for that kind. |
| `imageTooLarge` | The image's dimensions exceed the pixel limit (read from its header, before decoding). | Scale the image down before uploading it (`Aronia:Media:MaxPixels`). |
| `badDocument` | A GraphQL document doesn't parse, isn't valid against the schema (aronia.graphql), or doesn't say which operation to run. | Check the document against the committed aronia.graphql; `errors[]` includes the locations. |
| `badVariables` | A GraphQL operation's variables don't coerce to their declared types (a missing required one, an unknown input field, a wrong type). | Send variables that match the operation's declarations; the error names the variable and the path inside it. |
| `tooComplex` | A request exceeds a limit: GraphQL document length, tokens, fields, aliases, depth, or root fields; cost budget of a read, batch, or GraphQL operation; too many `where` terms; oversized request body; expanded references and shared components exceeding the size limit; or a plan whose steps precede too many needed parents. | Ask for less (smaller pages, fewer expansions or conditions), or split it (`Aronia:GraphQL`, `Aronia:Query:CostBudget`, `Aronia:Query:MaxWhereTerms`, `Aronia:Query:MaxRequestBytes`, `Aronia:Query:MaxExpandedSize`). |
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
| `personRequired` | Only a person can do this: approving (and changing passkeys) requires a first-party session on the host's pages rather than an API token (personal, OAuth, service, or agent); an agent cannot change its user's preferences. | Open the approval page in a browser (`aronia cs approve` opens it) and approve there; set preferences directly. |
| `providerSignInRequired` | The permission comes from a role mapped from an identity provider's groups, and the person's last sign-in through the provider is older than `Aronia:Identity:MappedRolesMaxAge`. `provider` names it. | Sign in through the provider again on the host's sign-in page; the same connection or token works again immediately. |
| `syncPushNotAccepted` | The target environment does not list the sender in `Aronia:Sync:PushFrom`. | Add the sender's name to `Aronia:Sync:PushFrom` on the target and restart it. |
| `stepUpRequired` | Approving, changing passkeys, inviting, recovering, enabling or deleting a person, changing roles, running a destructive job, or minting a token or client secret from a session requires a recent step-up in the session: a passkey with user verification, or the identity provider's multi-factor sign-in. | Confirm it is you on the step-up page (the problem's `stepUp` link), then try again. |
| `authorCannotApprove` | Four-eyes is on: whoever wrote to the changeset (themselves or through an agent) can't approve it. | Ask a colleague who didn't write to it to approve. |
| `adHocDocumentsOff` | Ad-hoc GraphQL documents are accepted in development; elsewhere only with a read or preview token on a site that enables them (trusted documents come with M9-B2). | Send a read token for a site with `Aronia:GraphQL:Sites:{site}:AdHoc` on, or use the REST endpoints. |
| `introspectionOff` | GraphQL introspection is only enabled in development. | Read the committed `aronia.graphql` next to `aronia.schema.json` (or `GET /api/query/v1/graphql/schema`). |
| `lastSignInMethod` | Removing the passkey would leave the user with no way to sign in: no other passkey, no password, and no identity provider. | Add another passkey first, or remove it anyway (`allowLastSignInMethod`) and sign in again through a recovery link: by email where the host sends email, from an administrator, or with the host's `recovery-link` command. |
| `serviceClient` | A service client acting with its own access token can't create tokens or clients: they would outlive its secret's rotation and its deletion. | Sign in as a person, or use a service token, for that. |
| `userRequired` | Preferences belong to a stored user: a service token or client, Aronia itself, or an identity without a user (the local developer before it signs in on the host's pages) has none. | Set them as a person signed in to the host (the local developer: sign in on the host's pages once). |
| `draftLeased` | Someone else holds the edit lease on the part or a field claim on a field the write changes, and this environment makes edit leases blocking (`Aronia:Leases:Blocking`): only the holder writes to it. | Wait until they finish (a lease or claim lapses two minutes after its last renewal), or take it over with `drafts.lease` (with `field` for a field claim) and takeOver: true. |
| `liveOff` | Presence and the live stream are turned off on this host (`Aronia:Live:Enabled`). | Turn them on in the host's configuration; field claims keep working without them. |
| `outsideChangeset` | The admin assistant writes only in its conversation's changeset, and the tool would have written elsewhere or published. | Make the change in the conversation's changeset; a person makes the others, and publishes. |
| `restricted` | The entry is live, but its visibility doesn't admit the reader (the read token's groups, narrowed to the visitor's). | Show the visitor that the page is for others (visibility says who); a read token or visitor groups that include one of them read it. |
| `localIdentityNotAllowed` | The local developer identity is issued only by a development environment, over loopback. | Use a personal access token, or sign in. |
| `sessionRequired` | The admin assistant takes only a token bound to a person's session on the host's own pages (the admin's); a personal access token, an outside client's OAuth token, or a service token can't spend the host's model budget. | Use the assistant in the admin, or bring your own assistant through the MCP server. |
| `agentNotAllowed` | Only people and the site's own code may run the operation; an agent token or the admin assistant is refused. | Run it as a person, or through the site's own code. |

### `not_found`

| Reason | Meaning | What to do |
|---|---|---|
| `entry` | No entry has the ID, or the actor can't read it. | Check the ID; content the actor can't read is not found too. |
| `version` | The entry has no such version. | List the entry's versions, or read the entry without @version. |
| `route` | No route matches the path. | Check the site, the locale prefix, and the path. |
| `site` | No site has the ID. | Use a site ID from the schema. |
| `operation` | No operation has the name. | See `GET /operations` for the catalog. |
| `endpoint` | The Authoring or Query API has no endpoint at the path. | Check the path against the API's OpenAPI document (GET openapi.json under its base path). |
| `changeset` | No changeset has the ID, or the caller's grant doesn't read any of its sites. | List changesets with `changesets.list`. |
| `gone` | The path was published once; what was there isn't live anymore. | Remove links to it, or publish the entry again. |
| `singleton` | The site has no singleton of the type (and key) yet. | Create it with `entries.create`. |
| `run` | No run has the ID, or it belongs to another actor. | Use the run ID the long-running operation returned. |
| `token` | No token has the ID, or it belongs to another actor. | List tokens with `tokens.list`. |
| `migration` | No content migration with the ID is registered in the host. | Register it with AddContentMigration, or check the ID. |
| `component` | The entry has no component with the key in that field. | Read the entry and use a key it returns. |
| `job` | The host declares no job with the name. | List the jobs with `jobs.list` (`aronia jobs ls`). |
| `jobRun` | There is no job run with the ID (finished runs are kept 30 days). | List a job's runs with `jobs.get`. |
| `webhook` | There is no webhook with the ID. | List the webhooks with `webhooks.list`. |
| `handler` | No event handler of the name is declared here, and none has a cursor. | List the event handlers with `handlers.list` (`aronia handlers ls`). |
| `handlerFailure` | The event handler has no parked event (or failing one) with the ID. | List its parked events with `handlers.failures` (`aronia handlers failures`). |
| `finding` | No active finding with that ID exists for the site. | List current findings with `statistics.findings`; findings clear automatically once resolved. |
| `delivery` | There is no webhook delivery with the ID (deliveries are kept 30 days). | List a webhook's deliveries with `webhooks.deliveries`. |
| `blob` | No uploaded file has the SHA-256. | Upload the file first (`POST /uploads`, aronia upload). |
| `asset` | The asset isn't published, has no file, or its file changed since the URL was made. | Read the asset again for its current URL; publish it to serve it. |
| `draft` | The entry has no draft in that layer, so there is nothing to checkpoint. | Change the entry first, or name the changeset that holds its draft. |
| `user` | There is no user with the ID. | List the users with `users.list` (`aronia users ls`). |
| `passkey` | The user has no passkey with that ID. | List passkeys with `passkeys.list` (the account page). |
| `connection` | There is no connection with the ID, or it belongs to another user. | List connections with `connections.list` (`aronia connections ls`). |
| `client` | There is no registered OAuth client with the ID. | List the registered clients with `clients.list` (`aronia clients ls`). |
| `syncSource` | No sync source of the name is configured. | Add it under `Aronia:Sync:Sources:{name}` (Url and Token, a read-only token of the source) on this environment's host. |
| `trustedDocument` | No trusted GraphQL document is registered with the ID (the SHA-256 of its text). | Register the front end's documents (aronia graphql register, `graphql.registerDocuments`) before deploying it. |
| `host` | No site served here is configured for the URL's host. | Use the host of a site's origin or one of its aliases (`Aronia:Sites:{site}:Origin`, :Aliases), or resolve by path with /sites/{site}/resolve. |

### `conflict`

| Reason | Meaning | What to do |
|---|---|---|
| `revisionMismatch` | The draft or changeset moved on since the revision or version sent, or the revision was read in another view. | Read the entry again from the write target (the same changeset, or without a changeset for the shared draft) and retry with that revision (`sys.revision` or the ETag). |
| `fieldConflict` | A field the patch changes was changed since the base revision. | `fields[]` has both values: merge them and patch again with the revision read from the write target (the same changeset, or the shared draft). |
| `routeTaken` | Another live page has the route. | Choose another slug or parent. |
| `noRoomBetween` | No sort key fits between the two neighbors' keys: they are equal, or adjacent (as 'b' and 'b0'). | Move one of the neighbors (it gets a new key), then try again. |
| `entryExists` | An entry with the ID exists already. | Update it instead, or use another key. |
| `entryInAnotherChangeset` | The entry exists only in another changeset that isn't finished, so the plan can't create or update it in its own. | Publish or abandon that changeset (named in 'changeset'; abandoning removes the entries created in it; unschedule a scheduled one first), then apply the plan again; an open one can also take the plan (changeset.id). |
| `concurrentChange` | A concurrent change got there first, the same idempotency key or confirm token is still claimed, or an external operation failed after it may have acted outside Aronia. | Retry; read the current state first. If an external operation may already have acted outside Aronia, check there (for a webhook, at its receiver) before confirming again with a new dry run or retrying with a new key. |
| `variantExists` | The entry already has a variant in the locale. | Update that variant instead. |
| `changesetNotOpen` | The changeset is scheduled, published, failed, or abandoned, so it takes no writes. For a write, the problem's `changeset` extension carries its ID. | Unschedule it, or write into another changeset. |
| `contentChanged` | The changeset's content changed since the content hash sent. | Review the changeset again (`changesets.diff`) and send its new contentHash. |
| `singletonExists` | The site already has the singleton. | Update the existing singleton. |
| `idempotencyKeyReused` | The Idempotency-Key was used for a different request in the last 24 hours. | Use a new key for a new request; reuse a key only to retry the same request. |
| `approvalStale` | What was confirmed or approved has changed since: the confirm token's dry run, or the changeset or plan a person approved (an edit after approval drops it). | Run the dry run again and confirm with its new token; for an approval, request a review again and have it approved as it is now. |
| `runFinished` | The run has finished, so it can't be canceled. | Read the run's result instead. |
| `schemaMismatch` | The sync source runs a different schema than this environment: sync moves content, not schema. | Deploy the same content model to both environments (apply the schema plan on the older one), then sync again. |
| `syncSourceChanged` | The sync source is a different environment or database than the one the stored cursor was read from (it was restored or replaced). | Pull again with reset: true (`aronia sync pull --reset`) to read its change feed from the start; the three-way check still protects this environment's changes. |
| `handlerDeclared` | The event handler is declared by this host, so its cursor and parked events stay. | Remove the handler from the host's code and deploy first; forget it after that. |
| `handlerNotBlocked` | The event handler isn't waiting on a failing event, so there is nothing to skip. | See `handlers.list` for where it is; parked events are replayed with `handlers.replay`. |
| `changesetNotPublished` | The changeset isn't published, so it has no versions for a version overlay. | Preview an open changeset with `changesets` (and `shared`), or name a published one. |
| `previewOutdated` | The preview token reads a version overlay built for a model that is no longer applied. | Create a new preview token with the same `versions` to rebuild the overlay for the applied model. |
| `syncChangesetWaiting` | Another sync changeset is waiting here, with entries in sites the caller doesn't read, so this sync can't continue or finish. | Someone who reads those sites must publish or abandon it, or sync; then sync again. |
| `tooManyRuns` | You have as many unfinished runs as one actor can have at once (`Aronia:Plans:MaxUnfinishedRuns`). | Wait until one ends (`runs.list`) or cancel one (`runs.cancel`), then start this one. |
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
| `targetLanguageMissing` | A reference marked `[RequiresTargetLanguage]` points to an entry without a variant in a language being published. | Add that language to the target (`entries.addLocale`), or publish the referrer without that language. |
| `checkFailed` | A publish check (`IValidator<T>`) of the content type reported a problem. | `errors[]` names each field and carries the check's `title` in English and Norwegian; follow its detail and hint. |
| `referenced` | Published content requires the entry, so it can't be unpublished or deleted. | Remove the references first (`entries.whereUsed` lists them). |
| `liveChildren` | A page with live children can't stop being live in their locale. | Unpublish or move the children first. |
| `draftedChildren` | Pages created in the changeset are drafted under the page being removed from it. | Remove those pages from the changeset first, or move them elsewhere. |
| `notUnique` | Another live entry of the type has the value (`[Unique]`). | Choose another value. |
| `breaksScheduled` | The change would make a scheduled changeset fail when it comes due. | Unschedule that changeset (the fix does), or change it. A scheduled changeset whose sites the caller doesn't read is named only by its due time and the kind of failure. |
| `entryDeleted` | The entry is deleted, so its drafts can't be published. | Restore it first. |
| `referenceRestricted` | A required reference points to an entry fewer readers can read than the referrer, so some would get null where the type promises a value. | Make the referenced entry at least as visible as the referrer, narrow the referrer, or make the reference optional. |
| `publishUntilConflict` | The change would make an end time impossible: something that stays published longer needs an entry that ends sooner. | Change the end times so what is needed stays live while it is needed, or remove the reference. |
| `publishUntilPassed` | The entry's end time has already passed, so it would not stay published. | Publish with a later `publishUntil`, or cancel the end time first with `entries.setPublishUntil`. |
| `crossSite` | A reference crosses sites in a way the model doesn't allow. | Create the entry in the referenced entry's site (set `site`), or reference an entry of the same site or a shared entry. |
| `mountNotLive` | A collection's route needs its mount page, live in the locale. | Publish the settings singleton's page reference first. |
| `mountInUse` | The mount would disappear while routes below it are live. | Move or unpublish the pages below it first. |
| `treeCycle` | The move would make a page its own ancestor, either directly or when a changeset's moves combine with the published tree. `pages` lists the pages in the loop. | Move the page under one outside its subtree. For a changeset that can't publish, move one of the pages out of the loop in the changeset. |
| `redirectLoop` | The redirect would lead back to itself. | Point it at a page, not a redirect chain back to it. |
| `addressReserved` | The address belongs to the CMS, which shares its hostname with the site (/admin, /api, and the rest), or to the site's front end (`/__aronia`). | Choose another address, or give the CMS its own hostname. |
| `pathTooLong` | The change would put the page, or one below it, at a path longer than 2,048 bytes. A draft of such a page has no URL. | Give the page, or one above it, a shorter slug, or move it up. |
| `treeTooDeep` | The change would put the page, or one below it, more than 64 levels below its site's root page. | Put the page further up. |
| `singleton` | Singletons can't be deleted. | Change its fields instead. |

A `treeCycle` problem lists the pages in the loop in `pages` (up to 100). Each item has `entry`, `type`, and `title`, ordered so each page is a child of the next and the last is a child of the first. `acrossLayers` is `true` when the loop comes from combining a changeset's moves with the published tree. `title` is `null` if you cannot read the page's site, and stored problems on a failed changeset or run omit titles.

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
| `confirmationTimeout` | A person did not answer an MCP confirmation question within the confirm token's 10-minute lifetime. | Ask again, or show the user the dry run and repeat the call with its confirm token; a new dry run issues a new token. |
| `emailUnavailable` | Email can't go out here: no sender (`Aronia:Email`), no sign-in pages to link to (AddIdentity), or the send failed. | Configure `Aronia:Email` and `Aronia:Identity:Issuer`, then try again. |
| `embeddingsUnavailable` | The embedding provider vector search uses didn't respond. | Try again, or search with mode=fts; check the provider (`Aronia:Search:Vector`). |
| `syncSourceUnavailable` | The sync source didn't respond, refused the token, or returned something other than its change feed. | Check `Aronia:Sync:Sources:{name}:Url` and Token (a token of the source with content:read), and that the source runs the same Aronia version. |
| `databaseUnavailable` | The database didn't respond: it is restarting, or the connection to it was lost. Nothing was written. | Retry in a moment (Retry-After); the host reconnects automatically. |
| `blobStoreUnavailable` | The blob store didn't accept the file (a folder that isn't writable, a bucket or container out of reach). Nothing was uploaded. | Upload it again later; the host's log says why. |
| `restoredDatabase` | The database belongs to another environment (a restored copy) on a non-production host: jobs, webhooks, email, and other outbound work are off here. A production host still runs outbound work on a restored database. Handler pausing is per-handler (`RunsWhenRestored`). | Check that nothing in it points at the other environment, then run aronia env adopt (`environment.adopt`) to make it this environment's. |
| `runInterrupted` | A run was picked up several times without finishing its next steps, because its worker stopped or lost the database each time. Finished steps are kept in its changeset, unpublished. | Check the host's log, then apply the plan again to resume the run. |
| `lockTableFull` | The database had no room for another lock, so the operation was rolled back. | Try again when less is running; if it happens again, raise `max_locks_per_transaction` on the Postgres server and restart it. |
| `entriesBusy` | Another operation was writing very many entries at once and held every entry's lock for longer than a write waits. Nothing was changed. | Try again when it is done (`Retry-After`); raising `max_locks_per_transaction` on the Postgres server lets larger operations run beside other writes. |
| `changesetBusy` | Another operation held the changeset for longer than a write waits (`Aronia:Storage:EntriesWait`). Nothing was changed. | Try again when it is done (`Retry-After`). |
| `writeBusy` | Another operation held something else the write needs, such as the publish lock, for longer than a write waits. On SQLite, any other write can do this. Nothing was changed. | Try again when it is done (`Retry-After`). |
| `assistantOff` | The admin assistant is off on this host: no model is configured (`Aronia:Assistant:Models`), the database was restored from another environment on a non-production host, or this is a site-only host. | Configure a model, or adopt the database (`aronia env adopt`); `aronia doctor` says why it is off. |

### `rate_limited`

| Reason | Meaning | What to do |
|---|---|---|
| `tooManySessions` | The person has as many MCP sessions as allowed (`Aronia:Mcp:MaxSessionsPerPerson`), each with a request running. | Close an assistant that isn't used, then connect again. |
| `tooManyStreams` | Too many preview or live streams are open for the token or on the replica (`Aronia:Query:PreviewStreamsPerToken`, `Aronia:Query:PreviewStreams`, `Aronia:Live:StreamsPerToken`, `Aronia:Live:Streams`). | Close another preview or admin tab, or wait for a stream to end. |
| `tooManyEmails` | Too many emails went to the address in the last hour. | Wait an hour, or check the address. |
| `tooManyBytes` | The caller's requests in flight hold more bytes of JSON than `Aronia:RateLimits:BodyBytesPerActor`. | Wait for the other requests to finish (`Retry-After`), and send large ones one after another. |
| `tooManyRequests` | Too many requests from the actor, the client, or the network in the rate limit's window. | Wait for Retry-After (RateLimit says what is left), then send fewer requests. |
| `budgetSpent` | The person has spent their admin assistant budget for the day (`Aronia:Assistant:DailyBudget`, in weighted tokens; a day in UTC). | Wait for the next day (UTC), or ask an administrator to raise the budget. |
