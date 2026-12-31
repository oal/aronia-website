Aronia runs as a library inside your own ASP.NET Core app. Its only external dependency is Postgres, though a small site can use [a SQLite file](aronia:$sqlite) instead. The project template sets up the content model, the host, the front end, and starter content.

## Install the template

Install the template package and scaffold a new project. Choose a front end with `--frontend`: `tanstack` (the default), `astro`, `razor`, or `none`. With `none`, you get the host, the model, and the tests, and no front end. Razor renders inside the host and does not need Node.js.

Every project includes `.mcp.json` to connect coding agents to the host's MCP server. Add `--skill` to include the agent skill in `.claude/skills/aronia`, which this tutorial uses.

The project starts with one page type and two pages. Pass `--starter blog` for a full starter blog to explore instead, or `--storage sqlite` to store content in [a SQLite file](aronia:$sqlite) instead of Postgres. This tutorial uses neither:

:::variant{for=tanstack}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.26
dotnet new aronia -n Example --skill
cd Example
dotnet tool restore
```
:::

:::variant{for=astro}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.26
dotnet new aronia -n Example --frontend astro --skill
cd Example
dotnet tool restore
```
:::

:::variant{for=razor}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.26
dotnet new aronia -n Example --frontend razor --skill
cd Example
dotnet tool restore
```
:::

## Start the dev loop

:::variant{for=headless}
One command starts the local stack: Postgres in a container with a persistent volume, the CMS host under `dotnet watch`, the starter seed when the database is empty, TypeScript codegen in watch mode, and the front-end dev server.

```sh
dotnet aronia dev        # or: aspire run
```

The host listens on `http://localhost:5180`, with the admin UI at `/admin`. The front end runs on `http://localhost:5181`. Open the front end in your browser to see the starter page seeded from `seed/plan.yaml`.
:::

:::variant{for=razor}
One command starts the local stack: Postgres in a container with a persistent volume, the CMS host under `dotnet watch`, and the starter seed when the database is empty. The host renders the site itself, so there is no separate front-end server.

```sh
dotnet aronia dev        # or: aspire run
```

The host listens on `http://localhost:5180`, with the site at `/` and the admin UI at `/admin`. Open the site in your browser to see the starter page seeded from `seed/plan.yaml`.
:::

## Check the setup

Leave `aronia dev` running and open a second terminal to verify that everything is wired up:

```sh
dotnet aronia doctor
```

You don't need to sign in locally. Against a development host, the CLI authenticates as the local developer on first use without a password.

## Project layout

:::variant{for=tanstack}
```text
Example.Model/      content types, aronia.schema.json, aronia.graphql
Example.Cms/        the host (Program.cs)
Example.Tests/      integration tests on a real Postgres
Example.AppHost/    the Aspire app model
web/                the front end (TanStack Start, with npm)
seed/plan.yaml      the starter content
aronia.json         environments, codegen, and the dev loop
Example.slnx        the solution
.config/            the aronia CLI as a local tool
.claude/, .mcp.json the agent skill and the MCP server, for coding agents
```
:::

:::variant{for=astro}
```text
Example.Model/      content types, aronia.schema.json, aronia.graphql
Example.Cms/        the host (Program.cs)
Example.Tests/      integration tests on a real Postgres
Example.AppHost/    the Aspire app model
web/                the front end (Astro, with npm)
seed/plan.yaml      the starter content
aronia.json         environments, codegen, and the dev loop
Example.slnx        the solution
.config/            the aronia CLI as a local tool
.claude/, .mcp.json the agent skill and the MCP server, for coding agents
```
:::

:::variant{for=razor}
```text
Example.Model/      content types, aronia.schema.json, aronia.graphql
Example.Cms/        the host, which renders the site too:
  Program.cs          the host's setup, with AddRazorSite<App>()
  App.razor           the document around every page
  Layouts/            the layout (MainLayout.razor)
  Templates/          a component per page type
  wwwroot/            CSS and other static files
Example.Tests/      integration tests on a real Postgres
Example.AppHost/    the Aspire app model
seed/plan.yaml      the starter content
aronia.json         environments and the dev loop
Example.slnx        the solution
.config/            the aronia CLI as a local tool
.claude/, .mcp.json the agent skill and the MCP server, for coding agents
```
:::

Every Aronia project has four main pieces:

- **The model**: content types declared as C# records. Building the project writes `aronia.schema.json` alongside them.
- **The host**: an ASP.NET Core app calling `AddAronia(...)` and `MapAronia()`.
- **The front end**: any server-rendering framework, or in-process Razor (see [Front ends](aronia:$front-ends)). The template ships with TanStack Start, Astro, Razor, and `none` options. With `none`, the project has no front end.
- **The seed**: a [plan](aronia:$plans) file defining the initial content for a fresh database.

:::callout{tone=tip title="Commit the generated files"}
The template does not initialize a Git repository, so run `git init` first. Commit everything, including `aronia.schema.json` and, with a headless front end, the generated `web/src/aronia.gen.ts`. The template ships no CI workflow. With `ContinuousIntegrationBuild=true` in CI, a stale `aronia.schema.json` or `aronia.graphql` fails the build. Add `dotnet aronia codegen --check` to CI to fail on a stale `web/src/aronia.gen.ts`.
:::

