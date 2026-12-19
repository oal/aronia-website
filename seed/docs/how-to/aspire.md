A project made with `dotnet new aronia` includes an Aspire AppHost alongside the host, so `aspire run` brings up the same local stack as `dotnet aronia dev`: PostgreSQL with a persistent volume, the host, the seed, codegen, and the front end, wired together with Aspire's dashboard for their logs, traces, and metrics. The resources come from `Aronia.Aspire.Hosting`. This guide explains how it works so you can change what the AppHost starts or add your own services alongside it.

This guide uses the project from [Create a project](aronia:$create-a-project), named `Example`. Use your own names in their place.

## Start it

You need Podman or Docker, as with `dotnet aronia dev`, unless the project uses [SQLite storage](aronia:$sqlite). Start the AppHost with the Aspire CLI, or with `dotnet run` if you don't have the CLI (the AppHost gets the dashboard from NuGet, so the CLI is optional):

```sh
aspire run
# or
dotnet run --project Example.AppHost
```

With Podman, set `ASPIRE_CONTAINER_RUNTIME=podman` first. The dashboard opens at the address in the AppHost's launch profile, `http://localhost:15180` in the template. The host listens on `http://localhost:5180`, and the front end, if your project has one, on `http://localhost:5181`.

## The template's AppHost

`Example.AppHost/AppHost.cs` depends on the front end you chose. With TanStack Start:

```csharp
var builder = DistributedApplication.CreateBuilder(args);

var aronia = builder.AddAronia<Projects.Example_Cms>("cms");

builder.AddViteApp("web", "../web")
    .WithNpm(install: true)
    .WithEndpoint("http", endpoint => endpoint.Port = aronia.WebPort)
    .WithAronia(aronia, site: "main");

builder.Build().Run();
```

With Astro, the front end is `builder.AddJavaScriptApp("web", "../web").WithNpm(install: true).WithHttpEndpoint(port: aronia.WebPort, env: "PORT")`, followed by the same `WithAronia`. With a Razor site, or with no front end, there is only the host, and codegen is off because there are no TypeScript types to write:

```csharp
builder.AddAronia<Projects.Example_Cms>("cms", new AroniaResourceOptions { Codegen = false });
```

`Projects.Example_Cms` is the class Aspire generates for the host project. A dotted project name becomes underscores: `Acme.Site` gives `Projects.Acme_Site_Cms`.

## What `AddAronia` adds

`builder.AddAronia<TProject>(name, options)` adds these resources, named after `name` (`cms` in the template):

| Resource | What it is |
|---|---|
| `cms-postgres` | A PostgreSQL container on the image tag `PostgresTag` (`18`), with a named volume `{AppHost name}-cms-pgdata` (`example-apphost-cms-pgdata` here) mounted at `/var/lib/postgresql`. Aspire generates its password and keeps it in the AppHost's user secrets, so the volume keeps working from run to run. |
| `cms-db` | Its database, `aronia`, given to the host as `ConnectionStrings:aronia`. |
| `cms` | The host project. It waits for the database and is ready when `/health/ready` responds. |
| `cms-tools` | `dotnet tool restore` in the project root, so the seed and codegen find the local `aronia` tool. Omitted when `Cli` is set, or when `Seed` and `Codegen` are both off. |
| `cms-seed` | `aronia seed` once the host is ready. |
| `cms-codegen` | `aronia codegen --watch`, which rewrites the front end's `aronia.gen.ts` when the model changes. |

On [SQLite storage](aronia:$sqlite) (`"storage": "sqlite"` under `dev` in `aronia.json`), `cms-postgres` and `cms-db` are omitted, and no container starts; the host opens its database file directly.

`AddAronia` also configures two settings on the host:

- `Aronia:Authoring:DevelopmentToken`: a development token, `aru_dev_` followed by a value generated on every run. The seed uses it, and the CLI on loopback signs in as the local developer without it.
- `Aronia:Media:BaseUrl`: the host's own endpoint, so asset URLs are absolute and a front end on another port can load them.

