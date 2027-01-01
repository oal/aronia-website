Connect Claude Code, Codex, Cursor, Gemini CLI, or another MCP client to an Aronia host, sign it in, and check which tools it can use. You can use the remote server over HTTP, the stdio server that runs through the `aronia` CLI, or install the generated agent skill for a coding agent that works in your repository.

## What you need

- A host with `AddMcp()` from `Aronia.Mcp`, and the host's URL for the remote server.
- For the stdio server, the `aronia` CLI and an `aronia.json` or environment to connect to.
- An MCP client or coding agent.

## Connect to the remote server

The remote server is streamable HTTP at `/mcp`. On the host, call `AddMcp()`; `MapAronia()` maps it, or `MapAroniaMcp()` maps it on its own.

To connect Claude Code:

```sh
claude mcp add --transport http aronia https://cms.example.com/mcp
```

The first connection needs OAuth authorization. The server answers `401` with a `WWW-Authenticate` header naming the protected resource metadata at `/.well-known/oauth-protected-resource/mcp` and the default scopes, `content:read content:write`. Your client follows that metadata, registers using a Client ID Metadata Document or dynamic registration, signs you in, and shows the consent page. The consent page offers `content:read` (always), `content:write`, `content:publish`, and `content:delete`, as far as your grants allow. A tool call runs as the signed-in user, narrowed by the scopes you consented to and marked as an agent whose client is the MCP host.

See [Remote server authentication](aronia:$mcp-tools#remote-server-authentication) for the full token rules.

## Connect to the stdio server

`dotnet aronia mcp` connects to the environment named by `--env` (default: `ARONIA_ENV`, else `local`, else the only environment in `aronia.json`). It selects credentials in this order:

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

`--env` (or `ARONIA_ENV`) also takes the host's URL directly. The stdio server fetches the host's operation catalog once when its tools are first listed or called, and keeps it until it exits. Closing standard input exits the server, even while waiting for a confirmation or approval response.

See [Stdio server authentication](aronia:$mcp-tools#stdio-server-authentication) for the server's token and instruction details.

## Install the agent skill

For coding agents that use the CLI inside your repository, `dotnet aronia skill install` generates an agent skill (`SKILL.md` and `reference.md`) from the host's operation catalog and your project's schema. It gives coding agents a concise reference to your content types, plan value formats, CLI commands, and safety rules.

When the project has a C# model, the skill also includes model and front-end guidance. The model guidance maps each C# field type to its Aronia field kind and notes what to use instead when a type is not supported. If the CLI can detect your front end from the project files (TanStack Start/React, Astro, or Razor), it includes one short example with sample types for that stack; otherwise, or for a headless project, it includes a short pointer instead.

By default, the command writes the skill to `.claude/skills/aronia` next to `aronia.json`; with no `aronia.json` here or above, the default destination is the user folder `~/.claude/skills/aronia` instead. Pass `--out <dir>` to write it to another folder, or `--user` to install it into `~/.claude/skills/aronia` for all projects (agents prefer the user-level copy over a project-level copy). Passing `--skill` to `dotnet new aronia` includes a repository skill from the start, and `dotnet aronia dev` updates it after codegen unless you customize it manually.

If `aronia.json` lives in a subfolder of a git repository and no skill exists at the repository root, installing next to `aronia.json` warns that an agent started at the root will not find it and prints the `--out` command to write a root copy. It never writes to the root automatically. `dotnet aronia doctor` checks a skill at the repository root too when one exists.

See [`aronia skill install`](aronia:$cli#aronia-skill-install) for every option.

## Troubleshooting

- **The stdio server starts but tools fail.** Without any of the credentials above, the server still starts. During `initialize`, it adds the sign-in problem and hint to the server instructions ("Not connected yet: …"), and listing or calling tools fails with a JSON-RPC error containing the problem's message. Run `dotnet aronia login` or `dotnet aronia login --agent`, or set `ARONIA_TOKEN`.
- **A token is refused at `/mcp`.** Tokens do not cross between the two APIs: a token issued for the Authoring API is refused at `/mcp`, and one issued for `/mcp` is refused by the Authoring API. Sign in through the MCP client's OAuth flow instead.
- **A session answers `404`.** A client whose session ended starts a new one. Sessions are stateful and kept in memory, so run the host that serves `/mcp` as one replica or route each MCP session to the same replica with session affinity. See [One replica, or session affinity](aronia:$mcp-tools#one-replica-or-session-affinity).

## Check that it worked

1. Start your client and list the server's tools. You should see the shared tools (`whoami`, `describe_schema`, `preview_link` and the catalog tools) with their arguments.
2. Call `whoami`. It returns who the agent is signed in as, its scopes and permissions, the environment, and where writes will go (`writesGoTo`). On the remote server it also returns `may` (`write`, `publish`, `delete`).
3. Call `describe_schema` to read your content model.
4. If you connected the stdio server, confirm that the stdio-only tools (`upload_asset`, `schema_status`, `schema_plan`, `codegen`) appear; the remote server does not list them.

To see every tool, its arguments, and its required permission, read [MCP tools](aronia:$mcp-tools). To add a tool of your own, see [Add an MCP tool](aronia:$add-an-mcp-tool). For the rules that constrain agent writes, read [Agents](aronia:$agents).
