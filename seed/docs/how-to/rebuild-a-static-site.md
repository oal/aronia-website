A static front end renders published content at build time, so it needs a new build after content changes. This guide connects an Aronia event webhook to your build trigger: when a changeset publishes, the host posts a signed request to your endpoint, and your endpoint starts a build.

The site must read published content from the [Query API](aronia:$query-api), such as an Astro site using the [content layer loader](aronia:$js-client) or a custom static generator. You also need an HTTPS build trigger endpoint, such as a CI job, deploy hook, or build server.

## Create the webhook

Subscribe an `events` webhook to `changeset.published`. Publishing a changeset emits `changeset.published`, including scheduled publishes, plan runs, content migrations, and environment sync.

```sh
dotnet aronia webhooks create static-rebuild \
  --url https://builds.example.com/hooks/aronia \
  --event changeset.published \
  --header "Authorization: Bearer $BUILD_HOOK_TOKEN"
```

`--header` is optional and repeatable. Passing `--header` replaces any existing headers on the webhook; use `--no-headers` with `webhooks update` to clear them. The command prints the signing secret (`whsec_…`) once. Store it on your build service to verify deliveries (see [Events and webhook payloads](aronia:$events)). You can also manage webhooks in the admin or configuration; see [Webhooks](aronia:$webhooks).

Publishing a single entry directly from the shared draft emits `entry.published` instead of `changeset.published`. Unpublishing emits `entry.unpublished` and deleting emits `entry.deleted`. If editors publish directly from the shared draft, add `--event entry.published`, `--event entry.unpublished`, and `--event entry.deleted`, and trigger a build for those events too.

## Start a build from the delivery

Handle the webhook in your build service:

1. Verify the `webhook-id`, `webhook-timestamp`, and `webhook-signature` headers with the webhook's secret, and reject requests whose signature does not match. `verifyWebhook` from `@aronia-cms/client` does this in JavaScript; the [events reference](aronia:$events) has JavaScript and C# examples.
2. Trigger a build for the events you subscribed to. Ignore `webhook.test` messages if your receiver should not rebuild for tests, or accept them to test the path without publishing.
3. Return `2xx` as soon as you record or queue the build so the receiver responds before the default 10-second timeout. Deliveries are at-least-once and retry on failure, so use `webhook-id` to ignore duplicate triggers you already queued.

The payload includes the published `entries` and `cacheTags`. A full rebuild can ignore them, while a cache purge or partial rebuild can use `cacheTags`. For incremental builds, see [Build from the change feed](#build-from-the-change-feed).

## Build from published content

A full build reads every route and resolves each page:

```http
GET /api/query/v1/sites/main/routes?locale=en
GET /api/query/v1/sites/main/resolve?path=/about
```

Read as an anonymous visitor for public content, or pass a read token if the static site includes restricted pages. The [Query API reference](aronia:$query-api) covers listings, trees, selection, and auth. On Astro, the [content layer loader](aronia:$js-client) handles this automatically.

### Build from the change feed

To avoid rebuilding every page on each publish, keep a cursor and apply only changes:

1. On the first build, read every route and request the change feed with `since=latest` (`GET /api/query/v1/feed?site=main&since=latest`). That returns `{ "items": [], "next": "<cursor>", "more": false }`; save `next`.
2. On later builds, read the feed from the saved cursor. Apply each `upsert` by resolving the entry again, delete pages listed in `remove`, and save the new `next`. Follow `more` until it is `false`. If the host rejects the cursor with `badCursor` (for example, after a reset or a [move to another database server](aronia:$backups)), run a full build.
3. Pass a read token to include restricted pages; the feed applies the same visibility rules as other Query API reads.

[Headless front ends](aronia:$headless) explains static builds with the content layer loader, and the [Query API change feed](aronia:$query-api) lists the fields and cursor rules.

## Check it worked

1. Publish a changeset and confirm that the build starts.
2. Run `dotnet aronia webhooks deliveries <id>` to inspect recent deliveries, response statuses, and failures. Run `dotnet aronia webhooks test <id>` to send a signed `webhook.test` delivery without publishing.
3. If a delivery fails, check that the host can reach the URL, that it uses `https` outside development, and that the receiver responds within `Aronia:Webhooks:Timeout` (10 seconds by default). The [events reference](aronia:$events) covers retries and automatic disabling after repeated failures.
