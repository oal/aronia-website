A page's URL comes from its content type's **route pattern**, defined in C# with a typed builder (see [The content model](aronia:$content-model)). Because each segment references C# symbols instead of strings, the compiler and source generator catch broken route patterns at build time (`ARN0009`).

## Tree pages vs mounted collections

Without a custom `Route` property, a page type defaults to `RoutePattern.For<T>().Parent().Slug()`. It lives in the site's **page tree**, where editors arrange pages under one another and each URL is its parent's path plus its own slug.

A slug is lowercase letters and digits, with `-` and `_` inside, starting and ending with a letter or digit. Repeated hyphens and underscores are allowed, so an address such as `/reports/2023_q4` or `/v2--draft` works. A slug cannot contain `.` or upper case. A `.Literal("…")` segment follows the same rule. A `.Literal` may hold `/` between segments, with each part following the slug rule.

When Aronia makes a slug from text, it drops accents and writes other letters out: `æ` becomes `ae`, `ø` becomes `o`, and `ß` becomes `ss`, so "Blåbær og rømme" becomes `blabaer-og-romme`. The admin does this when it suggests a slug from a page's title, and a text field used as a `.Segment(…)` gets the same treatment. Slugs that are already stored stay as they are.

A pattern has at most one anchor, `.MountedAt` comes first, and only literals may come before a reference segment. Any other pattern defines a **collection**. Collection pages are not placed in the page tree. Instead, they compute their URLs from a pattern combining these steps:

