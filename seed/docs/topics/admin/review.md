**Changesets** lists every changeset you can see, and each one has a review page. How changesets work is covered in [Drafts and changesets](aronia:$changesets); this page is about the admin's side of them.

:::adminShot{shot=changesets pins="filters newChangeset list"}
1. **Filters:** all changesets, those waiting for your review, those you own or wrote in, by state, and by kind (named, agent, migration, sync).
2. **New changeset:** start one, then work in it from the working-in bar.
3. **The list:** each changeset's state, who wrote in it, and when it last changed.
:::

## Reviewing a changeset

Agents and teammates submit changesets for review, producing a review page with field-level diffs, a live preview link, and review history.

:::adminShot{shot=review pins="entries diff decision publish"}
1. **Entries:** what the changeset touches, including new entries and pages moved in the tree.
2. **What publishing it changes:** every changed field, before and after, in each language.
3. **Your decision:** approve, with an optional comment, or reject and say what to change.
4. **Publish or schedule:** publish the changeset now, or schedule it for later.
:::

Reviewers approve with a passkey step-up right in `/admin`, cryptographically bound to the exact content hash reviewed. Any edit after the approval invalidates it, and the changeset goes back to **In review**.
