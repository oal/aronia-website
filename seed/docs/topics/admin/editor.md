Opening an entry opens the **entry editor**: a form generated from your content model, with a live preview of the site beside it.

:::adminShot{shot=editor pins="workingIn preview fields history publish"}
1. **Working-in bar:** this edit goes into the changeset *Spring issue*, not the shared draft. Changed fields are marked as changed in it.
2. **Live preview:** the real site, showing this draft. Switch between desktop, tablet, and phone widths.
3. **Fields, problems, and details:** the form, what would stop the entry from publishing, and who may read it.
4. **History:** earlier versions to compare and restore.
5. **Publish:** publishes the entry, or here, the whole changeset it is in.
:::

## Forms from your content model

Forms are generated from your C# [content model](aronia:$content-model) using `[Display(Name, Description, Group, Order)]`, `[MultiLine]`, `[Format]`, `[ReadOnly]`, and `[Hidden]`. Rich-text fields use a structured TipTap editor supporting inline typed components (`RichText<T>`) and internal links that survive page moves.

## Live preview and click-to-edit

Open the live site beside the editor to preview the shared draft or any changeset stack. Clicking any text or marked element in the preview jumps straight to its field in the editor (`Aronia-Stega: 1`), and saving reloads the preview automatically via `/preview/stream`.

For the whole site at the size of the window, open the [full-screen preview](aronia:$admin-preview). There you can also change images, formatted text, links, and lists over the page, without going back to the form.

## Autosave and history

Edits autosave as field-level patches and periodically capture immutable draft checkpoints (every 10 minutes by default, plus on explicit saves, review requests, and discards). Editors can compare versions side by side and restore an earlier version—whole or field by field—into a draft.

## Edit leases

While an editor has an entry open, the admin acquires a renewable edit lease (renewed every 30 seconds, expiring after 2 minutes) so teammates see who is editing the same part. Leases are advisory by default (warnings only, with one-click takeover recorded in the event log) and can be made blocking via `Aronia:Leases:Blocking`.
