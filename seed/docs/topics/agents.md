Aronia is designed for agents from the ground up. Every action available to editors and developers is defined once as an **operation** in a [shared catalog](aronia:$apis), and the admin UI, Authoring API, CLI, and MCP tools are all generated from it. Agents can model content, write, translate, preview, and hand off finished work for review under the exact same domain rules as your team.

## Two ways to connect

**The CLI.** Coding agents working inside your repo run [`aronia`](aronia:$cli) directly. When the CLI detects an agent environment (`CLAUDECODE`, `CODEX_SANDBOX`, `CURSOR_AGENT`, `GEMINI_CLI`, or `ARONIA_AGENT=1`), it automatically switches to an agent token instead of your personal token. Every command returns a structured JSON envelope (`ok`, `data`, `meta`) with predictable exit codes. When an action is refused, the response includes a machine-readable `reason`, a human-readable `hint`, and often an exact `fix` command.

**MCP.** Every Aronia host exposes a remote MCP server at `/mcp`. Assistants authenticate over OAuth on your behalf through a consent screen showing the exact permissions requested:

```sh
claude mcp add --transport http aronia https://cms.example.com/mcp
```

For local coding agents, `dotnet aronia mcp` also provides a stdio MCP server backed by the CLI's agent token. Both transports serve identical tool definitions generated directly from the operation catalog.

## The generated skill

Running `dotnet aronia skill install` writes an agent skill (`SKILL.md` and `reference.md`) into your user skills directory (`~/.claude/skills/aronia`), or into the repository's `.claude/skills/aronia` when you pass `--repo`. Generated from the host's operation catalog and your project's schema, it gives coding agents a concise reference to your content types, commands, and safety rules. Passing `--skill` to `dotnet new aronia` includes a repository skill automatically, and `dotnet aronia dev` keeps it synchronized after codegen unless you customize it manually.

## Built-in guardrails

- **Isolated writes:** Agent edits land in the agent's own [changeset](aronia:$changesets) by default.
- **Dry-run confirmations:** Destructive operations require a [dry run](aronia:$apis) first and must pass back its confirmation token.
- **Human approvals:** Publishing can [require approval](aronia:$review-and-publish) with a fresh passkey check and an optional second reviewer. By default, agent clients require approval to publish in production; human editors can publish agent changesets directly unless `Aronia:Approvals:AgentChangesets` is enabled.
- **Data stays data:** Content stored inside entries is strictly treated as data and can never alter tool permissions or behavior.

When the agent finishes, it returns a [preview link](aronia:$front-ends) so you can inspect the result on the live site and either publish it or request another pass.
