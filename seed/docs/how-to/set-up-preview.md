Configure where your Razor, Astro, or TanStack Start site previews, add the preview badge and live-refresh bridge, and mark fields for click-to-edit. For how preview works, see [Live preview and click-to-edit](aronia:$preview). For the package API, see [Client, React and shared packages](aronia:$js-core) and [Razor](aronia:$razor-reference).

You need a running Aronia host with the admin (`AddAdmin()`), a site with an origin or a preview address, and a front end serving that site (Razor pages in the host, or an Astro or TanStack Start app with the Aronia adapter). You also need entries you can open in the admin.

## Where each site is previewed

Each site has a preview address in each environment. By default, it is the site's origin with the standard route (`{origin}/__aronia/preview?path=/#token={token}`). Set `Aronia:Sites:{site}:PreviewUrl` when previews run somewhere else, such as a separate preview deployment.

With a host per locale, each locale can have its own address (`Aronia:Sites:{site}:Locales:{locale}:PreviewUrl`). A Razor site rendered by the host with no origin set previews on the CMS's own address. A site with neither a preview address nor an origin has no preview, and the admin says so where it would offer one.

The host builds every preview link from that address. `preview.createToken` returns the ready `url`, and the admin, MCP's `preview_link`, `dotnet aronia cs preview`, and the assistant all open it. Nothing else stores a copy, so changing one setting moves previews for the site.

A host with [several sites](aronia:$sites) previews each one on its own front end. The admin's Content Security Policy allows framing only the configured preview origins. See [Configuration](aronia:$configuration) for the accepted URL forms.

## Add the preview badge and the bridge

In preview, the page shows a badge with an Exit link. A bridge listens to the host's preview event stream (`/__aronia/preview/stream`) and refreshes the page when a draft in the stack changes. What you add depends on the front end:

:::variant{for=razor}
Nothing. `<PageView>` adds the badge, the bridge, and the editing overlay to every page in preview.
:::

:::variant{for=astro}
Add `<AroniaPreview session={preview} />` in the layout. It renders nothing outside preview.
:::

:::variant{for=tanstack}
Wrap the page in `<AroniaPreview session={preview}>`, which also provides the session to `useEditable` and `usePreview`.
:::

