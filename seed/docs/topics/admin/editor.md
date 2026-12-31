Opening an entry opens the **entry editor**: a form generated from your content model, with a live preview of the site next to it.

:::adminShot{shot=editor pins="workingIn preview fields history publish"}
1. **Working-in bar:** this edit goes into the changeset *Spring issue*, not the shared draft. Changed fields are marked.
2. **Live preview:** the real site, showing this draft. Switch between desktop, tablet, and phone widths.
3. **Fields, problems, and details:** the form, validation issues that would block publishing, and who can read the entry.
4. **History:** earlier versions to compare and restore.
5. **Publish:** publishes the entry, or in this case, the entire changeset.
:::

## Forms from your content model

Forms are generated from your C# [content model](aronia:$content-model) using `[Display(Name, Description, Group, Order, Placeholder)]`, `[MultiLine]`, `[Format]`, `[ReadOnly]`, and `[Hidden]`. A `[Computed]` value is shown as a calculated, read-only field and takes `[Display]` (without `Placeholder`) and `[Hidden]` too; its label and description are translated like a field's. Rich-text fields use a structured TipTap editor that supports inline typed components (`RichText<T>`) and internal links that survive page moves. The link dialog accepts an optional anchor, preserves any existing query string, and can open the link in a new tab.

A field's `[Display(Placeholder = "…")]` is the hint it shows while empty. A site can also render that hint on the previewed page for an empty field; clicking one opens its field in the editor, and a plain-text hint edits in place from empty. The hint text is never saved as the field's value. See [Placeholders in empty fields](aronia:$preview#placeholders-in-empty-fields).

A page's slug follows its title until you edit it, while the entry is unpublished. Once the entry is published, editing the title does not move the slug. The slug field accepts lowercase letters and digits, with `-` and `_` inside, starting and ending with a letter or digit. A slug with a dot, upper case, or `-` or `_` at either end is not saved until you fix it, and the field says why in the admin's language.

A date or time that doesn't exist or is incomplete is not saved either; when you leave the field, it says what to enter (for example after typing 31 April). This applies to every date and time field, including the event log's **From** date filter.

## Check for problems

The **Problems** panel validates the entry's changeset (or runs a publish dry run on the shared draft). In a changeset, **Check for problems** validates the whole changeset and lists this entry's problems. Field-level problems link to their field and show a locale when the problem names one, navigating to that locale when needed. Problems about the entry as a whole are listed without a field link. If this entry is valid but other entries in the changeset have problems, the panel links to the changeset instead of showing a clean check.

## Write mode

Types marked `[WriteMode]` open as one document instead of a form beside the preview. It suits articles, guides, and other entries that are mostly writing.

:::adminShot{shot=write pins="title arrangement chips side"}
1. **Title:** the first text field, written large, with the subtitle under it. Enter moves on to the next place.
2. **Write / Canvas:** each person chooses per type; Canvas is the form beside the preview.
3. **Chips:** fields with a `Group`, plus built-in, computed, and retired fields, which are chips even without a `Group`, under the title. Each opens its own editor.
4. **Preview, problems, and details:** tabs beside the document. Preview in the header shows or hides them.
:::

Ordinary fields without a `Group` appear down the page in the model's order: text fields edit in place, component lists render as blocks, and image fields show the picture. Grouped fields appear as chips under the title, as do built-in, computed, and retired fields even without a `Group`. A computed field's `[Display]` group and order place its chip too, and a `[Hidden]` one is left out. The layout comes from the content model, so adding or removing a `Group` moves an ordinary field between the page flow and the chips. See [Turn on write mode](aronia:$write-mode).

In a document, the `/` menu also reaches other places: typing `/ban` in the text can add a banner to the page's sections, and **Back to where you were** (Esc) returns to the same spot in the text.

## Typing / and adding anywhere

In any rich-text field, `/` at the start of a line or after a space opens a menu of what the field allows: a paragraph, headings, lists, quotes, code, a divider, a table, and its component types. Keep typing to filter, use the arrows to choose, and press Enter (or Tab). Items with a Markdown shortcut show it (`## ` for a heading), and those shortcuts work as you type.

Type `@` at the start of text or after a space, opening bracket, or quote to open an internal-link menu for entries the field can link to. The menu searches the current site and draft (or changeset), displays each entry's type and address beneath its title to distinguish duplicates, and shows when it is searching, when nothing matches, or when search fails. An `@` inside an email address does not open the menu, and pressing Esc closes it while keeping what you typed.

Keep typing to filter, use the arrow keys to choose an entry, and press Enter to insert an internal link. The link text uses the entry's title in the language you are editing, falling back to the listed title if that language has none. Entries without a title appear as **Untitled** and use what you typed (or their address if you typed nothing); an untitled entry with neither is omitted. Inside a changeset, selecting an entry marked **Shared draft only** adds it to the changeset before inserting the link.

In a list of components or items, a new one can go anywhere: use **Add above** or **Add below** in an item's **More** menu, or the insert point that shows between two items under the pointer.

## Live preview and click-to-edit

Open the live site next to the editor to preview the shared draft or the working changeset. Clicking any text or marked element in the preview jumps straight to its field in the editor (`Aronia-Stega: 1`), and saving reloads the preview automatically via the preview stream (`/__aronia/preview/stream`). Empty fields that declare a placeholder can show their hint on the page; the hint disappears when you type a value and comes back when the field is empty again.

To view the full site, open the [full-screen preview](aronia:$admin-preview). There you can also edit images, formatted text, links, and lists directly on the page without returning to the form.

## Autosave and history

Edits autosave as field-level patches. Aronia also captures immutable draft checkpoints when the first write in a new 10-minute bucket (10 minutes by default) first keeps the previous bucket's state as a checkpoint, as well as on explicit saves, review requests, and discards. Editors can compare versions side by side and restore an earlier version into a draft in full; field-by-field restore is only available via the API (`entries.restoreVersion` with `fields`).

## Edit leases

While an editor has an entry open, the admin holds a renewable edit lease so teammates can see who is editing it. Leases renew every 30 seconds and expire after 2 minutes.

:::callout{tone=note title="Leases do not lock by default"}
By default, leases are advisory: they show a warning and allow one-click takeover, which is recorded in the event log. To make them blocking, set `Aronia:Leases:Blocking`.
:::
