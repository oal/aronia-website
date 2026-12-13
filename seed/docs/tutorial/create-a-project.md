Aronia is a library you host inside your own ASP.NET Core app, with Postgres as its only external dependency. The project template wires up everything else: a content model, a host, a front end, and starter content.

## Install the template

Install the template package and scaffold a new project. Choose a front end with `--frontend`: `tanstack` (the default), `astro`, `razor` (rendered directly by the host, with no Node.js required), or `none`. Add `--skill` if you work with a coding agent. This tutorial uses Astro and includes the agent skill:

```sh
dotnet new install Aronia.Templates@0.1.0-preview.4
dotnet new aronia -n Example --frontend astro --skill
cd Example
dotnet tool restore
```

## Start the dev loop

One command brings up the full local stack: Postgres in a container with a persistent volume, the CMS host under `dotnet watch`, starter content seeding, TypeScript codegen in watch mode, and the front-end dev server.

```sh
dotnet aronia dev        # or: aspire run
```

The host listens on `http://localhost:5180` (with the admin UI at `/admin`), and the front end runs on `http://localhost:5181`. Open the front end in your browser. The starter page you see is seeded from `seed/plan.yaml`.

## Check the setup

Leave `aronia dev` running and open a second terminal to verify that everything is wired up:

```sh
dotnet aronia doctor
```

You don't need to sign in locally. Against a development host, the CLI authenticates automatically as the local developer on first use, with no password required.

## Project layout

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

Every Aronia project has four main pieces:

- **The model**: content types declared as C# records. Building the project writes `aronia.schema.json` alongside them.
- **The host**: an ASP.NET Core app calling `AddAronia(...)` and `MapAronia()`.
- **The front end**: any server-rendering framework, or in-process Razor (see [Front ends](aronia:$front-ends)). The template ships with TanStack Start, Astro, and Razor options.
- **The seed**: a [plan](aronia:$plans) file defining the initial content for a fresh database.

:::callout{tone=tip title="Commit the generated files"}
The template does not initialize a Git repository, so run `git init` first. Commit everything, including `aronia.schema.json` and the generated `web/src/aronia.gen.ts`. CI checks fail if those files fall out of date.
:::

## Troubleshooting

- **The CLI reports that it signed in again.** A stored token from an earlier project on the same port was detected. On a local development host, the CLI replaces it automatically, so no action is needed.
- **A port is already in use.** Pass custom ports when creating the project: `dotnet new aronia -n Example --frontend astro --cms-port 5190 --web-port 5191`. For Postgres, pass `--pg-port` to `dotnet aronia dev`.

Next, you will [add a custom content type](aronia:$model-a-content-type) to the model.
