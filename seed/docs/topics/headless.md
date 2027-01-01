A headless front end runs separately from the CMS host and reads published content over the [Query API](aronia:$query-api). Aronia has adapters for two server-rendering frameworks, Astro (`@aronia-cms/astro`) and TanStack Start (`@aronia-cms/tanstack-start`), and framework-agnostic packages for any other. Each adapter gives the front end:

- a helper for the catch-all route: `resolvePage` (Astro, for the starter's `src/pages/[...path].astro`) or `loadPage` (TanStack Start, called from a server function for the starter's `$.tsx` route), and a registry with one template per page type;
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

Add `--starter blog` to either for a finished blog, with numbered pages, search, a feed, and a component inside rich text to copy from.

The front end lives in `web/`. Running `dotnet aronia dev` (or `aspire run`) starts it with the database, the host, and the seed when the database is empty. By default, the front end runs on port 5181 (`dev.webPort` in `aronia.json`, set with `--web-port` when scaffolding), and the host runs on port 5180 (set with `--cms-port` when scaffolding).

The front end reads from the host at `ARONIA_URL`, using `ARONIA_READ_TOKEN` when configured. Only a development server has a default address (and tests under Vitest; with another test runner, set `ARONIA_URL`): the built server does not start without `ARONIA_URL`. Run `npm run codegen` after changing the C# model to regenerate `src/aronia.gen.ts`.

Both starters create the client in a server-only module, so the host's URL and a read token never reach the browser:

```ts
// src/cms.ts (Astro; in TanStack Start, src/server/cms.ts importing "../aronia.gen")
import { aroniaUrl, createClient } from "@aronia-cms/client";
import { schema, type Schema } from "./aronia.gen";

export const cms = createClient<Schema>({
  baseUrl: aroniaUrl("http://localhost:5180"), // ARONIA_URL; the address here is for development only
  schema,
  ...(process.env["ARONIA_READ_TOKEN"] ? { token: process.env["ARONIA_READ_TOKEN"] } : {}),
});
```

