The **assistant** is an agent built into the admin. You ask for a change in your own words, it does the work in a [changeset](aronia:$changesets), and you review and publish the result. It suits editors who don't have an AI assistant of their own connected over [MCP](aronia:$agents).

It is optional. You see an **Assistant** button beside Search when the host has it set up and your role lets you use it. To set it up, see [Add the admin assistant](aronia:$add-assistant).

## Ask for a change

Open the panel with the **Assistant** button, or with **Ask the assistant** in the command palette (`Ctrl K`). Then write what you want:

> Make the summaries of the three newest articles shorter, at most 30 words each.

The assistant knows where you are: the page or entry you have open, its language, the draft you are working in, and today's date. So "translate this page to Norwegian" works without naming the page. Each step it takes shows as a line in the conversation, such as "Updated *Garden talk in April*", with a link to the entry.

Press **Stop** to end an answer early. Changes it has already made stay in the changeset, and the panel lists them. It doesn't remember a turn you stopped, so when you ask again it reads the changeset first.

## Where its changes go

Nothing the assistant does is live until a person publishes it.

- **A changeset per conversation.** The first change creates a changeset you own, named after your request. It shows as a card at the top of the panel, with **Open** for its review page and **Preview** for the site with its changes. Choose **Work in it** to see the changes in the form and the preview as they land.
- **Or one you choose.** Before you send the first message, **Work in** lets you pick an open changeset instead. The assistant then becomes one of its authors: the changeset needs the approvals that agents' work needs, and its first change drops an approval the changeset already had.
- **New conversation** starts over. If the assistant's changeset has unpublished changes, you choose whether to keep it or abandon it.

You publish the changeset from [Changesets](aronia:$changesets), under the same approval rules as any other.

## When it asks you first

Deleting an entry or moving a published page needs your answer. The assistant shows what the change would do, and you choose **Apply** or **Don't**. The question expires after ten minutes; after that, ask again.

## What it can and can't do

| It can | It can't |
|---|---|
| Find, search, and read entries, their history, and where they are used | Publish, schedule, approve, or abandon |
| Create and update entries, and add languages | Write to the shared draft, or to another changeset |
| Move, delete, and restore, after asking where a confirmation is needed | Change who may read an entry |
| Check a changeset for problems, and ask for a review | Upload or look at images |
| | Change people, webhooks, jobs, or the content model |

It never has more rights than you. An entry you can't change, it can't change either, and it tells you why it was refused. If a colleague has the same entry open, your host decides whether the assistant warns about it or is stopped, as for any editor. Your own open form doesn't get in its way.

## Point at something on the page

In the [full-screen preview](aronia:$admin-preview), and beside the preview pane in the editor, **Point** lets you show the assistant what you mean. Click it, then click a heading, an image, or any other part of the page. The choice appears as a chip in the message box, such as "*Heading* on *Spring sale*". Write "make this shorter" and send.

What you have typed on the page is saved first, so the assistant reads the latest text. If it can't be saved, nothing is sent until you have resolved it.

In the full-screen preview, the page follows the assistant to its changeset, so you see the changes appear. It then shows that changeset over what is *published*: drafts in the shared draft that aren't published don't show. **Show the shared drafts** takes you back.

## Privacy and limits

- **The conversation is kept in your browser tab**, not on the server. It is gone when you close the tab or sign out.
- **Your messages and the content it reads go to the AI provider your host uses.** Fields marked as personal data are left out when the assistant reads an entry, unless the host is set up to send them. This is best effort: titles, search results, and comparisons between versions can still contain personal data.
- **A daily budget** may apply. The panel then shows how much you have left; it resets at midnight UTC.
- **One answer at a time.** If the assistant is already answering you in another tab, wait for it or stop it there.
