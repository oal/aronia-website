Use this page when `dotnet aronia dev` stops with a conflict or a busy port, when a second project clashes with the first, or when the host will not start after you change the starter model. Each section names the message you see and what to do. For the normal setup and first run, see [Create a project](aronia:$create-a-project).

## The CLI was signed in again: the stored token isn't valid

When the CLI prints `The stored token isn't valid on <environment> (a token from an earlier project on the same URL): signed in again as the local developer.`, it found a stored token from an earlier project on the same port. On a local development host, the CLI replaces it automatically, so no action is needed.

## `dotnet aronia dev` says it is already running

A second dev for the same project prints `dotnet aronia dev is already running for this project (<folder>). Stop it first, then run dotnet aronia dev again.` and reports `conflict`/`devAlreadyRunning`.

Only one `dotnet aronia dev` process can run per project at a time. Stop the active one with `Ctrl+C` and wait for it to exit before starting another or running `--reset`. Stopping the database container takes a few seconds; a second `Ctrl+C` exits immediately but may leave the container running.

Starting a second `dev` instance for the same project (with or without `--reset`, `--dry-run`, or `--confirm`) fails with `conflict`/`devAlreadyRunning` before changing anything. The lock file lives in your local application data directory under `aronia/dev` and is released automatically by the OS if the process is killed (even with `kill -9`). If that folder is unavailable, `dev` warns and falls back to port checks.

On Postgres, two projects whose folders have the same name would use the same container, so the second one is refused too: see [Another dotnet aronia dev is already running with the Postgres container](#another-dotnet-aronia-dev-is-already-running-with-the-postgres-container).

## A port is already in use

An occupied host port prints `Port <port> is already in use by something else, so the host can't listen at <url>.` and reports `usage`/`portInUse`. An occupied Postgres port prints `Something else is using port <port> on 127.0.0.1, so Postgres can't listen on it.` and reports the same code.

The host's own port is checked before anything starts. Postgres's port is checked when dev will start or take over a container that is not already running on that port. An occupied host port is refused with `usage`/`portInUse` before `--reset` asks for confirmation, again after the confirmation, and on Postgres again after the container is started or taken over and before the reset. An occupied Postgres port returns the same error with a hint naming `dev.pgPort` and `--pg-port`.

If something else answers on the host's port after the check, it never counts as `Host: ready`. When `/health/ready` keeps answering 200 for 10 seconds without being the host this run started, dev ends with `conflict`/`hostNotOurs` and says what it saw:

```text
The server at <url> kept answering /health/ready with 200 for <seconds> seconds, but it isn't the host this dotnet aronia dev run started
```

Stop what is using the port and run it again.

Pass custom ports when creating the project: `--cms-port 5190` for the host, plus `--web-port 5191` for a headless front end. For Postgres, set `dev.pgPort` in `aronia.json` or pass `--pg-port` to `dotnet aronia dev`. Valid values are 1 to 65535 (`usage`/`badConfig` for `dev.pgPort` in `aronia.json`, which is validated when the file loads; `usage`/`badInput` for `--pg-port` if out of range, on the same port-check path).

## Another dotnet aronia dev is already running with the Postgres container

`dotnet aronia dev` names each project's Postgres container after its folder (`aronia-dev-<folder>`). Two projects with the same folder name would share that container, and the second is refused with `conflict`/`devAlreadyRunning`:

```text
Another dotnet aronia dev is already running with the Postgres container <containerName>, which is named after the project folder. Stop it first, then run dotnet aronia dev again.
```

There is no setting for the container name, so rename one folder. For a second project with a different folder name, set a different `dev.pgPort` in `aronia.json` (or pass `--pg-port`) and choose separate ports when creating it (`--cms-port`, plus `--web-port` for a headless front end).

The template updates the CMS port across `aronia.json`, `.mcp.json`, the host's launch profile, and the front end's development default for `ARONIA_URL`. In development, the host also includes its port in the sign-in cookie name, so signing in to one project doesn't sign you out of the other.

## The host won't start after changing the starter's model

A new project seeds entries for its starter site and page type. If your first model change removes or renames either of them, the database still holds live entries for the old model and the development host refuses to start. The message starts with `Aronia can't start:` and ends with:

```text
If `aronia dev` runs this database, `aronia dev --reset` starts over, losing all content, users, passkeys and tokens.
```

Run `dotnet aronia dev --reset` to start from an empty database and seed again.

:::callout{tone=warning title="Resetting deletes more than the starter seed"}
Resetting removes all content, plus local users, passkeys, and API tokens (unlike `dotnet aronia reset`, which keeps users, passkeys, and tokens). Uploaded files stay.
:::

### What --reset deletes

`--reset` works differently depending on storage:

- **Postgres:** drops and recreates the `aronia` database in the project's container. The container and its volume stay.
- **SQLite:** deletes the database file the host's configuration names, along with its `-wal` and `-shm` logs. A file that does not exist yet is already empty, so there is nothing to delete.

For SQLite, the file is resolved from `ConnectionStrings:aronia` in `appsettings.Development.json` first, then `appsettings.json`; if neither sets a connection string, the command uses `Data:Root` from those files, or `data/aronia.db` under the host project. Paths are resolved with symlinks followed; a file outside the project folder is refused and named. If a connection string names no SQLite `Data Source`, the command refuses and asks you to delete the file yourself or give its path.

If Postgres's container is running and its database can be read, the command shows counts of entries, drafts, users, and API tokens. Otherwise it lists what will be lost without counts, and for SQLite it shows the database file's path and size.

### Before you reset

Stop `dotnet aronia dev` before `--reset`. `--reset` also refuses a SQLite database whose lock file is held by another process (`conflict`/`databaseInUse`, with the message `The SQLite database <file> is in use by another process (its lock file <file>-lock is held).`). An occupied host port is refused before the confirmation, again after it, and on Postgres again after the container is started or taken over and before the reset (`usage`/`portInUse`).

### Confirming a reset

In an interactive terminal, `--reset` shows what will be lost and asks before changing anything or starting Postgres. In a pipe, from an agent, or with `--json`, the first call stops without changing or starting anything, shows what will be lost, and prints a `--confirm <token>` command. It reports `needs_confirmation`/`confirmTokenRequired` with the message `aronia dev --reset empties the database, losing all content, local users, passkeys and API tokens, so it needs confirming. Nothing changed yet.` Pass `--dry-run` to get that token without an error.

The token is a confirmation check, not a security boundary. It lasts 10 minutes and matches the same database and its current state, so it stops working once the reset runs. Pass `--no-seed` to skip seeding after the reset. Staging and production hosts never suggest resetting.
