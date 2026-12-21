Opening an entry opens the **entry editor**: a form generated from your content model, with a live preview of the site next to it.

:::adminShot{shot=editor pins="workingIn preview fields history publish"}
1. **Working-in bar:** this edit goes into the changeset *Spring issue*, not the shared draft. Changed fields are marked.
2. **Live preview:** the real site, showing this draft. Switch between desktop, tablet, and phone widths.
3. **Fields, problems, and details:** the form, validation issues that would block publishing, and who can read the entry.
4. **History:** earlier versions to compare and restore.
5. **Publish:** publishes the entry, or in this case, the entire changeset.
:::

## Forms from your content model

Forms are generated from your C# [content model](aronia:$content-model) using `[Display(Name, Description, Group, Order, Placeholder)]`, `[MultiLine]`, `[Format]`, `[ReadOnly]`, and `[Hidden]`. Rich-text fields use a structured TipTap editor that supports inline typed components (`RichText<T>`) and internal links that survive page moves. The link dialog takes an optional anchor and keeps an existing query.

A field's `[Display(Placeholder = "…")]` is the hint it shows while empty.

## Check for problems

The **Problems** panel runs validation for the entry's changeset (or a publish dry run for the shared draft). In a changeset, one validation returns every problem in the changeset, and **Check for problems** shows this entry's problems from that list, each linked to its field, locale, and component. When the changeset can't publish but this entry has no problem of its own, the panel says that other entries have problems and links to the changeset. It never reports no problems while the changeset is invalid.

## Write mode

Types marked `[WriteMode]` open as one document instead of a form beside the preview. It suits articles, guides, and other entries that are mostly writing.

:::adminShot{shot=write pins="title arrangement chips side"}
1. **Title:** the first text field, written large, with the subtitle under it. Enter moves on to the next place.
2. **Write / Canvas:** each person chooses per type; Canvas is the form beside the preview.
3. **Chips:** the fields that have a `Group`, under the title. Each opens its own editor.
4. **Preview, problems, and details:** tabs beside the document. Preview in the header shows or hides them.
:::

Fields without a `Group` appear down the page in the model's order: text fields edit in place, component lists render as blocks, and image fields show the picture. Grouped fields appear as chips under the title. The layout comes from the content model, so adding or removing a field's `Group` moves it between the page flow and the chips. See [Turn on write mode](aronia:$write-mode).

In a document, the `/` menu also reaches other places: typing `/ban` in the text can add a banner to the page's sections, and **Back to where you were** (Esc) returns to the same spot in the text.

## Typing / and adding anywhere

In any rich-text field, `/` at the start of a line or after a space opens a menu of what the field allows: headings, lists, quotes, a divider, a table, and its component types. Keep typing to filter, use the arrows to choose, and press Enter. Items with a Markdown shortcut show it (`## ` for a heading), and those shortcuts work as you type.

In a list of components or items, a new one can go anywhere: use **Add above** or **Add below** in an item's **More** menu, or the insert point that shows between two items under the pointer.

## Live preview and click-to-edit

Open the live site next to the editor to preview the shared draft or any changeset stack. Clicking any text or marked element in the preview jumps straight to its field in the editor (`Aronia-Stega: 1`), and saving reloads the preview automatically via `/preview/stream`.

To view the full site, open the [full-screen preview](aronia:$admin-preview). There you can also edit images, formatted text, links, and lists directly on the page without returning to the form.

## Autosave and history

Edits autosave as field-level patches. Aronia also captures immutable draft checkpoints every 10 minutes by default, as well as on explicit saves, review requests, and discards. Editors can compare versions side by side and restore an earlier version into a draft, either in full or field by field.

## Edit leases

While an editor has an entry open, the admin holds a renewable edit lease so teammates can see who is editing it. Leases renew every 30 seconds and expire after 2 minutes. By default, leases are advisory: they show a warning and allow one-click takeover, which is recorded in the event log. To make them blocking, set `Aronia:Leases:Blocking`.