## Troubleshooting

### The CLI reports that it signed in again

This happens when a stored token from an earlier project on the same port is found. On a local development host, the CLI replaces it automatically, so no action is needed.

### `dotnet aronia dev` says it is already running

Only one `dotnet aronia dev` runs for a project at a time. Stop the running one with `Ctrl+C` first and wait for it to exit: stopping the database container can take a few seconds, and a second `Ctrl+C` ends it at once but may leave the container running. Do that before starting another or running `--reset`. A second `dev` for the same project, with or without `--reset`, `--dry-run` or `--confirm`, is refused with `conflict`/`devAlreadyRunning` before it deletes, starts, changes or stops anything. The operating system releases the project lock if the process is killed, even with `kill -9`. The lock file lives in your local application data, in `aronia/dev`, not in the project; if that folder can't be used, dev warns and relies on the port check alone.

On Postgres, two projects whose folders have the same name would use the same container (`aronia-dev-<folder>`), so the second one is refused too, with a message naming the container. There is no setting for the container name: rename one folder to give it a container of its own.

### A port is already in use

The host's own port is checked before anything starts. Postgres's port is checked when dev will start or take over a container that is not already running on that port. An occupied host port is refused with `usage`/`portInUse` before `--reset` asks for confirmation, again after the confirmation, and on Postgres again after the container is started or taken over and before the reset. An occupied Postgres port returns the same error with a hint naming `dev.pgPort` and `--pg-port`.

If something else answers on the host's port after the check, it never counts as `Host: ready`. When `/health/ready` keeps answering 200 for 10 seconds without being the host this run started, dev ends with `conflict`/`hostNotOurs` and says what it saw; stop what is using the port and run it again.

Pass custom ports when creating the project: `--cms-port 5190` for the host, plus `--web-port 5191` for a headless front end. For Postgres, set `dev.pgPort` in `aronia.json` or pass `--pg-port` to `dotnet aronia dev`. Valid values are 1 to 65535 (`usage`/`badConfig` for `dev.pgPort` in `aronia.json`, which is validated when the file loads; `usage`/`badInput` for `--pg-port` if out of range, on the same port-check path).

### Running two projects at once

`dotnet aronia dev` names each project's Postgres container after its folder. Two projects with the same folder name would share that container and the second would be refused with `conflict`/`devAlreadyRunning`; there is no setting for the container name, so rename one folder. For a second project with a different folder name, set a different `dev.pgPort` in `aronia.json` (or pass `--pg-port`) and choose separate ports when creating it (`--cms-port`, plus `--web-port` for a headless front end).

The template updates the CMS port across `aronia.json`, `.mcp.json`, the host's launch profile, and the front end's development default for `ARONIA_URL`. In development, the host also includes its port in the sign-in cookie name, so signing in to one project doesn't sign you out of the other.

### The host won't start after changing the starter's model

A new project seeds entries for its starter site and page type. If your first model change removes or renames either of them, the database still holds live entries for the old model and the development host refuses to start. Run `dotnet aronia dev --reset` to start from an empty database and seed again.

:::callout{tone=warning title="Resetting deletes more than the starter seed"}
Resetting removes all content, plus local users, passkeys, and API tokens (unlike `dotnet aronia reset`, which keeps users, passkeys, and tokens). Uploaded files stay.
:::

`--reset` works differently depending on storage:

- **Postgres:** drops and recreates the `aronia` database in the project's container. The container and its volume stay.
- **SQLite:** deletes the database file the host's configuration names, along with its `-wal` and `-shm` logs. A file that does not exist yet is already empty, so there is nothing to delete.

For SQLite, the file is resolved from `ConnectionStrings:aronia` in `appsettings.Development.json` first, then `appsettings.json`; if neither sets a connection string, the command uses `Data:Root` from those files, or `data/aronia.db` under the host project. Paths are resolved with symlinks followed; a file outside the project folder is refused and named. If a connection string names no SQLite `Data Source`, the command refuses and asks you to delete the file yourself or give its path.

If Postgres's container is running and its database can be read, the command shows counts of entries, drafts, users, and API tokens. Otherwise it lists what will be lost without counts, and for SQLite it shows the database file's path and size.

Stop `dotnet aronia dev` before `--reset`. `--reset` also refuses a SQLite database whose lock file is held by another process (`conflict`/`databaseInUse`). An occupied host port is refused before the confirmation, again after it, and on Postgres again after the container is started or taken over and before the reset (`usage`/`portInUse`).

In an interactive terminal, `--reset` shows what will be lost and asks before changing anything or starting Postgres. In a pipe, from an agent, or with `--json`, the first call stops without changing or starting anything, shows what will be lost, and prints a `--confirm <token>` command. Pass `--dry-run` to get that token without an error.

The token is a confirmation check, not a security boundary. It lasts 10 minutes and matches the same database and its current state, so it stops working once the reset runs. Pass `--no-seed` to skip seeding after the reset. Staging and production hosts never suggest resetting.

Next, you will [add a custom content type](aronia:$model-a-content-type) to the model.
