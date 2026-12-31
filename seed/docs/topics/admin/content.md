[Finding your way around](aronia:$admin#finding-your-way-around) explains the panel, the stage, and the bar, and [Words in the admin](aronia:$admin#words-in-the-admin) explains the draft and requests.

The panel's **Site** tab is where you find everything on a site: its pages as a tree, and every other entry by type.

:::adminShot{shot=tree pins="types newPage drag actions"}
1. **Also on the site:** a list for each type without a place in the tree, then Media, the menus, the site's settings, and Redirects.
2. **New content:** makes a page or another entry. It offers only what your content model and your role allow.
3. **Drag handle:** move a page among its siblings or under another page.
4. **Actions:** what you can do with the page, such as moving, unpublishing, or deleting it.
:::

## The page tree

The tree shows the site's pages, including the ones that aren't published. While you work in a request, it shows them as the request has them. A mark says when a page has unpublished edits, isn't on the site, is restricted, is read-only for you, or is open by someone else.

Choose a page to open it on the stage. A level with many pages shows the first 40, those with edits, and the open one. Its last row, such as **All 214**, opens the level [as a list](#entry-lists).

**Organise** opens the same tree on the stage, with a column for languages, whether each page is on the site, and who has it open. Use it for larger moves, and to find and restore deleted pages.

### Make a page

Choose **New content**, or the plus sign beside a page to make one under it. Types that belong under that page come first. The new page opens in Edit, and nobody sees it until you publish.

### Move a page

Drag a page, or choose **Move to…** in its menu. From the keyboard, `Alt+Up` and `Alt+Down` move a page among its siblings, and `Ctrl+X` and `Ctrl+V` cut and paste it. A page is pasted under the page you are on when the rules allow that, otherwise after it. If neither is allowed, nothing moves. The rules are those of your [content model](aronia:$content-model): `[ChildTypes<…>]`, `[ParentTypes<…>]`, and `[LeafPage]`.

:::callout{tone=warning title="A published page moves on the site at once"}
This is so when your edits go to the draft. The admin first shows which addresses change and asks you to confirm. In a request, the move happens when the request is published.
:::

Where a move needs approval, the admin offers **Move it in a new request**.

A page can't go under itself or one of the pages below it. In a request, that includes the pages the request's own moves put below it, so you can't move two pages under each other there. A move published elsewhere can still create a loop with your request's moves. For example, if your request moves page A under page B and someone then publishes B under A, you can't publish the request until you move A somewhere else in it.

## Entry lists

Each type without a place in the tree has a list, and so has a long level of the tree. The list is on the stage, and its search and filters are in the panel: status, language, **Edited by me**, and the sort order. A type's list also has **Deleted**, and a level has the type. The language filter appears only for types that have languages.

The search finds entries that have all your words in the title, in any order, or in their searchable text. The number of filters that are set stands under the list's name, with **Clear filters**. Filters are part of the address, so a link or a reload keeps them.

A row says when its entry is taken off the site, if it has an [end time](aronia:$admin-editor#take-a-page-off-the-site-at-a-time).

## Unpublish or delete

**Unpublish** takes an entry off the site and keeps it as a draft. **Delete** also takes it out of the tree and the lists, and it can be restored.

Before either one, the admin says where the entry is used, with links, and what happens there:

- If content on the site needs the entry, it can't be deleted or unpublished until something else is chosen there.
- Where the site shows it without needing it, it disappears from there.
- Links to it in text become plain text.

You are told only about places you can read, so the dialog never promises that nothing uses the entry. When pages that aren't published are under a page you delete, it also says that the tree will hide them.

## Redirects

**Redirects**, under **Also on the site**, lists every redirect for the site: both manual redirects and redirects Aronia recorded when a page moved. Each row shows the address, target, redirect type (301, 302, 307, 308, or 410), and status. A 410 redirect says that the address is gone for good, so it has no target.

Redirects recorded for moved pages are read-only and show how long Aronia keeps them. Manual redirects open in the entry editor when clicked, and you can publish them from their row when your edits go to the draft.

### Look up an address

Type in the search box in the panel to filter the list by address or target page. If you enter a path starting with `/` or paste a full URL, Aronia also follows that address on the published site and shows where a visitor lands:

| Result | What it means |
|---|---|
| A page | A published page answers, either directly or after the redirects listed. |
| Another site | A redirect points to another site. Aronia does not follow external sites. |
| A loop | Redirects cycle back to an address already visited, or exceed 20 hops. |
| Gone | What was at the address is no longer published, or a 410 redirect says it is gone for good. Click **Create redirect** to open the form with the address filled in, unless a redirect from there is waiting to be published. A manual 410 answer offers no new redirect. |
| Nothing | No page or redirect answers. Click **Create redirect** to open the form with the address filled in, unless a redirect from there is waiting to be published. |

Each step shows the redirect that forwards the visitor. A step that answers because the address differs only in letter case says so and, when it leads straight to a page, has no entry to open. When a path takes two or more hops to reach a page and the first redirect is a manual one, Aronia suggests pointing that first redirect straight to the final page.

A draft or changed redirect that would answer at an address appears as waiting, except where a page still answers there in the draft. In a request, it also stays hidden when the request does not take that page away. Waiting redirects do not take effect until published.

### Add a redirect

1. Click **New redirect**.
2. Enter the old address. End it with `/*` to match everything under that prefix.
3. Enter the destination URL, or click **Choose a page**. Redirects to a page keep working if that page moves later.
4. Choose the redirect type and create the redirect. With **410 Gone** there is no destination to enter: visitors get your not-found page.
5. Publish it. In a request, the redirect goes live when the request is published.

For address syntax and validation rules, see [Pages and routes](aronia:$routes).
