**Changesets** lists every changeset you can see, and each one has a review page. How changesets work is covered in [Drafts and changesets](aronia:$changesets); this page covers the admin interface for them.

The changeset list, Home, and the working-in switch follow the core's visibility rules. A changeset whose entries are all in sites your grant cannot read is omitted from lists, and a direct link to it shows the same not-found page as an unknown ID. A changeset with no entries, and one you own or wrote to, is still seen even when all its entries are in sites your grant cannot read. If the switch was set to a changeset you can no longer read, it returns to the shared draft.

**Edit title and description** appears when the changeset can still be changed (open, in review, or approved) and your grants allow `changesets.update`. With any limited grant (not only a site limit), you must own the changeset or have write access in one of its sites; a changeset with only shared, no-site entries needs an unlimited-site write grant, unless you own it.

:::adminShot{shot=changesets pins="filters newChangeset list"}
1. **Filters:** all changesets, those waiting for your review (shown only when you may approve), those you own or wrote in, by state (except while "Waiting for your review" is selected, which covers in-review changesets only), and by kind (named, agent, migration, sync). When many requests are outside your grants, "Waiting for your review" may need you to choose **Show more** to reach requests you can approve.
2. **New changeset:** start one, then work in it from the working-in bar.
3. **The list:** each changeset's state, who wrote in it, and when it last changed.
:::

## Reviewing a changeset

When an agent or teammate submits a changeset for review, its review page lists every entry the changeset touches and what publishing will change. It also shows a live preview link, when you may run `preview.createToken` and either a touched site has a preview address or the changeset touches no sites, and the review history.

Each entry appears as a card with its title, type, change kind (new, moved, unpublished, deleted, or restored), **Compare**, and a **Reviewed** tick. In the expanded body, a **Visibility changed** row appears when the changeset changes who may read the entry, hidden when the card folds after a **Reviewed** tick. The card then lists every changed field before and after in each language.

If a field conflicts with something published in the meantime, the card links to the conflict. Ticking **Reviewed** folds the card to its header; **Show changes** unfolds it again without clearing the tick. The tick is the same one the comparison uses, kept in your browser.

Changed formatted text appears in one column, with added and removed words marked inside each paragraph or heading. Unchanged paragraphs fold into a summary line such as "4 paragraphs unchanged".

| Content | How changes appear |
|---|---|
| Formatting and line breaks | Kept words whose formatting changed are marked and labeled **Formatting changed**. Inserted, deleted, or changed code line breaks show a visible `↵`. |
| Links | Link targets appear after the link text: external addresses in parentheses, and internal links as the target entry's title and address (with its query and anchor, or its ID if it has no address). |
| Tables | Changed tables are compared row by row and word by word in each changed cell. Unchanged rows fold into a line such as "2 unchanged rows", while the header row stays visible. Wide tables scroll inside their own box instead of widening the page. |
| Lists and code blocks | Small changed lists are compared item by item. A changed multi-line code block stays one code block. |

Link titles and addresses reflect the changeset, so pages it creates or moves are named too. In a paragraph, table cell, or list item edited in place, a link that was added, removed, or retargeted is named after the text, giving the old and new addresses when it was retargeted and the one address when it was added or removed. A whole added, removed, or unchanged block shows only its own link's address, after the text.

A changed image or file shows a small thumbnail with its title, file name, and size.

The page's **Validation** section runs the same check as `dotnet aronia cs validate`. It groups every problem by entry, links each entry to its editor, and says when the list stops at the first 100.

