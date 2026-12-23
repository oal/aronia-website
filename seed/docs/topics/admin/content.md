**Content** is where you find everything on a site: its pages as a tree, and every other entry by type.

:::adminShot{shot=tree pins="types newPage drag actions"}
1. **Content types:** the page tree first, then a list for each page, entry, and asset type, the site settings, and the site's menus.
2. **New page:** offers only the page types your content model allows at that location.
3. **Drag handle:** move a page among its siblings or under another page.
4. **Actions:** what you can do with the page, such as unpublishing or deleting it.
:::

## The page tree

The tree shows the site's pages for your active draft, including unpublished pages. Each row shows the page's languages, whether it is published, and who has it open.

You can reorder and nest pages by dragging them or using the keyboard: `Alt+Up` and `Alt+Down` move a page among its siblings, and `Ctrl+X` and `Ctrl+V` cut and paste it under another page. The tree respects the rules of your [content model](aronia:$content-model): `[ChildTypes<…>]`, `[ParentTypes<…>]`, and `[LeafPage]` determine where each page type can go.

In the shared draft, moving a published page updates it on the live site immediately. In a changeset, the move goes live when the changeset is published.

A page can't go under itself or one of the pages below it. In a changeset, that includes the pages the changeset's own moves put below it, so you can't move two pages under each other there. A move published elsewhere can still create a loop with your changeset's moves. For example, if your changeset moves page A under page B and someone then publishes B under A, you can't publish the changeset until you move A somewhere else in it.

## Entry lists

Every other entry type gets its own list. Filter it by status, locale, or **Edited by me**. For assets, the **Where used** panel shows references. Unpublishing or deleting an entry that published content still requires is refused.

## Redirects

**Redirects** in the list of content types shows every redirect of the site. It has the ones people made and the ones Aronia recorded when a page moved. Each row shows the address, where it leads, the redirect type (301, 302, 307, or 308), and the status.

A redirect recorded for a moved page is read-only and shows how long Aronia keeps it. Any other redirect opens in the entry editor when you click it, and you can publish it from its row when you work in the shared draft.

### Look up an address

Type in the search box to filter the list by address or by the page a redirect leads to. If you type a path that starts with `/`, or paste a full URL, Aronia also follows that address on the published site and shows where a visitor ends up:

| Result | What it means |
|---|---|
| A page | A published page answers, directly or after the redirects listed. |
| Another site | A redirect leads away from this site. Aronia doesn't check the other site. |
| A loop | The redirects lead back to an address already visited, or there are more than 20 of them. |
| Gone | What was at the address is no longer published. |
| Nothing | No page or redirect answers. **Create redirect** opens the form with the address filled in. |

Each step shows the redirect that sends the visitor on. If several redirects are needed to reach a page, Aronia suggests changing the first one to lead straight there. A redirect that is drafted but not published yet is shown as waiting, because it has no effect until you publish it.

### Add a redirect

1. Click **New redirect**.
2. Enter the old address. End it with `/*` to redirect everything under it.
3. Enter where it leads, or click **Choose a page**. A redirect to a page keeps working when the page moves.
4. Choose the redirect type, then create the redirect.
5. Publish it. If you work in a changeset, it goes live when the changeset is published.

For what an address can contain and which redirects Aronia refuses, see [Pages and routes](aronia:$routes).
