Every page's URL is determined by its content type's **route pattern**, defined in C# with a typed builder (see [The content model](aronia:$content-model) for page types). By default, a page lives in the site's page tree, where its URL is its parent's path followed by its own slug.

## Mounted collections

A page type with a custom route pattern behaves as a collection. For example, blog posts can mount under a blog landing page grouped by publication year:

```csharp
public static RoutePattern<BlogPost> Route { get; } = RoutePattern.For<BlogPost>()
    .MountedAt<SiteSettings>(s => s.Blog)     // under the page configured in site settings
    .Segment(p => p.PublishedOn, "yyyy")      // followed by the publication year
    .Slug();                                  // followed by the post's slug
```

That pattern produces URLs like `/blog/2026/v1-is-done`. Posts are **mounted** under the blog page rather than nested as tree children. If an editor renames or moves the blog page, every post updates with a single mount update and one prefix redirect.

This site's [changelog](aronia:$changelog) uses the same pattern: releases mount under the changelog page and sort by release date.

## Automatic redirects

Routes are generated strictly from published state. Whenever a published page's slug changes or the page moves in the tree, Aronia automatically records a redirect from the old URL so inbound links stay intact. Dry-running a move previews every URL that will change before anything goes live.

## Locale URL strategies

How locales appear in URLs is controlled by `UrlStrategy` on the site attribute:

| `UrlStrategy` | URL structure |
|---|---|
| `SingleLocale` | Single locale with no prefix: `/news/hello`. |
| `LocalePrefix` | Every path starts with its locale code: `/en/news/hello` and `/nb/nyheter/hei`. |
| `LocalePrefixExceptDefault` | All locales except the default (first listed) carry a prefix: `/news/hello` and `/nb/nyheter/hei`. |
| `HostPerLocale` | Each locale is served from its own configured host origin with no path prefix. |
| `Default` | Uses `SingleLocale` for single-locale sites and `LocalePrefix` for multi-locale sites. |

```csharp
[Site("main", "en", "nb", UrlStrategy = UrlStrategy.LocalePrefixExceptDefault)]
public sealed partial class MainSite : ISite;
```

A page has a URL in a locale only when it is live in that locale. Configure `FallbackRouting` on the site (see [locale fallback](aronia:$content-model)) to control what happens for untranslated paths: return 404 (`None`, the default), redirect to the fallback locale's URL (`Redirect`), or serve the fallback content with a canonical link (`Canonical`). Hostnames always live in environment configuration rather than code.
