Aronia works both as an integrated .NET CMS and as a headless CMS. You can render pages directly inside your ASP.NET Core host with `Aronia.Razor` (no Node.js required), or run a separate headless front end in any server-rendering framework over the [Query API](aronia:$query-api).

For JavaScript and TypeScript front ends, the framework-agnostic packages (`@aronia-cms/client`, `@aronia-cms/richtext`, and `@aronia-cms/preview`) run anywhere. `@aronia-cms/react` provides React components for rich text, images, templates, and preview, while dedicated adapters for Astro (`@aronia-cms/astro`) and TanStack Start (`@aronia-cms/tanstack-start`, re-exporting `@aronia-cms/react`) wire up preview, revalidation, and templates out of the box.

## Typed end to end

With `Aronia.Razor`, your templates reference your C# content model directly with no codegen step.

For JavaScript front ends, [`dotnet aronia codegen`](aronia:$cli) generates `aronia.gen.ts` directly from your C# model: an interface for every [content type](aronia:$content-model), discriminated unions for component lists, and the `Schema` type that parameterizes the client. Rename a field in C# and TypeScript immediately flags every template that needs updating.

`cms.entries(["article", "news"], { … })` lists several types under one sort and one cursor, typed as a union of their entries: `select` takes a fragment per type (`"...article": { … }`), and `where` and `sort` offer only the fields every listed type filters or sorts the same way. A query whose URL would be too long (over the client's `batchGetLimit`, 4,000 characters by default) is sent as a `POST` [batch](aronia:$query-api) of one instead, which answers the same but isn't cached by shared caches or retried.

## Razor (in-process)

`Aronia.Razor` renders a site inside the CMS host using static Razor components typed against your C# model. Scaffold a project with `dotnet new aronia --frontend razor`, wire it up with `AddRazorSite<App>()`, and implement templates by inheriting `PageTemplate<T>` and `ComponentView<T>`:

```razor
@inherits PageTemplate<BlogPost>
@attribute [Include(nameof(BlogPost.Author))]

<PageHead Title="@Entry.Heading" Description="@Entry.Summary" />
<article>
    <h1 @attributes="Edit(p => p.Heading)">@Entry.Heading</h1>
    @if (Entry.Author?.Entry is { } author)
    {
        <p>By @author.Name</p>
    }
    <RichTextView Value="Entry.Body" Field="@nameof(BlogPost.Body)" />
    <ComponentList Items="Entry.Sections" Field="@nameof(BlogPost.Sections)" />
</article>
```

- **Typed queries:** Every template inherits `Site` (`SiteReader`), letting you run typed reads such as `await Site.Query<Release>().OrderByDescending(r => r.ReleasedOn).Take(20).ToListAsync()` or `await Site.SingletonAsync<Menu>("main")` while automatically accumulating cache tags for the response. System fields are named by key: `.Where("parent", id)` finds a page's children, and `.Where("ancestor", id)` every page below it at any depth. `.WhereIn("id", ids)` filters on ids, `Site.EntriesAsync<T>(ids)` reads entries in the order given (leaving out any that aren't live or readable), and `.WithTotal()` gives `EntryPage<T>.Total`, the number of entries the query matches. A filter or sort the engine would refuse, such as on a field without `[Filterable]` or `[Sortable]`, fails the build (`ARN0038`) rather than every read.
- **Explicit reference includes:** Accessing `Ref<T>.Entry` requires declaring `[Include(...)]` on the template or query (otherwise `NotIncludedException` tells you which include to add), preventing accidental N+1 queries.
- **Built-in components and templates:** `<PageHead>`, `<RichTextView>` (with `<Node>` overrides for custom blocks), `<ComponentList>`, `<ComponentItem>`, `<Picture>`, `NotFoundTemplate`, `ErrorTemplate`, and `JsonLd(...)` structured data graphs. The site also serves its own `/sitemap.xml` and `/robots.txt`.
- **Compile-time view checks:** `Aronia.Razor.Analyzers` warns when a page or component type has no template (`ARN0034`; opt out with `[assembly: WithoutView(typeof(T))]`) and errors on invalid `[Include]` paths (`ARN0035`).
- **Naming:** Name templates `{Type}Template.razor` and component views `{Type}View.razor` (`ArticleTemplate`, `QuoteView`), so the component's class doesn't hide your model type; where that name is taken, pick another (the starter's `Page` template is `StandardPage.razor`). Don't give model types `Aronia.Razor`'s names, such as `Picture`, `PageHead`, `RichTextView`, or `PageTemplate`.
- **The page's culture:** A page renders in its locale's culture. `CurrentCulture` and `CurrentUICulture` are set for its template, layout, and components, so `IStringLocalizer` with `.resx` files (`Text.resx`, `Text.nb.resx`) speaks the page's locale, and numbers and dates are written its way. By default the culture is the one .NET knows by the locale's name (`RazorSiteOptions.CultureOf`). Set `options.Culture` in `AddRazorSite` to choose another (for example to write `en` as `en-GB`), or set it to `null` to keep the host's culture. `SiteRequest.Culture` says which was chosen. Write what machines read (`datetime` attributes, JSON-LD) with `CultureInfo.InvariantCulture`, and keep words editors should change in a localized [singleton](aronia:$content-model).
- **Site-only hosts:** To run dedicated front-end instances without exposing `/admin`, `/api`, or `/mcp`, set `Aronia:Roles` to `site` and connect with a read-only PostgreSQL user.

### Page endpoints

A page endpoint answers below every page of a type: a feed, a calendar, JSON, or an HTML fragment that a script loads.

```csharp
app.MapPageEndpoint<BlogIndex>("feed.xml", async (SitePage<BlogIndex> blog) =>
{
    var posts = await blog.Site.Query<Post>().OrderByDescending(p => p.PublishedOn).Take(20).ToListAsync();
    // … build the feed, with links from blog.Request.AbsoluteUrl(blog.Request.UrlOf(post))
    return Results.Text(xml, "application/rss+xml; charset=utf-8");
});
app.MapPageEndpoint<Home>("more", (string? after) => new SiteFragmentResult<MoreStories>(new { After = after }));
```

The handler is a minimal-API handler that can bind `SitePage<TPage>` (`Entry`, `Resolved`, `Site`, `Request`, `Name`). It answers `GET` and `HEAD` at `{page}/{name}`, such as `/en/blog/feed.xml`, but only where no page has that path. A name with a dot can never clash with a slug, while a child page named `more` hides the `more` endpoint. It reads as its page does: preview, visitor groups, hosts, redirects, members-only answers, and cache tags all follow the page. Return `SiteFragmentResult<TComponent>` to render a component without the document or layout, `SitePageResult<TComponent>` for a page in the site's document, or any other minimal-API result. A `404` without a body gives the site's 404 page. Link to an endpoint with `Request.EndpointUrl("feed.xml")`; `Request.AbsoluteUrl(path)` makes links absolute, as feeds need. Authorization attributes on the handler are refused, because an endpoint is as visible as its page. Stega marks are off in page endpoints, as a mark in a feed or JSON would be junk; `Edit(...)` still works in a fragment.

## Astro (headless example)

`@aronia-cms/astro` provides middleware, catch-all route resolution, and rendering components for Astro sites:

```ts
// src/middleware.ts
export const onRequest = aroniaMiddleware(cms);
```

The middleware handles preview routes and attaches a request-scoped client to `Astro.locals.aronia`. Reads made through that client automatically populate `Cache-Tag` and `Cache-Control` response headers.

The built-in page cache and signed revalidation endpoint (`/__aronia/revalidate`) activate only when a revalidation secret is configured via `ARONIA_REVALIDATE_SECRET` or the middleware's `revalidateSecret` option. Without a secret, the endpoint returns 404 and the front end skips caching so stale pages cannot get stuck. In development (Vite's `import.meta.env.DEV`, else `NODE_ENV=development`) there is no page cache by default either, so a changed template shows on the next request; a `cache` you pass in is used there too. Vitest sets `import.meta.env.DEV`, so tests of your app get no default cache: pass one if a test needs it. The same rules apply to TanStack Start's `aroniaHandler`. Pass `cache: null` if you want to keep the revalidation endpoint while delegating caching to an external CDN.

