Aronia works with any server-rendering front-end stack. For JavaScript and TypeScript sites, the framework-agnostic packages (`@aronia-cms/client`, `@aronia-cms/richtext`, and `@aronia-cms/preview`) run anywhere, `@aronia-cms/react` provides React components for rich text, images, templates, and preview, and dedicated adapters for Astro (`@aronia-cms/astro`) and TanStack Start (`@aronia-cms/tanstack-start`, re-exporting `@aronia-cms/react`) wire up preview, revalidation, and templates out of the box. For .NET teams that prefer to skip Node.js altogether, `Aronia.Razor` renders sites directly inside the CMS host using static Razor components typed against your C# model.

## Typed end to end

For JavaScript front ends, `aronia codegen` generates `aronia.gen.ts` directly from your C# model: an interface for every content type, discriminated unions for component lists, and the `Schema` type that parameterizes the client. Rename a field in C# and TypeScript immediately flags every template that needs updating. With `Aronia.Razor`, your templates reference the C# model types directly with no codegen step needed.

## Astro example

`@aronia-cms/astro` provides middleware, catch-all route resolution, and rendering components for Astro sites:

```ts
// src/middleware.ts
export const onRequest = aroniaMiddleware(cms);
```

The middleware handles preview routes and attaches a request-scoped client to `Astro.locals.aronia`. Reads made through that client automatically populate `Cache-Tag` and `Cache-Control` response headers.

The built-in page cache and signed revalidation endpoint (`/__aronia/revalidate`) activate only when a revalidation secret is configured via `ARONIA_REVALIDATE_SECRET` or the middleware's `revalidateSecret` option. Without a secret, the endpoint returns 404 and the front end skips caching so stale pages cannot get stuck. Pass `cache: null` if you want to keep the revalidation endpoint while delegating caching to an external CDN.

Components (`RichText`, `Image`, `SeoHead`, `AroniaPreview`, and `PageTemplate`) are imported individually (for example, `@aronia-cms/astro/RichText.astro`). `PageTemplate` looks up the right template from your `defineTemplates` registry automatically, eliminating manual `switch` blocks in your catch-all route. `RichText` renders embedded components using your own Astro components and enforces that every permitted component type is mapped. Its `nodes` option lets you override top-level blocks, which is how these docs apply syntax highlighting to code blocks.

For static builds, `@aronia-cms/astro/loader` integrates with Astro's content layer. The initial build fetches all pages, and subsequent builds pull only entries changed since the last run:

```ts
// src/content.config.ts
import { defineCollection } from "astro:content";
import { aroniaLoader } from "@aronia-cms/astro/loader";

export const collections = { pages: defineCollection({ loader: aroniaLoader({ client: cms }) }) };
```

## Live preview

Opening a preview link sets a scoped preview token in a cookie. Every query made on that request overlays the token's draft target (a single changeset, a stack of changesets, or the shared draft) on top of published content:

```sh
dotnet aronia cs preview
```

In preview mode, clicking content on the page jumps straight to its field in the admin editor (automatically for text fields, and via `editable(...)` attributes for structural elements), while the preview badge reloads the page whenever a draft in the stack changes.

## Tag-based revalidation

When content is published, the host sends a signed webhook containing the affected cache tags to your front end. The middleware purges only the pages that read those entries, so the next visitor gets fresh HTML while unrelated pages stay cached.
