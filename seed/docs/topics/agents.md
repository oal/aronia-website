Every action available to editors and developers is defined once as an **operation** in a [shared catalog](aronia:$apis). The Authoring API and OpenAPI surface and the `[McpTool]` subset are projected from the catalog, and CLI verbs are curated wrappers plus the generic `aronia op`/`aronia ops`. Both MCP servers also add hand-written `whoami`, `describe_schema`, and `preview_link`. The stdio server also adds `upload_asset`, `schema_status`, `schema_plan`, and `codegen`. Projected operations exclude `NoAgents` operations. Agents can model content, write, translate, preview, and hand off finished work for review under the same domain rules as your team.

## Three ways to work with an agent

### The CLI

Coding agents working inside your repo run [`dotnet aronia`](aronia:$cli) directly. When the CLI detects an agent environment (`CLAUDECODE`, `CODEX_SANDBOX`, `CURSOR_AGENT`, `GEMINI_CLI`, or `ARONIA_AGENT=1`), it automatically switches to an agent token instead of your personal token. Set `ARONIA_AGENT=0` to force personal mode.

### MCP

A host that calls `AddMcp()` exposes a remote MCP server at `/mcp`. Assistants authenticate over OAuth 2.1 on your behalf through a consent screen showing the exact permissions requested:

```sh
claude mcp add --transport http aronia https://cms.example.com/mcp
```

When remote assistants finish staging edits, they return clickable preview links using each site's preview address. That address is the site's origin, or `Aronia:Sites:{site}:PreviewUrl` when previews run elsewhere (see [Live preview](aronia:$preview)).

For local coding agents, `dotnet aronia mcp` also provides a stdio MCP server backed by the CLI's agent token. Both serve the `[McpTool]` operations projected from the operation catalog, excluding `NoAgents` operations, plus the hand-written tools above; the stdio server adds the development tools. [MCP tools](aronia:$mcp-tools) lists every tool, its arguments, and the permission it needs.

### The admin assistant

A host that calls `AddAssistant()` provides an agent directly in the admin for editors who don't connect their own. It runs on a model you configure. By default it creates its own changeset on the first write, but the person can choose an existing open changeset when starting a conversation. Editors can read [The assistant](aronia:$admin-assistant); to set it up, see [Add the admin assistant](aronia:$add-assistant).

## CLI output contract and exit codes

When stdout is not a terminal, or when you pass `--json`, every CLI command returns a single JSON object with `ok`, `data`, and `meta`. On failure, it also includes `error` with `code`, `reason`, `message`, `hint`, and an optional machine-executable `fix`. Redirected stdout and stderr are UTF-8 without a byte order mark, and redirected stdin is read as UTF-8; a terminal keeps its own encoding:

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

Running `dotnet aronia skill install` generates an agent skill (`SKILL.md` and `reference.md`) from the host's operation catalog and your project's schema. It gives coding agents a concise reference to your content types, plan value formats, CLI commands, and safety rules.

When the project has a C# model, the skill also includes model and front-end guidance. The model guidance maps each C# field type to its Aronia field kind and notes what to use instead when a type is not supported. If the CLI can detect your front end from the project files (TanStack Start/React, Astro, or Razor), it includes one short example with sample types for that stack; otherwise, or for a headless project, it includes a short pointer instead.

By default, the command writes the skill to `.claude/skills/aronia` next to `aronia.json`; with no `aronia.json` here or above, the default destination is the user folder `~/.claude/skills/aronia` instead. Pass `--out <dir>` to write it to another folder, or `--user` to install it into `~/.claude/skills/aronia` for all projects (agents prefer the user-level copy over a project-level copy). Passing `--skill` to `dotnet new aronia` includes a repository skill from the start, and `dotnet aronia dev` updates it after codegen unless you customize it manually.

If `aronia.json` lives in a subfolder of a git repository and no skill exists at the repository root, installing next to `aronia.json` warns that an agent started at the root will not find it and prints the `--out` command to write a root copy. It never writes to the root automatically. `dotnet aronia doctor` checks a skill at the repository root too when one exists.

## Built-in guardrails

By default, agent edits land in the agent's own [changeset](aronia:$changesets). They do not touch the shared draft or live content.

An agent's successful write also shows it as present on the entry for a minute, with the person's name, the client's name, and the changeset, for up to the first 50 entries an operation writes. `presence.report` and `presence.leave` refuse agents (`agentNotAllowed`). When an agent changes a field someone has claimed, the result carries a `leasedBy` warning, or is refused with `draftLeased` when `Aronia:Leases:Blocking` is enabled. See [Editing together](aronia:$admin-together).

In a piped, JSON, or agent run whose dry run issues a confirm token, publishing and destructive commands exit with code `6` instead of running immediately. The response includes the dry-run result and a `fix` command with `--confirm <token>`. A dry run issuing no token runs the command instead, and an interactive human is prompted instead of getting exit code `6`. An agent shows the dry run to the user and passes `--confirm` only after they agree.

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
