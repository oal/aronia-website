Aronia is a library you host inside your own ASP.NET Core app, with Postgres as its only external dependency (a small site can use [a SQLite file](aronia:$sqlite) instead). The project template wires up everything else: a content model, a host, a front end, and starter content.

## Install the template

Install the template package and scaffold a new project. Choose a front end with `--frontend`: `tanstack` (the default), `astro`, `razor` (rendered directly by the host, with no Node.js required), or `none`. Every project gets `.mcp.json`, which connects coding agents to the host's MCP server; add `--skill` to also add the agent skill (`.claude/skills/aronia`). This tutorial includes it.

The project starts with one page type and two pages. `--starter blog` gives you a finished blog to take apart instead, and `--storage sqlite` keeps the content in [a SQLite file](aronia:$sqlite) instead of Postgres. The tutorial uses neither:

:::variant{for=tanstack}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.10
dotnet new aronia -n Example --skill
cd Example
dotnet tool restore
```
:::

:::variant{for=astro}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.10
dotnet new aronia -n Example --frontend astro --skill
cd Example
dotnet tool restore
```
:::

:::variant{for=razor}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.10
dotnet new aronia -n Example --frontend razor --skill
cd Example
dotnet tool restore
```
:::

## Start the dev loop

:::variant{for=headless}
One command brings up the full local stack: Postgres in a container with a persistent volume, the CMS host under `dotnet watch`, starter content seeding, TypeScript codegen in watch mode, and the front-end dev server.

```sh
dotnet aronia dev        # or: aspire run
```

The host listens on `http://localhost:5180` (with the admin UI at `/admin`), and the front end runs on `http://localhost:5181`. Open the front end in your browser. The starter page you see is seeded from `seed/plan.yaml`.
:::

:::variant{for=razor}
One command brings up the full local stack: Postgres in a container with a persistent volume, the CMS host under `dotnet watch`, and starter content seeding. The host renders the site itself, so there is no separate front-end server.

```sh
dotnet aronia dev        # or: aspire run
```

The host listens on `http://localhost:5180`: the site at `/` and the admin UI at `/admin`. Open the site in your browser. The starter page you see is seeded from `seed/plan.yaml`.
:::

## Check the setup

Leave `aronia dev` running and open a second terminal to verify that everything is wired up:

```sh
dotnet aronia doctor
```

You don't need to sign in locally. Against a development host, the CLI authenticates automatically as the local developer on first use, with no password required.

## Project layout

:::variant{for=tanstack}
```text
Example.Model/      content types, aronia.schema.json, aronia.graphql
Example.Cms/        the host (Program.cs)
Example.Tests/      integration tests on a real Postgres
Example.AppHost/    the Aspire app model
web/                the front end (TanStack Start, with npm)
seed/plan.yaml      the starter content
aronia.json         environments, codegen, preview and the dev loop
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
aronia.json         environments, codegen, preview and the dev loop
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
aronia.json         environments, preview and the dev loop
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

- **The CLI reports that it signed in again.** A stored token from an earlier project on the same port was detected. On a local development host, the CLI replaces it automatically, so no action is needed.
- **A port is already in use.** Pass custom ports when creating the project: `--cms-port 5190` for the host, plus `--web-port 5191` for a headless front end. For Postgres, pass `--pg-port` to `dotnet aronia dev`.
- **Running two projects at once.** Each project's `dotnet aronia dev` names its Postgres container after the project's folder. Give the second project another `--pg-port`, and create it with other ports (`--cms-port`, and `--web-port` for a headless front end): the CMS port is not only in `aronia.json` but also in `.mcp.json`, the host's launch profile, its `appsettings.Development.json`, and the front end's default `ARONIA_URL`, and the template sets them all. In development the host puts its port in the name of its sign-in cookie, so signing in to one project doesn't sign you out of the other.

Next, you will [add a custom content type](aronia:$model-a-content-type) to the model.
