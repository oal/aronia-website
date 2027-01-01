The **assistant** is an agent built into the admin. You ask for a change in plain language, it does the work in a request, and you review and publish the result. (The CLI and MCP call a request a [changeset](aronia:$changesets).) It suits editors who don't have their own AI assistant connected over [MCP](aronia:$agents).

It is optional. You see an **Assistant** tab in the panel when the host has it configured and your role allows it. It also stays hidden while the database was restored from another environment on a non-production host, until the database is adopted. On a production host, a restored database still calls the provider. To set it up, see [Add the admin assistant](aronia:$add-assistant).

## Ask for a change

Choose the **Assistant** tab, or type your question in the search box (`Ctrl+K`, or `⌘K` on a Mac) and choose **Ask assistant**. Then write what you want:

> Make the summaries of the three newest articles shorter, at most 30 words each.

The assistant knows where you are: the page or entry you have open, its language, where your edits go, and today's date. For example, "translate this page to Norwegian" works without naming the page. Each step it takes appears as a line in the conversation, such as "Updated *Garden talk in April*", with a link to the entry. A link in an answer that leads outside the admin shows its host beside it.

Press **Stop** to stop a response early. Changes it has already made stay in the request, and the panel lists them. It doesn't remember a turn you stopped. Before you ask again, check in the request what it changed.

You can go on working while it answers. A mark on the tab says when it has answered, asks something, or didn't finish.

Here is the assistant after a turn, shown with sample content:

:::adminShot{shot=assistant pins="panel changeset log box"}
1. **Panel:** the conversation, with its request at the top.
2. **Request:** made on the first write, with **Open** to review it.
3. **Log:** each step as a line (for example, "Updated *Spring opening hours* (en)") with a link to the entry.
4. **Message box:** type your request. Anything selected with **Point** appears here as a chip.
:::

## Where its changes go

Nothing the assistant does is live until a person publishes it.

By default, the assistant makes a new request for each conversation on its first write, owned by you and named after what you asked for. A card at the top of the panel shows **Open** for its review. **Preview** for the site with its changes appears when you may create preview tokens and the request's sites have a preview address here. After its first write, the assistant offers **Switch to request**. Choose it to see the changes on the page and in the form as they land. The admin never switches by itself.

Before you send the first message, **Work in** lets you pick an open request instead. The assistant then becomes one of its authors: the request requires the approvals configured for agent work.

:::callout{tone=warning title="The assistant's first edit clears an existing approval"}
Its first edit invalidates any existing approval.
:::

**New conversation** starts over. If the request was made in this conversation and still has entries, you choose whether to keep it or abandon it. An empty or finished request, and one you chose to work in, are left as they are. You [review and publish](aronia:$admin-review) the request under the same approval rules as any other.

## When it asks you first

Deleting an entry, or a move that widens who can read a page, requires confirmation. The assistant shows what the change will do, and you choose **Apply** or **Decline**.

:::callout{tone=note title="Expired confirmations change nothing"}
The confirmation prompt expires after 10 minutes. An **Apply** after it expires changes nothing, so ask again.
:::

If it expires, answer **Decline** first.

## What it can and can't do

| It can | It can't |
|---|---|
| Find, search, and read entries, their history, and where they are used | Publish, schedule, approve, or abandon |
| Read the page tree, compare versions of an entry, and read a request | Write to the draft, or to another request |
| Create and update entries, and add languages | Change who can read an entry directly (a confirmed move into a more public section can widen access) |
| Move, delete, and restore an earlier version. Deleting and moving into a more public section prompt for confirmation first | Upload or view images |
| Check a request for problems, and ask for approval | Change people, webhooks, jobs, or the content model |
| Read entry and site statistics, what people search for, and suggested improvements | |
| List redirects and check where an address leads | |

It never has more permissions than you. If you can't edit an entry, neither can the assistant, and it explains why the action was refused. If a colleague has the same entry open, your host configuration determines whether the assistant warns about it or is blocked, just like any other editor. Your own open form does not block it. A successful write shows the assistant as present on the entry for a minute, with your name, `aronia-assistant`, and the request's changeset.

## Point at something on the page

While a page is on [the stage](aronia:$admin-preview), **Point** lets you show the assistant what you mean. Click it, then click a part backed by a field, such as a heading or an image field. Point is unavailable where the page can't be pointed at. The choice appears as a chip in the message box, such as "*Heading* on *Spring sale*". Write "make this shorter" and send.

What you have typed on the page is saved first, so the assistant reads the latest text. If it can't be saved, nothing is sent until you resolve the issue.

## Privacy and limits

- The conversation is stored in your browser tab, not on the server. It is gone when you close the tab or sign out. Signing out also sends the admin's other tabs in the same browser to the sign-in page, and text not saved there yet is lost.
- Your messages and the content the assistant reads are sent to your host's AI provider. Fields marked as personal data are excluded when the assistant reads an entry, unless the host is configured to send them. Search excerpts leave them out too, under the same setting.
- A daily budget may apply. When one is set, the panel shows how much you have left and resets at midnight UTC.
- Only one response can run at a time. If the assistant is already responding in another tab, wait for it to finish or stop it there.

:::callout{tone=warning title="The personal-data exclusion is best effort"}
Titles and slugs can still contain personal data.
:::
