For the admin layout and terms, see [Finding your way around](aronia:$admin#finding-your-way-around) and [Words in the admin](aronia:$admin#words-in-the-admin).

A comment is a note about an entry, a field, or words in a field that asks for a change. Comments stay beside the content. They make no draft, take no field claim or edit lease, and never appear on the live site.

## Comment on what you read

Open a page on the stage and switch to **Browse**. Comments are only made while you browse.

- Select words on the page. A **Comment** button appears beside the selection. When the words come from a field the page maps, the comment keeps the field's path, the quoted words, and a little text on each side. When they do not, the comment is about the whole entry.
- Point at a picture and click **Comment**. On a phone, tap the picture instead. The comment is about the picture's field.
- Double-click a word to get **Edit this**. **Comment** sits beside it. For words you cannot edit, **Comment** appears on its own.
- Press `Ctrl+Alt+M` (`⌘⌥M` on macOS) to comment on the selection, or on the whole page when nothing is selected. On Windows, `AltGr+M` writes a character and does not start a comment.

The composer is titled **New comment** and asks **What should change?**. It shows the quoted words, or **The whole page**, **The whole entry**, or **No text selected**. Press `Ctrl+Enter` (`⌘Enter` on macOS) or click **Comment** to send it. **Cancel** clears it and closes the composer. What you type is kept with those words or that thread when you close the composer or sign in again, until you send or cancel it.

Words with a comment are tinted, with a marker beside them. The marker holds the writer's initials, or **Fixed** when the comment waits for a request, and a count when there are replies. Its label says **Comment from** and the writer's name. Click the marked words or the marker to open the thread.

A comment on a picture or field opens at that place on the page. **Previous comment** and **Next comment** in the thread move through the comments on the page. Away from an entry, or on a page that cannot show comments yet, the thread opens from the list and shows the words it is about.

## Comment on the whole page or entry

With nothing selected, press `Ctrl+Alt+M` (`⌘⌥M` on macOS), or click **Comment on this page** in the Comments tab. On an entry with a page, the composer reads **The whole page**. On an entry without a page, such as an author, it reads **The whole entry**.

## The thread

The thread opens over the page under the words it is about, or at the top of the stage when the page cannot show them. On a phone it is a sheet over the bar. Its title gives its place, such as **3 of 12 on this page** or **3 of 12 on the site**, with **Previous comment**, **Next comment**, and close.

- Replies are one level deep. Each message shows who wrote it and when. An agent's message has the spark icon and its client name. The box at the bottom is **Reply**. `Ctrl+Enter` (`⌘Enter` on macOS) sends it.
- **Resolve** marks the comment as done. **Reopen** opens it again, or takes away the fixed mark of an open comment. Only a person can resolve or reopen. Agents reply, or mark a comment fixed in a changeset they may write to.
- **Delete comment** and **Delete reply** ask for confirmation first. You may delete what you wrote, and whoever holds `users.manage` may delete any comment or reply. Deleting a comment deletes its replies. An agent may delete only what it wrote through its own client.
- If somebody resolves or deletes a comment while you are reading or answering it, the thread stays open and says what happened. Your half-written reply is kept. You can still send it to a resolved comment. For a deleted comment, the comment's text is gone, and your unsent reply can still be copied.
- If a reply fails to send after you closed the thread, a message says **Not sent. Your text is kept where you wrote it.**

## What the labels mean

| Label | Meaning |
|---|---|
| **Fixed in …** | The comment is marked fixed in that request. Click the label to open the request. If you cannot see the request, the label says **Fixed in a request you can't see**. |
| **The text has changed since:** | The quoted words are no longer in the field, and the old quote is shown. The comment stays on its field. |
| **… needs you** | The last reply is from an agent and no fix is marked. Read the reply and answer it, or resolve the comment. Such a comment starts unticked in the list. |
| **Resolved by …** | The comment is resolved, and this person resolved it. A publish that resolved it names whoever published. |

Publishing the request, by hand, by a plan, or when it is due, resolves the comments marked fixed in it. A publish that fails resolves none. Abandoning the request removes the mark, and the comment stays open. Marking a comment fixed in another request replaces the first mark.

When a comment has no quote and what it was about is gone, the thread says **The text this was about is gone.** When the admin cannot tell whether the text changed, it shows the quote without a warning.

When a fix is made in the shared draft, there is no request to wait for. A person resolves the comment.

## The Comments tab

The **Comments** tab in the panel lists the open comments of the chosen site, or of this page. The number on the tab counts every open comment of the site, including those fixed in a request. It appears when you may read comments.

- Switch between **Whole site** (**All sites** under All sites) and **This page** when an entry is on the stage. Comments are grouped by entry title. **Show more comments** reads the next part of the site's list.
- Click a comment to open its entry in **Browse** with its thread. **Previous comment** and **Next comment** walk the list while the thread is open, and resolving goes on to the next comment.
- Each row has a tick. Ticked comments go to an agent. Every open comment starts ticked, except one already marked fixed in a request and one whose last reply is from an agent without a fix. The last shows **… needs you** and can still be ticked. A comment marked fixed has a disabled tick.
- At the foot of the list, **Ask the assistant to fix 3** appears when your site has [the assistant](aronia:$admin-assistant) and you may use it. **Copy 3 for an agent** appears beside it, or alone when there is no assistant. With nothing ticked, the button reads **Choose comments to fix** and is disabled. The note below says **The fixes go in a request you review before anything is published.**
- From one thread, **Ask for a fix** asks the assistant about that comment, or **Copy for an agent** copies the same prompt for that one comment.
- **Show comments on the page** turns the marks on and off. The choice is remembered in this browser.
- If the browser blocks copying, the prompt appears in a box labeled **Copy this to the agent** so you can copy it by hand.

The comment button in the bar shows how many comments on the page are open and not already fixed in a request, and opens or closes the tab. On a phone it is in the bar's "…" menu.

## Who can see and do what

- Whoever may read an entry here reads its comments. There are no private comments.
- Writing a comment or reply takes `content.write` and the right to read the entry. A grant's limits on writing do not narrow this. You may comment on a page you may not change. A comment gives no right over the entry.
- Resolving and reopening are for people only.
- Marking a comment fixed requires the right to write into the named request.
- Deleting a comment or reply requires being its writer, or holding `users.manage`.

[Permissions and scopes](aronia:$permissions#comments) has the complete permission rules. The [Authoring API](aronia:$authoring-api#comments) lists the operations and limits.

## Send comments to an agent

Tick the comments to fix, then use **Ask the assistant to fix 3** or **Copy 3 for an agent**. The assistant writes the fix into its conversation's request. An external agent reads the comments with `list_comments`, makes the change in its own request, and marks each comment fixed with `mark_comment_fixed`. Publishing the request resolves the comments fixed in it.

[Let an agent work through comments](aronia:$agent-comments) gives the steps for the assistant, an external MCP agent, and your own automation.
