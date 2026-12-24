**Changesets** lists every changeset you can see, and each one has a review page. How changesets work is covered in [Drafts and changesets](aronia:$changesets); this page covers the admin interface for them.

:::adminShot{shot=changesets pins="filters newChangeset list"}
1. **Filters:** all changesets, those waiting for your review, those you own or wrote in, by state, and by kind (named, agent, migration, sync).
2. **New changeset:** start one, then work in it from the working-in bar.
3. **The list:** each changeset's state, who wrote in it, and when it last changed.
:::

## Reviewing a changeset

When an agent or teammate submits a changeset for review, its review page lists every entry the changeset touches and what publishing will change. It also shows a live preview link, when a touched site has a preview address, and the review history.

Each entry appears as a card with its title, type, change kind (new, moved, unpublished, deleted, or restored), **Compare**, and a **Reviewed** tick. Below the header, the card lists every changed field before and after in each language. If a field conflicts with something published in the meantime, the card links to the conflict.

Changed formatted text is shown in one column, with added and removed words marked inside each paragraph or heading. Unchanged paragraphs fold into a line such as "4 paragraphs unchanged". A changed image or file shows a small thumbnail with its title, file name, and size.

The page's **Validation** section runs the same check as `dotnet aronia cs validate`. It groups every problem by entry, links each entry to its editor, and says when the list stops at the first 100.

Each entry's card also has small before-and-after pictures of its page. An entry without a page of its own, such as an author, is pictured on a page that shows it, labeled **Shown on** with that page's title. Click the pictures to compare the page in full (see [Compare on the pages](#compare-on-the-pages)).

:::adminShot{shot=review pins="entries diff decision publish"}
1. **Entries:** what the changeset touches, including new entries and pages moved in the tree.
2. **Each entry's changes:** every changed field, before and after, in each language, under the entry they belong to.
3. **Your decision:** approve, with an optional comment, or reject and say what to change.
4. **Publish or schedule:** publish the changeset now, or schedule it for later.
:::

Reviewers approve in `/admin` after stepping up (passkey with user verification, or the identity provider's multi-factor sign-in).

:::callout{tone=warning title="Any edit after approval drops it"}
Approval is bound to the exact content hash reviewed. Any edit after approval invalidates it and returns the changeset to **In review**.
:::

## Compare on the pages

**Compare on pages** opens the site's pages before and after the changeset side by side in the full window. Open it from the changeset's header, from **Compare** on an entry, or from an entry's page previews.

:::adminShot{shot=compare pins="rail before after drawer"}
1. **Entries:** the changeset's entries, each with a **Reviewed** tick, and the pages the selected entry shows on.
2. **Before:** the page as it is published now, with the changed parts outlined in dashed amber.
3. **After:** the same page with the changeset applied, with the changed parts outlined in the changeset's color.
4. **Field changes:** the selected entry's changes, field by field, as the changeset's page shows them.
:::

The two pages scroll together. Aronia lines them up by shared content, not pixels, so when a changeset adds a long section to an article, one page waits at the last shared paragraph while the other scrolls through the new text.

Choose **Desktop** or **Phone** width in the bar. On a narrow screen there is room for one page, and **F** flips between before and after.

An entry is outlined wherever it appears. Pick an author in the list of entries, and both pages scroll to the author's card on an article that names them. The list also shows other pages that use the selected entry, such as articles featuring that author.

### Reviewed ticks

Tick **Reviewed** on each entry as you go. The bar counts how many you have looked at. The ticks are your own notes and stay in your browser. Nobody else sees them, and they are not an approval. If someone edits an entry after you tick it, that entry's tick clears while the others stay.

To decide, use **Approve…** or **Reject…** in the bar. **Approve…** works as on the review page, with a comment and step-up; **Reject…** takes a comment only, with no step-up.

### Published changesets

You can also compare a published changeset. **Home** lists the most recently published changesets under **Recently published**, including those published by `dotnet aronia seed` or `plans.apply`, each with **Compare**.

Here both sides are today's site, with the changeset's entries at two points in time: the versions the changeset replaced (**Before this changeset**) and the versions it published (**Published version**). The bar says who published it and when, and the list marks entries that need a note:

| Note | What it means |
|---|---|
| **Changed again since** | Someone published the entry again after this changeset. Both sides still show the changeset's versions. |
| **Moved** | The changeset moved or renamed the page. Both sides open at today's address, and the note names the old one. |
| **Before not in this database** | The version the changeset replaced isn't in this database, for example because of a sync or a restore. Before shows the entry as it is published now. |

A page the changeset created shows a placeholder before, and one it took down shows a placeholder after. Here the ticks read **Checked**.

### What a comparison doesn't show

- Members-only content shows on both sides, as in any preview.
- Who may see a page is today's rule on both sides, so a change to an entry's visibility doesn't show.
- A reference shown only by its title, such as a byline, isn't outlined.

Outlines and synchronized scrolling need a current version of the site's preview package. A site on an older version is still shown, one side at a time, with a note to update the site's Aronia packages. The changeset's page shows that note in place of the pictures. See [Live preview](aronia:$preview) for details.

### Several sites

Each page opens at its own site's preview address, so a changeset that touches two sites compares each page on the site it belongs to. A site with no preview address in this environment shows **No preview for** that site in place of the pages, with its field changes still below. **Recently published** on Home follows the site chosen in the site switcher.
