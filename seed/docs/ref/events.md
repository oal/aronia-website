Every change in Aronia appends an event to the event log in the same database transaction. [Event handlers](aronia:$event-handlers) read the log in C#, and [webhooks](aronia:$webhooks) deliver events over HTTP. This page lists every event type, its payload, filter matching rules, and webhook delivery bodies, headers, and signatures.

`dotnet aronia webhooks events` (the `events.types` operation) prints the same list of types from the running host, with each type's name, document source, and English label. With `--json`, the operation also carries each type's retention class, whether it is an entry event, and its Norwegian label. `events.types` needs only the `admin` scope; its names, labels and retention classes are documentation.

## Reading the log

\`events.list\` (\`GET /events\`, \`dotnet aronia events\`, and the admin's **System → Events**) reads the log newest first, one page at a time. It needs the \`admin\` scope and \`audit.read\`.

\`\`\`sh
dotnet aronia events --type entry.published --actor me --since 2026-01-01T00:00:00Z --limit 20
\`\`\`

Filters: \`type\` (an exact name, \`prefix.*\`, or \`*\`), \`actor\` (an actor id or \`me\`), \`client\`, \`entry\`, \`changeset\`, and \`since\` (inclusive). \`limit\` is 1 to 100 (default 20); pass the previous reply's \`next\` as \`cursor\`. Each item has \`id\`, \`type\`, \`retention\`, \`entry\`, \`changeset\`, \`actor\`, \`at\` and \`payload\`.

A site-limited reader sees only events of changesets they can see and of entries in the sites they read (shared entries included); platform events naming neither are shown. Filtering happens in SQL before paging, so pages stay full. For a limited reader, entries they cannot read in a \`changeset.published\` payload keep only \`entry\` and \`type\`, and their places are dropped from \`changeset.failed\`. Legacy \`detail\` text in \`changeset.failed\` is removed for every reader.

## The event record

Each event in the log is an `EventRecord` in namespace `Aronia.Events`:

| Field | JSON | What it holds |
|---|---|---|
| `Id` | `id` | Event ID (UUIDv7). Event handler idempotency keys and webhook message IDs are derived from it. |
| `Type` | `type` | Event type in `{area}.{verb}` format, such as `entry.published`. |
| `Retention` | — | `Draft` (kept 90 days, configured by `Aronia:Retention:DraftEvents`) or `Audit` (kept permanently). |
| `EntryId` | `entryId` | Entry the event is about, or `null`. |
| `ChangesetId` | `changesetId` | Changeset the event belongs to, or `null`. For a draft event, `null` means the shared draft. |
| `Actor` | `actor` | Who acted: `{ "kind": "user" \| "service" \| "system", "id", "client" }`. Changes made by a job that an event handler queued also include `origin` (the handler's name). |
| `Payload` | `payload` | Event-specific payload documented below. |
| `CacheTags` | `cacheTags` | Cache tags purged by the change, in the [Query API's](aronia:$query-api) tag format (`e:{id}`, `l:{site}:{type}:{locale}`, `r:{site}:{locale}`, `a:{id}`, `s:{site}`, `x:{site}`). Empty when the event changes nothing visible to readers. |
| `At` | `at` | UTC timestamp in RFC 3339 format (`2027-03-01T09:00:00Z`). |

An event handler receives a `LoggedEvent`, which holds the record in `e.Event` along with its log position (`Position`, `TxId`). Call `e.Payload<T>()` to read the payload as one of the record types below, `e.Payload(jsonTypeInfo)` to read it with a custom source-generated context, or access `e.Event.Payload` as a raw `JsonObject`.

Payloads are a public contract. New members may be added over time, while existing members are never renamed or removed. Consumers should ignore unknown members. An event's payload is refused when emitted if a property is given twice or the payload nests deeper than 32 levels.

## Event types

The Document column shows which document a delivery includes when its webhook has `include: document` (see [Documents in deliveries](#documents-in-deliveries)): the entry's published document, its draft in the event's layer, or none. Only entry events, the types the catalog marks as entry events (`entry` in `events.types`), allow `include`, `where`, and `select`.

### Entries and drafts

| Type | Emitted when | Retention | Document | Payload |
|---|---|---|---|---|
| `entry.created` | An entry is created. | Audit | Draft | `EntryCreatedPayload` |
| `entry.draftSaved` | A write changed one part's draft (the shared draft, or a changeset's). | Draft | Draft | `DraftSavedPayload` |
| `entry.variantCreated` | A locale variant is added, empty or copied from another locale. | Audit | Draft | `VariantCreatedPayload` |
| `entry.published` | A publish wrote new versions of an entry's parts. | Audit | Published | `EntryPublishedPayload` |
| `entry.unpublished` | Parts of an entry were unpublished. | Audit | None | `EntryUnpublishedPayload` |
| `entry.deleted` | An entry was deleted, directly or by a changeset's publish. | Audit | None | `EntryLifecyclePayload` |
| `entry.restored` | A deleted entry was restored. | Audit | Published | `EntryLifecyclePayload` |
| `entry.draftRebased` | A publish changed the published version under a draft: fields it set to the draft's values left the draft, fields it changed otherwise got conflict markers. It also fires when only the draft's view changed, with empty `dropped`/`conflicts`. | Draft | Draft | `DraftRebasedPayload` |
| `entry.moved` | A tree page moved in its draft (no routes yet), or a published move with no parts published. When parts are published, the move is reported in the `entry.published` payload instead. | Audit | Published | `EntryMovedPayload` |
| `entry.visibilityChanged` | An entry's own or effective visibility changed. A page's change also emits one for each descendant whose effective visibility changed. | Audit | Published | `EntryVisibilityChangedPayload` |
| `entry.publishUntilChanged` | An entry's end time changed, or was cleared. | Audit | Published | `EntryPublishUntilChangedPayload` |
| `entry.publishUntilFailed` | The worker could not take the entry down at its end time. The entry stays live and keeps its time. | Audit | None | `EntryPublishUntilFailedPayload` |
| `entry.checkpointSaved` | An explicit save (or a review request) copied a part's draft to a checkpoint. | Draft | Draft | `CheckpointSavedPayload` |
| `entry.draftDiscarded` | A part's draft was thrown away (kept as a checkpoint). | Draft | None | `DraftDiscardedPayload` |
| `draft.leaseTakenOver` | Someone took over an edit lease or field claim from another editor. | Draft | None | `LeaseTakenOverPayload` |

### Changesets

| Type | Emitted when | Retention | Document | Payload |
|---|---|---|---|---|
| `changeset.created` | A changeset is created. | Audit | None | `ChangesetPayload` |
| `changeset.updated` | Its title or description changed. | Audit | None | `ChangesetPayload` |
| `changeset.entryAdded` | Parts of an entry were forked into the changeset. | Audit | Draft | `ChangesetEntryPayload` |
| `changeset.entryRemoved` | Parts of an entry (or the whole entry) were removed from the changeset. | Audit | None | `ChangesetEntryPayload` |
| `changeset.changeAdded` | A structural change (a move, unpublish, delete, restore, visibility or publish-until change) was recorded in the changeset. A create in a changeset emits `entry.created`, not this event. | Audit | Draft | `ChangesetChangePayload` |
| `changeset.scheduled` | It was scheduled to publish. | Audit | None | `ChangesetPayload` |
| `changeset.unscheduled` | Its schedule was removed. | Audit | None | `ChangesetPayload` |
| `changeset.published` | It was published. | Audit | None | `ChangesetPublishedPayload` |
| `changeset.failed` | A scheduled changeset couldn't publish when it came due. It keeps its drafts. | Audit | None | `ChangesetFailedPayload` |
| `changeset.abandoned` | It was abandoned. | Audit | None | `ChangesetPayload` |
| `changeset.reviewRequested` | A review was requested. | Audit | None | `ChangesetReviewPayload` |
| `changeset.approved` | A reviewer approved it. | Audit | None | `ChangesetReviewPayload` |
| `changeset.rejected` | A reviewer asked for changes. | Audit | None | `ChangesetReviewPayload` |
| `changeset.approvalDropped` | An approval stopped counting: the content changed, the approver's credentials were revoked, or the approval was given by the local developer and the host now runs outside development. | Audit | None | `ChangesetReviewPayload` |

### Schema, environment and system

| Type | Emitted when | Retention | Payload |
|---|---|---|---|
| `schema.planApproved` | A schema plan that needs approval was approved. | Audit | `SchemaPlanApprovedPayload` |
| `schema.applied` | A schema plan was applied. | Audit | `SchemaAppliedPayload` |
| `operation.refused` | An operation was refused: a missing permission or scope, or a rule about the content, such as a grant's limit or a missing approval. Repeats are recorded at most once a minute. | Audit | `OperationRefusedPayload` |
| `graphql.documentsRegistered` | Persisted GraphQL documents were registered, only when at least one document is newly created (the payload's `ids` are the new ones). | Audit | `GraphQLDocumentsPayload` |
| `environment.adopted` | A restored database was adopted (`dotnet aronia env adopt`), when adoption changes its stored name or kind; a same-identity adoption is a no-op and emits nothing. | Audit | `EnvironmentAdoptedPayload` |
| `sync.applied` | [Environment sync](aronia:$sync) wrote a page of another environment's changes (only when something was written or conflicted), finished a published sync changeset (without its changeset ID when the caller doesn't see it; not for abandoned or failed changesets), or set entries aside while finishing a sync changeset (`step: setAside`). | Audit | `SyncAppliedPayload` |
| `content.reset` | `dotnet aronia reset` deleted all content. It is the first event of the new log. | Audit | `ContentResetPayload` |

### People, tokens and clients

| Type | Emitted when | Retention | Payload |
|---|---|---|---|
| `token.created` | An API token was created. | Audit | `TokenPayload` |
| `token.revoked` | A token was revoked. | Audit | `TokenPayload` |
| `authorization.created` | A user connected an OAuth client (an MCP host, the CLI). | Audit | `AuthorizationPayload` |
| `authorization.revoked` | A connection was revoked. | Audit | `AuthorizationPayload` |
| `client.registered` | An OAuth or service client was registered. | Audit | `ClientPayload` |
| `client.secretRotated` | A client's secret was replaced. | Audit | `ClientPayload` |
| `client.deleted` | A client was deleted. | Audit | `ClientPayload` |
| `user.invited` | A user was invited. | Audit | `UserInvitedPayload` |
| `user.joined` | An invitation was accepted. | Audit | `UserSignedUpPayload` |
| `user.provisioned` | A user was created at their first sign-in through an identity provider. | Audit | `UserProvisionedPayload` |
| `user.passkeyAdded` | A passkey was added. | Audit | `UserPasskeyPayload` |
| `user.passkeyRemoved` | A passkey was removed. | Audit | `UserPasskeyPayload` |
| `user.rolesChanged` | A user's roles from one source changed. | Audit | `UserRolesChangedPayload` |
| `user.preferencesChanged` | A user changed their preferences. | Audit | `UserPreferencesChangedPayload` |
| `user.disabled` | A user was disabled. | Audit | `UserDisabledPayload` |
| `user.enabled` | A user was enabled again. | Audit | `UserPayload` |
| `user.deleted` | A user was deleted (the payload holds their pseudonymous ID). | Audit | `UserPayload` |
| `user.invitationRevoked` | An invitation was withdrawn. | Audit | `UserPayload` |
| `user.recovered` | A user recovered their account through a recovery link. | Audit | `UserSignedUpPayload` |
| `user.recoveryLinkMade` | An administrator made a recovery link. | Audit | `UserRecoveryLinkPayload` |

None of these payloads contain secrets.

### Forms

Emitted when [`Aronia.Forms`](aronia:$forms) is registered.

| Type | Emitted when | Retention | Payload |
|---|---|---|---|
| `form.submitted` | A visitor's submission was received, or moved out of spam for the first time. | Audit | `FormSubmittedPayload`: `submission`, `form`, `site`, `locale` |
| `form.recipientsChanged` | A form's email recipients changed. | Audit | `FormRecipientsChangedPayload`: `form`, `site`, `count` |

Neither holds an answer or an email address. Read the answers with `forms.getSubmission` (see [Pass form submissions on](aronia:$pass-on-form-submissions)).

## Payloads

Fields are listed by their JSON names; the C# records use the same names in PascalCase. A `locale` of `null` on a part means the invariant part (fields that are not localized). Every record below is read with `e.Payload<T>()` (all are in the source-generated JSON context) in the namespace listed for each; only a caller-defined type needs the `Payload(jsonTypeInfo)` overload.

### Entry payloads (`Aronia.Events`)

| Record | Fields |
|---|---|
| `EntryCreatedPayload` | `type`, `site`, `parent` (tree parent ID, or `null`), `locale` |
| `DraftSavedPayload` | `locale`, `revision`, `changedFields` (fields the draft changes relative to its base), `fields` (top-level fields changed by this write) |
| `VariantCreatedPayload` | `locale`, `from` (source locale, or `null`) |
| `EntryPublishedPayload` | `type`, `site`, `parts` (each `{ locale, version, number, changedFields }`), `locales` (where the entry is live now), `routes` (each `{ site, locale, path }`), `moved` (IDs of entries whose URLs moved with it) |
| `EntryUnpublishedPayload` | `type`, `site`, `parts` (unpublished locales, `null` for the invariant part), `locales` (where it is still live) |
| `EntryLifecyclePayload` | `type`, `site` |
| `DraftRebasedPayload` | `locale`, `revision`, `dropped` (fields removed from the draft), `conflicts` (fields given conflict markers), `viewChanged` |
| `EntryMovedPayload` | `type`, `site`, `parent` (`null` for a root), `routes`, `moved` |
| `EntryVisibilityChangedPayload` | `type`, `site`, `visibility` (entry's own: `["public"]`, `["signedIn"]`, or group names), `effective` (requirements that must all hold, each a list of names any one of which admits a reader; `[]` for public), `previous` (the effective visibility it was last live with, in the same shape as `effective`, or `null` when it never was live) |
| `EntryPublishUntilChangedPayload` | `type`, `site`, `parts` (each `{ locale, publishUntil }`, `locale` `null` for the invariant part, `publishUntil` `null` when cleared) |
| `EntryPublishUntilFailedPayload` | `type`, `site`, `locales` (the parts that could not be taken down), `code`, `reason` |
| `CheckpointSavedPayload` | `locale`, `version`, `number`, `reason`, `note` |
| `DraftDiscardedPayload` | `locale`, `changedFields`, `checkpoint` (checkpoint holding the discarded draft) |
| `LeaseTakenOverPayload` | `locale`, `field` (`null` for a whole part), `from` (previous lease holder), `since`. The event's `actor` is the new holder. |

### Changeset payloads

| Record | Namespace | Fields |
|---|---|---|
| `ChangesetPayload` | `Aronia.Events` | `title`, `kind` (`named`, `agent`, `migration`, `sync`), `state`, `version`, `publishAt`, `owner` (owning actor and client). An agent's changeset has an empty title. |
| `ChangesetEntryPayload` | `Aronia.Events` | `entry`, `parts` (locales, `null` for the invariant part), `from` (`published` or `shared`, what the parts were forked from; `null` on removal), `revision` (the entry revision the added drafts were written at; `null` on removal) |
| `ChangesetChangePayload` | `Aronia.Events` | `entry`, `kind` (`move`, `unpublish`, `delete`, `restore`, `visibility`, `publishUntil`), `locale` |
| `ChangesetPublishedPayload` | `Aronia.Events` | `title`, `contentHash`, `entries`, `kind`, `owner`. Each item of `entries` is `{ entry, type, published, unpublished, lifecycle, locales }`: the parts published (as in `entry.published`), unpublished locales, lifecycle (`active` or `deleted`), and currently live locales. In `events.list`, entries a limited reader cannot read are reduced to `entry` and `type`. |
| `ChangesetFailedPayload` | `Aronia.Events` | `title`, `code`, `reason`, `places` (up to 100 `{ pointer, code, entry, locale }` objects), `kind`, `owner`. Legacy `detail` is stripped from webhook deliveries and from `events.list` for every reader; in `events.list`, places of entries a limited reader cannot read are dropped. |
| `ChangesetReviewPayload` | `Aronia.Operations.Changesets` | `title`, `contentHash` (what was reviewed), `method` (how the approver stepped up), `comment`, `kind`, `owner` |

### Schema, environment and system payloads

| Record | Namespace | Fields |
|---|---|---|
| `SchemaPlanApprovedPayload` | `Aronia.Operations.Schema` | `planHash`, `fromHash`, `toHash`, `method` |
| `SchemaAppliedPayload` | `Aronia.Events` | `revision`, `fromHash`, `toHash`, `steps` (the plan's steps) |
| `OperationRefusedPayload` | `Aronia.Events` | `operation` (such as `entries.publish`), `reason` |
| `GraphQLDocumentsPayload` | `Aronia.Operations.GraphQL` | `ids`, `operations` |
| `EnvironmentAdoptedPayload` | `Aronia.Operations` | `id`, `name`, `kind` (new identity), `previousId`, `previousName`, `previousKind`, and cleanup counts (`webhooksDisabled`, `deliveriesDropped`, `jobRunsFailed`, `recoveryRequestsCleared`, `tokensRevoked`, `connectionsRevoked`, `sessionsEnded`, `clientSecretsCleared`, `linksExpired`; all zero on a production host) |
| `SyncAppliedPayload` | `Aronia.Sync` | `source`, `direction`, `step`, `sourceId`, `changeset`, `written`, `conflicts`, `cursor` |
| `ContentResetPayload` | `Aronia.Operations` | `entries` (how many were deleted), `syncSources`, `deliveriesDropped` |

### People, token and client payloads

| Record | Namespace | Fields |
|---|---|---|
| `TokenPayload` | `Aronia.Operations.Tokens` | `token`, `kind`, `name`, `user`, `client`, `scopes`, `site` |
| `AuthorizationPayload` | `Aronia.Operations.Users` | `authorization`, `user`, `clientId`, `client`, `scopes`, `audience` |
| `ClientPayload` | `Aronia.Operations.Tokens` | `client`, `kind`, `name`, `roles`, `scopes`, `redirectUris` |
| `UserInvitedPayload` | `Aronia.Operations.Users` | `user`, `email`, `roles`, `expiresAt`, `delivery` (`link` when handed to the inviter, `null` when emailed) |
| `UserSignedUpPayload` | `Aronia.Operations.Users` | `user`, `method` (sign-in method), `revokedOthers` (on recovery: whether other passkeys and sign-ins were ended) |
| `UserProvisionedPayload` | `Aronia.Operations.Users` | `user`, `provider` |
| `UserPasskeyPayload` | `Aronia.Operations.Users` | `user`, `passkey`, `name` |
| `UserRolesChangedPayload` | `Aronia.Operations.Users` | `user`, `source` (`assigned` or `provider:{name}`), `roles`, `added`, `removed`, and `grants` (with their limits) when a grant before or after is limited |
| `UserPreferencesChangedPayload` | `Aronia.Operations.Users` | `user`, `language` |
| `UserDisabledPayload` | `Aronia.Operations.Users` | `user`, `tokens`, `connections`, `sessions` (revoked counts) |
| `UserPayload` | `Aronia.Operations.Users` | `user` |
| `UserRecoveryLinkPayload` | `Aronia.Operations.Users` | `user`, `delivery` (`email` or `link`), `expiresAt` |

Deleting a user replaces their ID with a pseudonym in the `actor` of their events and in payloads that reference them.

## Event types from modules

A module (any code registering with `AddAronia`) can register its own event types with `cms.AddEventTypes(…)`. Each type has a name, a retention class, and labels in English and Norwegian:

```csharp
cms.AddEventTypes(new ModuleEventType(
    "order.placed", EventRetention.Audit, "Order placed", "Bestilling mottatt"));
