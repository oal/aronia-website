Connect Claude Code, Codex, Cursor, Gemini CLI, or another MCP client to an Aronia host, sign it in, and check which tools it can use. You can connect to the remote server over HTTP, run the stdio server through the `aronia` CLI, or install the generated agent skill for a coding agent working in your repository.

## What you need

- A host with `AddMcp()` from `Aronia.Mcp`, and the host's URL for the remote server.
- For the stdio server, the `aronia` CLI and an `aronia.json` or environment to connect to.
- An MCP client or coding agent.

## Connect to the remote server

The remote server uses streamable HTTP at `/mcp`. On the host, call `AddMcp()`. `MapAronia()` maps the endpoint automatically, or you can call `MapAroniaMcp()` on its own.

To connect Claude Code:

```sh
claude mcp add --transport http aronia https://cms.example.com/mcp
```

The first connection requires OAuth authorization. The server responds with `401` and a `WWW-Authenticate` header pointing to `/.well-known/oauth-protected-resource/mcp` with the default scopes `content:read content:write`. Your client reads that metadata, registers using a Client ID Metadata Document or dynamic registration, signs you in, and shows a consent page.

The consent page offers the scopes the client requested, filtered to what your grants allow. Without a requested scope list, the server defaults to `content:read content:write`. Tool calls run as the signed-in user, narrowed to the scopes you consented to and marked as an agent whose client is the MCP host.

