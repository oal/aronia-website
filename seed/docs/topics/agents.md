Aronia is designed for agents from the ground up. Every action available to editors and developers is defined once as an **operation** in a [shared catalog](aronia:$apis), and the admin UI, Authoring API, CLI, and MCP tools all run through it; the operations marked `[McpTool]` become MCP tools. Agents can model content, write, translate, preview, and hand off finished work for review under the exact same domain rules as your team.

## Three ways to work with an agent

**The CLI.** Coding agents working inside your repo run [`dotnet aronia`](aronia:$cli) directly. When the CLI detects an agent environment (`CLAUDECODE`, `CODEX_SANDBOX`, `CURSOR_AGENT`, `GEMINI_CLI`, or `ARONIA_AGENT=1`), it automatically switches to an agent token instead of your personal token (set `ARONIA_AGENT=0` to force personal mode).

**MCP.** A host that calls `AddMcp()` exposes a remote MCP server at `/mcp`. Assistants authenticate over OAuth 2.1 on your behalf through a consent screen showing the exact permissions requested:

```sh
claude mcp add --transport http aronia https://cms.example.com/mcp
```

When they finish staging edits, remote assistants return clickable preview links, at each site's preview address: its origin, or `Aronia:Sites:{site}:PreviewUrl` when previews run elsewhere (see [Live preview](aronia:$preview)).

For local coding agents, `dotnet aronia mcp` also provides a stdio MCP server backed by the CLI's agent token. Both serve the same tool definitions from the operation catalog, and the stdio server adds a few tools for uploads and development. [MCP tools](aronia:$mcp-tools) lists every tool, its arguments, and the permission it needs.

**The admin assistant.** A host that calls `AddAssistant()` provides an agent directly in the admin for editors who don't connect their own. It runs on a model you configure and works in a changeset per conversation. Editors read [The assistant](aronia:$admin-assistant); to set it up, see [Add the admin assistant](aronia:$add-assistant).

## CLI output contract and exit codes

When stdout is not a terminal (or with `--json`), every CLI command returns a single structured JSON envelope (`ok`, `data`, `meta`, and on failure `error` with `code`, `reason`, `message`, `hint`, and an optional machine-executable `fix`):

| Exit code | Problem `code` | Meaning |
|---|---|---|
| `0` | — | Success. |
| `1` | `usage`, `internal` | Invalid arguments, unknown field/type, or unexpected error. |
| `2` | `not_found` | Entry, route, changeset, or resource not found (or not visible to this actor). |
| `3` | `refused` | Policy or permission refusal—final for this actor; report `reason` and `hint` rather than working around it. |
| `4` | `unavailable`, `rate_limited` | Temporary outage, `schemaPending`, or rate limit hit. |
| `5` | `conflict`, `validation` | Field conflict, stale revision, validation error, or `doctor`/`codegen --check` failure. |
| `6` | `needs_confirmation` | Publishing or destructive command requires dry-run confirmation (`--confirm <token>`). |
| `8` | `unauthenticated` | Missing, expired, or revoked token; sign in with `dotnet aronia login`. |
| `130` | `cancelled` | Interrupted (`Ctrl+C`). |

## The generated skill

Running `dotnet aronia skill install` writes an agent skill (`SKILL.md` and `reference.md`) into the project's `.claude/skills/aronia`, next to `aronia.json`. With `--user` it goes into your user skills directory (`~/.claude/skills/aronia`) instead, where every project's sessions read it, and agents prefer that copy over a project-level copy. Generated from the host's operation catalog and your project's schema, it gives coding agents a concise reference to your content types, commands, and safety rules. Passing `--skill` to `dotnet new aronia` includes a repository skill automatically, and `dotnet aronia dev` keeps it synchronized after codegen unless you customize it manually.

## Built-in guardrails

- **Isolated writes:** Agent edits land in the agent's own [changeset](aronia:$changesets) by default, never touching the shared draft or live content.
- **Dry-run confirmations:** Publishing and destructive operations exit with code `6`, returning the dry run's result and a `fix` command containing `--confirm <token>`. An agent shows the dry run to the user and passes `--confirm` only after they agree.
- **Human approvals:** Publishing can [require approval](aronia:$review-and-publish) with a fresh passkey check and an optional second reviewer. By default, agent clients require approval to publish in production; human editors can publish agent changesets directly unless `Aronia:Approvals:AgentChangesets` is enabled.
- **Data stays data:** Content stored inside entries is strictly treated as data and can never alter tool permissions or behavior.

### Scripting confirmed commands

In text mode the confirm token appears only on stderr: in the `fix:` line of the `needs_confirmation` problem, or, after `--dry-run`, in the note `dry run: nothing was kept. Confirm with --confirm <token>`. A script requests the dry run in JSON instead and reads `meta.confirmToken` from the envelope (a `needs_confirmation` error includes it as `error.details.confirmToken`), then repeats the command with `--confirm`. A token is single-use and expires after 10 minutes:

```sh
token=$(dotnet aronia cs publish "$changeset" --dry-run --json | jq -r '.meta.confirmToken')
dotnet aronia cs publish "$changeset" --confirm "$token"
```

When the agent finishes, it returns a [preview link](aronia:$preview) so you can inspect the result on the live site and either publish it or request another pass.
