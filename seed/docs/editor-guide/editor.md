For the admin layout and terms, see [Finding your way around](aronia:$admin#finding-your-way-around) and [Words in the admin](aronia:$admin#words-in-the-admin).

Select an entry to open its page on the stage. You can edit directly on the page, in a write-mode document, or in the generated form. All three edit the same underlying draft, so you can switch freely at any time.

:::adminShot{shot=editor pins="workingIn modes preview fields history publish"}
1. **Edits go to:** saves changes into the *Spring issue* request rather than the shared draft.
2. **Browse, Edit, Translate:** controls what clicking on the page does.
3. **The page:** the live site rendering your current draft.
4. **The drawer:** fields, problems, details, and history (opened via **All fields** in the bar).
5. **History:** earlier versions to inspect and restore.
6. **The main action:** the next step available, here publishing the active request.
:::

For on-page editing and modes, see [Browse and edit on the page](aronia:$admin-preview).

## The bar and its main action

The bottom bar displays the active language, save status, **All fields**, and a "…" menu with secondary actions (**Check for problems**, **Save version**, **Duplicate**, **Unpublish**, and **Discard edits**).

The primary button adapts to the entry's state:

- **2 to decide** jumps to concurrent edit conflicts.
- **3 to fix** jumps to validation errors.
- **Publish…** or **Request approval…** opens the publish dialog.

When no action is needed, the bar reports the entry's current status (saved, awaiting approval, approved, or scheduled).

## The form

Click **All fields** to open the form drawer beside the page. Entries without a page render their form directly on the stage.

Rich-text fields support inline components and internal links that survive page moves. The link dialog accepts an optional anchor, preserves existing query strings, and can open links in a new tab. When a heading is followed by a non-paragraph block or sits at the end of a field, the editor shows a temporary empty paragraph for typing without saving it.

While an entry is unpublished, its slug tracks the title until you edit the slug manually; once published, changing the title leaves the slug unchanged. Slugs allow lowercase letters and digits with internal `-` or `_`, and must start and end with a letter or digit. Invalid slugs (such as those with dots, uppercase letters, or leading/trailing separators) are not saved and show a localized error.

Invalid or incomplete dates and times (such as 31 April) are also rejected on blur with a prompt showing the expected format. This applies to every date and time input, including the event log's **From** filter.

## Check for problems

Run **Check for problems** from the "…" menu or the drawer's **Problems** tab to see everything that would block publishing, even if you do not have publish rights. **Go to field** jumps to each field-level error in its language; entry-wide errors have no field link.

Inside a request, the check validates the entire request while listing this entry's problems. If only other entries have issues, it links to the request.

## Publish

1. Click **Publish…** in the bar. The dialog selects the active language if it has changes and lists the site's other languages underneath, showing who edited each one or why it is not ready (such as missing required text or unresolved conflicts). Click **Select all ready languages** to check all valid languages. Invariant fields publish with any selected language, or on their own if no language is selected.
2. Below the entry, the dialog lists your other unpublished edits followed by colleagues' edits. Check any entries that should publish together. Unpublished images or files referenced by a selected entry are included automatically.
3. Review any blockers or warnings. Entries with errors block publishing until unchecked. Missing targets and new images without alt text appear above the buttons as reminders (missing alt text never blocks publishing; add [alt text](aronia:$admin-media#alt-text-and-focal-points) or mark the image decorative).
4. Confirm to publish atomically. The confirmation toast names any languages that remain drafts.

Click **Schedule…** in the same dialog to move the selected languages into a scheduled request.

While working in a request, the primary action publishes the whole request instead. See [Requests and review](aronia:$admin-review).

### Request approval

When approval is required, the primary button reads **Request approval…**. The dialog lists up to three eligible approvers plus the count of others (or notes if none exist), and reminds you about new images without alt text.

Selected languages move into a request awaiting approval. When a matched list has changes across languages, those languages enter the request together, and the dialog flags any incomplete language. You remain on the page with a status banner naming the reviewers. You can keep editing this entry inside the request, though editing an already approved request requires re-approval. Editing a different entry saves to the shared draft.

Approval does not publish. Once approved, someone with publish rights clicks **Publish…** or **Schedule…** on the request page.

If an editor sends your work back, it appears under **Sent back to you** in **Today** with their comment. Open it, make the requested updates, and click **Request approval again…** in the bar.

Click **Withdraw…** to move your edits out of the request and back to the shared draft.

### Take a page off the site at a time

You can schedule an entry or specific languages to unpublish automatically. Unpublishing removes the entry from the live site without deleting it, so you can republish it later.

- **While publishing or scheduling:** check **Unpublish automatically at a set time** in the dialog and choose a date and time.
- **For an already published entry:** select **Set end time…** in the drawer's **Details** tab or the "…" menu. **Details** also provides **Change…** and **Remove end time…**.

If publishing requires approval, changing an end time also goes through a request. Inside a request, the end time takes effect when the request publishes.

End times are rejected if other live content still requires the entry at that time, or if child pages remain live. The dialog lists what blocks it.

If an automatic unpublish fails at its scheduled time, the entry stays live and Aronia retries. It appears at the top of **Today** for users who can edit the end time, and a banner above the bar explains why. See [Publish until](aronia:$content-model#publish-until).

### Update a scheduled request

Scheduled requests cannot be edited directly. If you continue editing the entry in the shared draft, a banner above the bar lets you click **Update scheduled request…** to pull those newer edits into the request. The dialog previews what will be replaced. The request keeps its scheduled time; if approval is required, it must be re-approved and rescheduled.

## Write mode

Content types marked `[WriteMode]` open as a single document in **Edit** mode, suited to articles, guides, and long-form writing. Switch to **Browse** to view the rendered page.

:::adminShot{shot=write pins="title chips modes details"}
1. **Title:** the first text field, rendered large with the subtitle below. Press Enter to advance to the next field.
2. **Chips:** grouped, built-in, computed, and retired fields below the title; each opens its own editor.
3. **Browse, Edit, Translate:** switch between the live page, document editor, and translation view.
4. **All fields:** opens the full form, problems, details, and history beside the document.
:::

Ungrouped ordinary fields appear down the page in model order: text fields edit inline, component lists render as blocks, and image fields display the picture. Grouped fields appear as chips under the title alongside built-in, computed, and retired fields. Computed fields follow their `[Display]` group and order, while `[Hidden]` fields are omitted. Adding or removing a `Group` in the content model moves a field between the document flow and the chips. See [Turn on write mode](aronia:$write-mode).

Inside a write-mode document, the `/` menu can also jump to other slots. For example, typing `/ban` inserts a banner into the page's sections, and clicking **Back to where you were** (or pressing Esc) returns your cursor to where you were writing.

## Typing / and adding anywhere

In any rich-text field, type `/` at the start of a line or after a space to insert paragraphs, headings, lists, quotes, code blocks, dividers, tables, or allowed inline components. Keep typing to filter, navigate with arrow keys, and press Enter or Tab. Items with Markdown shortcuts display them (`## ` for headings), and those shortcuts also work as you type.

Type `@` at the start of text or after a space, opening bracket, or quote to insert an internal link. The menu searches the current site and draft (or request), shows each entry's type and path beneath its title to distinguish duplicates, and reports loading, empty, or error states. Typing `@` inside an email address does not trigger the menu, and pressing Esc closes it while keeping your text.

Filter by typing, pick an entry with the arrow keys, and press Enter to insert the link. The link uses the entry's title in the active language (falling back to its listed title). Untitled entries appear as **Untitled** and use your typed text or the entry's path; untitled entries with neither are omitted. Inside a request, picking a **Draft only** entry adds it to the request before inserting the link.

In component or item lists, insert at any position using **Add above** or **Add below** in an item's **More** menu, or click the insertion bar that appears between items on hover.

Formatting tools appear in a bar above the footer while your cursor is inside rich text, or attached to the field inside drawers and dialogs.

## Live preview and click-to-edit

The stage renders the live site with your shared draft or active request. Typing in the form updates text on the page immediately. Other changes appear on save as the page listens to `/__aronia/preview/stream` and refreshes automatically. Click-to-edit maps rendered text back to fields using stega marks added by the host (`Aronia-Stega: 1`). See [Live preview](aronia:$preview).

## Autosave and history

Edits autosave as field-level patches. The bar shows **Saved**, **Saving…**, or **Unsaved**. If your connection drops, unsaved changes remain in the browser tab and retry when you reconnect. With live updates enabled, open forms and history refresh when colleagues save; see [Editing together](aronia:$admin-together#live-updates) for polling behavior when live updates are disabled.

If two people edit the same field concurrently, neither edit is lost. Click **2 to decide** in the bar and choose **Keep mine**, **Use theirs**, or **Keep both**. Discarded values are preserved in history.

Deleting an item from a matched list (such as form inputs) displays an **Undo** toast that restores the item and its text across all languages in one save. Later edits to other items are preserved, and the toast notes which changes were kept. If a language's prior version is no longer available, the item is restored empty in that language with a notice. Dismissing the toast, deleting another item, or leaving the field clears the undo option.

**History** in the drawer logs every save and publish with actor, timestamp, and changed fields. Aronia snapshots the draft on the first write in each 10-minute window (configurable in [Configuration](aronia:$configuration)), as well as on **Save version**, approval requests, and discards.

Select any version to preview it on the stage with differences highlighted (or as a text diff for entries without a page). **Restore** copies the full version or a single field into your draft without publishing, and **Undo** reverts the restore.

## Editing with others

While you edit an entry, the admin broadcasts your presence and claims each field you modify. Open views, including history and requests, refresh when someone saves. Viewing a page in **Browse** mode claims nothing.

Fields claimed by a colleague appear read-only with their name and **Take over**, while other fields stay editable. Structural actions, API clients, and agents use whole-part leases, which are advisory by default (`Aronia:Leases:Blocking` enforces them).

See [Editing together](aronia:$admin-together) for presence, field claims, live updates, edit leases, and configuration.

## How the form is made

Forms are generated from your C# [content model](aronia:$content-model) using `[Display(Name, Description, Group, Order, Placeholder)]`, `[MultiLine]`, `[Format]`, `[ReadOnly]`, and `[Hidden]`. Rich-text fields typed `RichText<T>` accept inline components of type `T`.

`[Computed]` properties render as read-only calculated fields. They support `[Display]` (except `Placeholder`), `[Hidden]`, and localized labels and descriptions.

`[Display(Placeholder = "…")]` sets the hint displayed when a field is empty. Sites can also render that placeholder on the preview page; placeholder text is never saved as a field value. See [Placeholders in empty fields](aronia:$preview#placeholders-in-empty-fields).