When you can compare on pages (a site has a preview address and you may run `preview.createToken`), each entry's card also has small before-and-after pictures of its page. Entries with no page and no page that shows them have no pictures. An entry without a page of its own, such as an author, is pictured on a page that shows it, labeled **Shown on** with that page's title. Click the pictures to compare the page in full (see [Compare on the pages](#compare-on-the-pages)).

:::adminShot{shot=review pins="entries diff decision publish"}
1. **Entries:** what the changeset touches, including new entries and pages moved in the tree.
2. **Each entry's changes:** every changed field, before and after, in each language, under the entry they belong to.
3. **Your decision:** approve, with an optional comment, or reject and say what to change.
4. **Publish or schedule:** publish the changeset now, or schedule it for later.
:::

Reviewers approve in `/admin` after stepping up (passkey with user verification, or the identity provider's multi-factor sign-in). A reviewer must be able to read every site the changeset touches; otherwise approval is refused before anything is recorded. When four-eyes approval is on, an author, including through an agent, is refused before anything is recorded. Approving also requires a person in a live, session-bound first-party session.

:::callout{tone=warning title="Any edit after approval drops it"}
Approval is bound to the exact content hash reviewed. Any edit after approval invalidates it and returns the changeset to **In review**. Setting, changing or cancelling an end time counts as an edit, and when the request is approved the end time dialog says so before you make the change.
:::

## Compare on the pages

**Compare on pages** opens the changeset in the full window. Open it from the changeset's header, from **Compare** on an entry, or from an entry's page previews.

:::adminShot{shot=compare pins="rail diff after next"}
1. **Entries:** the changeset's entries, each with a **Reviewed** tick, and the selected entry's page disclosure.
2. **Text:** the selected entry's field changes in reading order, with the current change marked.
3. **Page:** the page with the changes applied (or, in **Pages**, Before and After side by side), with the changed parts outlined.
4. **Reviewed, next entry:** tick the current entry and move to the next unticked one.
:::

The comparison bar offers three views (stored in the URL as `view`):

- **Text**: field changes alone at full height.
- **Text and page**: field changes beside one rendered page.
- **Pages**: Before and After pages side by side.

By default, entries with only text or rich-text changes (without embedded components) open in **Text and page** on wider screens (or **Text** on narrow screens). Entries with changed images, references, components, component lists, or structural changes open in **Pages**. So do new entries, visibility changes, changes to any other field kind (assets, dates, numbers, and so on), and entries with no changed fields. Once you pick a view, it stays active as you move between entries. Phones offer **Text** and **Pages** only, and an entry without a page shows its text changes alone and has no view switch.

Changed parts of the selected entry are outlined wherever the entry appears on the page: solid in teal on After (the site may recolour it with `--aronia-compare-after-color`), and dashed in amber on Before (the site may recolour it with `--aronia-compare-before-color`). Inside formatted text, each changed block, table row, or paired list is outlined separately, with the active change highlighted more strongly. A changed embedded component is outlined by its own region.

Each side outlines only the blocks it has. A block added or removed on one side is not marked as current on the other; instead, the other side scrolls to the neighboring kept block. A block that cannot be found falls back to its field's outline (outline only, never filled). For example, selecting an author in the entry list scrolls both pages to that author's card on an article. A reference shown only by its title, such as a byline, has no mark and is not outlined.

### Change by change

The bar counts the selected entry's changes (for example, **Change 2 of 5**), counting each changed field and each changed block, component, table row, or paired list in formatted text. Paired list items count as one list change. Use the arrow buttons or press **K** and **J** to step through changes (disabled in form fields, with modifier keys, or while a dialog or menu is open). Stepping past the last change moves to the next entry.

In the text views, stepping scrolls the diff to the change and marks it; scrolling the diff updates the active change and scrolls the page to match. The active change ring sits inside padded fields without shifting the label or text, and a highlighted table row keeps its added or removed colors visible. In **Pages**, stepping scrolls both pages and the field-changes drawer below them to the change.

In **Text and page**, a **Before** / **After** toggle switches the displayed page (**F** toggles it too). Switching views does not reload a page that stays on screen.

### The rail and the pages

The rail lists each entry by title with badges for notable states: **New entry**, **Taken down**, **Moved** (in both open and published changesets), and **Changed again since** (published changesets only). Tick **Reviewed** on each entry as you go; the bar counts how many you have ticked.

Under the selected entry, the rail shows its own address and, when other pages reference it, a folded **Used on N other pages** disclosure listing each page's title and address (plus a count of entries that use it without a page of their own, which are not listed). The disclosure opens automatically when one of those pages is on screen or when the entry has no page of its own. Picking a page loads it in the preview.

Field changes appear in the main column in the text views, or in a drawer below the pages in **Pages**. The drawer remembers whether you left it open.

### Pages and alignment

In **Pages**, the two pages scroll together. Aronia lines them up by shared content, not pixels, so when a changeset adds a long section to an article, one page waits at the last shared paragraph while the other scrolls through the new text.

Choose **Desktop** or **Phone** under **Display** in the toolbar. On a narrow screen **Pages** shows one page, and **F** flips between before and after.

### Reviewed ticks

Tick **Reviewed** on each entry as you go. The bar counts how many you have looked at. The ticks are your own notes and stay in your browser. Nobody else sees them, and they are not an approval. If someone edits an entry after you tick it, that entry's tick clears while the others stay. The changeset's page has the same tick on each card.

**Reviewed, next entry** ticks the current entry and moves to the next unticked one. When every entry is ticked, the button stays focusable, is marked unavailable, and tells assistive technology that every entry is reviewed. To decide, use **Approve…** or **Reject…** in the bar. **Approve…** works as on the review page, with a comment and step-up; **Reject…** takes a comment only, with no step-up.

### Published changesets

You can also compare a published changeset. When you can compare on pages (a site has a preview address and you may run `preview.createToken`), **Home** lists the five most recently published changesets under **Recently published**, including those published by `dotnet aronia seed` or `plans.apply`, each with **Compare**.

Here both sides are today's site, with the changeset's entries at two points in time: the versions the changeset replaced (**Before this changeset**) and the versions it published (**Published version**). The bar says who published it and when, and the selected entry's notes appear above the pages:

| Note | What it means |
|---|---|
| **Changed again since** | Someone published the entry again after this changeset. Both sides still show the changeset's versions. |
| **Moved** | The changeset moved or renamed the page. Both sides open at today's address, and the note names the old one. |
| **Before not in this database** | The version the changeset replaced isn't in this database, for example because of a sync or a restore. Before shows the entry as it is published now. |

A page the changeset created shows a placeholder before, and one it took down shows a placeholder after. Here the ticks read **Checked**, and the button reads **Checked, next entry**. When every entry is checked, the button stays focusable, is marked unavailable, and tells assistive technology that every entry is checked.

### What a comparison doesn't show

- Members-only content shows on both sides, as in any preview.
- Who may see a page is today's rule on both sides, so a change to an entry's visibility doesn't show.
- A reference shown only by its title, such as a byline, isn't outlined.

Outlines and synchronized scrolling need a current version of the site's preview package. A site on an older version is still shown, one side at a time, with a note to update the site's Aronia packages. The changeset's page shows that note in place of the pictures. See [Live preview](aronia:$preview) for details.

### Several sites

Each page opens at its own site's preview address, so a changeset that touches two sites compares each page on the site it belongs to. A site with no preview address in this environment shows **No preview for** that site in place of the pages, with its field changes still shown in the text view. **Recently published** on Home follows the site chosen in the site switcher.

## In the shared draft

When you open an entry in the shared draft, a note above it says when changes to it, or its taking down (in one language or the whole entry), wait for approval, are approved, or are scheduled. It names the changeset and links to its review page.

The note covers every unfinished changeset. It reads the changes from the `changes` list of `drafts.list`, so a takedown recorded in a waiting, approved or later scheduled changeset shows too.
