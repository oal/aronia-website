**Changesets** lists every changeset you can see, and each one has a review page. How changesets work is covered in [Drafts and changesets](aronia:$changesets); this page covers the admin interface for them.

:::adminShot{shot=changesets pins="filters newChangeset list"}
1. **Filters:** all changesets, those waiting for your review, those you own or wrote in, by state, and by kind (named, agent, migration, sync).
2. **New changeset:** start one, then work in it from the working-in bar.
3. **The list:** each changeset's state, who wrote in it, and when it last changed.
:::

## Reviewing a changeset

When an agent or teammate submits a changeset for review, its review page lists every entry the changeset touches, each with what publishing it changes, along with a live preview link and the review history.

Each entry is one card: its title and type, what kind of change it is (new, moved, deleted), **Compare**, a **Reviewed** tick, and below them every changed field, before and after, in each language. A conflict with something published meanwhile is linked from the card.

Changed formatted text is shown in one column, with the words added and removed marked inside each paragraph or heading. Unchanged paragraphs fold into a line such as "4 paragraphs unchanged". A changed image or file shows a small thumbnail with its title, file name, and size.

Each entry's card also has two small pictures of its page, before and after. An entry without a page of its own, such as an author, is pictured on a page that shows it, labelled **Shown on** with that page's title. Click the pictures to compare the page in full (see [Compare on the pages](#compare-on-the-pages)).

:::adminShot{shot=review pins="entries diff decision publish"}
1. **Entries:** what the changeset touches, including new entries and pages moved in the tree.
2. **Each entry's changes:** every changed field, before and after, in each language, under the entry they belong to.
3. **Your decision:** approve, with an optional comment, or reject and say what to change.
4. **Publish or schedule:** publish the changeset now, or schedule it for later.
:::

Reviewers approve in `/admin` after stepping up (passkey with user verification, or the identity provider's multi-factor sign-in). Approval is bound to the exact content hash reviewed; any edit after approval invalidates it and returns the changeset to **In review**.

## Compare on the pages

The field diffs tell you what changed. **Compare on pages** shows you what the pages will look like: the site's pages before and after the changeset, side by side, in the full window. Open it from the changeset's header, from **Compare** on one of its entries, or from the pictures of an entry's page.

:::adminShot{shot=compare pins="rail before after drawer"}
1. **Entries:** the changeset's entries, each with a **Reviewed** tick, and the pages the selected entry shows on.
2. **Before:** the page as it is published now, with the changed parts outlined in dashed amber.
3. **After:** the same page with the changeset applied, with the changed parts outlined in the changeset's colour.
4. **Field changes:** the selected entry's changes, field by field, as the changeset's page shows them.
:::

The two pages scroll together. Aronia lines them up by the content they share, not by pixels, so when the changeset adds a long section to an article, one page waits at the last shared paragraph while the other scrolls through the new text. Choose **Desktop** or **Phone** width in the bar. On a narrow screen there is room for one page, and **F** flips between before and after.

An entry is outlined wherever it appears. Pick an author in the list of entries, and both pages scroll to the author's card on an article that names them. The list also shows the other pages that use the selected entry, such as the articles that name an author.

### Reviewed ticks

Tick **Reviewed** on each entry as you go; the bar counts how many you have looked at. The ticks are your own notes and stay in your browser. Nobody else sees them, and they are not an approval. If someone edits an entry after you ticked it, its tick is cleared and the others stay.

To decide, use **Approve…** or **Reject…** in the bar. They work as on the changeset's page, with a comment and the same step-up.

### Published changesets

A published changeset can be compared too. **Home** lists the changesets published last under **Recently published**, each with **Compare**. Changesets that `dotnet aronia seed` or `plans.apply` publish are among them.

Here both sides are today's site, with the changeset's entries at two points in time: the versions the changeset replaced (**Before this changeset**) and the versions it published (**As it published it**). The bar says who published it and when, and the list marks entries that need a note:

| Note | What it means |
|---|---|
| **Changed again since** | Someone published the entry again after this changeset. Both sides still show the changeset's versions. |
| **Moved** | The changeset moved or renamed the page. Both sides open at today's address, and the note names the old one. |
| **Before not in this database** | The version the changeset replaced isn't in this database, for example because old versions were pruned. Before shows the entry as it is published now. |

A page the changeset created shows a placeholder before, and one it took down shows a placeholder after. Here the ticks read **Looked at**.

### What a comparison doesn't show

- Members-only content shows on both sides, as in any preview.
- Who may see a page is today's rule on both sides, so a change to an entry's visibility doesn't show.
- A reference shown only by its title, such as a byline, isn't outlined.

Outlines and scrolling together need a current version of the site's preview package. A site on an older one is still shown, but one side at a time, with a note to update the site's Aronia packages; the changeset's page shows that note in place of the pictures. See [Live preview](aronia:$preview) for what the site needs.

### Several sites

Each page opens at its own site's preview address, so a changeset that touches two sites compares each page on the site it belongs to. A site with no preview address in this environment shows **No preview for** that site in place of the pages, with its field changes still below. **Recently published** on Home follows the site chosen in the site switcher.