The built Astro starter and the TanStack starter send a `Content-Security-Policy` (Astro's dev server sends none), so the browser blocks scripts from other sites until you [allow them](aronia:$deploy#allow-scripts-from-other-sites).

## Astro

`@aronia-cms/astro` provides middleware, catch-all route resolution, and rendering components for Astro sites rendered on demand (`output: "server"`; the starter uses `@astrojs/node`).

### The middleware

```ts
// src/middleware.ts
import { aroniaMiddleware } from "@aronia-cms/astro";
import { cms } from "./cms";

export const onRequest = aroniaMiddleware(cms);
```

The middleware handles the preview routes, the revalidation endpoint, and the statistics collect endpoint (`/__aronia/collect`), and attaches a request-scoped client to `Astro.locals.aronia`. Reads made through that client automatically populate `Cache-Tag` and `Cache-Control` response headers.

By default, Astro buffers the full page before sending it so reads by components rendered after the page's frontmatter can still add cache tags. Pass `stream: true` to stream the response instead. Declare the locals type in `src/env.d.ts` with `AroniaLocals<Schema>`, as shown in the [JavaScript packages reference](aronia:$js-client).

In production, set `ARONIA_ALLOWED_HOSTS` when building the Astro front end to the comma-separated public hostnames (include the port if it is not the scheme's default). The template's `astro.config.mjs` passes this list to Astro's `security.allowedDomains`, which stays empty by default instead of allowing every host.

:::callout{tone=warning title="Do not set security.allowedDomains to [{}]"}
Do not set `security.allowedDomains` to `[{}]`, because a bare `{}` trusts `X-Forwarded-Host` from any caller and lets a visitor poison a `Host`-keyed cache with another host's page.
:::

Your proxy must overwrite `Host` and `X-Forwarded-Host` with the public hostname. When Astro's own request URL is a probe host such as `localhost`, the Aronia middleware reads the `Host` header for site selection, preview routes, and the page cache. Any `Host` that is not itself a probe host is used as-is; a probe `Host` is used only when it matches a configured origin by host and port (a portless origin counts its scheme's default port).

Site selection checks an explicit `site` first, then the only served site, then a preview token's site, then a match on the request's host against configured origins by host, and by port only where the origin names a port, then the site the CMS says the host is an alias of (`resolve?url=`), then the first site on a probe host or when it isn't indexable, otherwise a 404. A failed origin lookup keeps Astro's URL with `Cache-Control: no-store`.

With several sites and no explicit `site` or preview token, a probe `Host` matching no configured origin serves the first site. An unknown non-probe hostname returns `404` with `Cache-Control: no-store` only when the first site is indexable. A single-site app serves the page by path regardless of hostname, except that on a host-per-locale site an unknown non-probe hostname returns `404` only when that site is indexable, and serves the default locale otherwise.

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
const own = pageHead<Schema>(templates, page);
const head = seoHead(page, { ...own, site, noIndex: preview !== null || own.noIndex === true });
---
<Layout head={head} preview={preview}>
  <PageTemplate templates={templates} page={page} />
</Layout>
```

`resolvePage` returns either the resolved page or a response for a redirect, a missing path (`404`), a gone path (`410`), or a members-only page (`401` or `403`). The layout puts `<SeoHead head={head} />` in `<head>` and `<AroniaPreview session={preview} />` at the end of `<body>`.

Missing and gone paths render `src/pages/404.astro` with status `404` or `410`:

- For a missing path, the middleware carries what the first pass read and its response headers into Astro's second pass, so the 404 page's `Cache-Tag` holds the tags of both passes.
- If the layout fails on the 404 page, the failure is logged and answered with a short plain `404` with `Cache-Control: no-store`, without cache tags.
- If `src/pages/404.astro` is prerendered, Astro cannot rewrite an on-demand route to it, so a gone path returns a short plain HTML `410` response with its cache headers and tags intact.

A page that fails renders `src/pages/500.astro` with status `500`, `Cache-Control: no-store` and the security headers. Keep that page (and its layout) free of CMS reads: reading from the CMS may be what failed, and with the page view's limit a read made there gets only what is left, never a new wait. Keep it rendered on demand, not prerendered. The starter has one.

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

A template's optional `head` sets the page's title and description. It can also set `noIndex`, `canonical`, and `image`, a share image for Open Graph and Twitter cards. `pageHead` forwards those fields to `seoHead`, which writes the canonical link, `hreflang` alternates, robots meta tag, share image tags, and structured data. `noIndex: true` asks search engines not to index the page; a page in preview or on a site that isn't indexable always renders `noindex`, and a template cannot remove it. `jsonLd` provides structured data describing what the page is about. The template receives the typed `entry`:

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

`image` is `{ url, alt?, width?, height? }` or `null`. Build it from an asset stub with `shareImageOf(asset, preset?)` from `@aronia-cms/client`, which returns a JPEG or PNG transform for link previews, or `null` for an SVG, a file the host doesn't transform, or a preset that allows neither JPEG nor PNG.

`seoHead` writes `og:image` and `twitter:card: summary_large_image`, plus `og:image:alt`, `og:image:width`, and `og:image:height` when the image carries them. A relative image URL is made absolute on the site's origin; an absolute one is kept as-is. Without an origin (no site origin and no `baseUrl`) the share image is left out. It writes no other Open Graph tags. Templates' head text and image text pass through `stegaClean`.

### Components

Components (`ComponentList`, `ComponentItem`, `RichText`, `Image`, `FieldHint`, `SeoHead`, `AroniaPreview`, `AroniaStatistics`, `SearchStatistics`, and `PageTemplate`) are imported individually, for example `@aronia-cms/astro/RichText.astro`.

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

The loader reads as an anonymous visitor. On the first build, it requests `since=latest` from the change feed to get a starting cursor without replaying history, then resolves every route. An older host that does not know `latest` falls back to draining the feed from the start. Later builds read only the changes since the saved cursor, and also re-resolve pages that show a changed entry. Because preview routes and the revalidation endpoint require live requests, static builds have neither; trigger a rebuild on publish with an `events` [webhook](aronia:$webhooks) instead (see [Rebuild a static site when content is published](aronia:$rebuild-static-site)).

## TanStack Start

`@aronia-cms/react` provides React components and hooks: `ComponentList`, `ComponentItem`, `RichText`, `Image`, `FieldHint`, `PageTemplate`, `PageProvider`, `defineTemplates`, `pageHead`, `PreviewProvider`, `PreviewBridge`, `useEditable`, `usePage`, and `usePreview`.

`@aronia-cms/tanstack-start` re-exports those (except `PreviewBridge`, which `AroniaPreview` mounts automatically) along with `AroniaPreview`, `AroniaStatistics`, `seoHead`, `routerNonce`, and `Form` from `@aronia-cms/forms/react`. Its `/server` entry point adds the server helpers (`aroniaHandler`, `loadPage`, `withRequest`, `clientForRequest`, `pathInput`, `cacheAtMost`, and `formStateOf`). Import `@aronia-cms/tanstack-start/server` only from server functions and `src/server.ts`.

### The handler

`aroniaHandler` wraps TanStack Start's own request handler in the server entry: the preview routes, the revalidation endpoint, the statistics collect endpoint (`/__aronia/collect`), then the page cache for everything else. Its `visitor` hook, like Astro's middleware's, names a signed-in visitor from the app's own sign-in; their request neither reads from nor fills the shared page cache.

```ts
// src/server.ts
import handler, { createServerEntry } from "@tanstack/react-start/server-entry";
import { aroniaHandler } from "@aronia-cms/tanstack-start/server";

const aronia = aroniaHandler();

export default createServerEntry({ fetch: (request) => aronia(request, (r) => handler.fetch(r)) });
```

### The catch-all route and templates

A server function resolves the path with `loadPage`. It sets the response's cache headers and throws redirects as the router's `redirect`, missing routes as `notFound`, and gone paths as `notFound` with status `410`:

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
    const own = pageHead<Schema>(templates, loaderData.page);
    return seoHead(loaderData.page, { ...own, site: loaderData.site, noIndex: loaderData.preview !== null || own.noIndex === true });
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

## Lists in pages

A list pages either with cursors or with numbered pages. Cursors are the default for "load more", exports and reading every entry: follow `next`. Numbered pages use `offset` with `count: "exact"`: `offset` is how many entries to skip, from `0` to `Aronia:Query:MaxOffset` (`10 000` by default), and `total` is the match count. Entries can move between pages when content changes between two reads. The [Query API reference](aronia:$query-api#paging) has the exact rules.

In Astro, read the list in the page frontmatter so a 404 still goes through `aroniaMiddleware` and keeps the list's cache tags:

```ts
// src/pages/[...path].astro (frontmatter)
const raw = Astro.url.searchParams.get("page") ?? "1";
const page = /^[1-9][0-9]{0,4}$/.test(raw) ? Number(raw) : null;
if (page === null) return new Response(null, { status: 404 });
const size = 9;
const list = await Astro.locals.aronia.client.entries("post", {
  offset: (page - 1) * size, limit: size, count: "exact", sort: "-publishedOn",
});
if (page > 1 && list.items.length === 0) return new Response(null, { status: 404 });
const canonical = page === 1 ? undefined : `?page=${page}`;
```

In TanStack Start, keep `page` as a raw string in `validateSearch`, validate it in the server function inside `withRequest`, and throw `notFound()` for an invalid or past-the-end page:

```ts
// src/server/page.ts (inside withRequest)
const raw = page ?? "1";
if (!/^[1-9][0-9]{0,4}$/.test(raw)) throw notFound();
const number = Number(raw);
const size = 9;
const list = await client.entries("post", {
  offset: (number - 1) * size, limit: size, count: "exact", sort: "-publishedOn",
});
if (number > 1 && list.items.length === 0) throw notFound();
const canonical = number === 1 ? undefined : `?page=${number}`;
```

Check that the offset fits `Aronia:Query:MaxOffset` before calling the operation, or the API refuses it with `usage`/`badInput`. Use `canonicalUrl(page, { canonical })` (Astro) or the `canonical` option of your head helper for each page's canonical URL, and add the page number to the title. The pager should link page 1 without `?page=1`, mark the current page with `aria-current="page"`, and shorten long gaps with `…`. The blog starter's `web-shared/src/paging.ts` and `AroniaStarter.Cms/Paging.cs` hold these rules.

## Menus around a page

A menu, a footer, or site settings usually need only the site and the locale. The address already gives the locale, so the shell's queries can run beside the page's own `resolve` instead of one round trip after it. Read them in a batch, not as queries added to `resolve`: the batch starts beside `resolve` for each request, and its shared site and locale tags are merged into every page that reads it, so a menu publish purges every cached page carrying those tags. The options and types are in the [JavaScript packages reference](aronia:$js-client#page-shell).

In Astro, `defineShell<Schema>()` declares the queries and `resolvePage(Astro, { select, shell })` starts their batch beside `resolve`:

```ts
// src/shell.ts
import { defineShell } from "@aronia-cms/astro";
import type { Schema } from "./aronia.gen";

export const shell = defineShell<Schema>()(({ q, site, locale }) => ({
  main: q.singleton("menu", { key: "main", locale }),
}));
```

The catch-all page passes `shell` to `resolvePage`. The layout calls `readShell(Astro, shell)` to get the answer without a second read:

```astro
---
// src/layouts/Layout.astro
import { readShell } from "@aronia-cms/astro";
import { isAroniaError, isProblem } from "@aronia-cms/client";
import { shell } from "../shell";

// In an app serving several sites, catch not_found: a host no site has reaches its 404 page
// with readShell throwing the request's unknownHost.
const answer = await readShell(Astro, shell).catch((error: unknown) => {
  if (isAroniaError(error, "not_found")) return null;
  throw error;
});
const main = answer?.main;
const items = main === undefined || isProblem(main) ? [] : main.fields.items;
---
```

In an app serving several sites, a host that matches none gets its 404 from `resolvePage` and has `Astro.locals.aronia.unknownHost` set; `readShell` throws that error, so the layout catches `not_found` to render the 404 page. `readShell` also works without the `shell` option on `resolvePage`; it then reads the batch at the layout, as before. On a 404 page it reuses the read the catch-all started, so the page and its layout still make one batch; a 410 page's 404 reads again.

In TanStack Start, the root loader and the page's loader already run together. Put the shell in a server function wrapped in `withRequest`, so its tags reach the response, and call it from the root route's loader:

```ts
// src/server/shell.ts
import { createServerFn } from "@tanstack/react-start";
import { withRequest } from "@aronia-cms/tanstack-start/server";
import { cms } from "./cms";

export const readShell = createServerFn({ method: "GET" }).handler(() =>
  withRequest(cms, (client) => client.batch({
    main: client.q.singleton("menu", { key: "main" }),
  })),
);
```

```tsx
// src/routes/__root.tsx
export const Route = createRootRoute({
  loader: () => readShell(),
  component: Root,
});
```

Pass the locale to the singleton when the site has several. On a site with a host per locale, get it from the request with `localeOfRequest` rather than from the path.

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

`ComponentList` and `ComponentItem` also accept `props`: an object, or a function of the item, spread on each view after its own `fields`, `componentKey`, and `edit`. Those three keys (and React's `key`) cannot be passed in `props`; TypeScript rejects them. A view that needs extra props declares them on its props type (`ComponentViewProps<Hero> & { tone: string }`), and `ComponentViews<C, P>` carries `P`. The list infers `P` from `props`, not from `components`, so a view that requires a prop the list doesn't supply is a type error.

```tsx
<ComponentList
  items={entry.fields.sections}
  of={entry}
  field="sections"
  components={views}
  props={(item) => ({ tone: item.type === "quote" ? "quiet" : "loud" })}
/>
```

React's `ComponentList` also takes `children(view, item)` to wrap each rendered view, for example in an `<li>`. A component without a view, or mapped to `null`, is omitted and not wrapped. Astro's `ComponentList.astro` and `ComponentItem.astro` take the same `props`. For a loop written in the template, `@aronia-cms/astro` exports `viewOf(components, component, of, field, key, active, extra?)`, which returns the view and its props (`fields`, `componentKey`, `edit`, then `extra`) for one component.

A view gets three things: the component's `fields`, its `componentKey`, and `edit`, which makes a field clickable in the [preview](aronia:$preview). `edit` already knows where the component is, so the same view works in a list, in its own field, in rich text, and as a shared component. For a component that holds nested components, pass its `edit` on: `<ComponentList items={fields.buttons} of={edit} field="buttons" … />`.

In preview, a view can also render the placeholder of an empty field with `<FieldHint of={edit} field="headline" />` (or `FieldHint.astro` in Astro). See [Show placeholders on the previewed page](aronia:$write-mode#show-placeholders-on-the-previewed-page).

A missing view is a type error. Because content can be newer than the deployed site, a component without a view is omitted at runtime and a warning is logged, rather than failing the page. To omit a type intentionally, pass `null`.

`edit` is a function, and Astro can't pass functions to a component that hydrates in the browser (`client:load`). Pass that component the result instead, such as `edit("image")`.

A component view can also read its current page without receiving a prop from the template. In React, call `usePage<Schema>()`, which `PageTemplate` provides (or `PageProvider` when rendering templates yourself). In Astro, call `pageOf(Astro.locals)`, which `resolvePage` and `PageTemplate.astro` set. Both return the full resolved page (`entry`, `route`, `breadcrumbs`), or `null` outside a page.

In preview, text fields on that page carry stega marks like any other value. `id`, `type`, and `locale` are safe to compare directly, while text needs `stegaClean`. Because these read from a React hook or Astro locals, pass needed values as props to islands that hydrate in the browser.

## Several sites in one app

One Astro or TanStack Start app can serve [several sites](aronia:$sites) from a single host, just as a Razor site does. Create the client without a `site` option, and the adapter picks each request's site: in preview it uses the preview token's site; otherwise it asks the host for the site whose origin or alias matches the request hostname.

For a site named under `Aronia:Sites`, host-based selection requires `Aronia:Sites:{site}:Origin` for each non-host-per-locale site, and `Aronia:Sites:{site}:Locales:{locale}:Origin` for every locale on a `HostPerLocale` site, and a site-level `Origin` on a `HostPerLocale` site is a startup problem. A missing `Origin` on a non-`HostPerLocale` site only warns, outside development and when more than one site is served.

Outside development, a host serving several sites logs one warning naming each missing origin key, and API-only hosts still start. A site named under `Aronia:Sites` and missing a locale origin is refused at startup only outside development and test. An unnamed one only warns. Without origins, a multi-site front end cannot pick a site by hostname, and canonical links and sitemaps lack absolute URLs.

The Astro middleware and TanStack Start's `withRequest` and `loadPage` bind the request's client to that site with `forSite`. A page's menus, singletons, and listings then read from its own site, and a GraphQL document that declares `$site` gets it filled in. Because pages selected this way depend on the hostname, they vary on `Host` and the page cache keeps a copy per site.

Server routes outside a page, such as `/sitemap.xml`, get their client from `clientForRequest` (TanStack Start) or `Astro.locals.aronia.client`. To pin an app to one specific site, pass the adapter's `site` option. See [Add a second site](aronia:$add-a-site) for a walkthrough.

## Time limits

Each page view in Astro, TanStack Start, and Razor has one time limit, 10 seconds by default: the site's read, the resolve, the page's own reads (including the site's own endpoints in Astro, and a template's, layout's or component's reads in Razor), and the error page rendered for it all share it, with every attempt and retry. It is `deadlineMs` on `aroniaMiddleware` and `aroniaHandler` (also `deadlineMs` on `loadPage`/`withRequest`, and `{ deadlineMs }` or `withDeadline(at)` on a client of its own) and `RazorSiteOptions.PageTimeout` in Razor. `0` turns it off; a value too large for a timer is capped.

When the limit runs out, the read throws a `DeadlineError` (`unavailable`/`deadline`, status `0`) in JavaScript, or an `Aronia.Reading.PageTimeoutException` (a `TimeoutException`, which Blazor does not take for a cancelled component) in Razor, instead of waiting longer. A read that starts after it fails at once instead of starting: the error page never starts a new wait. In Razor, once the limit has expired by the time rendering ends, the answer is the 503 error page whoever's read it was, even if a template caught the exception. The answer is the site's error page with a status of 500 or 503 as before, `Cache-Control: no-store`, never kept by a page cache, and the security headers. A page that is slow but working is cut at the limit even if the CMS would answer a moment later; the next request starts a fresh page view with a fresh limit. In development the limit applies too: a cold start's first compile or time paused in a debugger can use it up, so raise it there when needed. When a `site()` or `sites()` refresh runs out at a caller's limit and there is a good answer within its day, the client returns that answer instead of failing, and a late answer fills the entry unless a newer read has answered.

`timeoutMs` (10 seconds by default) and `retries` (1 by default) still apply to each attempt inside that limit, and a timeout is never retried: a refused or dropped connection, a `502`, `503`, or `504` is. That also means a static build and the Astro content loader do not try a timed-out read again; one slow answer can fail a build unless you raise `timeoutMs`; raising `deadlineMs` helps only when a tighter deadline was the binding limit.

A shared read in flight is not aborted by one visitor's deadline; that visitor stops waiting, and the others still get the answer. When a caller gives up on a shared read or a kept `site()` answer at its deadline, new callers start a fresh read instead of joining it. In Astro, an endpoint that needs longer calls `Astro.locals.aronia.client.withDeadline(null)`; in TanStack Start a server function calls `client.withDeadline(null)`; in Razor, `SiteRequest.CancellationToken` is the page's token to pass to your own reads, though stopping is cooperative and the site's answer is bounded by the limit regardless.

Static builds (Astro's prerendering and the content layer loader), codegen, preview routes and streams, statistics, and change feeds are not page views and get no limit. Astro and TanStack Start always ask the visitor hook, also when a preview cookie is present: a valid preview still reads its token's stack, while the hook's answer is what the page reads as when the token is refused. Razor doesn't ask `VisitorGroups` in a valid preview. In all three, a page for a request carrying a preview cookie is never public: `private, no-store` in a valid preview, at least `private, max-age=0` otherwise. If the visitor hook throws, the answer is a `500` with `no-store` and the security headers, never the public page: the site's own error page in Astro and Razor, and a short built-in page in TanStack Start. The time the hook takes counts toward the limit, but the hook itself isn't cut off. The client options are in the [JavaScript packages reference](aronia:$js-client#createclient-options).

## Caching and revalidation

By default, the built-in page cache and signed revalidation endpoint (`/__aronia/revalidate`) activate only when a revalidation secret is configured via `ARONIA_REVALIDATE_SECRET` or the middleware's `revalidateSecret` option. Without a secret, the endpoint returns 404 and the front end skips caching (unless you pass `cache` explicitly) so stale pages cannot get stuck. Left to its default without a secret outside development, both adapters log one warning at the first request naming `ARONIA_REVALIDATE_SECRET` and `cache: null`; the secret itself is never logged. Pass `cache: null` to render without the cache without that warning, such as when a CDN caches pages instead.

In development (Vite's `import.meta.env.DEV`, or `NODE_ENV=development`), there is no default page cache either, so template changes show on the next request. Any `cache` you pass in explicitly is still used. Vitest also sets `import.meta.env.DEV`, so tests get no default cache unless you pass one.

The in-memory page cache is per process. It keeps up to 1,000 pages or 64 MiB of uncompressed bodies, whichever limit it reaches first, and evicts the oldest page when either is full. A single body larger than a quarter of the byte limit (16 MiB by default) is not cached. Pages are kept for one hour unless a publish purges them. To raise the limits, create a cache with your own options and pass it as `cache` to `aroniaMiddleware` or `aroniaHandler`; keep the revalidate webhook configured so a publish still purges it:

```ts
import { createTagCache } from "@aronia-cms/client";
import { aroniaMiddleware } from "@aronia-cms/astro";
// cms is your AroniaClient.
export const onRequest = aroniaMiddleware(cms, {
  cache: createTagCache({ maxEntries: 5000, maxBytes: 256 * 1024 * 1024 }),
});
```

Use a CDN instead of the in-memory cache when you run several front-end replicas, serve many pages, or need pages cached across restarts. Each process has its own cache and a revalidate webhook reaches one instance, so replicas can briefly serve different pages after a publish. Set `cache: null` and pass `purge` to purge your CDN by tag. Both adapters cap the page's tag header at `maxTags` (200 by default), collapsing larger sets to `s:{site}` and `x:{site}` while keeping the full tags for the page cache; see [Put a CDN in front](aronia:$cdn).

The same rules apply to TanStack Start's `aroniaHandler`. Pass `cache: null` if you want to keep the revalidation endpoint while delegating caching to an external CDN.

When content is published, the host sends a signed [revalidation webhook](aronia:$webhooks) containing the affected cache tags. The endpoint verifies its signature and purges only the pages that read those entries, so the next visitor gets fresh HTML while unrelated pages stay cached. `s:{site}` purges every page of the site; `x:{site}` is carried by any response whose tags were collapsed over the budget. Give the adapter a `purge` function to purge a CDN's cache by tag too.

If a page's tag is purged while the page is rendering, the response is still sent to the visitor, but the cache does not store it.

:::callout{tone=warning title="A publish during a render can cache a stale page"}
For a page cache in a shared store, record a ticket before rendering, keep the purge record in the same store, and skip storing when a tag it read was purged after that ticket. Check the record and write the page in a single atomic step. Otherwise, a publish during a render can leave the stale page cached until it expires.
:::

To set up revalidation in production:

```sh
dotnet aronia webhooks create revalidate --kind revalidate --url https://www.example.com/__aronia/revalidate
```

Pass the printed signing secret (`whsec_…`) to the front end as `ARONIA_REVALIDATE_SECRET`. [Deploy](aronia:$deploy) covers the remaining production setup: preview origins, rate limits, and GraphQL registration.

Published pages are sent with `public, max-age=0, s-maxage=31536000, stale-while-revalidate=60` (the `cacheControl` option). Preview responses are sent with `private, no-store`, and responses for signed-in visitors are sent with `private, max-age=0`. A page that shows something no publish purges can [shorten its own lifetime](aronia:$cdn#shorten-one-page-s-lifetime).

## Other frameworks

Any server-rendering framework can use the framework-agnostic packages directly:

| Package | Purpose |
|---|---|
| `@aronia-cms/client` | Reads the Query API with typed queries and resolves paths (`cms.resolve`). Includes SEO helpers (`canonicalUrl`, `alternateLinks`, `jsonLd`, `sitemap`, `robots`), image helpers, the revalidation handler (`createRevalidateHandler`), and the page cache (`createTagCache`). |
| `@aronia-cms/richtext` | Renders rich text to HTML (`toHtml`) and converts to and from Markdown. |
| `@aronia-cms/preview` | Handles preview routes (`handlePreviewRequest`), reads a request's preview session, and provides stega helpers, editable attributes, and the browser bridge and overlay. |
| `@aronia-cms/react` | Provides React components for any React framework. |
| `@aronia-cms/forms` | The framework-free contract of `POST /__aronia/form` and React and Astro components that draw the forms editors build; see [Add a contact form](aronia:$add-a-form). |

Wire them as the adapters do: run `handlePreviewRequest` and the revalidation handler first, read through a client bound to the request's preview token and a tag collector, and copy the tags to the response's `Cache-Tag` header. When you wire `createTagCache` and `handleRevalidate` yourself, call `forgetReads()` from `@aronia-cms/client` in the `purge` callback before `cache.purge(tags)`, so a page rendered after the webhook does not join a read that began before it. The [JavaScript packages reference](aronia:$js-client) lists every export.

## The host on its own

With the pages rendered elsewhere, the host serves only the APIs, the admin, and sign-in. That lets you compile it to a native binary, which isn't possible for a host with a Razor site. See [Publish a native AOT host](aronia:$native-aot).
