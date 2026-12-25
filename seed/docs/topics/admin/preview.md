The **full-screen preview** displays your site across the full window, with only a compact admin bar. Use it to read a page the way a visitor sees it, to walk through the site with a changeset applied, and to edit on the page itself.

## Open it

| From | How | What you see |
|---|---|---|
| The entry editor | The full-screen button above the preview | The page in the pane, with the same draft |
| A changeset's page | **Preview** | The first page the changeset touches, with its changes |
| The page tree | **Preview** in the page's menu | That page |

The browser URL includes the site, draft, page, and language, so you can reload, go back, or share the link with a colleague who can sign in.

To see a changeset's pages before and after side by side, use **Compare on pages** on the changeset's review page (see [Changesets and review](aronia:$admin-review)).

Here is the full-screen preview, shown with sample content:

:::adminShot{shot=preview pins="bar devices edit exit"}
1. **Bar:** sits along the bottom and shows the language and whether you are viewing the shared draft or a changeset.
2. **Device widths:** desktop, tablet, and phone.
3. **Edit:** open the page in the editor.
4. **Exit:** return to where you came from.
:::

## The bar

The bar sits along the bottom of the window. It shows whether you are looking at the shared draft or a changeset, the language, and the page's title and URL. From it you can:

- switch between desktop, tablet, and phone widths
- reload the page, or open it in a new tab
- open the page in the editor with **Edit**
- open the [assistant](aronia:$admin-assistant), if your site has it
- leave with **Exit**, which takes you back to where you came from

Collapse the bar to a small handle when it is in the way. Follow links on the site as usual; the bar updates as you navigate.

## Edit on the page

Double-click a heading or another plain text field (or select it and press Enter) to edit it in place, as in the preview next to the editor. Your change is saved as a draft in the changeset or shared draft shown in the bar, and the bar names the field you are editing.

An empty field that declares a placeholder shows its hint on the page when the site renders hints. Double-click a plain-text hint to edit that field from empty; the hint text is never saved as the value. In the editor's preview pane, clicking a hint opens its field in the form. The hint returns when the field is cleared. [Comparison frames](aronia:$preview#comparing-a-changeset) and the small static pictures on the review page hide hints.

Images, formatted text, links, and lists open over the page, with the same editor as in the form:

- **On a computer**, double-click one, or select it and press Enter. Its field opens next to it. Click another region to switch to that field, or anywhere else on the page to close it.
- **On a phone**, tap one, then **Edit** in the bar. The field opens in a drawer below the page. Drag the handle up for more room, or swipe down to close it.

In a list, **All of …** shows the whole list instead of the one item. Closing a field keeps your changes, because they are already saved to the draft. **Undo changes** reverts what you changed since you opened the field, leaving any edits a colleague saved in the meantime. If something you typed isn't finished, such as half a number, the editor prompts for confirmation before closing the field.

Content that belongs to another entry, such as a shared block, opens in the editor: click it, then **Edit** in the bar.

While you type, colleagues see that you are editing the page, as they do when you have its form open. If someone else is already editing it, the bar says who, and the page does not accept changes until they are done.

If a change can't be saved, or someone changed the same field, the bar says so and links to the field in the editor, where you choose what to keep. Navigating to another page doesn't lose the text: the bar keeps an **Unsaved edit** indicator linking back to it.

## What it needs

You need a site with [live preview](aronia:$preview) set up, the same one the preview pane uses. A Razor site in the host has it already.
