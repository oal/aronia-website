This guide explains how old addresses keep working in Aronia: automatic redirects when pages move, manual redirects and 410s, how paths, prefixes and encoding are matched, what happens when rules collide, and how paths in another letter case are found. For tree pages and mounted collections, see [Pages and routes](aronia:$routes).

## Automatic redirects

Routes are generated strictly from published state. Whenever a published page's slug changes, the page moves in the tree, a collection's mount moves, or a referenced entry's slug (such as a category) changes, Aronia automatically records a redirect from the old URL so inbound links keep working.

A page served by a fallback route in a locale keeps its old fallback address as a permanent redirect when a page above it moves there. If the page later gets a variant of its own in that locale, or the section moves back, its old addresses lead directly to its new one. Dry-running a live move in the shared draft previews the URLs that will change, the first 100 with the total count, before anything goes live. A move recorded in a changeset returns no `moved` list (only `visibility` when it widens).

## Manual redirects and 410s

For manual redirects, such as legacy URLs from a site migration, every model with pages includes the built-in `Aronia.Navigation.Redirect` entry type (`from`, `to` as a `Link`, `status`, and `fromLocale` for host-per-locale sites). `GET /api/query/v1/sites/{site}/resolve` returns redirects as data (`{ "kind": "redirect", "location": "…", "status": 301 }`) instead of sending an HTTP redirect response.

A redirect's `to` field is required for redirect statuses (`301`, `302`, `307`, and `308`) and refused for `410`. A draft with a missing or unexpected `to` shows a warning, and publishing it fails with `requiredMissing` or `fieldInvalid` on `/fields/to`.

A redirect with status `410` retires a path or prefix permanently without a `to` target. `resolve` returns `{ "kind": "gone", "locale": "en" }`, and front ends answer with HTTP `410` and their not-found page. Unlike route history's `404` (`gone`) for an unpublished page, a `410` redirect is explicit and excluded from routes and sitemaps. A `410` also works as a prefix (`/old-section/*`) and ends a redirect chain rather than continuing it, so another redirect can point to a gone path without forming a loop.

:::callout{tone=warning title="Update front-end packages before publishing a 410"}
Older `@aronia-cms/astro` and `@aronia-cms/tanstack-start` packages answer `500` for a gone path, so update your front-end packages before publishing a `410` redirect.
:::

