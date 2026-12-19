Every page's URL is determined by its content type's **route pattern**, defined in C# with a typed builder (see [The content model](aronia:$content-model) for page types). Because every segment references C# symbols rather than strings, the compiler and source generator catch broken route patterns at build time (`ARN0009`).

## Tree pages vs mounted collections

Without a custom `Route` property, a page type defaults to `RoutePattern.For<T>().Parent().Slug()` and lives in the site's **page tree**, where editors arrange pages under one another and each URL is its parent's path plus its own slug.

Any other pattern defines a **collection**. Collection pages are not placed in the page tree. They compute their URLs from a pattern combining these steps:

| Step | Effect |
|---|---|
| `.MountedAt<TSettings>(s => s.Blog)` | Mount under a tree page referenced by a `[Singleton]` settings type. |
| `.Literal("products")` | Insert a fixed lowercase URL segment. |
| `.Segment(p => p.PublishedOn, "yyyy")` | Take a segment from a required field on the page (text, slug, number, enum, or a formatted date such as `"yyyy"` or `"yyyy/MM"`). |
| `.Segment(p => p.Category, c => c.Slug)` | Take a segment from a required referenced entry. Renaming the category updates every page below it in one anchor row. |
| `.Slug()` | Always the final step. Appends the page's slug. |

```csharp
public static RoutePattern<BlogPost> Route { get; } = RoutePattern.For<BlogPost>()
    .MountedAt<SiteSettings>(s => s.Blog)     // under the page configured in site settings
    .Segment(p => p.PublishedOn, "yyyy")      // followed by the publication year
    .Slug();                                  // followed by the post's slug
```

That pattern produces URLs like `/blog/2026/v1-is-done`. If an editor renames or moves the blog page, every post updates with a single mount update and one prefix redirect. This site's [release notes](aronia:$changelog) use the same pattern: releases mount under the release notes page and sort by release date.

## Automatic redirects

Routes are generated strictly from published state. Whenever a published page's slug changes, the page moves in the tree, or a collection's mount moves, Aronia automatically records a redirect from the old URL so inbound links stay intact. Dry-running a move previews every URL that will change before anything goes live.

For manual redirects (such as legacy URLs from a site migration), every model with pages automatically includes the built-in `Aronia.Navigation.Redirect` entry type (`from`, `to` as a `Link`, `status`, and `fromLocale` for host-per-locale sites). Redirects are returned by `GET /api/query/v1/sites/{site}/resolve` as data (`{ "kind": "redirect", "location": "…", "status": 301 }`) rather than followed over HTTP.

## Reserved URL prefixes

When a site and the CMS share a hostname (as with an in-process `Aronia.Razor` host), publishing a page or redirect under `/admin`, `/api`, `/auth`, `/oauth`, `/mcp`, or `/.well-known` is refused at validation time with `addressReserved`. `/health` is also reserved when the host renders the site itself.

Every publish path runs this check: a changeset scheduled before the hostname was shared fails when it comes due, and a schema plan is refused if its new route pattern would move live pages (or a scheduled changeset's pages) under a reserved prefix. `/__aronia`, used for the front end's preview routes and a Razor site's images and health checks, is reserved on every site.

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

A page has a URL in a locale only when it is live in that locale. A tree page can be published in a locale only where its parent is live in that locale with a canonical route; a parent's fallback route does not count. Publishing a page's `nb` variant under a parent that is live only in `en` fails with `parentNotLive`. Publish the parent's `nb` variant first, or include it in the same changeset.

Configure `FallbackRouting` on the site (see [locale fallback](aronia:$localization)) to choose what happens for untranslated paths: return 404 (`None`, the default), redirect to the fallback locale's URL (`Redirect`), or serve the fallback content with a canonical link (`Canonical`).

## Per-environment site origins

Hostnames never live in code or the database. Configure each site's public origin, redirecting aliases, and search-engine indexability per environment:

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

For `UrlStrategy.HostPerLocale`, declare origins per locale instead (`Aronia:Sites:main:Locales:en:Origin` and `…:nb:Origin`). Requests to `GET /api/query/v1/resolve?url=` match the site (and locale) from the hostname, returning a `308` redirect for aliases. `Indexable` defaults to `true` only in `production`, keeping staging and preview deployments out of search indexes automatically. A site is previewed at its origin unless `PreviewUrl` says otherwise (see [Live preview](aronia:$preview)).

Each site has its own tree, routes, and redirects, so two sites can both have a page at `/about`. A host serving [several sites](aronia:$sites) tells them apart by host name.
