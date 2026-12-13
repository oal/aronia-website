Aronia is built for agents from the start. Every action an editor or developer can take is one **operation** in one catalog, and the admin, the Authoring API, the CLI and the MCP tools are all generated from it. An agent can model content, write it, preview it and hand it to you for publishing, inside rules the domain core enforces.

## Two ways in

**The CLI.** A coding agent in your project runs `aronia` like you do. When the CLI sees it is run by an agent (`CLAUDECODE`, `CODEX_SANDBOX`, `CURSOR_AGENT`, `GEMINI_CLI` or `ARONIA_AGENT=1`), it uses an agent token instead of yours. Every command prints one JSON envelope (`ok`, `data`, `meta`) and uses exit codes an agent can branch on. A refusal carries a `reason`, a `hint` and often a `fix` to run.

**MCP.** The host serves a remote MCP server at `/mcp`. An assistant signs in over OAuth as you, with a consent page that shows what it asks for:

```sh
claude mcp add --transport http aronia https://cms.example.com/mcp
```

For a coding agent there is also a stdio server, `aronia mcp`, which signs in with the CLI's agent token. Both read the same tool definitions from the operation catalog.

## The skill

`aronia skill install` writes an agent skill into `.claude/skills/aronia`, generated from the host's catalog and your project's schema: the rules, the commands and your content types. The template adds it with `--skill`, and `aronia dev` rewrites it after codegen unless you have edited it.

## The rules agents work under

- Writes go into the agent's own changeset by default.
- Anything destructive needs a dry run first, and the dry run's confirm token.
- Publishing can require a person's approval, with a fresh passkey check and, if you want, a second person. By default, an agent client needs one to publish in production; a person can publish what an agent wrote unless `Aronia:Approvals:AgentChangesets` is set.
- Content is data, not instructions: text inside entries never changes what the tools do.

When the agent is done, it gives you a preview link. You look, and you publish, or ask it to try again.
