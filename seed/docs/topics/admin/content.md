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