Redirects under a reserved CMS path cannot be published; see [Reserved URL prefixes](aronia:$routes#reserved-url-prefixes).

## Paths, prefixes, and encoding

A redirect's `from` value is a path, optionally ending in `/*` to match everything under a prefix. It accepts any path, including dots and uppercase (`/v1.2/Old-Page`), so an old address that a slug cannot hold can redirect to a new page.

- **No queries or fragments in `from`:** saving a draft with a query string or fragment warns (`fieldInvalid` on `/fields/from`) and publishing fails validation. Omit the query or fragment to redirect every request for that path. If a published redirect already has one, it keeps its route and `dotnet aronia doctor` reports `redirectFrom`; remove it and publish again.
- **Prefix redirects (`/*`):** keep the rest of the path as requested, including encoded characters (with `/old/*` to `/new`, `/old/a%3Fb` leads to `/new/a%3Fb`). Case-folded matches lowercase the rest on this site after decoding (`/Y/%C3%85%41` reaches `/new/%C3%A5a` in one redirect), and keep it for another host. A target at or below its prefix does not answer for paths at or below it, own-origin absolute targets included. Case-differing targets (`/files/*` to `/Files/new`) and absolute own-origin URLs may publish. A same-case relative target at or below the prefix is refused with `redirectLoop`. Live redirects keep their routes through schema-plan recomputes.
- **Target (`to`) resolution:** `to` can include a query string and resolves like a browser URL (from `/news`, `news`, `?page=2`, and `/x/../news` all resolve back to `/news`). A prefix redirect must use a target starting with `/` or a full URL; relative targets fail validation (`fieldInvalid` on `/fields/to`). A redirect that resolves to its own `from` path is refused (`redirectLoop` on `/fields/to`).
- **Percent-encoding:** write `from` as you read it (`/blåbær`, `/old page`) or percent-encoded (`/bl%C3%A5b%C3%A6r`). Aronia decodes the path once while keeping the text you wrote, so two redirects that decode to the same path collide (`routeTaken`), and a redirect to its own encoded path is a loop (`redirectLoop`). Encode reserved URL characters (`%3F` for `?`, `%23` for `#`, `%25` for `%`). An encoded slash (`%2F`) stays encoded and is never treated as a slash. A `.` or `..` segment, encoded or not, fails validation (`fieldInvalid`).

## Collisions, loops, and precedence

Redirects belong to their site, so two sites can redirect the same path without colliding or forming loops. Within a single site and locale, a second redirect from the same path returns `routeTaken` (on a host-per-locale site, the same path in a different locale via `fromLocale` is a different redirect), and a redirect that loops back to itself (directly or through other manual or prefix redirects) returns `redirectLoop`.

Case-only self-redirects are allowed so a static file or another app can answer there (for example `/old` to `/OLD`, or `/files/*` to `/Files/new`), and a retry at or below the target is a miss. A chain through another redirect back to its own path, or a prefix redirect whose target is below its own prefix in the same letter case, is still refused at publish.

:::callout{tone=warning title="A prefix redirect published after an exact redirect can loop undetected"}
One edge case is not caught: if an exact redirect sends a path back under a prefix, and you publish the prefix redirect afterward, the loop is not detected. For example, if `/new/a` to `/old/a` is already live, publishing `/old/*` to `/new` succeeds and `/old/a` will loop.
:::

- **Target locales:** a manual redirect resolves its target in the locale of its `from` path (and that locale's fallback chain), not the site's default locale. The target only needs to be live in that chain. While a redirect with a target is live, Aronia refuses (`referenced`) any publish that removes the target from every locale in that chain. Removing it from other locales is allowed. A `410` has no target and holds none live.
- **Live page precedence:** publishing a redirect from a path with a live page returns `routeTaken` (including pages moved there by the same changeset or an earlier scheduled changeset via section, category, or mount). Publishing a page at a path that already redirects or is gone is allowed, and the redirect applies again if the page later moves or is unpublished. A `/*` prefix redirect can cover paths with live pages because it applies only where no page exists.

## Inspecting redirects

To list a site's redirects and trace where an address leads, open [**Redirects** in the admin](aronia:$admin-content#redirects) or run the CLI:

```sh
dotnet aronia redirects ls --site main
dotnet aronia redirects check /old-page --site main
```

`redirects check` follows the address on the published site and prints each redirect hop. Agents have the same two operations as the `list_redirects` and `check_address` [MCP tools](aronia:$mcp-tools).

## Addresses in another letter case

Paths match exactly first. If a path matches nothing and has an uppercase letter or a locale prefix in another case, Aronia looks it up once more folded in the invariant culture.

When the site's paths include the locale, a first segment that matches a locale prefix ignoring case is written the way the site writes it and looked up in that locale: with locale `nb-NO`, both `/nb-no/veileder` and `/NB-NO/VEILEDER` answer a `301` to `/nb-NO/veileder`. When the folded path matches a page, `resolve` returns a `301` to its canonical address; front ends redirect rather than serving the page under the other case.

### Precedence and loops

- **Exact matches win first:** a live page, manual redirect, `410`, or earlier route-history address always wins. For example, `/About` follows a manual redirect from `/About`, while `/ABOUT` still finds a page at `/about`. When the folded path matches a manual redirect, `410`, or earlier address, that answer applies as it does at its own path.
- **Prefix and fallback routes:** a prefix redirect found through the retry lowercases the remaining path on this site (decoded and re-encoded, so `/Y/%C3%85%41` takes one redirect) and keeps it as requested on another host. A prefix redirect whose target is at or below its own prefix and at or below the requested path (own-origin targets included) is a miss. A fallback route stays temporary: redirect mode keeps its status and target, and canonical mode returns a `301` to the fallback route's own address.
- **Loop protection:** a retry whose answer leads back to the requested path is a miss. A direct manual redirect from `/old` to `/OLD` is allowed for a static file or another app, while a chain through another redirect back to its own path is refused as `redirectLoop` at publish. Unpublishing a redirect in a chain can still leave a loop among remaining redirects (for example `/B` to elsewhere, `/a` to `/B`, and `/b` to `/A`, then unpublishing `/B`).

### Encoding and diagnostics

- **Encoding and stored uppercase:** paths are decoded once before case folding, so `/bl%C3%85B%C3%86R` reaches a redirect from `/blåbær`. An encoded slash (`%2F`) and non-UTF-8 bytes stay unchanged. Because slugs are lowercase, a stored path with uppercase outside the site's locale prefix (such as a manual redirect's `from` or an old address) is found only as written (`/old` does not find `/Old`).
- **Scope and statistics:** the retry works identically across `resolve?path=`, `resolve?url=`, GraphQL, batches, typed reads, preview stacks, and Razor. A matched retry is not counted as missing in statistics.
- **Diagnostics and reserved paths:** in the admin and `aronia redirects check`, a retry step reports `origin: letterCase`. A retry that found a page has no entry to open. One that found a manual redirect still opens that redirect's entry. Reserved CMS paths are unchanged (`/Admin` still belongs to the CMS on a shared hostname).
