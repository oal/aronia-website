Preview renders the live site with unpublished drafts overlaid: a single changeset, several changesets stacked, or the shared draft. Inside the admin's preview pane, clicking content on the page also opens its field in the editor. Preview works the same on a [Razor site](aronia:$razor-sites) and on a [headless front end](aronia:$headless); only which layer serves the preview routes differs.

## Preview links and tokens

A preview link opens the site's preview route with a preview token in the URL's fragment:

```text
https://www.example.com/__aronia/preview?path=/#token=arp_…
```

Servers never see a URL fragment. Instead, the route responds with a small bootstrap page whose script posts the token back to the server. The route checks the token with the host, sets an HttpOnly cookie that expires with the token, and redirects to `path`. Every request with that cookie reads in preview, and `/__aronia/preview/exit` clears it. Preview responses are `private, no-store`, so shared caches do not store drafts.

```mermaid
sequenceDiagram
    accTitle: How a preview link becomes a preview session
    accDescr: The person opens a preview link. The browser loads a bootstrap page, which posts the token from the URL fragment to the preview route. The route checks the token with the host, sets an HttpOnly cookie, and redirects to the page. Later requests carry the cookie and read in preview.
    autonumber
    participant Person
    participant Browser
    participant Route as Preview route
    participant Host
    Person->>Browser: Open preview link
    Browser->>Route: Load bootstrap page
    Browser->>Route: Post token from fragment
    Route->>Host: Check token
    Host-->>Route: Token valid, draft target
    Route-->>Browser: Set HttpOnly cookie, redirect
    Browser->>Route: Request page with cookie
    Route-->>Browser: Page rendered in preview
```

The token's draft target says what is overlaid on published content: a single [changeset](aronia:$changesets), a stack of up to 10 changesets (the lowest layer first), the shared draft, or changesets on top of the shared draft. Every query on the request reads through that overlay, including listings and menus. Pages resolve to the addresses they would get after publishing:

- Renaming a page moves its child pages with it.
- Changing a collection's mount moves the collection's entries to the new parent.
- Clearing a collection's mount removes those entries' addresses.
- Discarding a draft restores the published addresses.

The page tree is in the order publishing the stack's layers in order would leave, including a page one layer takes down and moves and a later layer puts back.

A token applies to one site, lasts 1 hour by default (at most 24 hours), and never outlives the token that created it. Only published or abandoned changesets are refused. Changesets in other states, including publishing and failed, pass the check.

The admin also creates two other kinds of token for [comparing a changeset on its pages](aronia:$admin-review):

- A **published-only** token (`published: true`) reads currently published content as a preview: no shared cache, with stega marks and members-only content included. It is the before side of an open changeset.
- A **version overlay** token (`versions: { changeset, side }`) reads a published changeset's entries at the versions it replaced (`before`) or published (`after`), over everything else as it is published today. Creating the token builds the overlay. After a schema plan is applied, reads fail with `previewOutdated` until a new token rebuilds the overlay.

