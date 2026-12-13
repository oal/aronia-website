A page's URL comes from its type's **route pattern**, written with a typed builder. The default is a page in the tree: its parent's path plus its own slug.

## Collections

A type with its own route pattern is a collection. Blog posts, for example, can be mounted under the blog page by year:

```csharp
public static RoutePattern<BlogPost> Route { get; } = RoutePattern.For<BlogPost>()
    .MountedAt<SiteSettings>(s => s.Blog)     // under the page the settings point to
    .Segment(p => p.PublishedOn, "yyyy")      // then the year
    .Slug();                                  // then the post's own slug
```

That gives `/blog/2026/v1-is-done`. Posts aren't children of the blog page in the tree; they are **mounted** under it. Rename the blog page, and every post moves with one row and one prefix redirect.

This site's changelog works the same way: each release is mounted under the changelog page and listed by date.

## Redirects are automatic

Routes come from published state only. Old paths become redirects automatically, so a slug change or a move never breaks an inbound link. Moving a published page shows you, in its dry run, every URL that will change.

## Locales

Locales follow the site's URL strategy, declared on the site with `UrlStrategy`:

| `UrlStrategy` | Paths |
|---|---|
| `SingleLocale` | One locale, no prefix: `/news/hello`. |
| `LocalePrefix` | Every path starts with its locale: `/en/news/hello` and `/nb/nyheter/hei`. |
| `LocalePrefixExceptDefault` | Every locale but the default (the first one) has a prefix: `/news/hello` and `/nb/nyheter/hei`. |
| `Default` | `SingleLocale` for a site with one locale, `LocalePrefix` otherwise. |

```csharp
[Site("main", "en", "nb", UrlStrategy = UrlStrategy.LocalePrefixExceptDefault)]
public sealed partial class MainSite : ISite;
```

A page has a URL in a locale only when it is live there. `FallbackRouting` on the site decides what an untranslated page's path does instead: nothing (`None`, the default: a 404), a redirect to the fallback locale's URL (`Redirect`), or the fallback content with a canonical link (`Canonical`). Host names come from configuration, never from code.