Components (`RichText`, `Image`, `SeoHead`, `AroniaPreview`, and `PageTemplate`) are imported individually (for example, `@aronia-cms/astro/RichText.astro`). `PageTemplate` looks up the right template from your `defineTemplates` registry automatically, eliminating manual `switch` blocks in your catch-all route. `RichText` renders embedded components using your own Astro components and enforces that every permitted component type is mapped. Its `nodes` option lets you override top-level blocks such as headings or code blocks (in `Aronia.Razor`, `<RichTextView>` provides the same hook via its `<Node>` template, which is how these docs highlight code blocks).

For static builds, `@aronia-cms/astro/loader` integrates with Astro's content layer. The initial build fetches all pages, and subsequent builds pull only entries changed since the last run:

```ts
// src/content.config.ts
import { defineCollection } from "astro:content";
import { aroniaLoader } from "@aronia-cms/astro/loader";

export const collections = { pages: defineCollection({ loader: aroniaLoader({ client: cms }) }) };
```

## React and TanStack Start

`@aronia-cms/react` provides React components and hooks (`RichText`, `Image`, `PageTemplate`, `defineTemplates`, `pageHead`, `PreviewProvider`, `PreviewBridge`, `useEditable`, and `usePreview`). `@aronia-cms/tanstack-start` re-exports those (all but `PreviewBridge`, which its `AroniaPreview` mounts for you) alongside `AroniaPreview`, `seoHead`, and server helpers (`aroniaHandler`, `loadPage`, `withRequest`) wiring up catch-all route resolution, `/__aronia/preview`, `/__aronia/revalidate`, sitemaps, `robots.txt`, and JSON-LD structured data. Scaffold a TanStack Start project with `dotnet new aronia --frontend tanstack`.

