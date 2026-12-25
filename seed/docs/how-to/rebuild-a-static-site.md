A static front end renders published content at build time, so it needs a new build after content changes. This guide connects an Aronia event webhook to your build trigger: when a changeset publishes, the host posts a signed request to your endpoint, and your endpoint starts a build.

The site must read published content from the [Query API](aronia:$query-api), such as an Astro site using the [content layer loader](aronia:$js-client) or a custom static generator. You also need an HTTPS build trigger endpoint, such as a CI job, deploy hook, or build server.

## Create the webhook

Subscribe an `events` webhook to `changeset.published`. Publishing a changeset emits `changeset.published`, including scheduled publishes. Plan runs and content migrations emit it only when they publish the changeset (`publish: true`); environment sync emits it only for a sync finish that publishes.

```sh
dotnet aronia webhooks create static-rebuild \
  --url https://builds.example.com/hooks/aronia \
  --event changeset.published \
  --header "Authorization: Bearer $BUILD_HOOK_TOKEN"
```

`--header` is optional and repeatable. Passing `--header` replaces any existing headers on the webhook; use `--no-headers` with `webhooks update` to clear them. The command prints the signing secret (`whsec_…`) once. Store it on your build service to verify deliveries (see [Events and webhook payloads](aronia:$events)). You can also manage webhooks in the admin or configuration; see [Webhooks](aronia:$webhooks).

Publishing a single entry directly from the shared draft emits `entry.published` instead of `changeset.published`. Unpublishing or deleting directly from the shared draft emits `entry.unpublished` or `entry.deleted`; recorded in a changeset, those changes are only recorded as `changeset.changeAdded` and emit `entry.*` when the changeset publishes. If editors publish directly from the shared draft, add `--event entry.published`, `--event entry.unpublished`, and `--event entry.deleted`, and trigger a build for those events too.

:::callout{tone=tip title="Subscribing to both kinds double-fires"}
A changeset publish emits both the per-entry `entry.*` events and then `changeset.published`, as separate deliveries with different `webhook-id`s, so subscribing to both double-fires for one publish. Coalesce by `changesetId` or accept duplicate builds.
:::

## Start a build from the delivery

Handle the webhook in your build service:

1. Verify the `webhook-id`, `webhook-timestamp`, and `webhook-signature` headers with the webhook's secret, and reject requests whose signature does not match. `verifyWebhook` from `@aronia-cms/client` does this in JavaScript; the [events reference](aronia:$events) has JavaScript and C# examples.
2. Trigger a build for the events you subscribed to. Ignore `webhook.test` messages if your receiver should not rebuild for tests, or accept them to test the path without publishing.
3. Return `2xx` as soon as you record or queue the build so the receiver responds before the default 10-second timeout. Deliveries are at-least-once and retry on failure, so use `webhook-id` to ignore duplicate triggers you already queued.

`changeset.published` deliveries carry the changed entries at `data.payload.entries`. Events deliveries carry `data.cacheTags`. A `webhook.test` delivery does not carry `data.cacheTags`.

`entry.published` payloads carry the parts, locales, and routes for that entry. `entry.unpublished` payloads carry `parts` and `locales`. The `parts` list names the locales that were unpublished, with `null` for the invariant part. The `locales` list names where the entry is still live. `entry.unpublished` payloads carry no routes. `entry.deleted` payloads carry only `type` and `site`.

A full rebuild can ignore them. A cache purge or partial rebuild can use `data.cacheTags`. For incremental builds, see [Build from the change feed](#build-from-the-change-feed).

## Build from published content

A full build reads every route and resolves each page. `routes` is paged: 50 per page by default, up to 500 with `limit`. Page through it with `limit` and `cursor` until `next` is null:

```http
GET /api/query/v1/sites/main/routes?locale=en&limit=500
GET /api/query/v1/sites/main/resolve?path=/about&locale=en
```

Read as an anonymous visitor for public content, or pass a read token if the static site includes restricted pages. The [Query API reference](aronia:$query-api) covers listings, trees, selection, and auth.

:::callout{tone=note title="The Astro loader builds public pages only"}
On Astro, the [content layer loader](aronia:$js-client) builds public pages only: it reads as a signed-out visitor regardless of the client's token and leaves restricted pages out, so a site with restricted pages needs a custom build path that reads with a token and a visitor instead of the loader.
:::

### Build from the change feed

To avoid rebuilding every page on each publish, keep a cursor and apply only changes:

1. On the first build, request the change feed with `since=latest` first (`GET /api/query/v1/feed?site=main&since=latest`), then read every route (paged, as above) and resolve each page. That returns `{ "items": [], "next": "<cursor>", "more": false }`; save `next`.
2. On later builds, read the feed from the saved cursor. Feed items carry only `kind`, `id`, `type`, `locale`, and `at` (no path), so look an `upsert`'s entry up by id to get its current URL before resolving it, and keep an id→path map from the full build to know which file a `remove` deletes. Save the new `next`. Follow `more` until it is `false`. If the host rejects the cursor with `badCursor` (for example, after a reset or a [move to another database server](aronia:$backups)), run a full build.
3. Pass a read token to include restricted pages; the feed applies the same visibility rules as other Query API reads.

[Headless front ends](aronia:$headless) explains static builds with the content layer loader, and the [Query API change feed](aronia:$query-api) lists the fields and cursor rules.

## Check it worked

1. Publish a changeset and confirm that the build starts.
2. Run `dotnet aronia webhooks deliveries <id>` to inspect recent deliveries, response statuses, and failures. Run `dotnet aronia webhooks test <id>` to send a signed `webhook.test` delivery without publishing.
3. If a delivery fails, check that the host can reach the URL, that it uses `https` outside development, and that the receiver responds within `Aronia:Webhooks:Timeout` (10 seconds by default). The [events reference](aronia:$events) covers retries and automatic disabling after repeated failures.
