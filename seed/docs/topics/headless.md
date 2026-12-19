A headless front end runs separately from the CMS host and reads published content over the [Query API](aronia:$query-api). Aronia has adapters for two server-rendering frameworks, Astro (`@aronia-cms/astro`) and TanStack Start (`@aronia-cms/tanstack-start`), and framework-agnostic packages for any other. Each adapter gives the front end:

- one catch-all route that resolves the request's path through the Query API, and a registry with one template per page type;
- a request-scoped client whose reads set the page's `Cache-Tag` and `Cache-Control` headers;
- a page cache that a publish purges by tag, through a signed revalidation endpoint;
- the preview routes, the preview badge, and click-to-edit (see [Live preview and click-to-edit](aronia:$preview)).

This page shows how the pieces fit. The options of each function and component are in the [JavaScript packages reference](aronia:$js-client).

## Scaffold a project

The project template ships both, alongside the host, the model, and the tests:

```sh
dotnet new aronia -n Example --frontend tanstack   # the default
dotnet new aronia -n Example --frontend astro
```

Add `--starter blog` to either for a finished blog, with cursor paging, search, a feed, and a component inside rich text to copy from.

The front end is in `web/`. `dotnet aronia dev` (or `aspire run`) starts it with the database, the host, and the seed, on `aronia.json`'s `dev.webPort` (`--web-port`, default 5181); the host is on `--cms-port` (default 5180). The front end reads from the host at `ARONIA_URL`, with a read token in `ARONIA_READ_TOKEN` when it has one, and `npm run codegen` regenerates `src/aronia.gen.ts` after a model change.

Both starters create the client in a server-only module, so the host's URL and a read token never reach the browser:

```ts
// src/cms.ts (Astro; in TanStack Start, src/server/cms.ts importing "../aronia.gen")
import { createClient } from "@aronia-cms/client";
import { schema, type Schema } from "./aronia.gen";

export const cms = createClient<Schema>({
  baseUrl: process.env["ARONIA_URL"] ?? "http://localhost:5180",
  schema,
  ...(process.env["ARONIA_READ_TOKEN"] ? { token: process.env["ARONIA_READ_TOKEN"] } : {}),
});
```

## Astro

`@aronia-cms/astro` provides middleware, catch-all route resolution, and rendering components for Astro sites rendered on demand (`output: "server"`; the starter uses `@astrojs/node`).

### The middleware

```ts
// src/middleware.ts
import { aroniaMiddleware } from "@aronia-cms/astro";
import { cms } from "./cms";

export const onRequest = aroniaMiddleware(cms);
```

The middleware handles the preview routes and the revalidation endpoint, and attaches a request-scoped client to `Astro.locals.aronia`. Reads made through that client automatically populate `Cache-Tag` and `Cache-Control` response headers. By default, a page is buffered in full before it is sent, so reads made by components rendered after the page's frontmatter tag it too; `stream: true` streams it instead. Declare the locals in `src/env.d.ts` with `AroniaLocals<Schema>`, as the [reference](aronia:$js-client) shows.

### The catch-all page and templates

One page, `src/pages/[...path].astro`, matches every path (`/` too), resolves it, and renders the template for the entry's type:

```astro
---
import { pageHead, resolvePage, seoHead } from "@aronia-cms/astro";
import PageTemplate from "@aronia-cms/astro/PageTemplate.astro";
import Layout from "../layouts/Layout.astro";
import type { Schema } from "../aronia.gen";
import { templates } from "../templates";

const result = await resolvePage(Astro);
if (result.kind !== "page") return result.response;
const { page, preview, site } = result;
const head = seoHead(page, { ...pageHead<Schema>(templates, page), site, noIndex: preview !== null });
---
<Layout head={head} preview={preview}>
  <PageTemplate templates={templates} page={page} />
</Layout>
```

`resolvePage` returns the page, or a response to return for a redirect, a path with nothing published (`404`, rendered with `src/pages/404.astro`), or a members-only page (`401` or `403`). The layout puts `<SeoHead head={head} />` in its `<head>` and `<AroniaPreview session={preview} />` at the end of its `<body>`.

`PageTemplate` looks up the right template from your `defineTemplates` registry automatically, so you don't need a `switch` block in your catch-all route:

