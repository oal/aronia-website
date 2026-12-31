A **request** gathers edits so they can be approved, scheduled, or published together. The CLI, the API, and MCP call it a [changeset](aronia:$changesets), and that page explains how changesets work. This page covers them in the admin. [Finding your way around](aronia:$admin#finding-your-way-around) explains the panel, the stage, and the bar, and [Words in the admin](aronia:$admin#words-in-the-admin) explains the draft.

## The list of requests

Open the list with **All requests** at the foot of **Today**, or find it with `Ctrl+K`.

:::adminShot{shot=changesets pins="filters newChangeset list"}
1. **Filters:** all requests, those waiting for your review (shown only if you may approve), those you own or wrote in, and by state and kind. The kinds are **Named**, which people make, **Agent**, **Migration**, and **Sync**.
2. **New request:** start one, then work in it.
3. **The list:** each request's state, who wrote in it, and when it last changed.
:::

You see a request if you can read at least one of its sites, or if you own it or wrote in it. A request with no entries, or with a shared entry, is always shown. A link to a request you can't see leads to the same not-found page as an unknown ID.

If many requests are outside your grants, **Waiting for you** or the list may show **Show more** before the requests you can approve appear: `changesets.list` with `awaitingMyReview` looks at at most 200 changesets per call. The list reads a few pages by itself first.

An agent's request has no title of its own, so the admin names it after the agent and its owner, such as "Claude's changes for Kari Nordmann".

## Ask for approval

Ask from the entry you are editing with [Ask for approval…](aronia:$admin-editor#ask-for-approval), or from a request's own page. The dialog names up to three people who can approve it and how many others there are. It says so if nobody can.

While the request waits, those names stand in **Today**, on the entry, and on the request's page. You can go on editing the request. An edit after an approval means that it has to be approved again.

Approval doesn't publish anything. Someone who may publish still chooses **Publish…** or **Schedule…** afterwards.

If the request is sent back, it is under **Sent back to you** in **Today**, with the comment. Open it, change what the comment asks for, and ask for approval again.

## Review a request

**Waiting for you** in **Today** lists the requests you can approve, except those that you or your agent wrote in and those you asked for approval of. Those are under **With an editor**. A request opens on the stage with what it changes marked. The panel lists its entries with their changes, what stops it from being published, and its history.

:::adminShot{shot=review pins="entries diff decision publish"}
1. **Entries:** what the request touches, each with its changes and a **Reviewed** tick.
2. **What changes:** the text before and after, or the pages, as you choose in the bar.
3. **Your decision:** approve, with an optional comment. **Send back…** is beside it.
4. **More:** the other steps, such as previewing the request, working in it, or abandoning it.
:::

1. Read the writer's message, then step through the changes in the bar.
2. Choose **Approve…** or **Send back…** in the bar. Sending back needs a comment that says what must change.
3. Confirm that it's you with your passkey, or your identity provider's multi-factor sign-in, if the admin asks. You come back to the same place.

:::callout{tone=warning title="Any edit after approval drops it"}
Approval is bound to the exact content you reviewed. If someone changes the request while you read it, the admin says so, and you must say that you have looked at the latest changes before you can approve.
:::

You must be able to read every site the request touches. A request with something you can't see says so and names who can approve it. When four-eyes approval is on, nobody who wrote in the request can approve it, also not when they wrote through an agent.

### After an earlier review

When a request comes back to you, the panel says when it was last reviewed and what changed since. Choose **Only what changed** or **Everything**. If you gave the earlier review, it starts with only what changed.

### How changes are shown

Every changed field shows its value before and after, in each language. Formatted text is in one column, with added and removed words marked inside each paragraph or heading. Unchanged paragraphs fold into a line.

| Content | How changes appear |
|---|---|
| Formatting and line breaks | Kept words whose formatting changed are marked and labeled **Formatting changed**. Inserted, deleted, or changed code line breaks show a visible `↵`. |
| Links | Link targets appear after the link text: external addresses in parentheses, and internal links as the target entry's title and address (with its query and anchor, or its ID if it has no address). |
| Tables | Changed tables are compared row by row and word by word in each changed cell. Unchanged rows fold into a line such as "2 unchanged rows", while the header row stays visible. Wide tables scroll inside their own box instead of widening the page. |
| Lists and code blocks | Small changed lists are compared item by item. A changed multi-line code block stays one code block. |

Link titles and addresses are those the request gives them, so pages it creates or moves are named too. A changed image or file shows a small thumbnail with its title, file name, and size. A change of who can read an entry, and of when it is taken off the site, is a change of its own in the list.

### What stops a request

**What stops it** in the panel lists each problem under its entry, with a link to the entry. It stops at the first 100. It is the same check as `dotnet aronia cs validate`. When something stops the request, the main action is **See what stops it**.

A reference to something that won't be on the site is named too. It doesn't stop the request, but the reference won't show.

New pictures without a description are named here too, and in the dialogs to ask for approval and to publish. That is a reminder. It never stops the request.

Reviewers approve in `/admin` after stepping up (passkey with user verification, or the identity provider's multi-factor sign-in). A reviewer must be able to read every site the changeset touches; otherwise approval is refused before anything is recorded. When four-eyes approval is on, an author, including through an agent, is refused before anything is recorded. Approving also requires a person in a live, session-bound first-party session.

:::callout{tone=warning title="Any edit after approval drops it"}
Approval is bound to the exact content hash reviewed. Any edit after approval invalidates it and returns the changeset to **In review**. Setting, changing or cancelling an end time counts as an edit, and when the request is approved the end time dialog says so before you make the change.
:::

Someone may publish an entry while your request also changes it. If both changed the same field, the field has a conflict. Open the entry and choose what to keep. The request can't be published before that.

## Compare on the pages

A review shows the page of the selected entry, so you can see the change where visitors will. The published page is **Live now**, and the other side is **With this request**.

:::adminShot{shot=compare pins="rail diff after next"}
1. **Entries:** each with a **Reviewed** tick, its changes, and the pages that use it.
2. **Text:** the selected entry's changes in reading order, with the current change marked.
3. **Page:** the page with the changes applied and outlined.
4. **Reviewed, next entry:** tick the entry and go to the next unticked one.
:::

Choose the view in the bar:

- **Page**: one page. Press **F** to flip between before and after.
- **Side by side**: both pages, where there is room.
- **Text and page**: the changed text beside the page. Phones don't have this one.
- **Text**: the changes as text.

An entry with only text changes opens on its text, beside the page where there is room. A new page opens on the page alone. Anything else opens side by side. A view you choose stays as you go on. An entry that no page shows has its text.

**Display options**, the button with a screen icon in the bar, sets the width of the pages to **Desktop** or **Phone**. It also turns **Outline changes** and **Scroll together** on and off. In a narrow window, it is in the "…" menu.

Changed parts are outlined, solid after and dashed before. The site can set the colors with `--aronia-compare-after-color` and `--aronia-compare-before-color`. In formatted text, each changed block or table row is outlined by itself. The two pages scroll together by the content they share, so one waits while the other scrolls through new text.

### Change by change

The bar counts all the changes in the request, such as **Change 2 of 5**. Use the arrow buttons, or press **J** for the next and **K** for the previous. The keys do nothing while you type or a dialog is open.

The pages follow the change you are on: both sides are shown in that change's language. If the language isn't on the site yet, such as a request that only adds a translation, it shows as a new page and **Live now** has nothing rather than showing another language's page.

### Pages that use an entry

An entry such as an author can show on several pages. The panel lists them under the entry. Choose one to see the change there.

### Reviewed ticks

Tick **Reviewed** on each entry as you go. The ticks are your own notes and stay in your browser. Nobody else sees them, and they are not an approval. If someone edits an entry after you tick it, that entry's tick clears while the others stay. **Approve…** names the entries you haven't ticked.

### Published requests

**Published lately** in **Today** leads to requests that went live, including those published by `dotnet aronia seed` or `plans.apply`. You can compare them the same way. Both sides are today's site, with the entries as they were **Before this request** and as the **Published version**. Notes above the pages say more:

| Note | What it means |
|---|---|
| **Changed again since** | Someone published the entry again after this request. Both sides still show the request's versions. |
| **Moved** | The request moved or renamed the page. Both sides open at today's address, and the note names the old one. |
| The replaced version isn't in this database | Because of a sync or a restore, for example. Before shows the entry as it is published now. |

Here the ticks read **Checked**. An abandoned request has no pages to compare.

### What a comparison doesn't show

- Members-only content shows on both sides, as in any preview.
- Who may see a page is today's rule on both sides, so a change to an entry's visibility shows in the list of changes and not on the page.
- A reference shown only by its title, such as a byline, isn't outlined.

Outlines and scrolling together need a current version of the site's preview package. A site on an older version is shown one side at a time, with a note to update the site's Aronia packages. A site without a preview address shows the changes as text. Each page opens at its own site's preview address, so a request that touches two sites compares each page where it belongs. See [Live preview](aronia:$preview) for details.

## Publish or schedule

The bar's main action is the next step for the request that you may take:

| The request | Main action |
|---|---|
| Has no entries | **Add an entry…** |
| Waits for approval, and you can approve it | **Approve…**, with **Send back…** beside it |
| Can't be published as it is | **See what stops it** |
| Is open or approved, and you may publish | **Publish…**, with **Schedule…** beside it once the request is approved |
| Is open, and you may not publish | **Ask for approval…** |
| Couldn't be published at its scheduled time | **Unschedule** |

The other steps are in the "…" menu, such as **Schedule…** before the request is approved.

- **Publish…** lists what each entry publishes and publishes exactly that.
- **Schedule…** asks for a date, a time, and a time zone. It says if something would stop the request at that time.
- **Unschedule** takes a scheduled request back, so that it can be edited again.

A request whose scheduled publish failed keeps its changes. Unschedule it, fix what stopped it, and schedule it again.

To take newer edits from the draft into a scheduled request, open the entry and choose [Update what is scheduled…](aronia:$admin-editor#update-what-is-scheduled).

## Change what is in a request

- **Add an entry…** asks how the entry comes in: a copy of the draft, the draft moved there, or what is published.
- **Remove** takes an entry out. Its edits go to the draft, or you choose **Throw them away**. The dialog says what isn't kept, such as a new place in the page tree.
- **Take out of the schedule** removes one entry from a scheduled request and schedules the rest again at the same time. Where approval is needed, the rest must be approved again first.
- **Edit title and description** and **Abandon…** are in the "…" menu. Abandoning throws away the request's edits for good.

You can edit the title if you own the request or may write in one of its sites. A request with only shared entries needs a write grant that isn't limited to a site, unless you own it.

## When an entry is in a request

When you open an entry in the draft, a strip over the bar says if changes to it wait for approval, are approved, or are scheduled. The same goes for taking it down, and for a new end time. It names the request and links to it.

The strip covers every unfinished request. It reads the changes from the `changes` list of `drafts.list`.
