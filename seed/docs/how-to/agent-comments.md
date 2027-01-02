Comments let a person point at what should change, and let an agent do the work. This guide hands comments to the built-in assistant, to an external agent over MCP, or to your own automation from a webhook. For the buttons and thread, see [Comments on content](aronia:$admin-comments). For every operation, limit, and event, see [Authoring API](aronia:$authoring-api#comments), [MCP tools](aronia:$mcp-tools#comment-tools), and [Events and webhook payloads](aronia:$events#comments).

## What you need

- Comments on content you can read, and the right to write content. Reading comments takes `content.read`. Writing them and passing them on takes `content.write` and `content.read` ([Permissions and scopes](aronia:$permissions#comments)).
- For the assistant path, a host with `AddAssistant()` and a user who holds `assistant.use` ([Add the admin assistant](aronia:$add-assistant)).
- For the MCP path, an MCP client connected to the host ([Connect an MCP client](aronia:$connect-an-mcp-client)).
- For the webhook path, an endpoint the host can reach and a token with `content:read` for the receiver, plus a user who holds `webhooks.manage` to register the webhook ([Receive a webhook](aronia:$receive-webhooks)).

## Choose the comments

1. Open **Comments** in the panel. Choose **Whole site** (or **All sites**) or **This page**.
2. Tick the comments the agent should fix. Every open comment starts ticked, except one already marked fixed in a request and one whose last reply is from an agent without a fix. The ones with an agent's last reply show **… needs you**.
3. If a ticked comment is on an entry that exists only in a request, the prompt that follows includes that request's ID, so the agent can pass it to `list_comments`.

## Ask the assistant to fix them

1. Click **Ask the assistant to fix 3** at the foot of the list. This button appears when the host has the assistant and you may use it.
2. The admin sends a prompt with the site and the comments' IDs as a message in the assistant's conversation, and opens the **Assistant** tab. The prompt does not contain the comments' text. The assistant reads each comment with `list_comments`, makes the edits with the normal entry tools in its conversation's request, and marks each fixed with `mark_comment_fixed` in that request, with an optional reply.
3. The assistant's limits, daily budget, and one request per conversation apply ([The assistant](aronia:$admin-assistant)). It cannot resolve or reopen a comment. If it cannot make a fix, it replies with the reason and leaves the comment open.
4. From a single thread, **Ask for a fix** does the same for that comment. While an assistant turn runs, the button says **The assistant is working…**. When the assistant waits for your confirmation, it says **The assistant is waiting for you**.

## Give them to an external agent over MCP

Aronia never starts an external agent. The agent connects to Aronia, and the admin gives you a prompt to paste into it.

1. Connect your MCP client to the host ([Connect an MCP client](aronia:$connect-an-mcp-client)).
2. In the **Comments** tab, tick the comments and click **Copy 3 for an agent**. From a thread, click **Copy for an agent**.
3. Paste the prompt into the agent. It names the site and the comment IDs, and never their text. A prompt for two comments reads:

   ```text
   Fix these 2 comments on the site main: 0195f3c0-2b3c-7d4e-8f5a-6b7c8d9e0f12, 0195f3c0-2b3c-7d4e-8f5a-6b7c8d9e0f13. Read them with list_comments, make the changes, then call mark_comment_fixed for each with your changeset. If you can't make one, say why with reply_to_comment.
   ```

   When a comment is on content that exists only in a changeset, the prompt adds a line naming that changeset for `list_comments`.
4. The agent calls `list_comments` with the `ids` it was given, and with `changeset` when the prompt names one. It reads the comment text and anchor with its own rights, makes the edits with the entry tools into its changeset, then calls `mark_comment_fixed` with that changeset for each fix. If it cannot make a change, it calls `reply_to_comment` with the reason and leaves the comment open.
5. The agent cannot resolve or reopen a comment. `comments.resolve` and `comments.reopen` are refused to agents with `refused`/`agentNotAllowed`. A comment is a colleague's request about the entry and grants nothing beyond the agent's own grant ([MCP tools](aronia:$mcp-tools#comment-tools)).

## Start your own automation from a webhook

Use this when your own service should pick up new comments and start an agent, a job, or a task. Comment events carry no text or quote. The receiver reads the comment with `comments.list` as somebody who may read it.

1. Create an event webhook on `comment.created`, or on `comment.*` for every comment event, as in [Receive a webhook](aronia:$receive-webhooks):

   ```sh
   dotnet aronia webhooks create comment-agent \
     --url https://hooks.example.com/aronia/comments \
     --event comment.created
   ```

2. The delivery is a Standard Webhooks message with `type`, `timestamp`, and `data`. Read `data.payload`. It names the comment, its entry's type, site, locale, and path, and nothing of the comment's words:

   ```json
   {
     "comment": "0195f3c0-2b3c-7d4e-8f5a-6b7c8d9e0f12",
     "type": "article",
     "site": "main",
     "locale": "en",
     "path": "sections[k:7Hq2].headline",
     "reply": null,
     "changeset": null
   }
   ```

   The payload's `changeset` names the changeset a fix was marked in, or whose publish resolved a comment. An entry that exists only in a changeset is named by the event's `data.changesetId`.

3. Read the comment with `comments.list` and the `ids` filter, using a token that may read the entry:

   ```http
   POST /api/authoring/v1/comments/list
   Authorization: Bearer aru_…
   Content-Type: application/json

   { "ids": ["0195f3c0-2b3c-7d4e-8f5a-6b7c8d9e0f12"] }
   ```

   The item holds `body`, `anchor`, `entry`, `replies`, `textChanged`, and the rest of the comment ([Authoring API](aronia:$authoring-api#comments)). If the event's `data.changesetId` is set, the entry exists only in that changeset; pass it as `changeset` to `comments.list`. Use `"state": "all"` when your automation also handles resolved comments.

4. Start your agent or job with the comment ID and what the receiver read. The agent uses `reply_to_comment` to ask a question or explain what it cannot do, and `mark_comment_fixed` with its changeset when it makes the change.

A `comments.list` filtered by `ids` leaves out a comment on an entry the receiver cannot read, so the list is empty. An operation that names that comment directly returns `not_found`/`comment`.

## Check that it worked

1. Open the comment's thread. A reply appears under the comment. A comment the agent fixed shows **Fixed in …** with a link to the request, and says **Resolves when the request is published.**
2. Open the request and review the change ([Requests and review](aronia:$admin-review)). Nothing the agent wrote is live until someone publishes it.
3. Publish the request. Publishing resolves every comment marked fixed in it in the same transaction. Abandoning the request makes them open again without the fixed mark.
4. A comment that stays open with **… needs you** was answered by an agent without a fix. Read the reply and answer it, or resolve the comment yourself.
