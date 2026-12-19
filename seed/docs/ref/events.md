Every change in Aronia appends an event to the event log, in the same transaction as the change. [Event handlers](aronia:$event-handlers) read the log in your own C# code, and [webhooks](aronia:$webhooks) deliver it over HTTP. This page lists every event type, its payload, how filters match events, and the exact bodies, headers, and signatures of webhook deliveries.

`dotnet aronia webhooks events` (the `events.types` operation) prints the same list of types from the running host, with each type's label, retention class, and document source.

## The event record

Each event in the log is an `EventRecord` (namespace `Aronia.Events`):

| Field | JSON | What it holds |
|---|---|---|
| `Id` | `id` | The event's ID (a UUIDv7). An event handler's idempotency key and a webhook's message ID are derived from it. |
| `Type` | `type` | The event type, `{area}.{verb}`, such as `entry.published`. |
| `Retention` | | `Draft` (kept 90 days, `Aronia:Retention:DraftEvents`) or `Audit` (kept for good). |
| `EntryId` | `entryId` | The entry the event is about, or null. |
| `ChangesetId` | `changesetId` | The changeset the event belongs to, or null. For a draft event, null means the shared draft. |
| `Actor` | `actor` | Who acted: `{ "kind": "user" \| "service" \| "system", "id", "client" }`. A change made by a job an event handler queued also has `origin`, the handler's name. |
| `Payload` | `payload` | The type's payload, below. |
| `CacheTags` | `cacheTags` | The cache tags the change purges, in the [Query API's](aronia:$query-api) tag format (`e:{id}`, `l:{site}:{type}:{locale}`, `r:{site}:{locale}`, `a:{id}`, `s:{site}`). Empty for events that change nothing a reader sees. |
| `At` | `at` | When it happened, in UTC (RFC 3339, `2027-03-01T09:00:00Z`). |

An event handler gets a `LoggedEvent`: the record as `e.Event`, plus its place in the log (`Position`, `TxId`). `e.Payload<T>()` reads the payload as one of the records below; for any other contract, `e.Payload(jsonTypeInfo)` reads it with your own source-generated context, and `e.Event.Payload` is the raw `JsonObject`.

Payloads are a public contract: members are added over time, never renamed or removed. Read them tolerantly (ignore members you don't know).

## Event types

The document column says which document a delivery includes when its webhook has `include: document` (see [Documents in deliveries](#documents-in-deliveries)): the entry's published document, its draft in the event's layer, or none. Only entry events (those with a document column) allow `include`, `where`, and `select`.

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
| `entry.draftRebased` | A publish changed the published version under a draft: fields it set to the draft's values left the draft, fields it changed otherwise got conflict markers. | Draft | Draft | `DraftRebasedPayload` |
| `entry.moved` | A tree page moved: in its draft (no routes yet), or when the move was published. | Audit | Published | `EntryMovedPayload` |
| `entry.visibilityChanged` | An entry's own or effective visibility changed. A page's change also emits one for each descendant whose effective visibility changed. | Audit | Published | `EntryVisibilityChangedPayload` |
| `entry.checkpointSaved` | An explicit save (or a review request) copied a part's draft to a checkpoint. | Draft | Draft | `CheckpointSavedPayload` |
| `entry.draftDiscarded` | A part's draft was thrown away (kept as a checkpoint). | Draft | None | `DraftDiscardedPayload` |
| `draft.leaseTakenOver` | Someone took over the edit lease on a part from another editor. | Draft | None | `LeaseTakenOverPayload` |

### Changesets

| Type | Emitted when | Retention | Document | Payload |
|---|---|---|---|---|
| `changeset.created` | A changeset is created. | Audit | | `ChangesetPayload` |
| `changeset.updated` | Its title or description changed. | Audit | | `ChangesetPayload` |
| `changeset.entryAdded` | Parts of an entry were forked into the changeset. | Audit | Draft | `ChangesetEntryPayload` |
| `changeset.entryRemoved` | Parts of an entry (or the whole entry) were removed from the changeset. | Audit | None | `ChangesetEntryPayload` |
| `changeset.changeAdded` | A structural change (a create, move, unpublish, delete, restore, or visibility change) was recorded in the changeset. | Audit | Draft | `ChangesetChangePayload` |
| `changeset.scheduled` | It was scheduled to publish. | Audit | | `ChangesetPayload` |
| `changeset.unscheduled` | Its schedule was removed. | Audit | | `ChangesetPayload` |
| `changeset.published` | It was published. | Audit | | `ChangesetPublishedPayload` |
| `changeset.failed` | A scheduled changeset couldn't publish when it came due. It keeps its drafts. | Audit | | `ChangesetFailedPayload` |
| `changeset.abandoned` | It was abandoned. | Audit | | `ChangesetPayload` |
| `changeset.reviewRequested` | A review was requested. | Audit | | `ChangesetReviewPayload` |
| `changeset.approved` | A reviewer approved it. | Audit | | `ChangesetReviewPayload` |
| `changeset.rejected` | A reviewer asked for changes. | Audit | | `ChangesetReviewPayload` |
| `changeset.approvalDropped` | An approval stopped counting: the content changed, or the approver's credentials were revoked. | Audit | | `ChangesetReviewPayload` |

### Schema, environment and system

| Type | Emitted when | Retention | Payload |
|---|---|---|---|
| `schema.planApproved` | A schema plan that needs approval was approved. | Audit | `SchemaPlanApprovedPayload` |
| `schema.applied` | A schema plan was applied. | Audit | `SchemaAppliedPayload` |
| `operation.refused` | The access policy refused an operation (a missing permission or scope). | Audit | `OperationRefusedPayload` |
| `graphql.documentsRegistered` | Persisted GraphQL documents were registered. | Audit | `GraphQLDocumentsPayload` |
| `environment.adopted` | A restored database was adopted (`dotnet aronia env adopt`). | Audit | `EnvironmentAdoptedPayload` |
| `sync.applied` | [Environment sync](aronia:$sync) wrote a page of another environment's changes, or finished a sync changeset. | Audit | `SyncAppliedPayload` |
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

None of these contain a secret.

## Payloads

Fields are listed by their JSON names; the C# records use the same names in PascalCase. A `locale` of `null` on a part means the invariant part (the fields that aren't localized). The records in `Aronia.Events` are read with `e.Payload<T>()`; the others live alongside their operations, in the namespace given.

### Entry payloads (`Aronia.Events`)

- **`EntryCreatedPayload`**: `type`, `site`, `parent` (the tree parent, or null), `locale`.
- **`DraftSavedPayload`**: `locale`, `revision`, `changedFields` (the fields the draft changes relative to its base), `fields` (the top-level fields this write changed).
- **`VariantCreatedPayload`**: `locale`, `from` (the locale it was copied from, or null).
- **`EntryPublishedPayload`**: `type`, `site`, `parts` (each `{ locale, version, number, changedFields }`), `locales` (where the entry is live now), `routes` (each `{ site, locale, path }`), `moved` (IDs of entries whose URLs moved with it).
- **`EntryUnpublishedPayload`**: `type`, `site`, `parts` (the locales unpublished, null for the invariant part), `locales` (where it is still live).
- **`EntryLifecyclePayload`**: `type`, `site`.
- **`DraftRebasedPayload`**: `locale`, `revision`, `dropped` (fields that left the draft), `conflicts` (fields that got a conflict marker), `viewChanged`.
- **`EntryMovedPayload`**: `type`, `site`, `parent` (null for a root), `routes`, `moved`.
- **`EntryVisibilityChangedPayload`**: `type`, `site`, `visibility` (the entry's own: `["public"]`, `["signedIn"]`, or group names), `effective` (requirements that must all hold, each a list of names any one of which admits a reader; empty for public).
- **`CheckpointSavedPayload`**: `locale`, `version`, `number`, `reason`, `note`.
- **`DraftDiscardedPayload`**: `locale`, `changedFields`, `checkpoint` (the checkpoint holding the discarded draft).
- **`LeaseTakenOverPayload`**: `locale`, `from` (the actor who held the lease), `since`. The event's actor is the new holder.

### Changeset payloads

- **`ChangesetPayload`** (`Aronia.Events`): `title`, `kind` (`named`, `agent`, `migration`, `sync`), `state`, `version`, `publishAt`, `owner` (the owning actor and client). An agent's changeset has an empty title.
- **`ChangesetEntryPayload`** (`Aronia.Events`): `entry`, `parts` (locales, null for the invariant part), `from` (`published` or `shared`, what the parts were forked from; null on removal).
- **`ChangesetChangePayload`** (`Aronia.Events`): `entry`, `kind` (`create`, `move`, `unpublish`, `delete`, `restore`, `visibility`), `locale`.
- **`ChangesetPublishedPayload`** (`Aronia.Events`): `title`, `contentHash`, `entries`, `kind`, `owner`. Each item of `entries` is `{ entry, type, published, unpublished, lifecycle, locales }`: the parts published (as in `entry.published`), the locales unpublished, the entry's lifecycle (`active` or `deleted`), and where it is live now.
- **`ChangesetFailedPayload`** (`Aronia.Events`): `title`, `code`, `reason`, `places` (up to 100 `{ pointer, code, entry, locale }` objects), `kind`, `owner`. Legacy `detail` is stripped from webhook deliveries.
- **`ChangesetReviewPayload`** (`Aronia.Operations.Changesets`): `title`, `contentHash` (what was reviewed), `method` (how the approver stepped up), `comment`, `kind`, `owner`.

### Schema, environment and system payloads

- **`SchemaPlanApprovedPayload`** (`Aronia.Operations.Schema`): `planHash`, `fromHash`, `toHash`, `method`.
- **`SchemaAppliedPayload`** (`Aronia.Events`): `revision`, `fromHash`, `toHash`, `steps` (the plan's steps).
- **`OperationRefusedPayload`** (`Aronia.Events`): `operation` (its name, such as `entries.publish`), `reason`.
- **`GraphQLDocumentsPayload`** (`Aronia.Operations.GraphQL`): `ids`, `operations`.
- **`EnvironmentAdoptedPayload`** (`Aronia.Operations`): `id`, `name`, `kind` (the new identity), `previousId`, `previousName`, `previousKind`, and what adopting turned off: `webhooksDisabled`, `deliveriesDropped`, `jobRunsFailed`, `recoveryRequestsCleared`, `tokensRevoked`, `connectionsRevoked`, `sessionsEnded`, `clientSecretsCleared`, `linksExpired` (all zero on a production host).
- **`SyncAppliedPayload`** (`Aronia.Sync`): `source`, `direction`, `step`, `sourceId`, `changeset`, `written`, `conflicts`, `cursor`.
- **`ContentResetPayload`** (`Aronia.Operations`): `entries` (how many were deleted), `syncSources`, `deliveriesDropped`.

### People, token and client payloads

- **`TokenPayload`** (`Aronia.Operations.Tokens`): `token`, `kind`, `name`, `user`, `client`, `scopes`, `site`.
- **`AuthorizationPayload`** (`Aronia.Operations.Users`): `authorization`, `user`, `clientId`, `client`, `scopes`, `audience`.
- **`ClientPayload`** (`Aronia.Operations.Tokens`): `client`, `kind`, `name`, `roles`, `scopes`, `redirectUris`.
- **`UserInvitedPayload`** (`Aronia.Operations.Users`): `user`, `email`, `roles`, `expiresAt`, `delivery` (`link` when the link was handed to the inviter, null when it was emailed).
- **`UserSignedUpPayload`** (`Aronia.Operations.Users`): `user`, `method` (how they sign in now), `revokedOthers` (on recovery: whether their other passkeys and sign-ins were ended).
- **`UserProvisionedPayload`** (`Aronia.Operations.Users`): `user`, `provider`.
- **`UserPasskeyPayload`** (`Aronia.Operations.Users`): `user`, `passkey`, `name`.
- **`UserRolesChangedPayload`** (`Aronia.Operations.Users`): `user`, `source` (`assigned` or `provider:{name}`), `roles`, `added`, `removed`, and `grants` (with their limits) when a grant before or after is limited.
- **`UserPreferencesChangedPayload`** (`Aronia.Operations.Users`): `user`, `language`.
- **`UserDisabledPayload`** (`Aronia.Operations.Users`): `user`, `tokens`, `connections`, `sessions` (how many were revoked with it).
- **`UserPayload`** (`Aronia.Operations.Users`): `user`.
- **`UserRecoveryLinkPayload`** (`Aronia.Operations.Users`): `user`, `delivery` (`email` or `link`), `expiresAt`.

Deleting a user replaces their ID with a pseudonym in the actor of their events and in the payloads that name them.

## How filters match

Event handlers (`EventHandlerDefinition`) and webhooks take the same filters, and match them the same way:

- **Events:** an exact type (`entry.published`), a prefix (`entry.*`), or `*` for every type. An event must match one of them.
- **Sites:** the event's site is the payload's `site`. An event whose payload names no site passes.
- **Types:** the event's content types are the payload's `type`, plus the `type` of each item in `entries` (a `changeset.published` names the types of every entry it published). An event that names no content type passes.
- **Locales:** the event's locales are the payload's `locale` and `locales`. An event that names no locale passes.

An empty filter matches everything, so a filter narrows only events that include the field it checks. For example, a webhook for `*` with `Types = ["article"]` still receives every user event, every token event, and every changeset event except `changeset.published` (whose entries name their types), because those events name no content type. Subscribe to the event types you want as well as filtering them.

A webhook gets only events that happened after it was created. An event handler starts where its `StartAt` says (see [Event handlers](aronia:$event-handlers)).

## Changeset publishes

Every publish of a changeset writes one event per changed entry (`entry.published`, `entry.unpublished`, `entry.deleted`, `entry.restored`, `entry.moved`, `entry.visibilityChanged`), each with the changeset's `changesetId`, and then one `changeset.published` that lists every entry and includes the cache tags of the whole publish. Publishing one entry directly (`entries.publish`) writes its entry events with no `changesetId`.

- **Events webhooks and event handlers** get each entry event and the `changeset.published` event, as their filters match them.
- **Revalidate webhooks** skip entry events that have a `changesetId`, and send the `changeset.published` event's tags instead, so one publish is one revalidation (in parts, if it has many tags).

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
    "cacheTags": ["e:0195f3a1-0c2b-7a10-9d4e-1f2a3b4c5d6e", "l:main:article:en"],
    "visibility": []
  }
}
```

`timestamp` is the event's time. `data` holds the event record and, for an entry event, `visibility`: the entry's effective visibility when the event was dispatched. `visibility` is a list of requirements that must all hold, where each requirement is a list of names any one of which admits a reader. It is `[]` for public, or `null` when the entry no longer exists. A receiver that builds a public index can drop anything that isn't `[]`.

### Documents in deliveries

A webhook with `include: document` gets one delivery per event and locale, with message ID `msg_{event id}_{locale}` (the event ID without hyphens). Its `data` adds:

- `locale`: the locale of this delivery. An event that names locales is sent for those (the webhook's `Locales` filter applies); one that names none is sent for every locale of the entry's site.
- `document`: `{ "source": "published" | "draft", "layer", "version", "locale", "body" }`, or null. `layer` is `shared` or the changeset's ID for a draft, null for a published document. `body` is the document as the Query API returns it, shaped by the webhook's `select`.
- `documentReason`, when an entry event whose type has a document includes none: `documentGone` (there is no document in that source and locale anymore) or `documentWithheld` (the webhook's reader can't read it).

The document is read when the event is dispatched, with the permissions of the user who last created or updated the webhook, so fields they can't see are omitted. A webhook declared in configuration reads as the system. With `where`, an event whose document doesn't match isn't delivered; an event without a document to check (an unpublish, a delete) is delivered with IDs only, so the receiver can remove what it holds.

A `where` the Query API would refuse, such as a number compared with a text field, is refused when you create or update a webhook, and stops the host from starting when it is in configuration. A webhook stored earlier with a `where` that is refused now sends its events with IDs only, with a warning.

With `visibility: public`, a delivery includes only what an anonymous reader can read. Drafts are never included, and fields with a visibility restriction are omitted from `body`. An event about an entry the public can't read goes out with `payload: null`, empty `cacheTags`, no document, and `documentReason: documentWithheld`.

### Revalidate webhooks

A revalidate webhook gets every event that includes cache tags (a direct publish, a changeset publish, a schema change, a content reset), except the entry events of a changeset publish. It ignores the `Events`, `Sites`, `Types`, and `Locales` filters. Its type is always `aronia.revalidate`:

```json
{
  "type": "aronia.revalidate",
  "timestamp": "2027-03-01T09:00:00Z",
  "data": {
    "tags": ["e:0195f3a1-0c2b-7a10-9d4e-1f2a3b4c5d6e", "l:main:article:en", "r:main:en"],
    "event": { "id": "0195f3a2-5b1c-7d2e-8f3a-4b5c6d7e8f90", "type": "changeset.published", "at": "2027-03-01T09:00:00Z" },
    "part": 1,
    "parts": 1
  }
}
```

An event with more tags than `Aronia:Webhooks:MaxTagsPerDelivery` (default 250) is split into several deliveries numbered by `part` of `parts`, with message IDs `msg_{event id}_{part}` (the event ID without hyphens). An event sent in one delivery has no `_{part}`. The front-end adapters' `/__aronia/revalidate` route, `createRevalidateHandler` from `@aronia-cms/client`, verifies these and purges the tags (see [Headless front ends](aronia:$headless)).

### Test messages

`dotnet aronia webhooks test <id>` sends `{ "type": "webhook.test", "timestamp", "data": { "webhook", "name" } }` to either kind, signed the same way.

## Headers

| Header | Value |
|---|---|
| `Content-Type` | `application/json; charset=utf-8` |
| `User-Agent` | `Aronia-Webhooks/1.0` |
| `webhook-id` | The message ID. The same on every retry and redelivery, so a receiver can drop duplicates. |
| `webhook-timestamp` | The time of this attempt, in Unix seconds. |
| `webhook-signature` | `v1,` and the base64 signature. Receivers should accept any of several space-separated signatures. |

A webhook's own `Headers` (an API key the receiver wants, say) are added to each request. They can't be named `webhook-*` or `Content-Type`.

## Verify a delivery

The signature is HMAC-SHA256 over `{webhook-id}.{webhook-timestamp}.{body}`, keyed by the secret's bytes: the base64 after the `whsec_` prefix, decoded. Check it over the raw body, before parsing it, and reject a `webhook-timestamp` more than five minutes from now, so an old message can't be replayed. Any Standard Webhooks library does both.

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

Any `2xx` response is a success; anything else, or no response within `Aronia:Webhooks:Timeout` (default 10 seconds), is a failed attempt. Redirects aren't followed. The first 2 KB of each response are kept with the delivery (`dotnet aronia webhooks deliveries <id>`).

After a failed attempt the delivery waits 30 seconds, doubling with each attempt (60, 120, 240 …, at most 6 hours), give or take 10%. After `Aronia:Webhooks:MaxAttempts` attempts (default 8) it is dead. `webhooks.redeliver` (`dotnet aronia op webhooks.redeliver`) sends a delivery again, a dead one too, with the same message ID. A webhook whose consecutive failures reach `Aronia:Webhooks:FailureThreshold` (default 20) over at least `Aronia:Webhooks:FailurePeriod` (default 24 hours) is disabled.

Delivery is at least once, and messages can arrive out of order when an earlier one is being retried. Use `webhook-id` to drop duplicates and the event's `at` to order them.

## Endpoint options

A webhook is created through `webhooks.create` (the CLI's `dotnet aronia webhooks create`, the admin's System → Webhooks), or declared in configuration under `Aronia:Webhooks:Endpoints:{name}`. A webhook from configuration is created or updated at startup, removed when it leaves the configuration, and read-only through the API.

| Option | Configuration | CLI | What it does |
|---|---|---|---|
| Name | The key `{name}` | `<name>` | Unique, at most 100 characters. |
| `Url` | `Url` | `--url` | Where deliveries go. Outside `development` it must be `https` and can't be a private or loopback address, unless `Aronia:Webhooks:AllowPrivateTargets` allows it. |
| `Kind` | `Kind` | `--kind` | `events` (the default) or `revalidate`. |
| `Events` | `Events` | `--event` | The event types an `events` webhook gets: exact, `prefix.*`, or `*`. Required through the API; `*` when omitted from configuration. Ignored for `revalidate`. |
| `Sites`, `Types`, `Locales` | Same names | `--site`, `--type`, `--locale` | Filters, matched as in [How filters match](#how-filters-match). |
| `Headers` | | | Extra request headers, through the API only. |
| `Secret` | `Secret` (required) | | `whsec_` and the base64 of at least 24 bytes. Generated when omitted through the API, and returned once. |
| `Include` | `Include` | `--include` | `document`: each delivery includes the document its event is about. Only for an `events` webhook whose event patterns all match entry events. |
| `Where` | `Where` (JSON as a string) | `--where` | The Query API's `where`: only events whose document matches are delivered. Needs `Include`. |
| `Select` | `Select` | `--select` | The Query API's `select` for the document's `body`. Needs `Include`. |
| `Visibility` | `Visibility` | | `public`: deliver only what an anonymous reader can read. Needs `Include`. Through the API, set it with `dotnet aronia op webhooks.create`. |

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