```

A module type's name is lower-case letters, optionally followed by a dot and letters, such as `order.placed`. It cannot use one of the core's event areas (the part before the dot of its built-in event types, such as `entry`, `changeset`, `user` or `content`), so `entry.*` keeps matching only entry events. The host refuses to start when a type is registered twice, takes a core name, uses a core area, has an invalid name, or lacks a label.

Registered types appear in `events.types` (`dotnet aronia webhooks events`), and webhook patterns such as `order.*` and `*` match them. Module event types have no document and are not entry events, so `include: document`, `where`, and `select` do not apply to them.

From an operation, emit the type in the operation's transaction with `OperationContext.Emit`:

```csharp
ctx.Emit(OrderEvents.Placed, null, payload, OrderJsonContext.Default.OrderPlacedPayload);
```

A module's endpoint, job, or event handler emits it in the transaction it writes in with `EventCatalog.AppendAsync` or `EventCatalog.Record`, passing its own source-generated `JsonTypeInfo`. Emitting an unregistered type throws. A host without the module still consumes events of its types from the log, so rolling deploys and site-only hosts do not lose them.

## How filters match

Event handlers (`EventHandlerDefinition`) and webhooks accept the same filters and evaluate them identically, except `Kinds` applies only to event handlers:

| Filter | Matches against |
|---|---|
| `Events` | Exact type (`entry.published`), prefix (`entry.*`), or `*` for all types. An event must match at least one pattern. |
| `Sites` | Payload's `site`. Events whose payload names no site pass this filter. |
| `Types` | Payload's `type`, plus the `type` of each item in `entries` (`changeset.published` includes all published entry types). Events that name no content type pass this filter. |
| `Kinds` | Manifest kind (`page`, `entry`, `component`, `asset`) of each type named by the event, resolved against the current schema at match time (including `[RenamedFrom]` aliases). When combined with `Types`, the type must match both filters. Events that name no content type pass. |
| `Locales` | Payload's `locale` and `locales`. Events that name no locale pass this filter. |

:::callout{tone=warning title="Filters pass events that name no checked field"}
An empty filter matches everything, so a filter narrows only events that carry the checked field. A webhook subscribed to `*` with `Types = ["article"]` still receives every user, token, and changeset event except `changeset.published` (whose entries name their types), because those events name no content type. Subscribe to specific event types in `Events` as well as setting `Sites`, `Types`, or `Locales` (and `Kinds` for event handlers).
:::

If an event handler's `Types` filter lists a key not found in the model (including `[RenamedFrom]` names), the host logs one warning at startup and still starts, allowing an older host to run against a newer model. `Kinds` values must be `page`, `entry`, `component`, or `asset`.

A webhook receives only events that occurred after it was created. An event handler starts from the position configured in `StartAt` (see [Event handlers](aronia:$event-handlers)).

## Changeset publishes

Publishing a changeset writes one or more events per changed entry (the applicable ones of `entry.published`, `entry.unpublished`, `entry.deleted`, `entry.restored`, `entry.moved`, `entry.visibilityChanged`) with the changeset's `changesetId`, followed by one `changeset.published` event listing all entries and all cache tags for the publish. Publishing a single entry directly (`entries.publish`) writes entry events without a `changesetId`.

Events webhooks and event handlers receive each matching entry event and the `changeset.published` event.

Revalidate webhooks skip entry events that have a `changesetId` and send the `changeset.published` event's tags instead, so one publish triggers one revalidation (split into parts if it exceeds the tag limit).

## Webhook deliveries

A delivery is a `POST` with a JSON body in the [Standard Webhooks](https://www.standardwebhooks.com) shape: `{ "type", "timestamp", "data" }`. A webhook is one of two kinds, `events` or `revalidate`.

### Events webhooks

Each matching event is one delivery, with message ID `msg_{event id without hyphens}`:

```json
{
  "type": "entry.published",
  "timestamp": "2027-03-01T09:00:00Z",
  "data": {
    "id": "0195f3a2-5b1c-7d2e-8f3a-4b5c6d7e8f90",
    "type": "entry.published",
    "at": "2027-03-01T09:00:00Z",
    "entryId": "0195f3a1-0c2b-7a10-9d4e-1f2a3b4c5d6e",
    "changesetId": "0195f3a2-4a0b-7c1d-8e2f-3a4b5c6d7e8f",
    "actor": { "kind": "user", "id": "ada@example.com", "client": null },
    "payload": {
      "type": "article",
      "site": "main",
      "parts": [ { "locale": "en", "version": "0195f3a2-5b1c-7d2e-8f3a-000000000001", "number": 3, "changedFields": ["heading"] } ],
      "locales": ["en"],
      "routes": [ { "site": "main", "locale": "en", "path": "/news/hello" } ],
      "moved": []
    },
    "cacheTags": ["e:0195f3a1-0c2b-7a10-9d4e-1f2a3b4c5d6e", "l:main:article:en", "x:main"],
    "visibility": []
  }
}
```

`timestamp` is the event's time. `data` holds the event record and, for entry events, `visibility`. `visibility` is the entry's effective visibility when the event was dispatched, represented as a list of requirements that must all hold, where each requirement is a list of names any one of which admits a reader. It is `[]` for public entries, or `null` when the entry no longer exists. A receiver building a public index can drop any event whose `visibility` is not `[]`.

### Documents in deliveries

A webhook with `include: document` gets one delivery per event and locale, with message ID `msg_{event id}_{locale}` (using the event ID without hyphens). Its `data` object adds these fields:

| Field | Value |
|---|---|
| `locale` | The locale of this delivery. Events that name locales are sent for those locales (subject to the webhook's `Locales` filter); events that name none are sent for every locale of the entry's site. |
| `document` | `{ "source": "published" \| "draft", "layer", "version", "locale", "body" }`, or `null`. `layer` is `shared` or the changeset's ID for a draft, and `null` for a published document. `body` is the document in Query API format, shaped by the webhook's `select`. |
| `documentReason` | Included when an entry event whose type has a document includes none: `documentGone` (no document exists in that source and locale anymore), `documentWithheld` (the webhook's reader cannot read it), or `documentTooLarge` (`body` exceeds 1,000,000 JSON characters as sent, or its expanded references and shared components exceed `Aronia:Query:MaxExpandedSize`). Use a narrower `select` to reduce document size. |

:::callout{tone=note title="Documents are read as the webhook's last editor"}
The document is read when the event is dispatched using the permissions of the user who last created or updated the webhook, so fields they cannot see are omitted.
:::

Webhooks declared in configuration read as the system. When `where` is set, events whose document does not match are not delivered. Events without a document to check (such as unpublishes and deletes) are delivered with IDs only, so receivers can remove stale records.

A `where` filter that the Query API would refuse (such as comparing a number to a text field) is rejected when creating or updating a webhook, and prevents the host from starting when set in configuration. If an existing stored webhook has a `where` filter that is now rejected, it delivers its events with IDs only and the webhook shows the warning (`documentWarning`, via `webhooks.get`).

With `visibility: public`, deliveries include only what an anonymous reader can read. Drafts are never included, and fields with a visibility restriction are omitted from `body`. An event about an entry the public cannot read is sent with `payload: null`, empty `cacheTags`, no document, and `documentReason: documentWithheld`.

### Revalidate webhooks

A revalidate webhook receives every event that includes cache tags (direct publishes, changeset publishes, schema changes, and content resets), except the individual entry events of a changeset publish. It ignores `Events`, `Sites`, `Types`, and `Locales` filters. Its type is always `aronia.revalidate`:

```json
{
  "type": "aronia.revalidate",
  "timestamp": "2027-03-01T09:00:00Z",
  "data": {
    "tags": ["e:0195f3a1-0c2b-7a10-9d4e-1f2a3b4c5d6e", "l:main:article:en", "r:main:en", "x:main"],
    "event": { "id": "0195f3a2-5b1c-7d2e-8f3a-4b5c6d7e8f90", "type": "changeset.published", "at": "2027-03-01T09:00:00Z" },
    "part": 1,
    "parts": 1
  }
}
```

An event with more tags than `Aronia:Webhooks:MaxTagsPerDelivery` (default `250`) is split into multiple deliveries numbered by `part` of `parts`. Message IDs take the form `msg_{event id}_{part}` (using the event ID without hyphens); single-part deliveries omit `_{part}`.

Every publish that can change a site's published content emits `x:{site}` for that site: the entry's site, every site of the model when a shared entry or referrer changes, and each site named by a moved anchor or route tag. Schema changes and `content.reset` emit `x:{site}` for every site they can change. A response whose tags exceeded `Aronia:Cache:MaxTags` carries `s:{site}` and `x:{site}`, so the receiver purges it through `x:{site}`.

For headless front ends, `createRevalidateHandler` from `@aronia-cms/client` (mounted at `/__aronia/revalidate`) verifies these deliveries and purges the tags. See [Headless front ends](aronia:$headless).

### Test messages

`dotnet aronia webhooks test <id>` sends `{ "type": "webhook.test", "timestamp", "data": { "webhook", "name" } }` to either kind of webhook, signed the same way.

## Headers

| Header | Value |
|---|---|
| `Content-Type` | `application/json; charset=utf-8` |
| `User-Agent` | `Aronia-Webhooks/1.0` |
| `webhook-id` | Message ID. Remains identical across retries and redeliveries so receivers can deduplicate. |
| `webhook-timestamp` | Attempt timestamp in Unix seconds. |
| `webhook-signature` | `v1,` followed by the base64 signature. Receivers should accept any matching signature in a space-separated list. |

Custom `Headers` on a webhook (such as a receiver API key) are sent on every request. Set them through `webhooks.create` or `webhooks.update`, or pass repeatable `--header "Name: value"` options in the CLI (each value is split at the first colon and trimmed). Passing headers replaces the existing set; pass `--no-headers` with `webhooks update` to clear them.

Header names must be 1 to 64 letters, digits, and hyphens, and cannot start with `webhook-` or equal `Content-Type`. Content-header names that a request cannot carry as custom headers are also refused: `Allow`, `Content-Disposition`, `Content-Encoding`, `Content-Language`, `Content-Length`, `Content-Location`, `Content-MD5`, `Content-Range`, `Expires`, and `Last-Modified`. Header values must be single-line printable ASCII (tabs are allowed); values with a line break, another control character, or a non-ASCII character fail with `badInput`.

Aronia never prints header values, though values passed on the command line remain in your shell history.

## Verify a delivery

The signature is an HMAC-SHA256 digest over `{webhook-id}.{webhook-timestamp}.{body}`. Its key is the decoded base64 bytes after the `whsec_` prefix.

:::callout{tone=warning title="Verify the raw body and the timestamp before parsing"}
Verify the signature against the raw request body before parsing JSON, and reject any `webhook-timestamp` more than five minutes from the current time to prevent replay attacks.
:::

Any Standard Webhooks library handles both checks.

In JavaScript, `verifyWebhook` from `@aronia-cms/client` checks the headers, the timestamp (within 300 seconds by default, `toleranceSeconds` to change it), and the signature with Web Crypto, and throws `WebhookVerificationError` otherwise:

```ts
import { verifyWebhook, WebhookVerificationError } from "@aronia-cms/client";

