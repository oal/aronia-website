**Content** is where you find everything on a site: its pages as a tree, and every other entry by type.

:::adminShot{shot=tree pins="types newPage drag actions"}
1. **Content types:** the page tree first, then a list for each page, entry, and asset type, the site settings, and the site's menus.
2. **New page:** offers only the page types your content model allows at that location.
3. **Drag handle:** move a page among its siblings or under another page.
4. **Actions:** what you can do with the page, such as unpublishing or deleting it.
:::

## The page tree

The tree shows the site's pages for your active draft, including unpublished pages. Each row shows the page's languages, whether it is published, and who else has it open.

You can reorder and nest pages by dragging them or using the keyboard: `Alt+Up` and `Alt+Down` move a page among its siblings, and `Ctrl+X` and `Ctrl+V` cut and paste it under another page when the rules allow that, otherwise after it if that is allowed too. If neither is allowed, nothing moves. The tree respects the rules of your [content model](aronia:$content-model): `[ChildTypes<…>]`, `[ParentTypes<…>]`, and `[LeafPage]` determine where each page type can go.

:::callout{tone=warning title="Shared-draft moves go live at once"}
In the shared draft, moving a published page updates it on the live site immediately. In a changeset, the move goes live when the changeset is published.
:::

A page can't go under itself or one of the pages below it. In a changeset, that includes the pages the changeset's own moves put below it, so you can't move two pages under each other there. A move published elsewhere can still create a loop with your changeset's moves. For example, if your changeset moves page A under page B and someone then publishes B under A, you can't publish the changeset until you move A somewhere else in it.

## Entry lists

Every other entry type gets its own list. Filter it by status, locale, **Edited by me**, or **Deleted**. The locale filter appears only for localized types or sites with more than one locale. Unpublishing or deleting an entry that published content still requires is refused. In the entry editor, an asset's **Where used** panel shows references to it.

## Redirects

**Redirects** in the content types list shows every redirect for the site: both manual redirects and redirects Aronia recorded when a page moved. Each row shows the address, target, redirect type (301, 302, 307, 308, or 410), and status. A 410 redirect says that the address is gone for good, so it has no target.

Redirects recorded for moved pages are read-only and show how long Aronia keeps them. Manual redirects open in the entry editor when clicked, and you can publish them from their row when working in the shared draft.

### Look up an address

Type in the search box to filter the list by address or target page. If you enter a path starting with `/` or paste a full URL, Aronia also follows that address on the published site and shows where a visitor lands:

| Result | What it means |
|---|---|
| A page | A published page answers, either directly or after the redirects listed. |
| Another site | A redirect points to another site. Aronia does not follow external sites. |
| A loop | Redirects cycle back to an address already visited, or exceed 20 hops. |
| Gone | What was at the address is no longer published, or a 410 redirect says it is gone for good. Click **Create redirect** to open the form with the address filled in, unless a redirect from there is waiting to be published. A manual 410 answer offers no new redirect. |
| Nothing | No page or redirect answers. Click **Create redirect** to open the form with the address filled in, unless a redirect from there is waiting to be published. |

Each step shows the redirect that forwards the visitor. A step that answers because the address differs only in letter case says so and, when it leads straight to a page, has no entry to open. When a path takes two or more hops to reach a page and the first redirect is a manual one, Aronia suggests pointing that first redirect straight to the final page.

A draft or changed redirect that would answer at an address appears as waiting, except where a page still answers there in the shared draft. In a changeset, it also stays hidden when the changeset does not take that page away. Waiting redirects do not take effect until published.

### Add a redirect

1. Click **New redirect**.
2. Enter the old address. End it with `/*` to match everything under that prefix.
3. Enter the destination URL, or click **Choose a page**. Redirects to a page keep working if that page moves later.
4. Choose the redirect type and create the redirect. With **410 Gone** there is no destination to enter: visitors get your not-found page.
5. Publish it. In a changeset, the redirect goes live when the changeset is published.

For address syntax and validation rules, see [Pages and routes](aronia:$routes).
