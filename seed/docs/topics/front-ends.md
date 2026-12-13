Any server-rendering framework works with Aronia. The framework-free packages (`@aronia-cms/client`, `@aronia-cms/richtext` and `@aronia-cms/preview`) run anywhere. `@aronia-cms/react` adds React components for rich text, images, templates and preview. Astro (`@aronia-cms/astro`) and TanStack Start (`@aronia-cms/tanstack-start`, which re-exports `@aronia-cms/react`) have adapters with preview, revalidation and templates wired in.

## Typed end to end

`aronia codegen` writes `aronia.gen.ts` from the model: a type per content type, a discriminated union per component list, and the `Schema` the client is typed with. A field you rename in C# is a type error in the front end until you follow it.

## Astro

`@aronia-cms/astro` gives an Astro site a middleware, page resolution for the catch-all route, and components.

```ts
// src/middleware.ts
export const onRequest = aroniaMiddleware(cms);
```

The middleware serves the preview routes and puts a request-bound client in `Astro.locals.aronia`. Reads through that client set the page's `Cache-Tag` and `Cache-Control` headers.

The page cache and the signed revalidate endpoint (`/__aronia/revalidate`) exist only when a revalidate secret is configured: `ARONIA_REVALIDATE_SECRET`, or the middleware's `revalidateSecret` option. Without one, the endpoint answers 404 and nothing is cached in the front end, since nothing would tell it what changed. Pass `cache: null` to keep the endpoint but leave caching to a CDN.

The components are `RichText`, `Image`, `SeoHead`, `AroniaPreview` and `PageTemplate`, imported one file at a time (`@aronia-cms/astro/RichText.astro`). `PageTemplate` renders the template your `defineTemplates` registry has for the page's type, so the catch-all page needs no `switch`. `RichText` renders embedded components with your own Astro components, and the map must cover every component type the field allows. Its `nodes` option overrides top-level blocks, which is how these docs highlight code blocks.

For a static build, `@aronia-cms/astro/loader` is a content layer loader. The first build reads every page; later builds read only the change feed since the last one.

```ts
// src/content.config.ts
import { defineCollection } from "astro:content";
import { aroniaLoader } from "@aronia-cms/astro/loader";

export const collections = { pages: defineCollection({ loader: aroniaLoader({ client: cms }) }) };
```

## Preview

A preview link opens your front end with a token in a cookie, and every read on that request sees the drafts the token covers: a changeset, a stack of changesets, or the shared draft.

```sh
dotnet aronia cs preview
```

In preview, templates mark their fields with `editable(...)` attributes, so a click on the page opens the field in the admin, and the preview badge reloads the page when a draft in the stack changes.

## Revalidation

When something is published, the host posts a signed webhook to the front end with the cache tags that changed. The middleware purges the pages that read them, and the next request renders fresh. Pages that didn't read the change stay cached.
