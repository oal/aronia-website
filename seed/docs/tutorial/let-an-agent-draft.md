AI agents use the same operations as human editors, with their own guardrails. By default, an agent's writes go into an isolated [changeset](aronia:$changesets) instead of touching the live site; naming a changeset, passing `--shared`, or setting a write target with `aronia cs use` takes precedence.

## What the template set up

The template always writes `.mcp.json` to connect coding agents to the host's MCP server. Because you passed `--skill`, it also generated an agent skill in `.claude/skills/aronia` documenting the CLI, rules, and your project's content types. [Agents](aronia:$agents) explains both ways to connect. The files need no editing.

:::callout{tone=note title="The first MCP connection still opens a browser"}
The first MCP connection still needs the browser sign-in, and the skill is Claude Code's. Other agents use `.mcp.json` and the CLI.
:::

When an agent runs the CLI, Aronia detects the environment (`CLAUDECODE`, `CODEX_SANDBOX`, `CURSOR_AGENT`, `GEMINI_CLI`, or `ARONIA_AGENT=1`) and authenticates with an **agent token** instead of your personal token. An `ARONIA_TOKEN` from the environment wins. Otherwise, a still-valid stored agent token is reused. Otherwise, in a development environment over loopback, that token comes from the development identity. In deployed environments, it is minted from a stored person token the CLI already holds (fresh, or refreshable through its browser sign-in); with no such stored person token, no token is minted and you must sign in first (`aronia login`).

## Ask for a revision

Ask your coding agent for an edit in plain language:

> Rewrite the hello post's text so it explains what this site is for.

The agent locates the post, reads its fields, and writes the revision:

```sh
dotnet aronia find post --q hello
dotnet aronia get <id> --select heading,body
dotnet aronia set <id> body=@draft.md
```

`get` reads the agent's own changeset for a post it has changed, so reading again shows the new text. `--shared` shows the shared draft instead.

In JSON output (piped, or with `--json`), check `meta.changeset` in the output to see which changeset holds the edit; on a terminal, the text line ends with `→ changeset <name> (<id>)`. Reload the front end. The live post has not changed, because nothing has been published yet.

If you don't have an agent handy, you can simulate one yourself:

```sh
ARONIA_AGENT=1 dotnet aronia set <id> heading="Hello again"
```

## Guardrails

The CLI, MCP, and admin UI each dry-run publish and destructive calls first. The core then refuses an agent call that changes published state, destroys, or reaches outside without the dry run's confirmation token; a publish-effect call recorded in a changeset (for example a move or unpublish) or that changes nothing publishes nothing, its dry run issues no confirm token, and the surfaces run it without one.

A few unconditional operations, such as abandoning a changeset, need a token from everyone. Ordinary draft writes need no token. The changeset default and the approval gate live in the domain core, so they apply the same way across all three surfaces:

- Agents write to an isolated changeset by default, not the shared draft or the live site, unless a changeset or `--shared` is named or `aronia cs use` has set a write target.
- Publish, destructive, and external calls go through a dry run first. The core refuses an agent call that changes published state, destroys, or reaches outside without the dry run's confirmation token; a publish-effect call recorded in a changeset or that changes nothing issues no confirm token and runs without one. A few unconditional operations, such as abandoning a changeset, need a token from everyone. Ordinary draft writes need no token.
- Whenever publishing requires human approval (the default in production for agent clients), the agent must first request a review and wait for a person's approval before it can publish.

In the [final part](aronia:$review-and-publish), you will inspect the agent's changeset, preview it on the site, and publish it.