| Step | Effect |
|---|---|
| `.MountedAt<TSettings>(s => s.Blog)` | Mount under a tree page referenced by a `[Singleton]` settings type. |
| `.Literal("products")` | Insert a fixed segment (or, with `/` between parts, one segment per part): lowercase letters and digits, with `-` and `_` inside, starting and ending with a letter or digit. |
| `.Segment(p => p.PublishedOn, "yyyy")` | Take a segment from a required field on the page: text, slug, number, enum, or a formatted date such as `"yyyy"` or `"yyyy/MM"`. Remove a field from the pattern before marking it [`[Retired]`](aronia:$schema-migrations#retired-fields-that-are-still-needed). |
| `.Segment(p => p.Category, c => c.Slug)` | Take a segment from a required referenced entry. Renaming the category updates every page below it in one anchor row per page type using that reference segment. |
| `.Slug()` | Always the final step. Appends the page's slug. |

```csharp
public static RoutePattern<BlogPost> Route { get; } = RoutePattern.For<BlogPost>()
    .MountedAt<SiteSettings>(s => s.Blog)     // under the page configured in site settings
    .Segment(p => p.PublishedOn, "yyyy")      // followed by the publication year
    .Slug();                                  // followed by the post's slug
```

That pattern produces URLs like `/blog/2026/v1-is-done`. If an editor renames or moves the blog page, every post updates with a single mount update and one prefix redirect. This site's [release notes](aronia:$changelog) mount releases under the release notes page without a year segment, and list them by `ReleasedOn`.

Two collections can share a path, such as posts mounted at `/bikes` and products in a category with the slug `bikes`, as long as no two pages get the same URL. A publish that would give two pages the same URL is refused with `routeTaken`, whether it publishes a single page or moves a mount or category above many pages. The problem names the URL and both entries. Change the slug of one of them, or choose another path for the mount or category.

## Automatic redirects

Routes are generated strictly from published state. Whenever a published page's slug changes, the page moves in the tree, a collection's mount moves, or a referenced entry's slug (such as a category) changes, Aronia automatically records a redirect from the old URL so inbound links keep working.

A page served by a fallback route in a locale keeps its old fallback address as a permanent redirect when a page above it moves there. If the page later gets a variant of its own in that locale, or the section moves back, its old addresses lead directly to its new one. Dry-running a live move in the shared draft previews the URLs that will change, the first 100 with the total count, before anything goes live. A move recorded in a changeset returns no `moved` list (only `visibility` when it widens).

### Manual redirects and 410s

For manual redirects, such as legacy URLs from a site migration, every model with pages includes the built-in `Aronia.Navigation.Redirect` entry type (`from`, `to` as a `Link`, `status`, and `fromLocale` for host-per-locale sites). `GET /api/query/v1/sites/{site}/resolve` returns redirects as data (`{ "kind": "redirect", "location": "…", "status": 301 }`) instead of sending an HTTP redirect response.

A redirect's `to` field is required for redirect statuses (`301`, `302`, `307`, and `308`) and refused for `410`. A draft with a missing or unexpected `to` shows a warning, and publishing it fails with `requiredMissing` or `fieldInvalid` on `/fields/to`.

A redirect with status `410` retires a path or prefix permanently without a `to` target. `resolve` returns `{ "kind": "gone", "locale": "en" }`, and front ends answer with HTTP `410` and their not-found page. Unlike route history's `404` (`gone`) for an unpublished page, a `410` redirect is explicit and excluded from routes and sitemaps. A `410` also works as a prefix (`/old-section/*`) and ends a redirect chain rather than continuing it, so another redirect can point to a gone path without forming a loop.

:::callout{tone=warning title="Update front-end packages before publishing a 410"}
Older `@aronia-cms/astro` and `@aronia-cms/tanstack-start` packages answer `500` for a gone path, so update your front-end packages before publishing a `410` redirect.
:::

### Paths, prefixes, and encoding

A redirect's `from` value is a path, optionally ending in `/*` to match everything under a prefix. It accepts any path, including dots and uppercase (`/v1.2/Old-Page`), so an old address that a slug cannot hold can redirect to a new page.

- **No queries or fragments in `from`:** saving a draft with a query string or fragment warns (`fieldInvalid` on `/fields/from`) and publishing fails validation. Omit the query or fragment to redirect every request for that path. If a published redirect already has one, it keeps its route and `dotnet aronia doctor` reports `redirectFrom`; remove it and publish again.
- **Prefix redirects (`/*`):** keep the rest of the path as requested, including encoded characters (with `/old/*` to `/new`, `/old/a%3Fb` leads to `/new/a%3Fb`). Case-folded matches lowercase the rest on this site after decoding (`/Y/%C3%85%41` reaches `/new/%C3%A5a` in one redirect), and keep it for another host. A target at or below its prefix does not answer for paths at or below it, own-origin absolute targets included. Case-differing targets (`/files/*` to `/Files/new`) and absolute own-origin URLs may publish. A same-case relative target at or below the prefix is refused with `redirectLoop`. Live redirects keep their routes through schema-plan recomputes.
- **Target (`to`) resolution:** `to` can include a query string and resolves like a browser URL (from `/news`, `news`, `?page=2`, and `/x/../news` all resolve back to `/news`). A prefix redirect must use a target starting with `/` or a full URL; relative targets fail validation (`fieldInvalid` on `/fields/to`). A redirect that resolves to its own `from` path is refused (`redirectLoop` on `/fields/to`).
- **Percent-encoding:** write `from` as you read it (`/blåbær`, `/old page`) or percent-encoded (`/bl%C3%A5b%C3%A6r`). Aronia decodes the path once while keeping the text you wrote, so two redirects that decode to the same path collide (`routeTaken`), and a redirect to its own encoded path is a loop (`redirectLoop`). Encode reserved URL characters (`%3F` for `?`, `%23` for `#`, `%25` for `%`). An encoded slash (`%2F`) stays encoded and is never treated as a slash. A `.` or `..` segment, encoded or not, fails validation (`fieldInvalid`).

### Collisions, loops, and precedence

Redirects belong to their site, so two sites can redirect the same path without colliding or forming loops. Within a single site and locale, a second redirect from the same path returns `routeTaken` (on a host-per-locale site, the same path in a different locale via `fromLocale` is a different redirect), and a redirect that loops back to itself (directly or through other manual or prefix redirects) returns `redirectLoop`.

Case-only self-redirects are allowed so a static file or another app can answer there (for example `/old` to `/OLD`, or `/files/*` to `/Files/new`), and a retry at or below the target is a miss. A chain through another redirect back to its own path, or a prefix redirect whose target is below its own prefix in the same letter case, is still refused at publish.

:::callout{tone=warning title="A prefix redirect published after an exact redirect can loop undetected"}
One edge case is not caught: if an exact redirect sends a path back under a prefix, and you publish the prefix redirect afterward, the loop is not detected. For example, if `/new/a` to `/old/a` is already live, publishing `/old/*` to `/new` succeeds and `/old/a` will loop.
:::

- **Target locales:** a manual redirect resolves its target in the locale of its `from` path (and that locale's fallback chain), not the site's default locale. The target only needs to be live in that chain. While a redirect with a target is live, Aronia refuses (`referenced`) any publish that removes the target from every locale in that chain. Removing it from other locales is allowed. A `410` has no target and holds none live.
- **Live page precedence:** publishing a redirect from a path with a live page returns `routeTaken` (including pages moved there by the same changeset or an earlier scheduled changeset via section, category, or mount). Publishing a page at a path that already redirects or is gone is allowed, and the redirect applies again if the page later moves or is unpublished. A `/*` prefix redirect can cover paths with live pages because it applies only where no page exists.

### Inspecting redirects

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

### Encoding, caching, and diagnostics

- **Encoding and stored uppercase:** paths are decoded once before case folding, so `/bl%C3%85B%C3%86R` reaches a redirect from `/blåbær`. An encoded slash (`%2F`) and non-UTF-8 bytes stay unchanged. Because slugs are lowercase, a stored path with uppercase outside the site's locale prefix (such as a manual redirect's `from` or an old address) is found only as written (`/old` does not find `/Old`).
- **Scope and caching:** the retry works identically across `resolve?path=`, `resolve?url=`, GraphQL, batches, typed reads, preview stacks, and Razor. Responses carry the route's cache tags for every locale involved, misses with uppercase letters are tagged for both lookups, and statistics do not count matched retries as missing.
- **Diagnostics and reserved paths:** in the admin and `aronia redirects check`, a retry step reports `origin: letterCase`. A retry that found a page has no entry to open. One that found a manual redirect still opens that redirect's entry. Reserved CMS paths are unchanged (`/Admin` still belongs to the CMS on a shared hostname).

## Reserved URL prefixes

When a site and the CMS share a hostname, such as with an in-process `Aronia.Razor` host, publishing a page or redirect under `/admin`, `/api`, `/auth`, `/oauth`, `/mcp`, or `/.well-known` fails validation with `addressReserved`. `/health` is also reserved when the host renders the site itself and the site shares an address with the CMS. That means its origin is the CMS's, it has no origin, or the CMS itself has no origin configured (`Aronia:Admin:Origin` / `Aronia:Identity:Issuer` unset), regardless of the site's distinct origin. A rendered host with a distinct origin of its own leaves `/health` free.

Every publish path runs this check. A changeset scheduled before the hostname became shared fails when it comes due. A schema plan is also refused if its new route pattern would move live pages or scheduled changeset pages under a reserved prefix. On every site, `/__aronia` is reserved for front-end preview routes and a Razor site's images and health checks.

## Locale URL strategies

How locales appear in URLs is controlled by `UrlStrategy` on the site attribute:

| `UrlStrategy` | URL structure |
|---|---|
| `SingleLocale` | Single locale with no prefix: `/news/hello`. |
| `LocalePrefix` | Every path starts with its locale code: `/en/news/hello` and `/nb/nyheter/hei`. |
| `LocalePrefixExceptDefault` | All locales except the default (first listed) include a prefix: `/news/hello` and `/nb/nyheter/hei`. |
| `HostPerLocale` | Each locale is served from its own configured host origin with no path prefix. |
| `Default` | Uses `SingleLocale` for single-locale sites and `LocalePrefix` for multi-locale sites. |

```csharp
[Site("main", "en", "nb", UrlStrategy = UrlStrategy.LocalePrefixExceptDefault)]
public sealed partial class MainSite : ISite;
```

A page has a URL in a locale only when it is live in that locale. A tree page can be published in a locale only when its parent is live in that locale with a canonical route; a parent's fallback route does not count. Publishing a page's `nb` variant under a parent that is live only in `en` fails with `parentNotLive`. Publish the parent's `nb` variant first, or include it in the same changeset.

Use `FallbackRouting` on the site (see [locale fallback](aronia:$localization)) to choose how untranslated paths behave: return 404 (`None`, the default), redirect to the fallback locale's URL (`Redirect`), or serve the fallback content with a canonical link (`Canonical`).

## Per-environment site origins

Hostnames live in environment configuration, not in code or the database. Configure each site's public origin, redirecting aliases, and search-engine indexability per environment:

```json
{
  "Aronia": {
    "Sites": {
      "main": {
        "Origin": "https://www.example.com",
        "Aliases": ["example.com"],
        "Indexable": true
      }
    }
  }
}
```

For `UrlStrategy.HostPerLocale`, declare origins per locale instead (`Aronia:Sites:main:Locales:en:Origin` and `…:nb:Origin`). `GET /api/query/v1/resolve?url=` matches the site and locale from the hostname and returns a `308` redirect for aliases. `Indexable` defaults to `true` only in `production`, so staging and preview deployments stay out of search indexes automatically. A site is previewed at its origin unless `PreviewUrl` specifies another address. On a host-per-locale site, each locale's `PreviewUrl` applies first, then the site's `PreviewUrl`, then that locale's origin. A rendered site with no origin previews at the CMS's address (see [Live preview](aronia:$preview)).

Each site has its own tree, routes, and redirects, so two sites can both have a page at `/about`. A host serving [several sites](aronia:$sites) tells them apart by hostname.
