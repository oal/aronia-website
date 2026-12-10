Aronia is a library you host in your own ASP.NET Core app, with Postgres as the only service it needs. The template gives you everything else: a content model, a host, a front end and some starter content.

## Install the template

Install the template, then create a project. Pick the front end with `--frontend` (`astro`, `tanstack` or `none`), and add `--skill` if you work with a coding agent. This tutorial uses Astro and the skill:

```sh
dotnet new install Aronia.Templates@0.1.0-preview.1
dotnet new aronia -n Example --frontend astro --skill
cd Example
dotnet tool restore
```

:::callout{tone=warning title="If the build fails with NU1903"}
Projects made from 0.1.0-preview.1 stopped building on 10 December 2026, when a security advisory was published for a package Aronia depends on. Until the next release, add these two lines to `Directory.Packages.props`, inside its `PropertyGroup` and `ItemGroup` respectively:

- `<CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>`
- `<PackageVersion Include="Microsoft.Bcl.Cryptography" Version="10.0.16" />`
:::

## Start it

One command starts everything: Postgres in a container with a persistent volume, the host under `dotnet watch`, the seed, codegen in watch mode and the front end's dev server.

```sh
dotnet aronia dev        # or: aspire run
```

The host listens on `http://localhost:5180`, with the admin at `/admin`, and the front end on `http://localhost:5181`. Open the front end. The page you see comes from `seed/plan.yaml`.

## Sign in

Leave `aronia dev` running, and in another terminal sign the CLI in to your local host. In development this uses the local developer identity, so there is no password:

```sh
dotnet aronia login
dotnet aronia doctor     # checks the setup, the sign-in included
```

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

- **The CLI says the token isn't valid.** You have a token from an earlier project on the same port. Run `dotnet aronia login` again, and `dotnet aronia login --agent` if an agent uses the CLI.
- **A port is taken.** Create the project with other ports: `dotnet new aronia -n Example --frontend astro --cms-port 5190 --web-port 5191`. Postgres takes `--pg-port` on `dotnet aronia dev`.

In the next part you add a content type of your own.
