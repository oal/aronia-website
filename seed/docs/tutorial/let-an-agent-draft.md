Aronia treats a coding agent as a user with rules of its own. An agent works through the same operations you do, and its writes go into a changeset of its own instead of the live site.

## What the template set up

With `--skill`, the project has an agent skill in `.claude/skills/aronia`, which explains the CLI, the rules and your content types. `.mcp.json` points coding agents at the host's MCP server. You don't need anything else.

When an agent runs the CLI, the CLI notices (from `CLAUDECODE`, `CODEX_SANDBOX`, `CURSOR_AGENT`, `GEMINI_CLI` or `ARONIA_AGENT=1`) and uses an **agent token** instead of yours. In development that token comes from the local identity. Everywhere else it is minted from your own sign-in.

## Ask for a change

Ask your agent for an edit, in plain words:

> Rewrite the hello post's text so it explains what this site is for.

The agent finds the post, reads it, and writes the change:

```sh
dotnet aronia find post --q hello
dotnet aronia get <id> --select heading,body
dotnet aronia set <id> body=@draft.md
```

The result's `meta.changeset` names the changeset the write went to. Open the front end: the post hasn't changed, because nothing was published.

You can try the same thing without an agent by acting as one:

```sh
ARONIA_AGENT=1 dotnet aronia set <id> heading="Hello again"
```

## What an agent can't do

The rules live in the domain core, not in the tool, so they hold the same way in the CLI, MCP and the admin:

- An agent writes to its own changeset by default, never to the shared draft or the live site.
- Anything destructive needs a dry run first, and the dry run's confirm token.
- Where publishing needs a person's approval (by default, in production, when an agent client publishes), the agent can only ask for a review.

In the last part you review what the agent did and publish it.
