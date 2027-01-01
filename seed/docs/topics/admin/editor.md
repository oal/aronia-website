[Finding your way around](aronia:$admin#finding-your-way-around) explains the panel, the stage, and the bar, and [Words in the admin](aronia:$admin#words-in-the-admin) explains the draft and requests.

Choose an entry and its page opens on the stage. Change it there, in its document, or in the form that Aronia makes from your content model. All three are the same edit, so you can switch between them at any time.

:::adminShot{shot=editor pins="workingIn modes preview fields history publish"}
1. **Edits go to:** this edit goes into the request *Spring issue*, not the draft.
2. **Browse, Edit, Translate:** what a click on the page does.
3. **The page:** the real site, showing this draft.
4. **The drawer:** fields, problems, details, and history. **All fields** in the bar opens it.
5. **History:** earlier versions to look at and bring back.
6. **The main action:** the next thing to do. Here it publishes the whole request.
:::

[Browse and edit on the page](aronia:$admin-preview) covers the modes and how to change a field where it stands.

## The bar and its main action

The bar has the entry's language, whether your edits are saved, **All fields**, and a "…" menu. The menu has what you need less often, such as Check for problems, Save version, Duplicate, Unpublish, and Discard edits.

The main action is the next thing to do:

- **2 to decide** leads to a text that you and someone else both changed.
- **3 to fix** leads to a field with a problem.
- **Publish…** or **Request approval…** opens the publish dialog.

When there is nothing to do, the bar says so, or says that the entry waits for approval, is approved, or is scheduled.

## The form

**All fields** opens the form in a drawer beside the page. An entry that no page shows has its form on the stage.

Rich-text fields can hold components among the text, and their internal links survive page moves. The link dialog takes an optional anchor, keeps an existing query string, and can open the link in a new tab. A heading followed by a non-paragraph block or the end of the text has an empty paragraph to write in; the editor never stores it.

A page's slug follows its title until you edit it, while the entry is unpublished. Once the entry is published, editing the title does not move the slug. The slug field accepts lowercase letters and digits, with `-` and `_` inside, starting and ending with a letter or digit. A slug with a dot, upper case, or `-` or `_` at either end is not saved until you fix it, and the field says why in the admin's language.

A date or time that doesn't exist or is incomplete is not saved either; when you leave the field, it says what to enter (for example after typing 31 April). This applies to every date and time field, including the event log's **From** date filter.

## Check for problems

Choose **Check for problems** in the "…" menu or in the drawer's **Problems** tab. It finds what would stop the entry from being published, and you can run it even if you may not publish yourself. **Go to field** leads to each problem, in its own language. Problems about the entry as a whole have no field to go to.

In a request, the check covers the whole request and lists this entry's problems. If only other entries have problems, it says so and links to the request.

## Publish

1. Choose **Publish…** in the bar. The dialog starts with the language you have open, ticked when it has changes. The other languages of the site are listed under it, each with who edited it or why it can't go yet, such as missing texts or unresolved conflicts. Tick the languages that should go out. **Select all ready languages** ticks every language that is ready. Shared fields go with any ticked language, and alone when you tick none.
2. Your other unpublished edits are listed under the entry, then those of others, with their names. Tick what should go out together. A picture or file that isn't on the site yet follows the entry that needs it.
3. Read what the dialog says about each one. An entry with a problem stops the publish until you untick it. What will be missing on the site is named above the buttons. So are new pictures without a description. That is a reminder and never stops you. Write the [alt text](aronia:$admin-media#alt-text-and-focal-points) if the picture means something to the page, or mark it decorative if it does not.
4. Publish. What you ticked goes live together, or nothing does. The message afterwards names the languages that stay drafts.

**Schedule…** in the same dialog moves what you ticked, by language, into a request that goes live at the time you choose.

While you work in a request, the main action publishes the request instead. See [Requests and review](aronia:$admin-review).

### Request approval

Where a person must approve first, the button reads **Request approval…**. The dialog names up to three people who can approve, and says how many others there are. If nobody can, it says that too. It also reminds you of new pictures without a description.

What you tick moves into a request that waits for approval, by language. A matched list's languages with changes enter the request together, and the dialog names what is missing in any that isn't ready. You stay on the page, and a strip over the bar says who it waits for. You can go on editing this entry in the request. If the request was already approved, a change means that it has to be approved again. If you open another entry and edit it, those edits go to the draft, not to the request.

Approval doesn't publish anything. When the request is approved, someone who may publish still chooses **Publish…** or **Schedule…** on its page.

If an editor sends your work back, it is under **Sent back to you** in **Today**, with their comment. Open it from there, make the changes, and choose **Request approval again…** in the bar.

**Withdraw…** moves your edits from the request to the draft again.

### Take a page off the site at a time

A page can be taken off the site at a time you choose, for the whole entry or for some languages. It isn't deleted, and you can publish it again later.

- **When you publish or schedule**, tick **Unpublish automatically at a set time** in the dialog and pick a time.
- **When the entry is already on the site**, choose **Set end time…** in the drawer's **Details** tab or in the "…" menu. Details also has **Change…** and **Remove end time…**.

Where publishing needs approval, so does an end time, and the change goes into a request. In a request you work in, it counts when the request is published.

A time is refused if content that stays on the site needs the entry then, or if pages under it stay. The dialog names what is in the way and says what to do.

If the entry can't be taken off when the time comes, it stays on the site and Aronia tries again. It is then at the top of **Today** for those who may change the time, and a strip over the bar says why. [Publish until](aronia:$content-model#publish-until) has the rules.

### Update a scheduled request

A scheduled request takes no edits. If you go on writing in the draft, a strip over the bar says that the draft has newer changes. Choose **Update scheduled request…** to take them into the request. The dialog shows what is taken in and what it replaces. The request keeps its time. Where approval is needed, someone has to approve it again, and then it must be scheduled again.

## Write mode

Types marked `[WriteMode]` open as one document when you choose **Edit**. It suits articles, guides, and other entries that are mostly writing. **Browse** shows the page.

:::adminShot{shot=write pins="title chips modes details"}
1. **Title:** the first text field, written large, with the subtitle under it. Enter moves on to the next place.
2. **Chips:** the grouped fields under the title, with built-in, computed, and retired ones. Each opens its own editor.
3. **Browse, Edit, Translate:** Browse shows the article on the site.
4. **All fields:** opens the form, problems, details, and history beside the document.
:::

Ordinary fields without a `Group` appear down the page in the model's order: text fields edit in place, component lists render as blocks, and image fields show the picture. Grouped fields appear as chips under the title, as do built-in, computed, and retired fields even without a `Group`. A computed field's `[Display]` group and order place its chip too, and a `[Hidden]` one is left out. The layout comes from the content model, so adding or removing a `Group` moves an ordinary field between the page flow and the chips. See [Turn on write mode](aronia:$write-mode).

In a document, the `/` menu also reaches other places: typing `/ban` in the text can add a banner to the page's sections, and **Back to where you were** (Esc) returns to the same spot in the text.

## Typing / and adding anywhere

In any rich-text field, `/` at the start of a line or after a space opens a menu of what the field allows: a paragraph, headings, lists, quotes, code, a divider, a table, and its component types. Keep typing to filter, use the arrows to choose, and press Enter (or Tab). Items with a Markdown shortcut show it (`## ` for a heading), and those shortcuts work as you type.

Type `@` at the start of text or after a space, opening bracket, or quote to open an internal-link menu for entries the field can link to. The menu searches the current site and draft (or request), displays each entry's type and address beneath its title to distinguish duplicates, and shows when it is searching, when nothing matches, or when search fails. An `@` inside an email address does not open the menu, and pressing Esc closes it while keeping what you typed.

Keep typing to filter, use the arrow keys to choose an entry, and press Enter to insert an internal link. The link text uses the entry's title in the language you are editing, falling back to the listed title if that language has none. Entries without a title appear as **Untitled** and use what you typed (or their address if you typed nothing); an untitled entry with neither is omitted. Inside a request, selecting an entry marked **Draft only** adds it to the request before inserting the link.

In a list of components or items, a new one can go anywhere: use **Add above** or **Add below** in an item's **More** menu, or the insert point that shows between two items under the pointer.

The tools for formatted text stand in one strip over the bar while the caret is in a text. In the drawer and in dialogs they stand with the field.

## Live preview and click-to-edit

The page on the stage shows the draft, or the request you work in. Text you type in the form shows on the page as you type. Other changes show when they are saved: the page listens to the preview stream (`/__aronia/preview/stream`) and refreshes by itself. The admin finds the field behind a text from marks the host adds to a preview read (`Aronia-Stega: 1`). See [Live preview](aronia:$preview).

## Autosave and history

Edits save by themselves as you write, as field-level patches. The bar says **Saved**, **Saving…**, or **Unsaved**. What couldn't be sent is kept in the browser tab and sent again when the connection is back. With live updates on, open forms and history read again when someone else saves; see [Editing together](aronia:$admin-together#live-updates) for the fallback when it is off.

If you and someone else change the same text, neither is overwritten. **2 to decide** in the bar leads to them, and you choose **Keep mine**, **Use theirs**, or **Keep both**. The one you don't choose goes to the history.

Removing an item from a matched list, such as a form's inputs, shows a message with **Undo**. Undo puts the item back in every language in one save, with its text in each. Text changed later in other items stays, and the message says which changes were kept. If a language's saved version is gone, the item comes back there without text and the message says so. Closing the message, removing another item, or leaving the field ends it.

**History** in the drawer has a row for each save or publish: who made it, when, and which fields it changed. Aronia keeps a version of the draft when the first write in a new 10-minute period arrives (the length is a [setting](aronia:$configuration)). It also keeps one when you choose **Save version**, ask for approval, or discard edits.

Pick a version to see it on the stage, with what differs from the draft marked. A version that has no page to show lists the differences as text. **Restore** restores all of it or one field into what you are editing, and publishes nothing. **Undo** takes that back.

## Editing with others

While you edit an entry, the admin reports that you are there and claims each field you change. Open screens, including the entry's history and requests, read again when someone saves. Looking at a page in Browse claims nothing.

A field someone else has claimed is read-only, with their name and **Take over**, while the other fields stay editable. Whole-part edit leases still cover structural actions, API clients, and agents, and are advisory by default (`Aronia:Leases:Blocking` makes them blocking).

[Editing together](aronia:$admin-together) covers presence, field claims, live updates, edit leases, and the settings for them.

## How the form is made

This part is for developers. Forms are generated from your C# [content model](aronia:$content-model) using `[Display(Name, Description, Group, Order, Placeholder)]`, `[MultiLine]`, `[Format]`, `[ReadOnly]`, and `[Hidden]`. A rich-text field typed `RichText<T>` takes inline components of type `T`.

A `[Computed]` value is shown as a calculated, read-only field. It takes `[Display]` (without `Placeholder`) and `[Hidden]` too, and its label and description are translated like a field's.

A field's `[Display(Placeholder = "…")]` is the hint it shows while empty. A site can also render that hint on the page for an empty field. The hint text is never saved as the field's value. See [Placeholders in empty fields](aronia:$preview#placeholders-in-empty-fields).