See [Remote server authentication](aronia:$mcp-tools#remote-server-authentication) for the full token rules.

## Connect to the stdio server

`dotnet aronia mcp` connects to the environment passed to `--env`. If you omit `--env`, it falls back in order to `ARONIA_ENV`, `local`, or the only environment in `aronia.json`. It selects credentials in this order:

1. `ARONIA_TOKEN`, when it is set.
2. The agent token stored for the environment (`dotnet aronia login --agent`).
3. On a development host reached over loopback, the local developer identity.
4. Otherwise, a new agent token minted with the user's stored sign-in (`dotnet aronia login`), then stored.

To run it from a `.mcp.json` next to `aronia.json`:

```json
{
  "mcpServers": {
    "aronia": { "command": "dotnet", "args": ["aronia", "mcp", "--env", "local"] }
  }
}
```

`--env` (or `ARONIA_ENV`) also accepts the host's URL directly. The stdio server fetches the host's operation catalog once when its tools are first listed or called, and keeps it until it exits. Closing standard input exits the server, even while waiting for a confirmation or approval response.

See [Stdio server authentication](aronia:$mcp-tools#stdio-server-authentication) for the server's token and instruction details.

## Install the agent skill

`aronia new` writes the agent files for a new project. In an existing project, `dotnet aronia skill install` writes or updates them from the host's operation catalog and the project's schema. Run it in the project, where `aronia.json` is, while the host can be reached.

### What it writes

In a project, `dotnet aronia skill install` writes:

- `SKILL.md` and `reference.md` in `.claude/skills/aronia` and `.agents/skills/aronia` beside `aronia.json`, for Claude Code and other agents that read `.agents`.
- A block between `<!-- aronia:begin version=… hash=… -->` and `<!-- aronia:end -->` in `AGENTS.md` beside `aronia.json`. It creates `AGENTS.md` when it is missing, appends the block when it is absent, and replaces it when it is stale. Text outside the block stays as the project wrote it.
- `CLAUDE.md` with `@AGENTS.md` when it is missing.

The skill carries the CLI's version and a hash in its front matter, and the block carries its version and hash in its begin line. The skill describes the CLI, the agent rules, the project's content types and fields, plan value formats, and the operation catalog. When the CLI recognizes the project's front end (TanStack Start, Astro or Razor), the skill includes one short example for it. It reads the front end from the project files.

The options choose another target:

| Option | What it does |
|---|---|
| `--user` | Writes the skill to `~/.claude/skills/aronia` and `~/.agents/skills/aronia`, for every project. Writes no `AGENTS.md` or `CLAUDE.md`. |
| `--repo` | Writes beside `aronia.json`, as the default does, and fails when there is no `aronia.json`. |
| `--out <dir>` | Writes only `SKILL.md` and `reference.md` into that folder. Writes no `AGENTS.md` or `CLAUDE.md`. |
| `--force` | Overwrites skill copies or an `AGENTS.md` block that have local edits. |

Without `aronia.json` and without an option, the command writes to the user's folders, as `--user` does. `--user`, `--repo` and `--out` cannot be combined.

### What it never touches

- Text in `AGENTS.md` outside the `<!-- aronia:begin … -->` block. The rest of the file keeps its text and line endings.
- An existing `CLAUDE.md`. The command reads it to check that it imports `AGENTS.md` (`@AGENTS.md` or `@./AGENTS.md`), and warns when it does not. It never rewrites it. A dangling symbolic link at `CLAUDE.md` is refused.
- Skill copies or an `AGENTS.md` block with local edits. The command refuses and changes nothing unless you pass `--force`.
- Files outside the project through symbolic links. In project mode, every target is checked to be inside the git repository root (or the folder of `aronia.json`) before anything is written.
- The repository root when `aronia.json` is in a subfolder. The command warns that an agent started at the root will not find the files, prints the `skill install --out` commands for the root folders, and names the root `AGENTS.md` block. It never writes there unasked.

Every target is checked before the first write: encoding (strict UTF-8, keeping a byte order mark), writability, links, markers, and existing edits. A refusal therefore writes nothing. Each write goes through a temporary file in the target's folder, keeps the file's mode, and leaves the file alone if it changed before the rename.

### Keep the files current with `aronia dev`

`dotnet aronia dev` keeps existing skill copies and an existing `AGENTS.md` block in step with the host. It checks them at start and whenever the host's catalog or schema hash changes, with the same checks as `skill install`:

- It creates nothing. A project without skill folders, `AGENTS.md` or `CLAUDE.md` gets none.
- Current files are left alone.
- A skill copy or block with local edits is left alone, with a note to run `dotnet aronia skill install --force`.
- Malformed markers are left alone, with a note.
- A failed check or write is logged as a note and skipped. It does not stop `aronia dev` from starting.
- A write that has started is not cancelled, so stopping dev cannot leave a half-written file.

### Check the files with `aronia doctor`

`dotnet aronia doctor` reports the state of the skill copies and the `AGENTS.md` block:

- When the project has neither a skill copy nor an `AGENTS.md` block, it says nothing about them.
- A partial set is reported as `info`.
- A stale or edited skill copy or block is a `warning`, with the fix `dotnet aronia skill install`, and `--force` when the copy or block has local edits.
- A missing block in an existing `AGENTS.md` is `info`. Malformed markers are a `warning` that says to fix the markers by hand and run the command again.
- User-folder copies are checked too. When both a project copy and a user copy exist, it warns that agents read the user's copy instead of the project's and says to remove it.
- When `aronia.json` is in a subfolder of a git repository, it checks existing skill copies and an `AGENTS.md` block at the repository root as well.

See [`aronia skill install`](aronia:$cli#aronia-skill-install) for every option.

## Troubleshooting

- **The stdio server starts but tools fail.** Without any of the credentials above, the server still starts. During `initialize`, it adds the sign-in problem and hint to the server instructions ("Not connected yet: …"), and listing or calling tools fails with a JSON-RPC error containing the problem's message. Run `dotnet aronia login` or `dotnet aronia login --agent`, or set `ARONIA_TOKEN`.
- **A token is refused at `/mcp`.** Tokens do not cross between the two APIs. A token issued for the Authoring API is refused at `/mcp`, and one issued for `/mcp` is refused by the Authoring API. Sign in through the MCP client's OAuth flow instead.
- **A session answers `404`.** A client whose session ended starts a new one. Sessions are stateful and kept in memory, so run the host that serves `/mcp` as one replica or route each MCP session to the same replica with session affinity. See [One replica, or session affinity](aronia:$mcp-tools#one-replica-or-session-affinity).

## Check that it worked

1. Start your client and list the server's tools. You should see the shared tools (`whoami`, `describe_schema`, `preview_link`, and the catalog tools) with their arguments.
2. Call `whoami`. It returns who the agent is signed in as, its scopes and permissions, the environment, and where writes will go (`writesGoTo`). On the remote server it also returns `may` (`write`, `publish`, `delete`).
3. Call `describe_schema` to read your content model.
4. If you connected the stdio server, confirm that the stdio-only tools (`upload_asset`, `schema_status`, `schema_plan`, `codegen`) appear. The remote server does not list them.

To see every tool, its arguments, and its required permission, read [MCP tools](aronia:$mcp-tools). To add a tool of your own, see [Add an MCP tool](aronia:$add-an-mcp-tool). For the rules that constrain agent writes, read [Agents](aronia:$agents).
