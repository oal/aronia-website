Every error from the Authoring API, the Query API, GraphQL, the CLI, and the MCP tools has a stable `code` and a typed `reason`. Switch on those two values, never on message text. This page lists every code and reason, what to do about each, and the CLI's output contract and exit codes.

## How problems are reported

REST endpoints return RFC 9457 `application/problem+json` responses with these extensions:

- `code`: a stable category (`validation`, `conflict`, `refused`, …).
- `reason`: a typed cause (`invariantNotPublished`, `fieldConflict`, …).
- `hint`: a human-readable explanation of what to do next.
- `errors`: field-level errors with JSON Pointers.
- `fix` (when available): a machine-executable operation and input that resolves the problem.

GraphQL reports the same `code`, `reason`, and `hint` values inside its `errors[].extensions` envelope. The CLI's exit codes and MCP tool errors return the same codes and reasons, so a client can switch on them instead of message text. The [Authoring API](aronia:$authoring-api#problems) shows a full problem response and its headers; [MCP tools](aronia:$mcp-tools#problems) shows how a tool result carries one.

## Problem codes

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

Writes are refused with `schemaPending` while the content model's schema plan waits to be applied. Each operation lists its other reasons in the catalog, and the tables below list them all.

An unknown path returns `404` `not_found`/`endpoint`, and a path that only supports other methods returns `405` `usage`/`methodNotAllowed`, with an `Allow` header.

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
| `destructiveSteps` | The schema plan removes data. | Review the steps, then apply with `allowDestructive: true` and, outside `development`, the hash of a plan a person approved (`schema.approve`). Without that approval the call returns `refused`/`approvalRequired`; with an approval for another plan it returns `conflict`/`approvalStale`. |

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

## CLI output contract and exit codes

When stdout is not a terminal, or when you pass `--json`, every CLI command returns a single JSON object with `ok`, `data`, and `meta`. On failure, it also includes `error` with `code`, `reason`, `message`, `hint`, and an optional machine-executable `fix`. Redirected stdout and stderr are UTF-8 without a byte order mark, and redirected stdin is read as UTF-8; a terminal keeps its own encoding:

| Exit code | Problem `code` | Meaning |
|---|---|---|
| `0` | — | Success. |
| `1` | `usage`, `internal` | Invalid arguments, unknown field/type, or unexpected error. |
| `2` | `not_found` | Entry, route, changeset, or resource not found (or not visible to this actor). |
| `3` | `refused` | Policy or permission refusal. This is final for the actor. Report `reason` and `hint` instead of retrying or working around it. |
| `4` | `unavailable`, `rate_limited` | Temporary outage, `schemaPending`, or rate limit hit. |
| `5` | `conflict`, `validation` | Field conflict, stale revision, validation error, or `doctor`/`codegen --check` failure. |
| `6` | `needs_confirmation` | Publishing or destructive command requires dry-run confirmation (`--confirm <token>`). |
| `8` | `unauthenticated` | Missing, expired, or revoked token; sign in with `dotnet aronia login`. |
| `130` | `cancelled` | Interrupted (`Ctrl+C`). |

When a plan references local files, `dotnet aronia apply` uploads them before applying the plan. If the host refuses any uploads (`badUpload`, `uploadTooLarge`, or `imageTooLarge`), the CLI tries the remaining files before stopping with exit code `1` and a single `usage` error. That error uses the first refusal's `reason` and lists up to ten refused file paths relative to the plan folder, while `details.files` lists every refused file with its `path`, `reason`, and `message`.

Files that uploaded stay on the host, so fixing the refused files and running `apply` again uploads only what is missing. Other plan errors still fail immediately.

In a piped, JSON, or agent run whose dry run issues a confirm token, publishing and destructive commands exit with code `6` instead of running immediately. The response includes the dry-run result and a `fix` command with `--confirm <token>`. A dry run issuing no token runs the command instead, and an interactive human is prompted instead of getting exit code `6`. An agent shows the dry run to the user and passes `--confirm` only after they agree.

### Scripting confirmed commands

In text mode, the confirm token appears only on stderr: in the `fix:` line of the `needs_confirmation` problem, or after `--dry-run` in the note `dry run: nothing was kept. Confirm with --confirm <token>`.

A script should request the dry run in JSON instead. Read `meta.confirmToken` from the JSON response, or `error.details.confirmToken` on a `needs_confirmation` error, then repeat the command with `--confirm`. Each token is single-use and expires after 10 minutes:

```sh
token=$(dotnet aronia cs publish "$changeset" --dry-run --json | jq -r '.meta.confirmToken')
dotnet aronia cs publish "$changeset" --confirm "$token"
```

