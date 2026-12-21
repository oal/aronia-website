A static front end renders published content at build time, so it needs a new build after content changes. This guide connects an Aronia event webhook to your build trigger: when a changeset publishes, the host posts a signed request to your endpoint, and your endpoint starts a build.

The site must read published content from the [Query API](aronia:$query-api), such as one built with the [Astro content layer loader](aronia:$js-client) or your own generator. The build trigger must be an HTTPS endpoint that can start a build (a CI job, a deploy hook, or your own server).

## Create the webhook

Subscribe an `events` webhook to `changeset.published`. A changeset publish emits one such event, including scheduled publishes, plan runs, content migrations, and environment sync.

```sh
dotnet aronia webhooks create static-rebuild \
  --url https://builds.example.com/hooks/aronia \
  --event changeset.published \
  --header "Authorization: Bearer $BUILD_HOOK_TOKEN"
```

`--header` is optional and repeatable; the headers given replace the webhook's existing set (use `--no-headers` with `webhooks update` to clear them). The command prints the signing secret (`whsec_…`) once. Store it on the build service to verify deliveries, as [Events and webhook payloads](aronia:$events) describes. The [Webhooks](aronia:$webhooks) topic covers creating and updating webhooks in the admin or configuration too.

A single entry published directly from the shared draft emits `entry.published` instead of `changeset.published` (and unpublishing or deleting emit the corresponding `entry.*` events). If your editors publish that way, add `--event entry.published`, `--event entry.unpublished`, and `--event entry.deleted` as well, and treat those events as rebuild triggers too.

## Start a build from the delivery

Handle the webhook in the build service:

1. Verify the `webhook-id`, `webhook-timestamp`, and `webhook-signature` headers with the webhook's secret, and reject a signature that doesn't match. `verifyWebhook` from `@aronia-cms/client` does this in JavaScript; the [events reference](aronia:$events) has both JavaScript and C# examples.
2. Trigger a build for the events you subscribed to. Ignore `webhook.test` messages if your receiver should not rebuild for a test, or accept them to test the path without publishing.
3. Answer `2xx` after recording or queueing the build, so the receiver responds before the default 10-second webhook timeout. Deliveries are at least once and retry after failures, so use `webhook-id` to ignore a repeat of a build trigger you already queued.

The event's payload lists the published `entries` and the publish's `cacheTags`; a full static rebuild doesn't need them, while a cache purge or partial rebuild can use the tags. [Change feed](#build-from-the-change-feed) describes the incremental alternative.

## Build from published content

A full build reads every route and resolves each page:

```http
GET /api/query/v1/sites/main/routes?locale=en
GET /api/query/v1/sites/main/resolve?path=/about
```

Read as an anonymous visitor for public content, or pass a read token if the static site includes restricted pages. The [Query API reference](aronia:$query-api) covers listings, trees, selection, and auth. The [Astro content layer loader](aronia:$js-client) does the full build for you on Astro.

### Build from the change feed

To avoid rebuilding every page on each publish, keep a cursor and apply only changes:

1. On the first build, read every route and request the change feed with `since=latest` (`GET /api/query/v1/feed?site=main&since=latest`). That answers `{ "items": [], "next": "<cursor>", "more": false }`; save `next`.
2. On later builds, get the feed from the saved cursor, apply each `upsert` by resolving the entry again, delete pages named by `remove`, and save the new `next`. Follow `more` until it is false. A cursor the host refuses with `badCursor`, for example after a reset, starts a full build.
3. Read restricted pages only with a read token that admits them; the feed applies the same visibility rules as other Query API reads.

[Headless front ends](aronia:$headless) explains the content layer loader's static builds, and the [Query API change feed](aronia:$query-api) lists the fields and cursor rules.

## Check it worked

1. Publish a changeset and confirm that the build starts.
2. Run `dotnet aronia webhooks deliveries <id>` to inspect recent deliveries, their response status, and any failure. `dotnet aronia webhooks test <id>` sends a signed `webhook.test` delivery without publishing.
3. If a delivery fails, check that the URL is reachable from the host, uses `https` outside development, and that the receiver answers within `Aronia:Webhooks:Timeout` (10 seconds by default). The [events reference](aronia:$events) covers retries and automatic disabling after repeated failures.
