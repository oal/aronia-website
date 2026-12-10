Any server-rendering framework works with Aronia. The framework-free packages (`@aronia-cms/client`, `@aronia-cms/richtext` and `@aronia-cms/preview`) run anywhere, and Astro and TanStack Start have adapters with preview, revalidation and templates wired in.

## Typed end to end

`aronia codegen` writes `aronia.gen.ts` from the model: a type per content type, a discriminated union per component list, and the `Schema` the client is typed with. A field you rename in C# is a type error in the front end until you follow it.

## Astro

`@aronia-cms/astro` gives an Astro site a middleware, page resolution for the catch-all route, and components.

```ts
// src/middleware.ts
export const onRequest = aroniaMiddleware(cms);
```

The middleware serves the preview routes and the signed revalidate endpoint, keeps a page cache indexed by cache tag, and puts a request-bound client in `Astro.locals.aronia`. Reads through that client set the page's `Cache-Tag` and `Cache-Control` headers.

The components are `RichText`, `Image`, `SeoHead` and `AroniaPreview`. `RichText` renders embedded components with your own Astro components, and the map must cover every component type the field allows. Its `nodes` option overrides top-level blocks, which is how these docs highlight code blocks.

## Preview

A preview link opens your front end with a token in a cookie, and every read on that request sees the drafts the token covers: a changeset, a stack of changesets, or the shared draft.

```sh
dotnet aronia cs preview
```

In preview, templates mark their fields with `editable(...)` attributes, so a click on the page opens the field in the admin, and the preview badge reloads the page when a draft in the stack changes.

## Revalidation

When something is published, the host posts a signed webhook to the front end with the cache tags that changed. The middleware purges the pages that read them, and the next request renders fresh. Pages that didn't read the change stay cached.
