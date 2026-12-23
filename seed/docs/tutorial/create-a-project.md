Aronia runs as a library inside your own ASP.NET Core app. Its only external dependency is Postgres, though a small site can use [a SQLite file](aronia:$sqlite) instead. The project template sets up the content model, the host, the front end, and starter content.

## Install the template

Install the template package and scaffold a new project. Choose a front end with `--frontend`: `tanstack` (the default), `astro`, `razor`, or `none`. Razor renders inside the host and does not need Node.js.

Every project includes `.mcp.json` to connect coding agents to the host's MCP server. Add `--skill` to include the agent skill in `.claude/skills/aronia`, which this tutorial uses.

The project starts with one page type and two pages. Pass `--starter blog` for a full starter blog to explore instead, or `--storage sqlite` to store content in [a SQLite file](aronia:$sqlite) instead of Postgres. This tutorial uses neither:

:::variant{for=tanstack}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.19
dotnet new aronia -n Example --skill
cd Example
dotnet tool restore
```
:::

:::variant{for=astro}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.19
dotnet new aronia -n Example --frontend astro --skill
cd Example
dotnet tool restore
```
:::

:::variant{for=razor}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.19
dotnet new aronia -n Example --frontend razor --skill
cd Example
dotnet tool restore
```
:::

## Start the dev loop

:::variant{for=headless}
One command starts the local stack: Postgres in a container with a persistent volume, the CMS host under `dotnet watch`, starter content seeding, TypeScript codegen in watch mode, and the front-end dev server.

```sh
dotnet aronia dev        # or: aspire run
```

The host listens on `http://localhost:5180`, with the admin UI at `/admin`. The front end runs on `http://localhost:5181`. Open the front end in your browser to see the starter page seeded from `seed/plan.yaml`.
:::

:::variant{for=razor}
One command starts the local stack: Postgres in a container with a persistent volume, the CMS host under `dotnet watch`, and starter content seeding. The host renders the site itself, so there is no separate front-end server.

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
  Layouts/            the layout: header, footer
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
- **The front end**: any server-rendering framework, or in-process Razor (see [Front ends](aronia:$front-ends)). The template ships with TanStack Start, Astro, and Razor options.
- **The seed**: a [plan](aronia:$plans) file defining the initial content for a fresh database.

:::callout{tone=tip title="Commit the generated files"}
The template does not initialize a Git repository, so run `git init` first. Commit everything, including `aronia.schema.json` and, with a headless front end, the generated `web/src/aronia.gen.ts`. CI checks fail if those files fall out of date.
:::

## Troubleshooting

### The CLI reports that it signed in again

This happens when a stored token from an earlier project on the same port is found. On a local development host, the CLI replaces it automatically, so no action is needed.

### A port is already in use

Pass custom ports when creating the project: `--cms-port 5190` for the host, plus `--web-port 5191` for a headless front end. For Postgres, set `dev.pgPort` in `aronia.json` or pass `--pg-port` to `dotnet aronia dev`. Valid values are 1 to 65535 (`usage`/`badConfig` if out of range); an occupied port returns `usage`/`portInUse` with a hint naming `dev.pgPort` and `--pg-port`.

### Running two projects at once

`dotnet aronia dev` names each project's Postgres container after its folder. For a second project, set a different `dev.pgPort` in `aronia.json` (or pass `--pg-port`) and choose separate ports when creating it (`--cms-port`, plus `--web-port` for a headless front end).

The template updates the CMS port across `aronia.json`, `.mcp.json`, the host's launch profile, `appsettings.Development.json`, and the front end's default `ARONIA_URL`. In development, the host also includes its port in the sign-in cookie name, so signing in to one project doesn't sign you out of the other.

### The host won't start after changing the starter's model

A new project seeds entries for its starter site and page type. If your first model change removes or renames either of them, the database still holds live entries for the old model and the development host refuses to start. Run `dotnet aronia dev --reset` to start from an empty database and seed again.

`--reset` works differently depending on storage:

- **Postgres:** drops and recreates the `aronia` database in the project's container. The container and its volume stay.
- **SQLite:** deletes the database file the host's configuration names, along with its `-wal` and `-shm` logs. The file is resolved from `ConnectionStrings:aronia` in `appsettings.Development.json` first, then `appsettings.json`; if neither sets a connection string, the command uses `Data:Root` from those files, or `data/aronia.db` under the host project. Paths are resolved with symlinks followed; a file outside the project folder is refused and named. A file that does not exist yet is already empty, so there is nothing to delete. If a connection string names no SQLite `Data Source`, the command refuses and asks you to delete the file yourself or give its path.

Resetting removes all content (entries and drafts), local users, passkeys, and API tokens (which `dotnet aronia reset` keeps), while uploaded files stay. Where the database can be reached cheaply, the command counts entries, drafts, users, and API tokens first; when the Postgres container is stopped or the SQLite file cannot be read, it names what is lost without counts and still asks.

In an interactive terminal, `--reset` shows what will be lost and asks before it changes anything, including starting Postgres. In a pipe, from an agent, or with `--json`, the first call stops before changing or starting anything, shows what will be lost, and prints the command to confirm with `--confirm <token>`. Pass `--dry-run` to get that token without the confirmation error. The token is single use, lasts 10 minutes, and is only valid for the same database while its content has not changed. Pass `--no-seed` to skip seeding after the reset. Staging and production hosts never suggest resetting.

Next, you will [add a custom content type](aronia:$model-a-content-type) to the model.
