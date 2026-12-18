Aronia works both as an integrated .NET CMS and as a headless CMS. You can render pages directly inside your ASP.NET Core host with `Aronia.Razor` (no Node.js required), or run a separate headless front end in any server-rendering framework over the [Query API](aronia:$query-api). Both read the same published content, with the same previews, URLs, and cache tags.

## Choosing a front end

- **Razor, in the host.** `Aronia.Razor` renders the site in the CMS host with static Razor components typed against your C# content model. There is no second deployment, no Node.js, and no codegen step, and preview works on the host without configuration. See [Razor sites](aronia:$razor-sites).
- **Astro or TanStack Start.** The adapters `@aronia-cms/astro` and `@aronia-cms/tanstack-start` give a JavaScript front end a catch-all route, a template per page type, preview, and a page cache that a publish purges by tag. See [Headless front ends](aronia:$headless).
- **Any other framework.** The framework-agnostic packages (`@aronia-cms/client`, `@aronia-cms/richtext`, and `@aronia-cms/preview`) run anywhere, and `@aronia-cms/react` provides React components for rich text, images, templates, and preview. A framework without an adapter wires these up itself; see the end of [Headless front ends](aronia:$headless) and the [JavaScript packages reference](aronia:$js-client).

With Razor, one host usually serves both the site and the admin:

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

The project template scaffolds each of the first two: `dotnet new aronia --frontend razor`, `--frontend astro`, or `--frontend tanstack` (the default). `--frontend none` gives the host, the model, and the tests without a front end. Add `--starter blog` to start from a finished blog (posts, categories, tags, search, and an RSS feed) instead of two bare pages. It comes in all three front ends, so you can also compare them.

Whichever you choose, editors get [live preview and click-to-edit](aronia:$preview): a preview link shows the site with a changeset's drafts, clicking something in the admin's preview pane opens its field, and in the [full-screen preview](aronia:$admin-preview) editors change it on the page itself.

## Typed end to end

With `Aronia.Razor`, your templates reference your C# content model directly with no codegen step.

For JavaScript front ends, [`dotnet aronia codegen`](aronia:$cli) generates `aronia.gen.ts` directly from your C# model: an interface for every [content type](aronia:$content-model), discriminated unions for component lists, and the `Schema` type that parameterizes the client. Rename a field in C# and TypeScript immediately flags every template that needs updating.

`cms.entries(["article", "news"], { … })` lists several types under one sort and one cursor, typed as a union of their entries: `select` takes a fragment per type (`"...article": { … }`), and `where` and `sort` offer only the fields every listed type filters or sorts the same way. A query whose URL would be too long (over the client's `batchGetLimit`, 4,000 characters by default) is sent as a `POST` [batch](aronia:$query-api) of one instead, which returns the same response but isn't cached by shared caches or retried.

## Tag-based revalidation

Every read returns the cache tags of the entries it read, and a rendered page includes the tags of everything it read in a `Cache-Tag` header. When content is published, the host knows which tags the publish touched:

- **Headless front ends** get a signed [revalidation webhook](aronia:$webhooks) containing the affected cache tags at `/__aronia/revalidate`. The adapter purges only the pages that read those entries from its page cache (and from a CDN, with its `purge` option), so the next visitor gets fresh HTML while unrelated pages stay cached. [Headless front ends](aronia:$headless) covers the page cache and the endpoint.
- **Razor sites** render each request from the database, so the host itself never serves a stale page. Pages anyone can view are sent with a long `s-maxage` for a CDN, which should be purged by tag on publish; where nothing purges the CDN, shorten it with `RazorSiteOptions.CacheControl`.

## Testing and EF Core

To test a site against a real host and database, or run Playwright tests on a front end with a changeset per worker, see [Test your site](aronia:$testing). To join published content with your own tables in an EF Core `DbContext`, see [Query published content from EF Core](aronia:$ef-core).