For another framework, use `mountPreviewOverlay` and `startPreviewBridge` from `@aronia-cms/preview`, or `PreviewBridge` in React (see [Bridge and overlay](aronia:$js-core#bridge-and-overlay)).

## Mark what an editor can click

Text needs no template code. The host appends invisible stega marks to readable plain-text fields, to each item in a list of readable text, and to the first text node of each top-level rich-text block. Fields with `[Format]`, `[Unique]`, `[Hidden]`, or `[Stega(false)]` are excluded, and slugs, links, enums, numbers, dates, references, assets, computed values, and `sys` are never marked. Clicking marked text in the admin's Edit mode opens its field.

For non-text elements such as an image, a list, or a section without marked text, add a `data-aronia` attribute to the element. The helper differs per front end:

:::variant{for=razor}
Use the `Edit` helper for the entry or component being rendered:

```razor
<h1 @attributes="Edit(p => p.Heading)">@Entry.Heading</h1>
<Picture Source="Entry.Hero" Attributes="Edit(p => p.Hero)" />

@foreach (var post in posts)
{
    <h2 @attributes="Edit(post, p => p.Heading)">@post.Entry.Heading</h2>
}
```

- `Edit(p => ...)` in a template addresses the page's entry.
- `Edit(c => ...)` in a component view addresses the component, wherever it is placed.
- `Edit(entry, e => ...)` addresses an entry that was read separately, such as a listing item or a singleton.

Outside preview, they return `null` and Razor writes no attribute.
:::

:::variant{for=tanstack}
In TanStack Start and React apps, get `editable` from `useEditable()` and spread it on the element:

```tsx
import { useEditable } from "@aronia-cms/tanstack-start";

const editable = useEditable();
<h1 {...editable(entry, "heading")}>{entry.fields.heading}</h1>
```

`editable(entry, "heading")` returns `{ "data-aronia": "{id}:{locale}:heading" }` in preview and nothing outside it.
:::

:::variant{for=astro}
In Astro, get `editable` from `editableFor(Astro.locals.aronia.preview)` and spread it on the element:

```astro
---
import { editableFor } from "@aronia-cms/astro";
const editable = editableFor(Astro.locals.aronia.preview);
---
<h1 {...editable(entry, "heading")}>{entry.fields.heading}</h1>
```

`editable(entry, "heading")` returns `{ "data-aronia": "{id}:{locale}:heading" }` in preview and nothing outside it.
:::

### Fields inside components

A component's field is addressed by its position in the page. In a list, the address uses the component's key (`sections[k:7Hq2].headline`). For a single-component field, it uses the field name directly (`factBox.title`). The component list computes these addresses automatically when you pass the field name:

:::variant{for=razor}
In Razor, pass `Field` to `<ComponentList>`:

```razor
<ComponentList Items="Entry.Sections" Field="@nameof(Page.Sections)" />
```

Each component's view then gets the `Edit` helper, which already knows the address, so `Edit(c => ...)` addresses the component wherever it is placed.
:::

:::variant{for=tanstack}
In TanStack Start, pass `field`, with `of` for the entry the field is in:

```tsx
<ComponentList items={entry.fields.sections} of={entry} field="sections" components={{ hero: HeroView }} />

function HeroView({ fields, edit }: ComponentViewProps<Hero>) {
  return <h2 {...edit("headline")}>{fields.headline}</h2>;
}
```
:::

:::variant{for=astro}
In Astro, import `ComponentList` from `@aronia-cms/astro/ComponentList.astro` and pass `field`, with `of` for the entry the field is in. A view is an `.astro` file that declares `type Props = ComponentViewProps<Hero>`:

```astro
<ComponentList items={entry.fields.sections} of={entry} field="sections" components={{ hero: HeroView }} />
```
:::

Rich text works the same way. Pass `Field` to `<RichTextView>` in Razor, or `of` and `field` to `<RichText>` in React and Astro. Without them, embedded components render without click-to-edit. For more on views, see the guides for [Astro](aronia:$astro-front-end#component-views), [TanStack Start](aronia:$tanstack-start-front-end#component-views), and [Razor](aronia:$razor-front-end#component-views).

If you render a component field without a list, `editable.component(entry, field, component, path)` builds the same addresses. It does not accept rich-text fields. Rich-text components require `of` and `field` on `RichText`.

### Clean marked text

:::callout{tone=warning title="Clean marked text before comparing, cutting, or putting it in a URL"}
A marked string renders as it is. Clean it first with `stegaClean` from `@aronia-cms/preview` (also re-exported by the adapters) before using it as a key, comparing it, truncating it, or putting it in a URL.
:::

```ts
import { stegaClean } from "@aronia-cms/preview";

const isHome = stegaClean(page.fields.heading) === "Home";
const description = stegaClean(post.fields.summary ?? "").slice(0, 160);
```

Where marks are kept, and when they are not added, is in [Stega marks](aronia:$preview#stega-marks).

### Match the outlines to your site

The overlay's styles are in the cascade layer `aronia`, so your own rules win over them, except for a few marked `!important`, such as the outline of a region being edited. Set these custom properties on `:root` to change how regions look:

| Property | Default | Changes |
|---|---|---|
| `--aronia-region-color` | `#2563eb` | The outline's color |
| `--aronia-region-width`, `--aronia-region-style`, `--aronia-region-offset` | `2px`, `solid`, `4px` | The outline itself |
| `--aronia-region-delay` | `80ms` | How long the pointer rests before the outline shows |
| `--aronia-region-fade-in`, `--aronia-region-fade-out` | `.12s`, `.25s` | How it appears and goes |
| `--aronia-region-group-strength` | `40%` | How strong the outline is around a region that holds others |
| `--aronia-highlight-fill` | a tint of the outline's color | The background of the region highlighted from the admin |

## Preview cookies and framing

The preview cookie uses `Secure`, `SameSite=None`, and `Partitioned`, which the admin needs when it frames the site from another origin. When `Secure` is turned off, the cookie uses `SameSite=Lax`. Browsers treat `http://localhost` as secure, so turn `Secure` off only for a development host running on plain HTTP under another hostname.

The adapters and `Aronia.Razor` let the admin's preview frame the site, and no other site unless you list it in [`frameAncestors`](aronia:$cms-hostname#the-site-s-own-headers). A site that sends its own `frame-ancestors` header must allow the admin's origin itself, which a Razor page finds in `Request.Preview.AdminOrigin`.

## Preview in Razor and headless front ends

| | Razor | Headless (Astro, TanStack Start) |
|---|---|---|
| Preview routes | Served by the host, at the site's `/__aronia/preview` | Served by the adapter's middleware or handler |
| Preview address | The site's origin, else the CMS's address | The site's origin (the front end's address), or `Aronia:Sites:{site}:PreviewUrl` when previews run elsewhere |
| Token check | In process | The adapter checks it with the host at `ARONIA_URL` |
| Badge, bridge, overlay | Added by `<PageView>` | `<AroniaPreview>` in the layout or route |
| Editable attributes | `Edit(...)` | `editable(...)` (`useEditable()`, `editableFor(preview)`), and `edit(...)` in a component's view |
| Cookies | `Secure` unless `RazorSiteOptions.SecurePreviewCookies` is `false` | `Secure` unless the adapter's `secureCookie` is `false` |

## Check that it worked

1. Create a preview link with `dotnet aronia cs preview`, or open a preview from the admin, and follow it. The site opens with a preview badge that has an Exit link.
2. Change a draft in the stack and save it. Razor and Astro pages reload. TanStack Start reloads without a full page refresh. If the host restarts or disconnects, the page stays visible, reconnects, and refreshes to pick up changes saved in the meantime.
3. In the admin's Edit mode, click marked text or an element you gave an `Edit(...)` or `editable(...)` attribute. Its field opens. While the form is open beside the page, a click goes to the field in the form.
4. Click Exit, or open `/__aronia/preview/exit`. The preview cookie is cleared and the page shows published content. The page also exits preview when the token expires.

To show placeholder hints in empty fields, see [Show placeholders in empty fields](aronia:$field-placeholders).
