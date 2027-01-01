Aronia runs as a library inside your own ASP.NET Core app. It stores content in Postgres, or in [a SQLite file](aronia:$sqlite) for a small site. Local development with Postgres requires Podman or Docker, and a headless front end requires Node.js. The project template sets up the content model, the host, the front end, and starter content.

## Create the project

`aronia new` creates a project from the template. It installs the template into a private folder of the CLI, runs `dotnet new aronia` with every choice explicit, and restores the project's tools.

Without a name or options, it asks for each choice in order: the project name, the front end, the storage, the starter, and whether to add files for coding agents. It never asks for ports.

```sh
aronia new
```

Pass the choices as options to create the project in one command, for scripts and agents. A name, `--frontend` and `--storage` are needed when no terminal can answer; `--starter` defaults to `minimal`, and `--skill` defaults to `true`.

```sh
aronia new Example --frontend tanstack --storage postgres
```

The front end is `tanstack` (the default), `astro`, `razor`, or `none`. With `none`, you get the host, the model, and the tests, and no front end. Razor renders inside the host and does not need Node.js. `--storage sqlite` keeps content in [a SQLite file](aronia:$sqlite) instead of Postgres. `--starter blog` starts with a finished blog instead of one page type and two pages. `--skill false` leaves out the files for coding agents.

Without the CLI installed, use `dnx Aronia.Cli@0.1.0-preview.27 -y -- new` in place of `aronia new`. The template also still works with `dotnet new install Aronia.Templates@0.1.0-preview.27` followed by `dotnet new aronia`.

Every project includes `.mcp.json` to connect coding agents to the host's MCP server. With the default `--skill true`, it also writes `AGENTS.md`, `CLAUDE.md` and the Aronia skill in `.claude/skills/aronia` and `.agents/skills/aronia`. The skill documents the CLI, the rules, and your project's content types. [Agents](aronia:$agents) explains what each file is for.

This tutorial uses the defaults, with the starter's one page type.

:::variant{for=tanstack}
```sh
aronia new Example --frontend tanstack
cd Example
```
:::

:::variant{for=astro}
```sh
aronia new Example --frontend astro
cd Example
```
:::

:::variant{for=razor}
```sh
aronia new Example --frontend razor
cd Example
```
:::

`aronia new` already restored the project's tools. On a terminal, it also offers to start `dotnet aronia dev` when it finishes.

## Start the dev loop

:::variant{for=headless}
One command starts the local stack: Postgres in a container with a persistent volume, the CMS host under `dotnet watch`, the starter seed when the database is empty, TypeScript codegen in watch mode, and the front-end dev server (running `npm install` on the first start).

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
AGENTS.md, CLAUDE.md, .claude/, .agents/, .mcp.json
                      agent files and the MCP server, for coding agents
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
AGENTS.md, CLAUDE.md, .claude/, .agents/, .mcp.json
                      agent files and the MCP server, for coding agents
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
AGENTS.md, CLAUDE.md, .claude/, .agents/, .mcp.json
                      agent files and the MCP server, for coding agents
```
:::

Every Aronia project has four main pieces:

- **The model**: content types declared as C# records. Building the project writes `aronia.schema.json` alongside them.
- **The host**: an ASP.NET Core app calling `AddAronia(...)` and `MapAronia()`.
- **The front end**: any server-rendering framework, or in-process Razor (see [Front ends](aronia:$front-ends)). The template ships with TanStack Start, Astro, Razor, and `none` options. With `none`, the project has no front end.
- **The seed**: a [plan](aronia:$plans) file defining the initial content for a fresh database.

:::callout{tone=tip title="Commit the generated files"}
The template does not initialize a Git repository, so run `git init` first. Commit everything, including `aronia.schema.json`, `aronia.graphql`, and, with a headless front end, the generated `web/src/aronia.gen.ts`. The template ships no CI workflow. With `ContinuousIntegrationBuild=true` in CI, a stale `aronia.schema.json` or `aronia.graphql` fails the build. Add `dotnet aronia codegen --check` to CI to fail on a stale `web/src/aronia.gen.ts`.
:::

If `dotnet aronia dev` reports a conflict or a busy port, or the host will not start after a model change, see [Fix a local host that does not start](aronia:$troubleshoot-dev).

Next, you will [add a custom content type](aronia:$model-a-content-type) to the model.