```ts
// src/templates/index.ts
import { defineTemplates } from "@aronia-cms/astro";
import type { Schema } from "../aronia.gen";
import PageTemplate from "./PageTemplate.astro";
import PostTemplate from "./PostTemplate.astro";

export const templates = defineTemplates<Schema>()({
  page: { component: PageTemplate, head: (entry) => ({ description: entry.fields.summary }) },
  post: { component: PostTemplate },
});
```

A page type without a template is a type error, so adding a page type to the C# model and running codegen lists the work left; a `fallback` template covers the rest. A template's optional `head` sets the page's title and description, and `jsonLd` provides structured data describing what the page is about. The template gets the typed `entry`:

```astro
---
import { editableFor, type TemplateProps } from "@aronia-cms/astro";
import RichText from "@aronia-cms/astro/RichText.astro";
import type { Schema } from "../aronia.gen";

type Props = TemplateProps<Schema, "page">;

const { entry } = Astro.props;
const { heading, summary, body } = entry.fields;
const editable = editableFor(Astro.locals.aronia.preview);
---
<article>
  <h1 {...editable(entry, "heading")}>{heading}</h1>
  {summary !== null && <p class="summary" {...editable(entry, "summary")}>{summary}</p>}
  <RichText value={body} />
</article>
```

### Components

Components (`ComponentList`, `ComponentItem`, `RichText`, `Image`, `SeoHead`, `AroniaPreview`, and `PageTemplate`) are imported individually, for example `@aronia-cms/astro/RichText.astro`.

