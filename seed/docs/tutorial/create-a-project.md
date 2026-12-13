Aronia is a library you host in your own ASP.NET Core app, with Postgres as the only service it needs. The template gives you everything else: a content model, a host, a front end and some starter content.

## Install the template

Install the template, then create a project. Pick the front end with `--frontend`: `tanstack` (the default), `astro` or `none`. Add `--skill` if you work with a coding agent. This tutorial uses Astro, so it passes `--frontend astro`, and the skill:

```sh
dotnet new install Aronia.Templates@0.1.0-preview.3
dotnet new aronia -n Example --frontend astro --skill
cd Example
dotnet tool restore
```

:::callout{tone=warning title="The npm packages are on 0.1.0-preview.2"}
0.1.0-preview.3 changed only the .NET packages and the CLI, so the npm packages weren't published again. The template still writes `0.1.0-preview.3` for them in `web/package.json`: change the four `@aronia-cms/…` versions there to `0.1.0-preview.2` before you start the project.
:::

## Start it

One command starts everything: Postgres in a container with a persistent volume, the host under `dotnet watch`, the seed, codegen in watch mode and the front end's dev server.

```sh
dotnet aronia dev        # or: aspire run
```

The host listens on `http://localhost:5180`, with the admin at `/admin`, and the front end on `http://localhost:5181`. Open the front end. The page you see comes from `seed/plan.yaml`.

## Check the setup

Leave `aronia dev` running, and in another terminal check that everything is in place:

```sh
dotnet aronia doctor
```

You don't need to sign in locally: on a development host, the CLI signs in as the local developer the first time you use it, with no password.

## What you got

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

A project has four parts:

- **The model**: content types as C# records. The build writes `aronia.schema.json` next to them.
- **The host**: an ASP.NET Core app that calls `AddAronia(...)` and `MapAronia()`.
- **The front end**: any server-rendering framework. The template ships Astro and TanStack Start.
- **The seed**: a plan file with the content a fresh database starts with.

:::callout{tone=tip title="Commit the generated files"}
The template doesn't create a repository, so run `git init` first. Then commit all of it, including `aronia.schema.json` and the generated `web/src/aronia.gen.ts`: CI fails when they are stale.
:::

## If something goes wrong

- **The CLI says it signed in again.** A token from an earlier project on the same port was stored. The CLI replaces it on a local development host by itself, so there is nothing to do.
- **A port is taken.** Create the project with other ports: `dotnet new aronia -n Example --frontend astro --cms-port 5190 --web-port 5191`. Postgres takes `--pg-port` on `dotnet aronia dev`.

In the next part you add a content type of your own.
