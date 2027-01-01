Aronia works both as an integrated .NET CMS and as a headless CMS. You can render pages directly inside your ASP.NET Core host with `Aronia.Razor` (no Node.js required), or run a separate headless front end in any server-rendering framework over the [Query API](aronia:$query-api). Both read the same published content, with the same previews, URLs, and cache tags.

## Choosing a front end

### Razor in the host

`Aronia.Razor` renders the site inside the CMS host using static Razor components typed against your C# content model. There is no second deployment, no Node.js runtime, and no codegen step. Preview works on the host without extra configuration. See [Razor sites](aronia:$razor-sites).

```mermaid
flowchart TD
    accTitle: A Razor site in the host
    accDescr: Visitors and editors both reach the Aronia host. It renders the site's Razor pages and serves the admin, and both use the same database.
    visitor([Visitor]) --> site
    editor([Editor]) --> admin
    subgraph host [Aronia]
        site[Razor pages]
        admin[Admin]
    end
    site --> db[(Database)]
    admin --> db
```

### Astro or TanStack Start

The `@aronia-cms/astro` adapter provides `resolvePage` for the starter's `src/pages/[...path].astro` catch-all page. The `@aronia-cms/tanstack-start` adapter provides `loadPage` for the starter's `$.tsx` catch-all route, in a server function. Both provide a template registry per page type and preview support. Outside development, when revalidation is configured, both provide a page cache that purges by tag when content is published. See [Headless front ends](aronia:$headless).

### Other frameworks

The framework-agnostic packages (`@aronia-cms/client`, `@aronia-cms/richtext`, and `@aronia-cms/preview`) run in any JavaScript runtime. `@aronia-cms/react` provides React components for rich text, images, templates, and preview. Frameworks without a dedicated adapter wire these packages together directly. See the end of [Headless front ends](aronia:$headless) and the [JavaScript packages reference](aronia:$js-client).

With a headless front end, visitors reach a separate application, which reads content from the host over HTTP:

```mermaid
flowchart TD
    accTitle: A headless front end beside the host
    accDescr: Visitors reach a separate front end, which reads from the Query API of the Aronia host. Editors reach the admin in the host. The Query API and the admin use the same database, and the front end never connects to it.
    visitor([Visitor]) --> web[Front end]
    web --> api
    editor([Editor]) --> admin
    subgraph host [Aronia]
        api[Query API]
        admin[Admin]
    end
    api --> db[(Database)]
    admin --> db
```

The project template scaffolds any of these setups:

- `dotnet new aronia --frontend tanstack` (default)
- `dotnet new aronia --frontend astro`
- `dotnet new aronia --frontend razor`
- `dotnet new aronia --frontend none` (creates the host, model, and tests without a front end)

Add `--starter blog` to start from a finished blog with posts, categories, tags, search, and an RSS feed instead of two bare pages. The blog starter is available for all three front ends. Its posts open in [write mode](aronia:$write-mode) in the admin. The starter shows a language's search link only when that language has a front page; on a host-per-language Razor site, each language's search route answers only on that language's host. Its feed sends `Cache-Control: no-store` on hosts outside the site's configured origins.

All three options support [live preview and click-to-edit](aronia:$preview). A preview link shows the site as its token names it. It can show a stack of changesets, optionally over the shared drafts. It can show published content only. It can show a published changeset's version overlay for one side. In the admin, editors [change fields directly on the page](aronia:$admin-preview).

## Typed end to end

With `Aronia.Razor`, your templates reference your C# content model directly with no codegen step.

For JavaScript front ends, [`dotnet aronia codegen`](aronia:$cli) generates `aronia.gen.ts` from the schema manifest built from your C# model. It produces a `<Name>Fields` interface and a typed `<Name>` entry/component type for each [content type](aronia:$content-model), discriminated unions for component lists, the `AnyComponent`, `AnyStandaloneComponent`, and `AnyEmbeddedComponent` unions of component types, and the `Schema` type used by the client. Each image preset in the generated `schema` carries `width` and `height` as `number | null`. If you rename a field in C#, TypeScript flags every template that needs updating.

`cms.entries(["article", "news"], { … })` queries multiple types under one sort and one cursor, typed as a union of their entries. `select` takes a fragment per type (`"...article": { … }`), while `where` and `sort` allow only the fields that all listed types filter or sort the same way.

:::callout{tone=note title="Long query URLs fall back to a single-item POST batch"}
If a query URL exceeds `batchGetLimit` (4,000 characters by default), the client sends it as a single-item `POST` [batch](aronia:$query-api) when the query is one a batch can hold: all kinds except `feed`, `batch`, `site`, and `sites`. A too-long `batch` query posts itself directly instead. It returns the same response, but shared caches do not cache `POST` requests and the client does not retry them.
:::

## Tag-based revalidation

Every read returns the cache tags of the entries it read, and a rendered page includes the tags of everything it read in a `Cache-Tag` header. When content is published, the host knows which tags the publish touched.

For headless front ends, configuring a revalidate webhook on the host and a secret on the front end enables tag-based purging. Publishing sends a signed [revalidation webhook](aronia:$webhooks) containing the affected cache tags to `/__aronia/revalidate`. The adapter purges only the pages that read those entries from its page cache (and from a CDN if you configure its `purge` option), so the next visitor gets fresh HTML while unrelated pages stay cached.

Without a revalidate secret, or in development, the default page cache stays off. Without a revalidate secret, the endpoint answers 404. Pages whose tags exceed the budget carry `s:{site}` and `x:{site}`, and every publish that can change a site's content sends `x:{site}`, so collapsed pages are purged too. See [Headless front ends](aronia:$headless) for the page cache (bounded by 1,000 pages or 64 MiB of bodies) and endpoint.

By default, Razor sites render each request from the database, so the host itself never serves a stale page. If you do not run a CDN, you can [cache rendered pages in the host's memory](aronia:$configuration#razor-page-cache-aronia-pagecache) instead. Each host watches for publish events in the database and purges only the pages that read changed content, typically within milliseconds.

Public pages are sent with a long `s-maxage` for a CDN, which should be purged by tag on publish. If nothing purges the CDN, shorten `s-maxage` with `RazorSiteOptions.CacheControl`.

## Testing and EF Core

To test a site against a real host and database, or run Playwright tests on a front end with a changeset per worker, see [Test your site](aronia:$testing). To join published content with your own tables in an EF Core `DbContext`, see [Query published content from EF Core](aronia:$ef-core).