## Live preview

Opening a preview link sets a scoped preview token in a cookie. Every query made on that request overlays the token's draft target (a single [changeset](aronia:$changesets), a stack of changesets, or the shared draft) on top of published content:

```sh
dotnet aronia cs preview
```

In preview mode, clicking content on the page jumps straight to its field in the admin editor (automatically for text fields via `Aronia-Stega: 1`, and via `editable(...)` in JS or `Edit(...)` in Razor for structural elements), while the preview badge reloads the page whenever a draft in the stack changes.

Razor pages, and Astro pages read whole (without `stream`), keep marks only in their text and in `alt`, `title`, and `aria-label`, so a marked value in a class name, a URL, or the head breaks nothing. TanStack Start streams the page, so clean any value you write into an attribute or the head yourself with `stegaClean` from `@aronia-cms/preview`.

A shared component's fields belong to its own entry, so clicking one opens that entry's form, not the page's. Its marks carry the shared entry's address, `{id}:{locale}:{path}`, with the path from that entry's root and the locale its document was read in. Components in the Query API carry that locale as `sys.locale`, beside `sys.ref`. `editable.component(...)` in JS and `Edit(...)` in a Razor component view address a shared component that way on their own, wherever it is placed.

## Tag-based revalidation

When content is published, the host sends a signed [revalidation webhook](aronia:$webhooks) containing the affected cache tags to headless front ends. The middleware purges only the pages that read those entries, so the next visitor gets fresh HTML while unrelated pages stay cached.

## Testing and EF Core integration

- **Testing:** `Aronia.Testing` boots an isolated in-process `AroniaTestHost` (`AroniaTestHost.StartAsync<TModel>(...)`) against a cloned PostgreSQL test database per test, while `@aronia-cms/testing` provides Playwright fixtures and plan helpers for end-to-end front-end tests.
- **EF Core:** `Aronia.EntityFrameworkCore` lets your application's own `DbContext` join published CMS content directly in SQL queries alongside your domain tables.