Create a link with the CLI (or the `preview.createToken` operation, or from the admin, MCP, or an agent's result):

```sh
dotnet aronia cs preview                  # the current target; for an agent, its own changeset
dotnet aronia cs preview <changeset>…     # a stack of changesets, lowest layer first
dotnet aronia cs preview <changeset> --no-shared   # over published content only
```

Without `--no-shared`, the changesets are previewed over the shared drafts.

## Where each site is previewed

Each site has a **preview address** in each environment. By default, it is the site's origin with the standard route (`{origin}/__aronia/preview?path=/#token={token}`). Set `Aronia:Sites:{site}:PreviewUrl` when previews run somewhere else, such as a separate preview deployment.

With a host per locale, each locale can have its own address (`Aronia:Sites:{site}:Locales:{locale}:PreviewUrl`). A Razor site rendered by the host with no origin set previews on the CMS's own address. A site with neither a preview address nor an origin has no preview, and the admin says so where it would offer one.

The host builds every preview link from that address. `preview.createToken` returns the ready `url`, and the admin, MCP's `preview_link`, `dotnet aronia cs preview`, and the assistant all open it. Nothing else stores a copy, so changing one setting moves previews for the site.

A host with [several sites](aronia:$sites) previews each one on its own front end. The admin's Content Security Policy allows framing only the configured preview origins. See [Configuration](aronia:$configuration) for the accepted URL forms.

## The preview badge and the bridge

In preview, the page shows a badge with an Exit link, and a bridge listens to the host's preview event stream (`/__aronia/preview/stream`). When a draft in the stack changes, the page refreshes: Razor and Astro pages reload, while TanStack Start calls `router.invalidate()` to reload without a full page refresh. When the token expires, the page exits preview. If the host restarts or disconnects temporarily, the page stays visible, reconnects automatically, and refreshes to pick up any changes saved in the meantime.

Inside the admin's preview pane and [full-screen preview](aronia:$admin-preview), the badge is omitted because the admin shows the draft status and its own exit controls.

| Front end | What to add |
|---|---|
| Razor | Nothing. `<PageView>` adds the badge, the bridge, and the editing overlay to every page in preview. |
| Astro | Add `<AroniaPreview session={preview} />` in the layout. It renders nothing outside preview. |
| TanStack Start | Wrap the page in `<AroniaPreview session={preview}>`, which also provides the session to `useEditable` and `usePreview`. |
| Other frameworks | Use `mountPreviewOverlay` and `startPreviewBridge` from `@aronia-cms/preview`, or `PreviewBridge` in React (see the [JavaScript packages reference](aronia:$js-client)). |

## Click to edit

In the admin's preview pane, clicking content on the page opens its field in the editor. The [full-screen preview](aronia:$admin-preview) finds fields the same way, and lets you change them on the page. Pointing at something for the [assistant](aronia:$admin-assistant) uses the same addresses. Two mechanisms address the fields:

For text, the host appends invisible **stega marks** to readable plain-text fields (no `[Format]`, not `[Unique]`, not `[Hidden]`/`[Stega(false)]`) and to the first text node of each top-level rich-text block, encoding the field's address. Other fields need `data-aronia`/`editable(…)`. Clicking text finds its mark, and no template code is needed.

For structure (an image, a list, or a section with no text to mark), add a `data-aronia` attribute using `editable(...)` in JavaScript or `Edit(...)` in Razor. Clicking anywhere in the element opens the field.

```razor
<h1 @attributes="Edit(p => p.Heading)">@Entry.Heading</h1>
<Picture Source="Entry.Hero" Attributes="Edit(p => p.Hero)" />

@foreach (var post in posts)
{
    <h2 @attributes="Edit(post, p => p.Heading)">@post.Entry.Heading</h2>
}
```

Use the `Edit` helper for the entry or component being rendered:

- `Edit(p => …)` in a template addresses the page's entry.
- `Edit(c => …)` in a component view addresses the component, wherever it is placed.
- `Edit(entry, e => …)` addresses an entry that was read separately, such as a listing item or a singleton.

Outside preview, they return `null` and Razor writes no attribute.

```tsx
const editable = useEditable();          // Astro: editableFor(Astro.locals.aronia.preview)
<h1 {...editable(entry, "heading")}>{entry.fields.heading}</h1>
```

`editable(entry, "heading")` returns `{ "data-aronia": "{id}:{locale}:heading" }` in preview and nothing outside it.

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

### Fields inside components

A component's field is addressed at the component's place in the page: by the component's key in a list (`sections[k:7Hq2].headline`), and without one when the field holds a single component (`factBox.title`). The component list computes that automatically, as long as it knows which field it renders. In Razor, that is `Field`:

```razor
<ComponentList Items="Entry.Sections" Field="@nameof(Page.Sections)" />
```

In React and Astro it is `field`, with `of` for the entry the field is in. Each component's view then gets an `edit` that already knows the address:

```tsx
<ComponentList items={entry.fields.sections} of={entry} field="sections" components={{ hero: HeroView }} />

function HeroView({ fields, edit }: ComponentViewProps<Hero>) {
  return <h2 {...edit("headline")}>{fields.headline}</h2>;
}
```

Rich text works the same way: pass `Field` to `<RichTextView>` in Razor, or `of` and `field` to `<RichText>` in React and Astro. Without them, embedded components are displayed without click-to-edit. See [Headless front ends](aronia:$headless) for more on views.

If you render a component field without a list, `editable.component(entry, field, component, path)` builds the same addresses. It does not accept rich-text fields; rich-text components require `of` and `field` on `RichText`.

### Shared components

A shared component's fields belong to its own entry, so clicking one opens that entry's form, not the page's. Its marks contain the shared entry's address, `{id}:{locale}:{path}`, with the path relative to that entry's root and the locale its document was read in. Components in the Query API include that locale as `sys.locale`, alongside `sys.ref`. A view's `edit(...)` and `editable.component(...)` in JavaScript and `Edit(...)` in a Razor component view address a shared component that way automatically, wherever it is placed.

## Placeholders in empty fields

An empty field renders nothing on the page, so an editor writing a new entry sees a hole with no way to tell which field fills it. Fields that declare a `[Display(Placeholder = …)]` can show that placeholder on the page in preview. A template opts in per field with `FieldHint` in React and Astro, or `@Hint` in Razor; see [Show placeholders on the previewed page](aronia:$write-mode#show-placeholders-on-the-previewed-page) for the helpers.

In preview, the helper renders a `<span class="aronia-hint" data-aronia="{entry}:{locale}:{path}" data-aronia-hint data-kind="{kind}" role="note" aria-label="{label}: {placeholder}">{placeholder}</span>`. The span uses the same field address as click-to-edit, so clicking it in the admin's preview pane opens its field in the editor, and double-clicking a plain-text hint edits that field in place from empty.

Alt-click copies the `aronia get` command only for a preview opened in its own tab, not in the admin's pane; in the pane Alt-click opens the field. The hint text is never saved as the field's value. Hints render only when the field is empty, so a published page, or a preview page whose field has a value, has no hint element.

Hints cover these empty fields: a text field that is `null` or `""`, an empty rich-text document, a `null` asset, a `null` component, and an empty component list. Whitespace and `[Format]` text are not empty, and other field kinds get no hint. A field marked `[Hidden]`, `[ReadOnly]`, or `[Retired]`, or one the reader can't see, gets none.

### Requesting and localizing hints

The preview read asks the host for hints with `Aronia-Hints: 1`. Only a preview read with a preview token can carry `sys.hints`, an object keyed `{entryId}:{path}` (a shared component uses its own entry and a path from its root). A preview opened in a tab of its own shows hints too. The response says `Aronia-Hints: on` and adds `Aronia-Hints` to `Vary`.

The preview token's language (chosen by `preview.createToken`'s `language`, else the creator's stored language, else the model's own) picks the labels and placeholders with a per-key fallback to the model's `[Display]` text. The admin makes preview tokens in the language it shows, so switching between English and Norwegian updates them. Published reads, read tokens, visitor tokens, and GraphQL ignore the header, and a published page's HTML, ETag, and cache tags never change.

The overlay styles hints with its injected stylesheet: full-strength italic text with a dashed underline, so a hint does not pass for the site's prose, and `user-select: none`, so copying the page leaves hints out. While a hint is edited in place (`data-aronia-editing`), that style stops applying. Asset and component hints are dashed frames instead. Set these custom properties in the site's CSS to adjust them:

| Property | Default | What it styles |
|---|---|---|
| `--aronia-hint-color` | `currentColor` | Hint text |
| `--aronia-hint-border` | The current text color | Dashed border of an asset or component hint |
| `--aronia-hint-height` | `8rem` | Minimum height of an asset or component hint |
| `--aronia-hint-radius` | `6px` | Corner radius of an asset or component hint |

When the form beside the preview saves a plain-text hint's value, the overlay hides the hint without waiting for the page to reload, and restores it when the field is cleared. Asset and component hints update on reload. A comparison frame (`compare=1` in the preview link) and a static picture (`static=1`) hide hints with their overlay stylesheet. Hints add no preview protocol message or version.

## Stega marks

A front end requests marks with the `Aronia-Stega: 1` request header on a preview read. The host marks the text only on a preview read (a stack, a published-only token, or a version overlay), never on a published read without a preview token. A marked response includes `Aronia-Stega: on` and varies by the header.

Marks are for the admin's preview pane, so a preview opened in its own browser tab has plain text. Set `Aronia:Preview:Stega` to `false` (default `true`) to have the host ignore the header, or pass `stega: false` to an adapter whose front end cannot handle marked strings.

:::callout{tone=warning title="Clean marked text before comparing, cutting, or putting it in a URL"}
A marked string renders as it is, but a value used as a key, compared, cut to a length, or put in a URL must be cleaned first, with `stegaClean` from `@aronia-cms/preview` (also re-exported by the adapters).
:::

```ts
import { stegaClean } from "@aronia-cms/preview";

const isHome = stegaClean(page.fields.heading) === "Home";
const description = stegaClean(post.fields.summary ?? "").slice(0, 160);
```

The client strips marks from the path it resolves, and `jsonLd` and the adapters' head helpers clean what they write. In Razor, `RichTextNode.PlainText` is already clean, for a code highlighter.

### Where marks are kept

Razor pages, and Astro pages buffered in full (without `stream`), keep marks only in their text and in `alt`, `title`, and `aria-label`, so a marked value in a class name, a URL, or the head breaks nothing. TanStack Start streams the page, so clean any value you write into an attribute or the head yourself with `stegaClean` from `@aronia-cms/preview`. Stega marks are off in Razor [page endpoints](aronia:$razor-sites), as a mark in a feed or JSON would be junk.

## Slots

Two admin tabs can preview different stacks of the same site at the same time. Each preview pane names a slot, and every request its frame makes includes that slot: fetches send the `aronia-preview-slot` header, and full-page loads pass the `aronia_slot` query parameter. This lets each tab read with its own token.

A browser keeps at most sixteen slots' cookies. The badge and the overlay set this up automatically. See the [JavaScript packages reference](aronia:$js-client) for the helpers if you write your own preview code.

## Comparing a changeset

The admin can show a changeset's pages before and after, side by side (see [Changesets and review](aronia:$admin-review)). Each side is a preview frame of the site with its own token: an open changeset is compared with what is published now, and a published one with the versions it replaced. Each frame has its own slot, the tab's slot with `a` or `b` after it, so the two sides keep their own cookies.

The site's preview overlay outlines the changed parts of the selected entry wherever it appears on the page and keeps both pages scrolled to the same content. Inside formatted text, it outlines each changed block, table row, or paired list separately, highlighting the active change more strongly. A changed embedded component is outlined by its own region.

Each side outlines only the blocks it has, so a block added or removed on one side is marked as current only there. If a block is missing on a side, the overlay falls back to an outline-only border on the field. Outlines follow sticky and fixed elements as the page scrolls.

The overlay locates changed parts using the same stega marks and `data-aronia` attributes as click-to-edit, so a page that supports click-to-edit needs no extra setup. A reference shown only by a title, such as a byline, has no mark and is not outlined. To change the outline colors, set `--aronia-compare-after-color` and `--aronia-compare-before-color` in the site's CSS. Older preview packages still outline the entire field region instead of individual blocks.

### Version gates

This requires releases after 0.1.0-preview.11 of `@aronia-cms/preview` and `Aronia.Razor`. With an older release, the admin shows one side at a time in flip mode, with the selected entry highlighted and a note that the site's Aronia packages should be updated, but doesn't outline changes or scroll the pages together.

Individual-block, table-row, and paired-list outlines need 0.1.0-preview.21 of `@aronia-cms/preview` (headless adapters) and of `Aronia.Razor` (Razor sites, whose overlay is embedded in the package). Releases after 0.1.0-preview.11 but before 0.1.0-preview.21 outline the whole field region instead.

The review page also shows small before-and-after previews of each page. These are preview frames loaded with `static=1`: they open no event stream and draw no overlay, and at most three pairs load at a time.

## Preview in Razor and headless front ends

| | Razor | Headless (Astro, TanStack Start) |
|---|---|---|
| Preview routes | Served by the host, at the site's `/__aronia/preview` | Served by the adapter's middleware or handler |
| Preview address | The site's origin, else the CMS's address | The site's origin (the front end's address); `Aronia:Sites:{site}:PreviewUrl` when previews run elsewhere |
| Token check | In process | The adapter checks it with the host at `ARONIA_URL` |
| Badge, bridge, overlay | Added by `<PageView>` | `<AroniaPreview>` in the layout or route |
| Editable attributes | `Edit(...)` | `editable(...)` (`useEditable()`, `editableFor(preview)`), and `edit(...)` in a component's view |
| Cookies | `Secure` unless `RazorSiteOptions.SecurePreviewCookies` is `false` | `Secure` unless the adapter's `secureCookie` is `false` |

The preview cookie uses `Secure`, `SameSite=None`, and `Partitioned`, which the admin's pane needs when it frames the site from another origin. When `Secure` is turned off, the cookie uses `SameSite=Lax`. Browsers treat `http://localhost` as secure, so turn `Secure` off only for a development host running on plain HTTP under another hostname. The adapters and `Aronia.Razor` let the admin's preview pane frame the site, and no other site unless you list it in [`frameAncestors`](aronia:$security#the-site-s-own-headers). A site that sends its own `frame-ancestors` header must allow the admin's origin itself, which a Razor page finds in `Request.Preview.AdminOrigin`.
