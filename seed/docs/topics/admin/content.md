**Content** is where you find everything on a site: its pages as a tree, and every other entry by type.

:::adminShot{shot=tree pins="types newPage drag actions"}
1. **Content types:** the page tree first, then a list for each page, entry, and asset type, the site settings, and the site's menus.
2. **New page:** offers only the page types your content model allows at that place.
3. **Drag handle:** move a page among its siblings or under another page.
4. **Actions:** what you can do with the page, such as unpublishing or deleting it.
:::

## The page tree

The tree shows the site's pages as the draft you are working in has them, unpublished pages included. Each row shows the page's languages, whether it is on the site, and who has it open.

You can reorder and nest pages by dragging them or from the keyboard: `Alt+Up` and `Alt+Down` move a page among its siblings, and `Ctrl+X` and `Ctrl+V` cut and paste it under another page. The tree respects the rules of your [content model](aronia:$content-model): `[ChildTypes<…>]`, `[ParentTypes<…>]`, and `[LeafPage]` decide where each page type can go.

In the shared draft, moving a published page moves it on the site at once. In a changeset, the move goes live when the changeset is published.

## Entry lists

Every other entry type gets its own list. Filter it by status, locale, or editor, and check where an entry is referenced before you unpublish or delete it.