`RichText` renders a rich-text field with the same markup as everywhere else, and each embedded component with your Astro component from `components`, which gets `fields`, `componentKey`, `edit`, and `node` (see [Component views](#component-views)). `components` is a plain record, and a component type without an entry in it is omitted from the page, with a warning logged. To make the compiler require one per component type the field allows, type the record with `RichTextComponents<C>`:

```astro
---
import RichText from "@aronia-cms/astro/RichText.astro";
import type { RichTextComponents } from "@aronia-cms/astro";
import type { FactBox, Quote } from "../aronia.gen";
import FactBoxView from "../components/FactBoxView.astro";
import QuoteView from "../components/QuoteView.astro";

// The body is a RichText<Quote | FactBox>: leaving either out is a type error.
const components: RichTextComponents<Quote | FactBox> = { quote: QuoteView, factBox: FactBoxView };
const { entry } = Astro.props;
---
<RichText value={entry.fields.body} of={entry} field="body" components={components} />
```

Its `nodes` option lets you override top-level blocks such as headings or code blocks: each override gets the `node` and `html`, the markup it would have had (in `Aronia.Razor`, `<RichTextView>` provides the same hook via its `<Node>` template, which is how these docs highlight code blocks).

### Static builds: the content layer loader

For static builds, `@aronia-cms/astro/loader` integrates with Astro's content layer. The initial build fetches all pages, and subsequent builds pull only entries changed since the last run:

```ts
// src/content.config.ts
import { defineCollection } from "astro:content";
import { aroniaLoader } from "@aronia-cms/astro/loader";
import { cms } from "./cms";

export const collections = { pages: defineCollection({ loader: aroniaLoader({ client: cms }) }) };
```

The loader reads as an anonymous visitor. Because preview routes and the revalidation endpoint handle live requests, pages built ahead of time have neither; rebuild on publish instead, for example from an `events` [webhook](aronia:$webhooks).

## TanStack Start

`@aronia-cms/react` provides React components and hooks (`ComponentList`, `ComponentItem`, `RichText`, `Image`, `PageTemplate`, `defineTemplates`, `pageHead`, `PreviewProvider`, `PreviewBridge`, `useEditable`, and `usePreview`). `@aronia-cms/tanstack-start` re-exports those (all but `PreviewBridge`, which `AroniaPreview` mounts automatically) alongside `AroniaPreview` and `seoHead`, and its `/server` entry adds the server helpers (`aroniaHandler`, `loadPage`, `withRequest`). Import `@aronia-cms/tanstack-start/server` only from server functions and `src/server.ts`.

### The handler

`aroniaHandler` wraps TanStack Start's own request handler in the server entry: the preview routes, the revalidation endpoint, then the page cache for everything else.

```ts
// src/server.ts
import handler, { createServerEntry } from "@tanstack/react-start/server-entry";
import { aroniaHandler } from "@aronia-cms/tanstack-start/server";

const aronia = aroniaHandler();

export default createServerEntry({ fetch: (request) => aronia(request, (r) => handler.fetch(r)) });
```

### The catch-all route and templates

A server function resolves the path with `loadPage`, which sets the response's cache headers and throws a redirect or a missing route as the router's own `redirect` and `notFound`:

```ts
// src/server/page.ts
import { createServerFn } from "@tanstack/react-start";
import { loadPage, pathInput } from "@aronia-cms/tanstack-start/server";
import { cms } from "./cms";

export const resolvePage = createServerFn({ method: "GET" })
  .validator(pathInput)
  .handler(({ data: path }) => loadPage(cms, path));
```

The catch-all route, `src/routes/$.tsx`, loads the page, writes its head, and renders its template inside `AroniaPreview`:

```tsx
import { createFileRoute } from "@tanstack/react-router";
import { PageTemplate, AroniaPreview, pageHead, seoHead } from "@aronia-cms/tanstack-start";
import type { Schema } from "../aronia.gen";
import { resolvePage } from "../server/page";
import { templates } from "../templates";

export const Route = createFileRoute("/$")({
  loader: ({ location }) => resolvePage({ data: location.pathname }),
  head: ({ loaderData }) => {
    if (!loaderData) return {};
    return seoHead(loaderData.page, { ...pageHead<Schema>(templates, loaderData.page), site: loaderData.site, noIndex: loaderData.preview !== null });
  },
  component: CatchAll,
});

function CatchAll() {
  const { page, preview } = Route.useLoaderData();
  return (
    <AroniaPreview session={preview}>
      <PageTemplate<Schema> templates={templates} page={page} />
    </AroniaPreview>
  );
}
```

In React the registry holds the components themselves, and a template's `head` and `jsonLd` are static properties of its component:

```tsx
// src/templates/PageTemplate.tsx
import { RichText, useEditable, type TemplateHead, type TemplateProps } from "@aronia-cms/tanstack-start";
import type { Page, Schema } from "../aronia.gen";

export function PageTemplate({ entry }: TemplateProps<Schema, "page">) {
  const editable = useEditable();
  return (
    <article>
      <h1 {...editable(entry, "heading")}>{entry.fields.heading}</h1>
      <RichText value={entry.fields.body} />
    </article>
  );
}

PageTemplate.head = (entry: Page): TemplateHead => ({ description: entry.fields.summary });

// src/templates/index.ts
import { defineTemplates } from "@aronia-cms/tanstack-start";
import type { Schema } from "../aronia.gen";
import { PageTemplate } from "./PageTemplate";

export const templates = defineTemplates<Schema>()({ page: PageTemplate });
```

React's `RichText` requires its `components` exactly when the field allows components, with one per type. For reads beyond the page (a menu, a listing), wrap them in `withRequest(cms, (client, preview) => …)` inside a server function, so their tags join the page's.

## Component views

A component field holds components of several types, and each type has a view. `ComponentList` picks the view for each component, and `ComponentItem` does the same for a field that holds only one:

```tsx
import { ComponentItem, ComponentList, type ComponentViewProps } from "@aronia-cms/tanstack-start";
import type { Article, FactBox, Hero, Quote } from "../aronia.gen";

export function ArticleBody({ entry }: { entry: Article }) {
  return (
    <>
      <ComponentItem value={entry.fields.factBox} of={entry} field="factBox" components={{ factBox: FactBoxView }} />
      <ComponentList items={entry.fields.sections} of={entry} field="sections" components={{ hero: HeroView, quote: QuoteView }} />
    </>
  );
}

function HeroView({ fields, edit }: ComponentViewProps<Hero>) {
  return (
    <section>
      <h2 {...edit("headline")}>{fields.headline}</h2>
      {fields.text !== null && <p {...edit("text")}>{fields.text}</p>}
    </section>
  );
}
```

In Astro, import them from `@aronia-cms/astro/ComponentList.astro` and `@aronia-cms/astro/ComponentItem.astro`, with the same props. A view is an `.astro` file that declares `type Props = ComponentViewProps<Hero>`, with the type from `@aronia-cms/astro`.

A view gets three things: the component's `fields`, its `componentKey`, and `edit`, which makes a field clickable in the [preview](aronia:$preview). `edit` already knows where the component is, so the same view works in a list, in its own field, in rich text, and as a shared component. For a component that holds nested components, pass its `edit` on: `<ComponentList items={fields.buttons} of={edit} field="buttons" … />`.

A missing view is a type error. Content can still be newer than the deployed site, so at runtime a component without a view is omitted from the page and a warning is logged; the page doesn't fail. To omit a type intentionally, pass `null`.

`edit` is a function, and Astro can't pass functions to a component that hydrates in the browser (`client:load`). Pass that component the result instead, such as `edit("image")`.

## Several sites in one app

One Astro or TanStack Start app can serve [several sites](aronia:$sites) of a host, as a Razor site does. Create the client without a `site`, and the adapter picks each request's site: the preview token's in preview, else the site whose origin is the request's host name (or an alias of it, by asking the host). The middleware (Astro) and `withRequest` and `loadPage` (TanStack Start) bind the request's client to that site with `forSite`, so a page's menus, singletons, and listings read its own site, and a GraphQL document that declares `$site` gets it filled in. Pages picked that way vary on `Host`, so the page cache keeps a copy per site. Server routes outside a page, such as `/sitemap.xml`, take their client from `clientForRequest` (TanStack Start) or `Astro.locals.aronia.client`. To pin an app to one site of several, pass the adapter's `site` option. [Add a second site](aronia:$add-a-site) walks through it.

## Caching and revalidation

The built-in page cache and signed revalidation endpoint (`/__aronia/revalidate`) activate only when a revalidation secret is configured via `ARONIA_REVALIDATE_SECRET` or the middleware's `revalidateSecret` option. Without a secret, the endpoint returns 404 and the front end skips caching so stale pages cannot get stuck.

In development (Vite's `import.meta.env.DEV`, else `NODE_ENV=development`) there is no page cache by default either, so a changed template shows on the next request. A `cache` you pass in is still used there. Vitest sets `import.meta.env.DEV`, so tests of your app get no default cache; pass one if a test needs it.

The same rules apply to TanStack Start's `aroniaHandler`. Pass `cache: null` if you want to keep the revalidation endpoint while delegating caching to an external CDN.

When content is published, the host sends a signed [revalidation webhook](aronia:$webhooks) containing the affected cache tags. The endpoint verifies its signature and purges only the pages that read those entries, so the next visitor gets fresh HTML while unrelated pages stay cached. Give the adapter a `purge` function to purge a CDN's cache by tag too. To set it up in production:

```sh
dotnet aronia webhooks create revalidate --kind revalidate --url https://www.example.com/__aronia/revalidate
```

and pass the printed signing secret (`whsec_…`) to the front end as `ARONIA_REVALIDATE_SECRET`. [Deploy](aronia:$deploy) lists the rest: where previews open, rate limits, and GraphQL registration.

Published pages are sent with `public, max-age=0, s-maxage=31536000, stale-while-revalidate=60` (the `cacheControl` option), preview responses with `private, no-store`, and responses for signed-in visitors with `private, max-age=0`.

## Other frameworks

Any server-rendering framework can use the framework-agnostic packages directly:

- `@aronia-cms/client` reads the Query API with typed queries, resolves paths (`cms.resolve`), and has the SEO helpers (`canonicalUrl`, `alternateLinks`, `jsonLd`, and `sitemap` and `robots` for the routes you serve them from), the image helpers, the revalidation handler (`createRevalidateHandler`), and the page cache (`createTagCache`).
- `@aronia-cms/richtext` renders rich text to HTML (`toHtml`) and converts it to and from Markdown.
- `@aronia-cms/preview` handles the preview routes (`handlePreviewRequest`), reads a request's preview session, and has the stega helpers, the editable attributes, and the bridge and overlay for the browser.
- `@aronia-cms/react` provides the React components for any React framework.

Wire them as the adapters do: run `handlePreviewRequest` and the revalidation handler first, read through a client bound to the request's preview token and a tag collector, and copy the tags to the response's `Cache-Tag` header. The [JavaScript packages reference](aronia:$js-client) lists every export.

## The host on its own

With the pages rendered elsewhere, the host serves only the APIs, the admin, and sign-in. That lets you compile it to a native binary, which isn't possible for a host with a Razor site: see [Publish a native AOT host](aronia:$native-aot).
