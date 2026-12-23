Every action available to editors and developers is defined once as an **operation** in a [shared catalog](aronia:$apis). The admin UI, Authoring API, CLI, and MCP tools all run through it, and the operations marked `[McpTool]` become MCP tools. Agents can model content, write, translate, preview, and hand off finished work for review under the same domain rules as your team.

## Three ways to work with an agent

### The CLI

Coding agents working inside your repo run [`dotnet aronia`](aronia:$cli) directly. When the CLI detects an agent environment (`CLAUDECODE`, `CODEX_SANDBOX`, `CURSOR_AGENT`, `GEMINI_CLI`, or `ARONIA_AGENT=1`), it automatically switches to an agent token instead of your personal token. Set `ARONIA_AGENT=0` to force personal mode.

### MCP

A host that calls `AddMcp()` exposes a remote MCP server at `/mcp`. Assistants authenticate over OAuth 2.1 on your behalf through a consent screen showing the exact permissions requested:

```sh
claude mcp add --transport http aronia https://cms.example.com/mcp
```

When remote assistants finish staging edits, they return clickable preview links using each site's preview address. That address is the site's origin, or `Aronia:Sites:{site}:PreviewUrl` when previews run elsewhere (see [Live preview](aronia:$preview)).

For local coding agents, `dotnet aronia mcp` also provides a stdio MCP server backed by the CLI's agent token. Both serve the same tool definitions from the operation catalog, and the stdio server adds a few tools for uploads and development. [MCP tools](aronia:$mcp-tools) lists every tool, its arguments, and the permission it needs.

### The admin assistant

A host that calls `AddAssistant()` provides an agent directly in the admin for editors who don't connect their own. It runs on a model you configure and works in a changeset per conversation. Editors can read [The assistant](aronia:$admin-assistant); to set it up, see [Add the admin assistant](aronia:$add-assistant).

## CLI output contract and exit codes

When stdout is not a terminal, or when you pass `--json`, every CLI command returns a single JSON object with `ok`, `data`, and `meta`. On failure, it also includes `error` with `code`, `reason`, `message`, `hint`, and an optional machine-executable `fix`:

| Exit code | Problem `code` | Meaning |
|---|---|---|
| `0` | — | Success. |
| `1` | `usage`, `internal` | Invalid arguments, unknown field/type, or unexpected error. |
| `2` | `not_found` | Entry, route, changeset, or resource not found (or not visible to this actor). |
| `3` | `refused` | Policy or permission refusal. This is final for the actor. Report `reason` and `hint` instead of retrying or working around it. |
| `4` | `unavailable`, `rate_limited` | Temporary outage, `schemaPending`, or rate limit hit. |
| `5` | `conflict`, `validation` | Field conflict, stale revision, validation error, or `doctor`/`codegen --check` failure. |
| `6` | `needs_confirmation` | Publishing or destructive command requires dry-run confirmation (`--confirm <token>`). |
| `8` | `unauthenticated` | Missing, expired, or revoked token; sign in with `dotnet aronia login`. |
| `130` | `cancelled` | Interrupted (`Ctrl+C`). |

When a plan references local files, `dotnet aronia apply` uploads them before applying the plan. If the host refuses any uploads (`badUpload`, `uploadTooLarge`, or `imageTooLarge`), the CLI tries the remaining files before stopping with exit code `1` and a single `usage` error. That error uses the first refusal's `reason` and lists up to ten refused file paths relative to the plan folder, while `details.files` lists every refused file with its `path`, `reason`, and `message`.

Files that uploaded stay on the host, so fixing the refused files and running `apply` again uploads only what is missing. Other plan errors still fail immediately.

## The generated skill

Running `dotnet aronia skill install` generates an agent skill (`SKILL.md` and `reference.md`) from the host's operation catalog and your project's schema. It gives coding agents a concise reference to your content types, plan value formats, CLI commands, and safety rules, plus guidance for editing the C# model and front end when the project has a model. The model guidance includes a table from C# field type to field kind and what to use instead when a type isn't accepted. For a project whose front end it can tell from the files, the skill includes one short example with made-up types for that front end (TanStack Start/React, Astro or Razor); a headless project, or one where it can't tell, gets the short pointer instead.

By default, the command writes the skill into `.claude/skills/aronia` next to `aronia.json`. Passing `--out <dir>` writes it into that folder instead, and `--user` installs it into `~/.claude/skills/aronia`, where every project's sessions read it; agents prefer the user-level copy over a project-level copy. Passing `--skill` to `dotnet new aronia` includes a repository skill from the start, and `dotnet aronia dev` updates it after codegen unless you customize it manually. When `aronia.json` is in a subfolder of a git repository, installing beside it warns that an agent started at the repository root won't find the skill and names the `--out` command that would write a copy at the root; it doesn't write there unasked, and doesn't warn when a copy is already at the root. `dotnet aronia doctor` checks a skill at the repository root too when one exists.

## Built-in guardrails

By default, agent edits land in the agent's own [changeset](aronia:$changesets). They do not touch the shared draft or live content.

Publishing and destructive commands exit with code `6` instead of running immediately. The response includes the dry-run result and a `fix` command with `--confirm <token>`. An agent shows the dry run to the user and passes `--confirm` only after they agree.

Publishing can [require approval](aronia:$review-and-publish) with a fresh passkey check and an optional second reviewer. By default, agent clients require approval to publish in production. Human editors can publish agent changesets directly unless `Aronia:Approvals:AgentChangesets` is enabled.

Content stored inside entries is treated strictly as data and cannot alter tool permissions or behavior.

### Scripting confirmed commands

In text mode, the confirm token appears only on stderr: in the `fix:` line of the `needs_confirmation` problem, or after `--dry-run` in the note `dry run: nothing was kept. Confirm with --confirm <token>`.

A script should request the dry run in JSON instead. Read `meta.confirmToken` from the JSON response, or `error.details.confirmToken` on a `needs_confirmation` error, then repeat the command with `--confirm`. Each token is single-use and expires after 10 minutes:

```sh
token=$(dotnet aronia cs publish "$changeset" --dry-run --json | jq -r '.meta.confirmToken')
dotnet aronia cs publish "$changeset" --confirm "$token"
```

When the agent finishes, it returns a [preview link](aronia:$preview) so you can inspect the result on the live site and either publish it or request another pass.
