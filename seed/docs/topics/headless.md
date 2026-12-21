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

The front end lives in `web/`. Running `dotnet aronia dev` (or `aspire run`) starts it with the database, the host, and the seed. By default, the front end runs on port 5181 (`dev.webPort` in `aronia.json`, or `--web-port`), and the host runs on port 5180 (`--cms-port`).

The front end reads from the host at `ARONIA_URL`, using `ARONIA_READ_TOKEN` when configured. Run `npm run codegen` after changing the C# model to regenerate `src/aronia.gen.ts`.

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

The middleware handles the preview routes and the revalidation endpoint, and attaches a request-scoped client to `Astro.locals.aronia`. Reads made through that client automatically populate `Cache-Tag` and `Cache-Control` response headers.

By default, Astro buffers the full page before sending it so reads by components rendered after the page's frontmatter can still add cache tags. Pass `stream: true` to stream the response instead. Declare the locals type in `src/env.d.ts` with `AroniaLocals<Schema>`, as shown in the [JavaScript packages reference](aronia:$js-client).

In production, set `ARONIA_ALLOWED_HOSTS` when building the Astro front end to the comma-separated public hostnames (include the port if it is not the scheme's default). The template's `astro.config.mjs` passes this list to Astro's `security.allowedDomains`, which stays empty by default instead of allowing every host. Do not set `security.allowedDomains` to `[{}]`, because a bare `{}` trusts `X-Forwarded-Host` from any caller and lets a visitor poison a `Host`-keyed cache with another host's page.

Your proxy must overwrite `Host` and `X-Forwarded-Host` with the public hostname. When Astro's own request URL is a probe host such as `localhost`, the Aronia middleware reads the `Host` header for site selection, preview routes, and the page cache. An unknown hostname on an indexable site returns `404` with `Cache-Control: no-store`.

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

`resolvePage` returns either the resolved page or a response for a redirect, a path with nothing published (`404`, rendered with `src/pages/404.astro`), or a members-only page (`401` or `403`). The layout puts `<SeoHead head={head} />` in `<head>` and `<AroniaPreview session={preview} />` at the end of `<body>`.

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

A missing template for a page type is a TypeScript error, so adding a page type to the C# model and running codegen highlights the templates left to create. You can add a `fallback` template to cover any remaining types.

A template's optional `head` sets the page's title and description, and `jsonLd` provides structured data describing what the page is about. The template receives the typed `entry`:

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

`RichText` renders a rich-text field to HTML and renders each embedded component using the matching Astro component from `components`. Each component receives `fields`, `componentKey`, `edit`, and `node` (see [Component views](#component-views)).

`components` is a plain record. If a component type is missing from it, that component is omitted from the page and a warning is logged. To require an entry for every component type the field allows, type the record with `RichTextComponents<C>`:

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

Its `nodes` option lets you override top-level blocks such as headings or code blocks. Each override receives the `node` and `html`, which is the default markup it would have rendered. (In `Aronia.Razor`, `<RichTextView>` provides the same hook via its `<Node>` template, which is how these docs highlight code blocks.)

### Static builds: the content layer loader

For static builds, `@aronia-cms/astro/loader` integrates with Astro's content layer. The initial build fetches all pages, and subsequent builds pull only entries changed since the last run:

```ts
// src/content.config.ts
import { defineCollection } from "astro:content";
import { aroniaLoader } from "@aronia-cms/astro/loader";
import { cms } from "./cms";

export const collections = { pages: defineCollection({ loader: aroniaLoader({ client: cms }) }) };
```

The loader reads as an anonymous visitor. Its first build asks the change feed for `since=latest` for its starting cursor, so it doesn't replay the log's history, then reads every route; later builds read only what changed since the last cursor. Because preview routes and the revalidation endpoint require live requests, static builds have neither. Trigger a rebuild on publish instead, for example from an `events` [webhook](aronia:$webhooks); [Rebuild a static site when content is published](aronia:$rebuild-static-site) has the steps.

## TanStack Start

`@aronia-cms/react` provides React components and hooks: `ComponentList`, `ComponentItem`, `RichText`, `Image`, `PageTemplate`, `PageProvider`, `defineTemplates`, `pageHead`, `PreviewProvider`, `PreviewBridge`, `useEditable`, `usePage`, and `usePreview`.

`@aronia-cms/tanstack-start` re-exports those (except `PreviewBridge`, which `AroniaPreview` mounts automatically) along with `AroniaPreview` and `seoHead`. Its `/server` entry point adds the server helpers (`aroniaHandler`, `loadPage`, `withRequest`). Import `@aronia-cms/tanstack-start/server` only from server functions and `src/server.ts`.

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

React's `RichText` requires the `components` prop whenever the field allows components, with an entry per allowed type.

For reads beyond the main page (such as a menu or a listing), wrap them in `withRequest(cms, (client, preview) => …)` inside a server function so their cache tags are included on the page.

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

A missing view is a type error. Because content can be newer than the deployed site, a component without a view is omitted at runtime and a warning is logged, rather than failing the page. To omit a type intentionally, pass `null`.

`edit` is a function, and Astro can't pass functions to a component that hydrates in the browser (`client:load`). Pass that component the result instead, such as `edit("image")`.

A component view can also read its current page without receiving a prop from the template. In React, call `usePage<Schema>()`, which `PageTemplate` provides (or `PageProvider` when rendering templates yourself). In Astro, call `pageOf(Astro.locals)`, which `resolvePage` and `PageTemplate.astro` set. Both return the full resolved page (`entry`, `route`, `breadcrumbs`), or `null` outside a page.

In preview, text fields on that page carry stega marks like any other value. `id`, `type`, and `locale` are safe to compare directly, while text needs `stegaClean`. Because these read from a React hook or Astro locals, pass needed values as props to islands that hydrate in the browser.

## Several sites in one app

One Astro or TanStack Start app can serve [several sites](aronia:$sites) from a single host, just as a Razor site does. Create the client without a `site` option, and the adapter picks each request's site: in preview it uses the preview token's site; otherwise it asks the host for the site whose origin or alias matches the request hostname.

Host-based selection requires `Aronia:Sites:{site}:Origin` for every site (and every locale on a `HostPerLocale` site). Outside development, a host serving multiple sites logs a single startup warning naming each missing origin key, while API-only hosts still start. Without origins, a multi-site front end cannot pick a site by hostname, and canonical links and sitemaps lack absolute URLs.

The Astro middleware and TanStack Start's `withRequest` and `loadPage` bind the request's client to that site with `forSite`. A page's menus, singletons, and listings then read from its own site, and a GraphQL document that declares `$site` gets it filled in. Because pages selected this way depend on the hostname, they vary on `Host` and the page cache keeps a copy per site.

Server routes outside a page, such as `/sitemap.xml`, get their client from `clientForRequest` (TanStack Start) or `Astro.locals.aronia.client`. To pin an app to one specific site, pass the adapter's `site` option. See [Add a second site](aronia:$add-a-site) for a walkthrough.

## Caching and revalidation

The built-in page cache and signed revalidation endpoint (`/__aronia/revalidate`) activate only when a revalidation secret is configured via `ARONIA_REVALIDATE_SECRET` or the middleware's `revalidateSecret` option. Without a secret, the endpoint returns 404 and the front end skips caching so stale pages cannot get stuck.

In development (Vite's `import.meta.env.DEV`, or `NODE_ENV=development`), there is no default page cache either, so template changes show on the next request. Any `cache` you pass in explicitly is still used. Vitest also sets `import.meta.env.DEV`, so tests get no default cache unless you pass one.

The same rules apply to TanStack Start's `aroniaHandler`. Pass `cache: null` if you want to keep the revalidation endpoint while delegating caching to an external CDN.

When content is published, the host sends a signed [revalidation webhook](aronia:$webhooks) containing the affected cache tags. The endpoint verifies its signature and purges only the pages that read those entries, so the next visitor gets fresh HTML while unrelated pages stay cached. Give the adapter a `purge` function to purge a CDN's cache by tag too.

To set up revalidation in production:

```sh
dotnet aronia webhooks create revalidate --kind revalidate --url https://www.example.com/__aronia/revalidate
```

Pass the printed signing secret (`whsec_…`) to the front end as `ARONIA_REVALIDATE_SECRET`. [Deploy](aronia:$deploy) covers the remaining production setup: preview origins, rate limits, and GraphQL registration.

Published pages are sent with `public, max-age=0, s-maxage=31536000, stale-while-revalidate=60` (the `cacheControl` option). Preview responses are sent with `private, no-store`, and responses for signed-in visitors are sent with `private, max-age=0`.

## Other frameworks

Any server-rendering framework can use the framework-agnostic packages directly:

| Package | Purpose |
|---|---|
| `@aronia-cms/client` | Reads the Query API with typed queries and resolves paths (`cms.resolve`). Includes SEO helpers (`canonicalUrl`, `alternateLinks`, `jsonLd`, `sitemap`, `robots`), image helpers, the revalidation handler (`createRevalidateHandler`), and the page cache (`createTagCache`). |
| `@aronia-cms/richtext` | Renders rich text to HTML (`toHtml`) and converts to and from Markdown. |
| `@aronia-cms/preview` | Handles preview routes (`handlePreviewRequest`), reads a request's preview session, and provides stega helpers, editable attributes, and the browser bridge and overlay. |
| `@aronia-cms/react` | Provides React components for any React framework. |

Wire them as the adapters do: run `handlePreviewRequest` and the revalidation handler first, read through a client bound to the request's preview token and a tag collector, and copy the tags to the response's `Cache-Tag` header. The [JavaScript packages reference](aronia:$js-client) lists every export.

## The host on its own

With the pages rendered elsewhere, the host serves only the APIs, the admin, and sign-in. That lets you compile it to a native binary, which isn't possible for a host with a Razor site. See [Publish a native AOT host](aronia:$native-aot).
