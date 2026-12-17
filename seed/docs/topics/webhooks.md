Webhooks deliver signed HTTP `POST` notifications whenever events commit to Aronia's transactional event log. Use webhooks to purge front-end caches on publish or integrate external services when you do not want to run custom C# [event handlers](aronia:$event-handlers) inside the CMS host.

## Two webhook kinds

- **`events` (default):** Delivers matching lifecycle events (such as `entry.published`, `entry.*`, `changeset.published`, or `*`), optionally filtered by site, content type, and locale. Run `dotnet aronia webhooks events` to list every available event type.
- **`revalidate`:** Delivers the affected cache tags on every publish (and on a schema change or `content.reset`), batched up to `Aronia:Webhooks:MaxTagsPerDelivery` (default 250). Headless front-end adapters (`@aronia-cms/astro`, `@aronia-cms/tanstack-start`) expose `/__aronia/revalidate` to verify these deliveries and purge only the affected pages.

The [events reference](aronia:$events) lists every event type with its payload, and shows the exact body each kind delivers.

Manage webhooks from `/admin` → System → Webhooks, through the [CLI](aronia:$cli), or declaratively in configuration under `Aronia:Webhooks:Endpoints`:

```sh
dotnet aronia webhooks create revalidate \
  --kind revalidate \
  --url https://www.example.com/__aronia/revalidate
```

## Document payloads

Entry-event webhooks can include the full affected entry document at delivery time rather than forcing the receiver to call back into the CMS:

```sh
dotnet aronia webhooks create search-sync \
  --url https://hooks.example.com/articles \
  --event entry.published \
  --type article \
  --include document \
  --where '{"publishedOn":{"gte":"2026-01-01"}}' \
  --select 'heading,summary,publishedOn,author{name}'
```

- `--include document` attaches the published or draft document matching the event, read at delivery time using the permissions of the user who last created or updated the webhook (restricted fields are omitted automatically). A webhook declared in configuration has no such user: it reads documents as the system, so set its `Visibility` to `public` to deliver only what the public can read.
- `--where` applies [Query API](aronia:$query-api) filter predicates so only matching documents trigger a delivery.
- `--select` shapes the embedded document payload.

The [events reference](aronia:$events) describes the delivery's `document` and `documentReason`, one delivery per locale, and the `visibility: public` option.

## Signatures and verification

Aronia signs every delivery following the [Standard Webhooks](https://www.standardwebhooks.com) specification, so existing Standard Webhooks libraries verify deliveries out of the box. Every request includes three headers:

- `webhook-id` — Unique message ID (unchanged across retries, for receiver idempotency).
- `webhook-timestamp` — Unix timestamp in seconds.
- `webhook-signature` — `v1,<base64>`, computed as HMAC-SHA256 over `{webhook-id}.{webhook-timestamp}.{body}` using the raw secret bytes (the base64 portion after the `whsec_` prefix).

The signing secret is printed once when a webhook is created. Always verify both the signature and that `webhook-timestamp` falls within a short tolerance window (such as 5 minutes) to reject replayed requests. The [events reference](aronia:$events) has verification code for C# and JavaScript (`verifyWebhook` from `@aronia-cms/client`).

## Retries, failures, and safety

- **Delivery guarantees:** Webhooks read from the append-only event log in the worker role, providing at-least-once delivery with exponential backoff up to `Aronia:Webhooks:MaxAttempts` (default 8) and a per-request timeout of `Aronia:Webhooks:Timeout` (default 10 seconds).
- **Circuit breaking:** If an endpoint accumulates `Aronia:Webhooks:FailureThreshold` consecutive failures (default 20) that also span `Aronia:Webhooks:FailurePeriod` (default 24 hours), Aronia automatically disables it. Inspect failed deliveries with `dotnet aronia webhooks deliveries <id>`, test connectivity with `dotnet aronia webhooks test <id>`, redeliver a failed message with `dotnet aronia op webhooks.redeliver`, and re-enable via `dotnet aronia webhooks update <id> --enabled true`.
- **SSRF protection:** Outside `development`, webhook URLs must use `https` and cannot target loopback or private network addresses unless `Aronia:Webhooks:AllowPrivateTargets` is explicitly enabled.
- **Restored databases:** Restoring a production database into staging or local development automatically suppresses outbound webhook deliveries until `dotnet aronia env adopt` is run (and outside production, adopting disables restored API webhooks and drops unsent deliveries).