The seed runs from the project root on every start, with `ARONIA_AGENT=0`. It applies the plan named by `seed` in `aronia.json` through `plans.apply`, which changes only what drifted, so it repairs the seed content and leaves the rest alone. Run `dotnet aronia seed` yourself to apply it again without restarting.

### Options

`AroniaResourceOptions` changes what is added:

| Option | Default | What it does |
|---|---|---|
| `ProjectRoot` | The AppHost's parent folder | Where `aronia.json`, the seed plan, and the local tool manifest are. |
| `PostgresTag` | `18` | The `postgres` image tag. Aronia needs PostgreSQL 18 or later. |
| `Seed` | `true` | Apply the seed plan once the host is ready. |
| `Codegen` | `true` | Run `aronia codegen --watch`. |
| `Cli` | the local tool | The `aronia` executable the seed and codegen run with, absolute or relative to the project root, such as a CLI built from source. Without it, they run `dotnet aronia` after `dotnet tool restore`. |

```csharp
var aronia = builder.AddAronia<Projects.Example_Cms>("cms", new AroniaResourceOptions
{
    Seed = false,      // start from an empty database
    Codegen = false,
});
```

### What it returns

`AddAronia` returns an `AroniaResources`, for wiring other resources to the host:

| Member | What it is |
|---|---|
| `Host` | The host's resource builder: add environment variables or references to it. |
| `Database` | The database resource, for other services that need the connection string. Reading it throws on SQLite storage, which has none. |
| `Endpoint` | The host's `http` endpoint. |
| `WebPort` | The front end's port from `aronia.json` (see [Ports](#ports)). |
| `DevelopmentToken`, `DevelopmentTokenValue` | The token's generated value as a parameter, and the full token (`aru_dev_…`) in the format expected by the host and `ARONIA_TOKEN`. |
| `RevalidateSecret`, `RevalidateSecretValue` | The same for the revalidate webhook's secret (`whsec_…`). |
| `ProjectRoot` | The project root it read `aronia.json` from. |

For example, to give the host [vector search](aronia:$semantic-search) settings without putting them in `appsettings.json`:

```csharp
aronia.Host
    .WithEnvironment("Aronia__Search__Vector__Provider", "ollama")
    .WithEnvironment("Aronia__Search__Vector__Model", "nomic-embed-text")
    .WithEnvironment("Aronia__Search__Vector__Dimensions", "768");
```

## Ports

The ports live in `aronia.json`, where `dotnet aronia dev` and the CLI read them too:

```json
{
  "environments": {
    "local": { "url": "http://localhost:5180" }
  },
  "dev": { "host": "Example.Cms", "web": "web", "webPort": 5181 }
}
```

- **The host** listens on the port of `environments.local.url`, whatever its launch profile says. A URL that isn't on loopback is ignored, and the host keeps its launch profile's port.
- **The front end** gets `dev.webPort` (`5181` when omitted) as `aronia.WebPort`. Pass it to the front end's endpoint, as the template does, so the site's origin and preview address point to it.

To move a port, change `aronia.json`, and also the host's launch profile (for a plain `dotnet run`), `.mcp.json`, and the front end's fallback `ARONIA_URL`, which the template wrote with the same port. The dashboard's ports are in the AppHost's own launch profile. PostgreSQL's port is whatever Aspire picks: read the connection string from the `cms-db` resource in the dashboard.

## Wire a front end

`WithAronia` connects a front-end resource to the host:

```csharp
builder.AddViteApp("web", "../web")
    .WithNpm(install: true)
    .WithEndpoint("http", endpoint => endpoint.Port = aronia.WebPort)
    .WithAronia(aronia, site: "main");
```

The front end gets:

- `ARONIA_URL`: the host's endpoint, for its server-side reads.
- `ARONIA_REVALIDATE_SECRET`: the secret the revalidate webhook is signed with.
- `ASTRO_TELEMETRY_DISABLED=1`, which turns Astro's anonymous telemetry off; other front ends ignore it.
- `ARONIA_READ_TOKEN`, when you pass `readToken`.

It starts once the host is ready. The host gets:

