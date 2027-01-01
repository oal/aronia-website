`aronia new` writes the agent files for a new project ([Agents](aronia:$agents)). In an existing project, `dotnet aronia skill install` writes or updates them.

## Run the command

You need version `0.1.0-preview.28` or later. An older CLI writes only `.claude/skills/aronia`, so [upgrade the project](aronia:$upgrading) first.

Start the host with `dotnet aronia dev` or `aspire run`. In a second terminal, run this from the folder with `aronia.json`:

```sh
dotnet aronia skill install
```

## What it writes

- `SKILL.md` and `reference.md` in `.claude/skills/aronia` and `.agents/skills/aronia`, from the host's operation catalog and your schema.
- The Aronia block in `AGENTS.md`, between `<!-- aronia:begin … -->` and `<!-- aronia:end -->`. It creates a missing `AGENTS.md`, appends a missing block, replaces a stale block, and keeps text outside it.
- `CLAUDE.md` with `@AGENTS.md` when missing. It never rewrites an existing `CLAUDE.md`, and warns if it does not import `AGENTS.md`.

## Keep your own text and edits

If `CLAUDE.md` exists, add `@AGENTS.md` yourself.

If a skill copy or the block has local edits, the command changes nothing. Move edits in `AGENTS.md` outside the block, or pass `--force` to overwrite them.

If `aronia.json` is in a subfolder of a git repository, the command prints two `skill install --out` commands for the root's skill folders. Run both, then copy the Aronia block from the project's `AGENTS.md` to the root's. It never writes to the repository root itself.

## Check the files

`dotnet aronia doctor` warns about stale or edited skill copies and blocks, and when a user-folder copy hides the project's.

While it runs, `dotnet aronia dev` updates stale skill copies and a stale `AGENTS.md` block. It leaves files with local edits alone and creates no missing files.

See [`aronia skill install`](aronia:$cli#aronia-skill-install) for every option.
