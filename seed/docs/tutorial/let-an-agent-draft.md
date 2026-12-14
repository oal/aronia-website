Aronia treats AI agents as first-class users with their own guardrails. Agents use the exact same operations you do, but their writes go into an isolated [changeset](aronia:$changesets) instead of touching the live site.

## What the template set up

The template wrote `.mcp.json` to connect coding agents to the host's MCP server; it always does. Because you passed `--skill`, it also generated an agent skill in `.claude/skills/aronia` documenting the CLI, rules, and your project's content types. [Agents](aronia:$agents) explains both ways to connect. No extra configuration is needed.

When an agent invokes the CLI, Aronia detects the environment (`CLAUDECODE`, `CODEX_SANDBOX`, `CURSOR_AGENT`, `GEMINI_CLI`, or `ARONIA_AGENT=1`) and authenticates with an **agent token** rather than your personal token. Locally, that token comes from the development identity; in deployed environments, it is minted from your own sign-in.

## Ask for a revision

Ask your coding agent for an edit in plain language:

> Rewrite the hello post's text so it explains what this site is for.

The agent locates the post, reads its fields, and writes the revision:

```sh
dotnet aronia find post --q hello
dotnet aronia get <id> --select heading,body
dotnet aronia set <id> body=@draft.md
```

Check `meta.changeset` in the output to see which changeset captured the edit. Reload the front end: the live post is untouched, because nothing has been published yet.

If you don't have an agent handy, you can simulate one yourself:

```sh
ARONIA_AGENT=1 dotnet aronia set <id> heading="Hello again"
```

## Guardrails enforced in the core

These rules live in the domain core rather than the client, so they apply identically across the CLI, MCP, and the admin UI:

- Agents write to an isolated changeset by default, never to the shared draft or the live site.
- Destructive operations require a dry run first and must pass back the dry run's confirmation token.
- Whenever publishing requires human approval (the default in production for agent clients), the agent can only request a review.

In the [final part](aronia:$review-and-publish), you will inspect the agent's changeset, preview it on the site, and publish it.
