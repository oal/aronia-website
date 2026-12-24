Webhooks deliver signed HTTP `POST` notifications whenever events commit to Aronia's transactional event log. Use webhooks to purge front-end caches on publish or integrate external services when you do not want to run custom C# [event handlers](aronia:$event-handlers) inside the CMS host.

## Two webhook kinds

| Kind | Purpose |
|---|---|
| `events` (default) | Delivers matching lifecycle events (such as `entry.published`, `entry.*`, `changeset.published`, or `*`), optionally filtered by site, content type, and locale. Run `dotnet aronia webhooks events` to list every available event type. |
| `revalidate` | Delivers affected cache tags on every publish, schema change, or `content.reset`, batched up to `Aronia:Webhooks:MaxTagsPerDelivery` (default `250`). Headless front-end adapters (`@aronia-cms/astro`, `@aronia-cms/tanstack-start`) expose `/__aronia/revalidate` to verify these deliveries and purge only the affected pages. `s:{site}` in the tags means the whole site; `x:{site}` is an ordinary tag emitted by every publish that can change the site's content, so pages whose tags were collapsed over the budget are purged too. |

The [events reference](aronia:$events) lists every event type with its payload and shows the exact body each kind delivers.

Manage webhooks from `/admin` → System → Webhooks, through the [CLI](aronia:$cli), or declaratively in configuration under `Aronia:Webhooks:Endpoints`:

```sh
dotnet aronia webhooks create revalidate \
  --kind revalidate \
  --url https://www.example.com/__aronia/revalidate
```

To send a receiver's API key or other custom headers, pass repeatable `--header "Name: value"` options (each value is split at the first colon and trimmed). Passing `--header` replaces any existing headers on the webhook; use `dotnet aronia webhooks update <id> --no-headers` to clear them. Header values go only to the server they were given for: when you change the URL's scheme, host, or port, give the headers again or clear them, or the update is refused. A header value is one line of ASCII text; Aronia refuses values with line breaks, and names that a request cannot carry, such as `Content-Language` or `Allow`. Aronia never prints header values, though values passed on the command line remain in your shell history. Webhooks declared in configuration cannot set custom headers.

```sh
dotnet aronia webhooks create site-rebuild \
  --url https://builds.example.com/hooks/aronia \
  --event changeset.published \
  --header "Authorization: Bearer $BUILD_HOOK_TOKEN"
```

[Rebuild a static site when content is published](aronia:$rebuild-static-site) shows this webhook in a full setup.

## Document payloads

Entry-event webhooks can embed the full affected entry document at delivery time so the receiver does not have to call back into the CMS:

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

| Header | Value |
|---|---|
| `webhook-id` | Unique message ID, unchanged across retries, for receiver idempotency. |
| `webhook-timestamp` | Unix timestamp in seconds. |
| `webhook-signature` | `v1,<base64>`, computed as HMAC-SHA256 over `{webhook-id}.{webhook-timestamp}.{body}` using the raw secret bytes (the base64 portion after `whsec_`). |

The signing secret is printed once when a webhook is created. Always verify both the signature and that `webhook-timestamp` falls within a short tolerance window (such as 5 minutes) to reject replayed requests. See the [events reference](aronia:$events) for C# and JavaScript verification examples (`verifyWebhook` from `@aronia-cms/client`).

## Retries, failures, and safety

The worker role reads from the append-only event log and delivers webhooks at least once with exponential backoff. By default, it retries up to `Aronia:Webhooks:MaxAttempts` (`8`) with a per-request timeout of `Aronia:Webhooks:Timeout` (`10` seconds).

If an endpoint accumulates `Aronia:Webhooks:FailureThreshold` consecutive failures (default `20`) spanning `Aronia:Webhooks:FailurePeriod` (default `24 hours`), Aronia disables it automatically. From the CLI, you can inspect failed deliveries (`dotnet aronia webhooks deliveries <id>`), test connectivity (`dotnet aronia webhooks test <id>`), redeliver a failed message (`dotnet aronia op webhooks.redeliver`), and re-enable the endpoint (`dotnet aronia webhooks update <id> --enabled true`).

A delivery cannot call the Authoring API: Aronia refuses such a request.

Outside `development`, webhook URLs must use `https` and cannot target loopback or private network addresses unless `Aronia:Webhooks:AllowPrivateTargets` is enabled, or `Aronia:Webhooks:Endpoints:{name}:AllowPrivateTargets` for one webhook from configuration.

Restoring a production database into staging or local development automatically suppresses outbound webhook deliveries until `dotnet aronia env adopt` is run. Outside production, adopting disables restored API webhooks and drops unsent deliveries.
