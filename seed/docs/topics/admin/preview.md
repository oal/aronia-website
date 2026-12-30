The **full-screen preview** displays your site across the full window, with only a compact admin bar. Use it to read a page the way a visitor sees it, to walk through the site with a changeset applied, and to edit on the page itself.

## Open it

| From | How | What you see |
|---|---|---|
| The entry editor | The full-screen button above the preview, once a page has loaded | The page in the pane, with the same draft |
| A changeset's page | **Preview** | The first page among the changeset's first 20 entries that the changeset does not delete, that has a preview address, with its changes (or, if none of those 20 has a page, the front page of the first of them whose site has a preview address). A published changeset has no **Preview** button |
| The page tree | **Preview** in the page's menu, where the site has a preview address, you may create preview tokens, and the page has a URL | That page |

The browser URL carries the site, the layer (the shared draft or a changeset), the page's path, and the language when there is one, so you can reload, go back, or share the link with a colleague who can sign in and may create preview tokens.

To see a changeset's pages before and after side by side, use **Compare on pages** on the changeset's review page (see [Changesets and review](aronia:$admin-review)). It appears only for a comparable or published changeset with entries to compare, where some site has a preview address and you may create preview tokens. When the changeset touches sites, one of those touched sites must also have a preview address. On narrow screens (under 1100 px) or with an older overlay it shows one side at a time instead.

Here is the full-screen preview, shown with sample content:

:::adminShot{shot=preview pins="bar devices edit exit"}
1. **Bar:** sits along the bottom and shows the language and whether you are viewing the shared draft or a changeset.
2. **Device widths:** desktop, tablet, and phone, except on a phone-width window, where there is no device control: the phone itself is the device.
3. **Edit:** open the page in the editor.
4. **Exit:** return to the page you opened the preview from, or to Home if you opened a shared link directly.
:::

## The bar

The bar sits along the bottom of the window. It shows whether you are looking at the shared draft or a changeset, the language, and the page's title and URL. From it you can:

- switch between desktop, tablet, and phone widths (not on a phone-width window, where the phone itself is the device)
- reload the page, or open it in a new tab
- open the page in the editor with **Edit**
- open the [assistant](aronia:$admin-assistant), if the host has the assistant enabled and you may use it
- leave with **Exit**, which takes you back to the page you opened the preview from, or to Home if you opened a shared link directly

Collapse the bar to a small handle when it is in the way. Follow links on the site as usual; the bar updates as you navigate.

## Edit on the page

Double-click a heading or another plain text field (or focus it with the keyboard and press Enter) to edit it in place, as in the preview next to the editor. Your change is saved as a draft in the changeset or shared draft shown in the bar, and the bar names the field you are editing.

If the page refreshes while you are editing a field, the refresh waits until the edit ends, and a refresh already under way changes neither the text you typed nor the caret.

An empty unformatted text, rich-text, image, component, or components field that declares a placeholder shows its hint on the page when the site renders hints. Double-click a plain-text hint to edit that field in place from empty. Double-click another hint to open its field over the page. On a phone, the field opens in a drawer. The hint text is never saved as the value. In the editor's preview pane, clicking a hint opens its field in the form. The hint returns when the field is cleared. [Comparison frames](aronia:$preview#comparing-a-changeset) and the small static pictures on the review page hide hints.

### Other fields

Any other field with a region on the page opens over the page, with the same editor as in the form. That includes an image, formatted text, a link, a list, a number, a date, and so on. On a site whose overlay does not say it opens fields, plain text still edits in place, but the other fields open in the entry's editor instead of over the page.

- **On a computer**, double-click one, Alt-click it, or focus it with the keyboard and press Enter. Its field opens beside it, or in a dialog when there is no room beside it. A single click offers the field in the bar unless one is already open; click another region to switch to that field, or anywhere else on the page to close it. A link's field needs Alt-click, or Alt+Enter when it has keyboard focus.
- **On a phone**, tap one, then **Edit** in the bar. The field opens in a drawer below the page. Drag the handle up for more room. Swipe down to shrink a tall drawer, or to close it when it is not tall.

In a list, **All of …** shows the whole list instead of the one item. Closing a field keeps your changes, because they are already saved to the draft. **Undo changes** reverts what you changed since you opened the field, leaving any edits a colleague saved in the meantime. If something you typed isn't finished, such as half a number, the editor prompts for confirmation before closing the field.

Content that belongs to another entry, such as a shared block, opens in the editor: click it, then **Edit** in the bar.

While you type, colleagues see that you are editing the page, as they do when you have its form open.

:::callout{tone=warning title="A page another editor holds takes no edits"}
If someone else is already editing it, the bar says who, and the page does not accept changes until they are done.
:::

If a change can't be saved, the bar offers **Try again**. If a change was refused or someone changed the same field, the bar links to the first such field in the editor, where you choose what to keep. Navigating to another page doesn't lose the text: while an edit left behind is still unsaved, the bar keeps an **Unsaved edit** indicator with **Go back** and **Discard** linking back to it.

## What it needs

You need a site with [live preview](aronia:$preview) set up, the same one the preview pane uses. A Razor site in the host has it already.
