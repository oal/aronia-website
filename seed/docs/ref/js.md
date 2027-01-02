This page lists the npm packages for JavaScript and TypeScript front ends, their entry points, and which reference page documents each one. For how they fit into a site, read [Headless front ends](aronia:$headless) first; for the HTTP endpoints underneath, see the [Query API reference](aronia:$query-api) and the [GraphQL reference](aronia:$graphql).

The packages are ES modules with TypeScript types. The framework-free ones (`@aronia-cms/client`, `@aronia-cms/richtext`, `@aronia-cms/preview`, and the root entry of `@aronia-cms/forms`) have no runtime dependencies beyond each other and run wherever `fetch` does: Node, Bun, Deno, workers, and edge runtimes.

## Packages

| Package | What it is | Entry points | Needs |
|---|---|---|---|
| `@aronia-cms/client` | The Query API client, typed by the generated schema, and helpers for SEO, images, navigation, search, revalidation, and a page cache. The Authoring API client. | `@aronia-cms/client`, `@aronia-cms/client/authoring`, `@aronia-cms/client/statistics`, `@aronia-cms/client/statistics-element`, `@aronia-cms/client/collector` | `@aronia-cms/richtext` (optional peer, for rich-text types) |
| `@aronia-cms/richtext` | The rich-text document types, `toHtml`, `toPlainText`, and Markdown in both directions. | `@aronia-cms/richtext` | Nothing |
| `@aronia-cms/preview` | Preview without a framework: the preview routes, stega marks, editable attributes, the bridge, and the overlay. | `@aronia-cms/preview` | `@aronia-cms/client` |
| `@aronia-cms/react` | React components and hooks for components, rich text, images, templates, and preview. | `@aronia-cms/react` | `react` 19 or later |
| `@aronia-cms/forms` | Forms that editors build: the framework-free contract of `POST /__aronia/form`, React and Astro components that draw a form, and the server request scope. | `@aronia-cms/forms`, `@aronia-cms/forms/react`, `@aronia-cms/forms/server`, `@aronia-cms/forms/astro` | `@aronia-cms/richtext`; `react` 19 or later for the React entry (an optional peer). The Astro entry is an `.astro` component. |
| `@aronia-cms/astro` | The Astro adapter: middleware (preview, revalidation, forms), page resolution, templates, components, and a content layer loader. | `@aronia-cms/astro`, `@aronia-cms/astro/integration`, `@aronia-cms/astro/loader`, and one per component (`@aronia-cms/astro/ComponentList.astro`, `ComponentItem.astro`, `RichText.astro`, `Image.astro`, `FieldHint.astro`, `PageTemplate.astro`, `AroniaPreview.astro`, `AroniaStatistics.astro`, `SearchStatistics.astro`, `SeoHead.astro`) | `astro` 7 or later |
| `@aronia-cms/tanstack-start` | The TanStack Start adapter: the client-safe half re-exports `@aronia-cms/react` and `@aronia-cms/forms/react`; the server half mounts preview, revalidation, forms, and the page cache. | `@aronia-cms/tanstack-start`, `@aronia-cms/tanstack-start/server` | `react` 19 or later, `@tanstack/react-router` 1.160 or later, and `@tanstack/react-start` 1.160 or later |
| `@aronia-cms/admin-extensions` | Experimental. Field editors and sections in the admin, and their Vite configuration. | `@aronia-cms/admin-extensions`, `@aronia-cms/admin-extensions/vite` | `react` 19 or later, `vite` 8 or later |
| `@aronia-cms/testing` | Typed seed plans and Playwright fixtures for end-to-end tests. | `@aronia-cms/testing`, `@aronia-cms/testing/playwright` | `@playwright/test` 1.50 or later |
| `aronia-cms` | The `aronia` CLI for JavaScript projects (`npx aronia-cms`). | The `aronia` binary | Node 18 or later |

`aronia new Example --frontend astro --yes` and `aronia new Example --frontend tanstack --yes` scaffold a front end with these packages, pinned to the release the template came from.

:::callout{tone=note title="Keep every @aronia-cms package at one version"}
The packages are released together at one version.
:::

## Reference pages

- [Client, React and shared packages](aronia:$js-core): `@aronia-cms/client`, `@aronia-cms/richtext`, `@aronia-cms/preview`, `@aronia-cms/react`, `@aronia-cms/testing`, and `aronia-cms`.
- [Astro package](aronia:$js-astro): `@aronia-cms/astro`.
- [TanStack Start package](aronia:$js-tanstack-start): `@aronia-cms/tanstack-start`.
- [Forms package](aronia:$js-forms): `@aronia-cms/forms`.
- [Admin extensions package](aronia:$js-admin-extensions): `@aronia-cms/admin-extensions`.

For the steps of a headless site, see [Render a site with Astro](aronia:$astro-front-end) and [Render a site with TanStack Start](aronia:$tanstack-start-front-end).