- A [revalidate webhook](aronia:$webhooks) to the front end, `Aronia:Webhooks:Endpoints:{resource name}` with `Kind=revalidate`, posting to `{front end}/__aronia/revalidate` (`revalidatePath` changes the path).
- With `site`, that site's origin and preview address (`Aronia:Sites:{site}:Origin` and `:PreviewUrl`) are the front end's address, so canonical and `hreflang` links are absolute, and the admin's preview pane, MCP's preview links, and `dotnet aronia cs preview` open the front end's preview route. For a site with a host per locale, name the locale the endpoint serves too: `WithAronia(aronia, site: "main", locale: "en")` sets `Aronia:Sites:main:Locales:en:Origin` and `:PreviewUrl`. The other locales resolve by path until you configure separate origins for them. Without `site`, nothing previews at this front end.

A front end that serves [several sites](aronia:$sites) can only be one site's origin on one port. Pass `site` for one of them and give the others origins of their own in `appsettings.Development.json`, on names such as `docs.localhost` that reach the same front end (see [Add a second site](aronia:$add-a-site)).

`endpointName` names the front end's endpoint when it isn't `http`. To read with a read token instead of anonymously, pass it as a secret parameter:

```csharp
var readToken = builder.AddParameter("read-token", secret: true);

builder.AddViteApp("web", "../web")
    .WithNpm(install: true)
    .WithEndpoint("http", endpoint => endpoint.Port = aronia.WebPort)
    .WithAronia(aronia, readToken: readToken, site: "main");
```

Make the token with `dotnet aronia op tokens.create kind=read name=web site=main`, and give Aspire its value as the `read-token` parameter (in the AppHost's user secrets, under `Parameters:read-token`).

Each wired front end gets its own webhook, keyed by its resource name, so multiple front ends can revalidate independently.

## Sign in through an identity provider

The host's remote MCP server (`/mcp`) signs the local developer in by default. To sign users in through an OpenID Connect provider instead, specify its issuer and the registered client ID:

```csharp
var aronia = builder.AddAronia<Projects.Example_Cms>("cms")
    .WithOidc("https://login.example.com", "aronia", builder.AddParameter("oidc-secret", secret: true));
```

That sets `Aronia:Identity:Oidc:Authority`, `ClientId`, and, when you pass the secret parameter, `ClientSecret` on the host. See [Security](aronia:$security) for what the provider's users can then do.

## Compared with `dotnet aronia dev`

Both read the same `aronia.json` and start the same pieces, so either works for day-to-day development. They differ in a few ways:

| | `aspire run` | `dotnet aronia dev` |
|---|---|---|
| Needs | The AppHost project | Only the CLI |
| PostgreSQL | Container `cms-postgres` on a port Aspire picks; volume `{AppHost name}-cms-pgdata` | Container `aronia-dev-{folder}` on `127.0.0.1:55432` (`--pg-port`); volume `aronia-dev-{folder}-pgdata` |
| The host | An Aspire project resource | `dotnet watch`, which applies code changes as you save (hot reload, or a restart) |
| Front end | Whatever resource you add with `WithAronia` | `npm run dev` in `dev.web`, after `npm install` when needed (`--no-web` skips it) |
| Site origin and preview address | `WithAronia(…, site:)` | Set for a model with exactly one site |
| Codegen | `Codegen` option | When `aronia.json` has `codegen.output` |
| Agent skill | Not touched | Keeps `.claude/skills/aronia` in step with the host when it is there and unedited |
| Output | The dashboard: logs, traces, and metrics per resource | One terminal, each process's lines prefixed (`[host]`, `[web]`) |

The two keep their PostgreSQL data in different volumes, so entries you create under one aren't in the other. The seed content appears in both. With SQLite storage there is no container in either, and both use the host's own database file, so run only one at a time. Ctrl+C stops either one and keeps its volume.

Choose Aspire when you want the dashboard, or when your application has other services (a queue, a second API) that should start alongside Aronia: add them to the same AppHost. Choose `dotnet aronia dev` when you'd rather not have an AppHost, or want code changes applied as you save.