export async function POST(request: Request): Promise<Response> {
  const body = await request.text();
  try {
    await verifyWebhook(request.headers, body, { secret: process.env.ARONIA_WEBHOOK_SECRET! });
  } catch (error) {
    if (error instanceof WebhookVerificationError) return new Response(error.message, { status: 401 });
    throw error;
  }
  const message = JSON.parse(body);
  // message.type, message.data …
  return new Response(null, { status: 204 });
}
```

In C#, with nothing but the base library (an ASP.NET Core minimal API here):

```csharp
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

app.MapPost("/hooks/aronia", async (HttpRequest request, IConfiguration configuration) =>
{
    using var reader = new StreamReader(request.Body, Encoding.UTF8);
    var body = await reader.ReadToEndAsync();
    if (!Verify(configuration["Aronia:WebhookSecret"]!, request.Headers["webhook-id"].ToString(),
            request.Headers["webhook-timestamp"].ToString(), request.Headers["webhook-signature"].ToString(), body))
    {
        return Results.Unauthorized();
    }
    var message = JsonNode.Parse(body)!;
    // message["type"], message["data"] …
    return Results.NoContent();
});

static bool Verify(string secret, string id, string timestamp, string signatures, string body)
{
    if (!long.TryParse(timestamp, out var seconds) || Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - seconds) > 300)
    {
        return false;
    }
    var key = Convert.FromBase64String(secret["whsec_".Length..]);
    var mac = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes($"{id}.{timestamp}.{body}"));
    var expected = Encoding.ASCII.GetBytes("v1," + Convert.ToBase64String(mac));
    return signatures.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Any(s => CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(s), expected));
}
```

A project that references Aronia can call `Aronia.Webhooks.WebhookSignature.Verify(secret, id, timestamp, signatures, body, now, tolerance)` instead.

## Retries and backoff

Any `2xx` response counts as a success. Any other status code, or no response within `Aronia:Webhooks:Timeout` (default 10 seconds), counts as a failed attempt. Only the response status decides success or failure: a response body that does not finish within the timeout does not fail the attempt. Redirects are not followed. The host stores the first 2 KB of each response with the delivery (`dotnet aronia webhooks deliveries <id>`).

After a failed attempt, the retry delay starts at 30 seconds and doubles with each attempt (60, 120, 240 seconds, up to 6 hours) with ±10% jitter. Once attempts reach `Aronia:Webhooks:MaxAttempts` (default 8), the delivery is marked dead. Calling `webhooks.redeliver` (`dotnet aronia op webhooks.redeliver`) resends any delivery, including a dead one, using the same message ID. If consecutive failures reach `Aronia:Webhooks:FailureThreshold` (default 20) over at least `Aronia:Webhooks:FailurePeriod` (default 24 hours), the webhook is disabled.

If the receiver or a proxy closes a keep-alive connection as a delivery is sent and no response bytes arrive, the host immediately resends the message once on a new connection. The resend keeps the same `webhook-id` with a new signature. Both sends count as one attempt and share its timeout.

:::callout{tone=warning title="Delivery is at least once and out of order"}
Delivery is at least once, and messages can arrive out of order while an earlier delivery is retrying. Use `webhook-id` to deduplicate and the event's `at` timestamp to order them.
:::

## Endpoint options

Webhooks are created through `webhooks.create` (`dotnet aronia webhooks create` or **System → Webhooks** in the admin) or declared in configuration under `Aronia:Webhooks:Endpoints:{name}`. Configured webhooks are created or updated at startup, deleted when removed from configuration, and read-only through the API, except that `webhooks.update` may re-enable a disabled one.

| Option | Configuration | CLI | Behavior |
|---|---|---|---|
| Name | `{name}` key | `<name>` | Unique, at most 100 characters. |
| `Url` | `Url` | `--url` | Delivery target URL. Outside `development`, or anywhere `Aronia:Webhooks:AllowPrivateTargets` is explicitly `false`, must use `https` and cannot target private or loopback addresses unless `Aronia:Webhooks:AllowPrivateTargets` is enabled, or `Aronia:Webhooks:Endpoints:{name}:AllowPrivateTargets` for one webhook from configuration. When `Aronia:Webhooks:AllowPrivateTargets` is unset, it allows private targets in `development` only. |
| `Kind` | `Kind` | `--kind` | `events` (default) or `revalidate`. |
| `Events` | `Events` | `--event` | Event types for an `events` webhook: exact type, `prefix.*`, or `*`. Required in the API; defaults to `*` in configuration. Ignored for `revalidate`. |
| `Sites`, `Types`, `Locales` | Same names | `--site`, `--type`, `--locale` | Filters matched using [How filters match](#how-filters-match). |
| `Headers` | — | `--header`, `--no-headers` (update) | Extra request headers. The headers given replace the existing set; `--no-headers` sends an empty set. Values are never printed. |
| `Secret` | `Secret` (required) | — | `whsec_` followed by base64 of at least 24 bytes. Generated when omitted in the API and returned once. |
| `Include` | `Include` | `--include` | `document` includes the event's document in each delivery. Allowed only on `events` webhooks whose event patterns all match entry events. |
| `Where` | `Where` (JSON string) | `--where` | Query API `where` filter; only events whose document matches are delivered. Requires `Include`. |
| `Select` | `Select` | `--select` | Query API `select` expression for the document's `body`. Requires `Include`. |
| `Visibility` | `Visibility` | — | `public` delivers only fields readable by anonymous visitors. Requires `Include`. Set via `dotnet aronia op webhooks.create` in the API. |

A configured webhook in `appsettings.json`:

```json
{
  "Aronia": {
    "Webhooks": {
      "Endpoints": {
        "search": {
          "Url": "https://search.example.com/hooks/aronia",
          "Secret": "whsec_…",
          "Events": ["entry.published", "entry.unpublished", "entry.visibilityChanged"],
          "Types": ["article"],
          "Include": "document",
          "Select": "heading,summary",
          "Visibility": "public"
        }
      }
    }
  }
}
```

Keep the secret out of the file: set `Aronia__Webhooks__Endpoints__search__Secret` in the environment instead.
