Webhooks deliver signed HTTP `POST` notifications whenever events commit to Aronia's transactional event log. Use webhooks to purge front-end caches on publish or integrate external services when you do not want to run custom C# [event handlers](aronia:$event-handlers) inside the CMS host.

## Two webhook kinds

| Kind | Purpose |
|---|---|
| `events` (default) | Delivers matching lifecycle events (such as `entry.published`, `entry.*`, `changeset.published`, or `*`), optionally filtered by site, content type, and locale. Run `dotnet aronia webhooks events` to list every available event type. |
| `revalidate` | Delivers cache tags from publishes, unpublishes, deletes, moves, `schema.applied`, `content.reset`, and other tag-carrying events, batched up to `Aronia:Webhooks:MaxTagsPerDelivery` (default `250`). See [Revalidation deliveries](#revalidation-deliveries) below. |

### Revalidation deliveries

Individual entry events of a changeset publish are excluded from separate `revalidate` deliveries because their tags ride on `changeset.published`.

Headless front-end adapters (`@aronia-cms/astro`, `@aronia-cms/tanstack-start`) expose `/__aronia/revalidate` to verify these deliveries and purge only the affected pages when a revalidate secret is configured (`ARONIA_REVALIDATE_SECRET` or `revalidateSecret`); without one, the route answers `404`. In the delivered tags, `s:{site}` means the whole site, and `x:{site}` is an ordinary tag emitted by every publish that can change the site's content so pages whose tags were collapsed over the budget are purged too.

The [events reference](aronia:$events) lists every event type with its payload and shows the exact body each kind delivers.

Manage webhooks from `/admin` → System → Webhooks, through the [CLI](aronia:$cli), or declaratively in configuration under `Aronia:Webhooks:Endpoints`:

```sh
dotnet aronia webhooks create revalidate \
  --kind revalidate \
  --url https://www.example.com/__aronia/revalidate
```

To send a receiver's API key or other custom headers, pass repeatable `--header "Name: value"` options (each value is split at the first colon and trimmed). Passing `--header` replaces any existing headers on the webhook; use `dotnet aronia webhooks update <id> --no-headers` to clear them. Custom headers are bound to the target origin: if you change the URL's scheme, host, or port, pass the headers again or clear them, or the update is refused.

Header values must be single-line ASCII text; Aronia refuses values with line breaks and restricted request header names such as `Content-Language` or `Allow`. Aronia never prints header values, though values passed on the command line remain in your shell history. Webhooks declared in configuration cannot set custom headers.

```sh
dotnet aronia webhooks create site-rebuild \
  --url https://builds.example.com/hooks/aronia \
  --event changeset.published \
  --header "Authorization: Bearer $BUILD_HOOK_TOKEN"
```

[Rebuild a static site when content is published](aronia:$rebuild-static-site) shows this webhook in a full setup.

## Document payloads

Only events with a published or draft document source embed the affected entry document, so the receiver does not have to call back into the CMS; other entry events, such as unpublishes, deletes, and discarded drafts, carry `document: null` instead.

```sh
dotnet aronia webhooks create search-sync \
  --url https://hooks.example.com/articles \
  --event entry.published \
  --type article \
  --include document \
  --where '{"publishedOn":{"gte":"2026-01-01"}}' \
  --select 'heading,summary,publishedOn,author{name}'
```

- `--include document` attaches the published or draft document matching the event, read at dispatch by the actor who last saved the webhook's settings and re-checked against that actor's rights on each send (restricted fields are omitted automatically, but a reader without `content.read`, or who can no longer act, withholds the whole document: `documentWithheld`, ids only). Re-enabling alone does not change the reader. A webhook declared in configuration has no such actor: it reads documents as the system, so set both `Include: document` and `Visibility: public` to deliver only what the public can read.
- `--where` applies [Query API](aronia:$query-api) filter predicates so only matching documents trigger a delivery.
- `--select` shapes the embedded document payload.

The [events reference](aronia:$events) describes the delivery's `document` and `documentReason`, one delivery per locale, and the `visibility: public` option.

## Signatures and verification

Aronia signs every delivery following the [Standard Webhooks](https://www.standardwebhooks.com) specification, so existing Standard Webhooks libraries verify deliveries out of the box. Every request includes three headers:

| Header | Value |
|---|---|
| `webhook-id` | Unique message ID, unchanged across retries, for receiver idempotency. |
| `webhook-timestamp` | Unix timestamp in seconds. |
| `webhook-signature` | `v1,<base64>`, computed as HMAC-SHA256 over `{webhook-id}.{webhook-timestamp}.{body}` using the raw secret bytes (the base64 portion after `whsec_`). |

The signing secret is printed once when a webhook is created.

:::callout{tone=warning title="Verify the signature and the timestamp"}
Always verify both the signature and that `webhook-timestamp` falls within a short tolerance window (such as 5 minutes) to reject replayed requests.
:::

See the [events reference](aronia:$events) for C# and JavaScript verification examples (`verifyWebhook` from `@aronia-cms/client`).

## Retries, failures, and safety

The worker role reads from the append-only event log and delivers webhooks at least once with exponential backoff. By default, it retries up to `Aronia:Webhooks:MaxAttempts` (`8`) with a per-attempt timeout of `Aronia:Webhooks:Timeout` (`10` seconds, covering the request and the response read).

If an endpoint accumulates `Aronia:Webhooks:FailureThreshold` consecutive failures (default `20`) spanning `Aronia:Webhooks:FailurePeriod` (default `24 hours`), Aronia disables it automatically. From the CLI, you can inspect failed deliveries (`dotnet aronia webhooks deliveries <id>`), test connectivity (`dotnet aronia webhooks test <id>`), redeliver a failed message (`dotnet aronia op webhooks.redeliver`), and re-enable the endpoint (`dotnet aronia webhooks update <id> --enabled true`).

Webhook deliveries cannot target the Authoring API; Aronia refuses those requests.

Outside `development`, webhook URLs must use `https` and cannot target loopback or private network addresses unless `Aronia:Webhooks:AllowPrivateTargets` is enabled, or `Aronia:Webhooks:Endpoints:{name}:AllowPrivateTargets` for one webhook from configuration.

Restoring a production database into staging or local development automatically suppresses outbound webhook deliveries until `dotnet aronia env adopt` is run. Outside production, adopting disables restored API webhooks and drops unsent deliveries. Restoring into a production host does not suppress outbound webhook deliveries. Adopting there only re-stamps the database, without disabling webhooks or dropping unsent deliveries.
