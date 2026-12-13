Aronia works both as an integrated .NET CMS and as a headless CMS. You can render pages directly inside your ASP.NET Core host with `Aronia.Razor` (no Node.js required), or run a separate headless front end in any server-rendering framework over the [Query API](aronia:$query-api).

For JavaScript and TypeScript front ends, the framework-agnostic packages (`@aronia-cms/client`, `@aronia-cms/richtext`, and `@aronia-cms/preview`) run anywhere. `@aronia-cms/react` provides React components for rich text, images, templates, and preview, while dedicated adapters for Astro (`@aronia-cms/astro`) and TanStack Start (`@aronia-cms/tanstack-start`, re-exporting `@aronia-cms/react`) wire up preview, revalidation, and templates out of the box.

## Typed end to end

With `Aronia.Razor`, your templates reference your C# content model directly with no codegen step.

For JavaScript front ends, [`aronia codegen`](aronia:$cli) generates `aronia.gen.ts` directly from your C# model: an interface for every [content type](aronia:$content-model), discriminated unions for component lists, and the `Schema` type that parameterizes the client. Rename a field in C# and TypeScript immediately flags every template that needs updating.

## Razor (in-process)

`Aronia.Razor` renders a site inside the CMS host using static Razor components typed against your C# model. Scaffold a project with `dotnet new aronia --frontend razor`, wire it up with `AddRazorSite<App>()`, and implement templates by inheriting `PageTemplate<T>` and `ComponentView<T>`.

Razor sites support rich text, image presets, SEO head tags, sitemaps, `robots.txt`, host-per-locale routing, and the admin's live preview with click-to-edit. To run dedicated front-end instances without exposing the admin or authoring APIs, set `Aronia:Roles` to `site` and connect with a read-only database user.

## Astro (headless example)

`@aronia-cms/astro` provides middleware, catch-all route resolution, and rendering components for Astro sites:

```ts
// src/middleware.ts
export const onRequest = aroniaMiddleware(cms);
```

The middleware handles preview routes and attaches a request-scoped client to `Astro.locals.aronia`. Reads made through that client automatically populate `Cache-Tag` and `Cache-Control` response headers.

The built-in page cache and signed revalidation endpoint (`/__aronia/revalidate`) activate only when a revalidation secret is configured via `ARONIA_REVALIDATE_SECRET` or the middleware's `revalidateSecret` option. Without a secret, the endpoint returns 404 and the front end skips caching so stale pages cannot get stuck. Pass `cache: null` if you want to keep the revalidation endpoint while delegating caching to an external CDN.

Components (`RichText`, `Image`, `SeoHead`, `AroniaPreview`, and `PageTemplate`) are imported individually (for example, `@aronia-cms/astro/RichText.astro`). `PageTemplate` looks up the right template from your `defineTemplates` registry automatically, eliminating manual `switch` blocks in your catch-all route. `RichText` renders embedded components using your own Astro components and enforces that every permitted component type is mapped. Its `nodes` option lets you override top-level blocks such as headings or code blocks (in `Aronia.Razor`, `<RichTextView>` provides the same hook via its `<Node>` template, which is how these docs highlight code blocks).

For static builds, `@aronia-cms/astro/loader` integrates with Astro's content layer. The initial build fetches all pages, and subsequent builds pull only entries changed since the last run:

```ts
// src/content.config.ts
import { defineCollection } from "astro:content";
import { aroniaLoader } from "@aronia-cms/astro/loader";

export const collections = { pages: defineCollection({ loader: aroniaLoader({ client: cms }) }) };
```

## Live preview

Opening a preview link sets a scoped preview token in a cookie. Every query made on that request overlays the token's draft target (a single [changeset](aronia:$changesets), a stack of changesets, or the shared draft) on top of published content:

```sh
dotnet aronia cs preview
```

In preview mode, clicking content on the page jumps straight to its field in the admin editor (automatically for text fields, and via `editable(...)` attributes for structural elements), while the preview badge reloads the page whenever a draft in the stack changes.

## Tag-based revalidation

When content is published, the host sends a signed webhook containing the affected cache tags to headless front ends. The middleware purges only the pages that read those entries, so the next visitor gets fresh HTML while unrelated pages stay cached.
