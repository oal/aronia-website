An Aronia deployment needs two things in production: PostgreSQL 18 and somewhere to store blobs (S3-compatible storage, Azure Blob Storage, or a persistent disk on a single server). No Redis, message broker, or separate search cluster is required. A small site in one process can [use a SQLite file](aronia:$sqlite) instead of PostgreSQL.

This guide covers the configuration every production deployment needs. If you are deploying to a memory-constrained VPS or container, follow up with [Run Aronia on a small server](aronia:$small-server). A headless host can also be [published with native AOT](aronia:$native-aot), for a faster start and a smaller image. To move to a new version later, see [Upgrade Aronia](aronia:$upgrading).

## 1. Set the environment and public issuer

Outside development, Aronia refuses to start without `Aronia:Identity:Issuer` so that OAuth metadata, passkey relying-party checks, and invitation links never depend on an untrusted `Host` header:

```text
Aronia__Environment=production
Aronia__Identity__Issuer=https://cms.example.com
```

If you run separate staging or QA environments, give each a distinct `Aronia:Environment` (`staging` or `test`) and optionally `Aronia:EnvironmentName` (for example `staging-eu`). Aronia stamps that identity into the database on first startup. Restoring a production backup into staging puts the copy in **restored mode** until you run `dotnet aronia env adopt`. In restored mode, the host holds back outbound webhooks, event handlers, jobs, emails, the embedding provider, and sync's blob fall-through. A host configured as `production` never holds them back. See [Back up, restore, and copy production to staging](aronia:$backups).

## 2. Configure site origins and indexability

Site hostnames always live in environment configuration rather than in code or the database:

```text
Aronia__Sites__main__Origin=https://www.example.com
Aronia__Sites__main__Aliases__0=example.com
Aronia__Sites__main__Indexable=true
```

- `Origin` is the canonical public origin used for absolute URLs, `sitemap.xml`, canonical links, and `GET /api/query/v1/resolve?url=`.
- `Aliases` redirect to `Origin` with `308 Permanent Redirect`.
- `Indexable` defaults to `true` only when `Aronia:Environment=production` and `false` everywhere else, so staging sites emit `noindex` and disallow crawling automatically.

For sites using `UrlStrategy.HostPerLocale`, configure origins per locale instead (`Aronia__Sites__main__Locales__en__Origin=https://www.example.com` and `…__nb__Origin=https://www.example.no`).

## 3. Trust your reverse proxy

Aronia's rate limits and sign-in throttles key on the client's IP address. Behind Traefik, nginx, Caddy, or a cloud load balancer, declare the proxy's address or network so Aronia applies `X-Forwarded-For` and `X-Forwarded-Proto` from it and from nowhere else:

```text
Aronia__ForwardedHeaders__KnownProxies__0=10.0.0.10
Aronia__ForwardedHeaders__KnownNetworks__0=172.20.0.0/14
```

:::callout{tone=warning title="Do not use ASPNETCORE_FORWARDEDHEADERS_ENABLED=true"}
ASP.NET Core's blanket `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` clears known proxies and trusts `X-Forwarded-For` from any caller, allowing clients who can reach the container to spoof IP addresses past rate limits and throttles. Use `Aronia:ForwardedHeaders` instead.
:::

Behind a CDN as well, see [Put a CDN in front](aronia:$cdn) to keep visitors' real IP addresses and purge cached pages on publish.

## 4. Choose blob storage

In `Program.cs`, swap local disk storage for object storage whenever you run more than one replica or ephemeral containers:

```csharp
// S3 or S3-compatible (R2, MinIO, DigitalOcean Spaces) — package Aronia.Blobs.S3
cms.UseS3Blobs();

// Azure Blob Storage — package Aronia.Blobs.Azure
cms.UseAzureBlobs();
```

Configure `Aronia:Blobs:S3` (at minimum `Bucket`, using IAM roles or `ServiceUrl`/`AccessKey`/`SecretKey`) or `Aronia:Blobs:Azure` (`Container` plus `ServiceUri` for Managed Identity or `ConnectionString`). On a single-node Docker host, `UseFileSystemBlobs("/data/blobs")` mounted on a persistent volume works out of the box.

For the package setup, the permissions the bucket needs, and moving existing files off the disk, see [Store uploads in S3 or Azure Blob Storage](aronia:$blob-storage).

ASP.NET Core Data Protection keys and cursor signing keys are automatically persisted in the database, so sessions and preview grants survive restarts and work across replicas with no extra setup.

## 5. Bootstrap the first administrator

Grant the initial administrator role in configuration using a plain grant key (Kubernetes and some shells reject `@` in environment variable names):

```text
Aronia__Access__Grants__owner__User=admin@example.com
Aronia__Access__Grants__owner__Roles__0=admin
```

Next, set up the administrator's first passkey:

- **Without SMTP:** Run the host's `recovery-link` command inside the container to print a single-use passkey registration link (valid for 24 hours):
  ```sh
  docker exec <cms container> dotnet MySite.Cms.dll recovery-link admin@example.com
  ```
  Open the printed URL in your browser to register a passkey. On [SQLite storage](aronia:$sqlite), stop the host before you run the command, since only one process can open the database. You can invite teammates later from `/admin` → People or with `dotnet aronia users invite teammate@example.com --role editor --link`.
- **With SMTP:** Configure `Aronia:Email:From` and `Aronia:Email:Smtp:*` (`Host`, `Port`, `UserName`, `Password`). Visit `/admin`, request a recovery link for `admin@example.com`, and follow the emailed link.
- **For CI or scripts:** Once signed in, create a personal access token with `dotnet aronia token create ci`, or an OAuth service client with `dotnet aronia clients create ci --role editor`. To print a token on the server before anyone has signed in, add a custom command to `Program.cs`, like `recovery-link`, that calls `app.Services.IssueUserTokenAsync(userId, name, scopes)`.

For enterprise SSO, configure an OIDC provider under `Aronia:Identity:Providers:{name}` and optionally set `Aronia:Identity:BuiltInUsers=false` for OIDC-only sign-in. See the [Configuration reference](aronia:$configuration) for all identity and approval options, and [Sign in with your identity provider](aronia:$sso) for a walkthrough.

## 6. Wire up preview and front-end revalidation

Each site is previewed at its **preview address**: by default its origin (`Aronia:Sites:{site}:Origin`) with the standard route, `https://www.example.com/__aronia/preview?path=/#token={token}`. The admin's preview pane, MCP's preview links, `dotnet aronia cs preview`, and the assistant all open it. Set `Aronia:Sites:{site}:PreviewUrl` only when previews run somewhere other than the site's origin (see [Live preview](aronia:$preview)).

- **In-process Razor (`Aronia.Razor`):** Preview and click-to-edit work on the host with nothing to set: the site's origin is where it is previewed.
- **Headless front end (Astro, TanStack Start, React):**
  1. Make sure the site's `Origin` is the front end's address, so previews open there. If the front end that serves previews has another address, set `Aronia:Sites:{site}:PreviewUrl` to it (`https://preview.example.com`).
  2. Register a revalidation webhook pointing at `https://www.example.com/__aronia/revalidate` (`dotnet aronia webhooks create revalidate --kind revalidate --url https://www.example.com/__aronia/revalidate`) and pass the printed signing secret to the front end as `ARONIA_REVALIDATE_SECRET`.
  3. If your front end makes server-side calls to the Query API from a fixed IP range, add that range to `Aronia:RateLimits:ExemptNetworks` or authenticate those reads with a read token (`arr_…`).
  4. If you use GraphQL, run `dotnet aronia graphql register` in your deployment pipeline before rolling out the new front end.

## 7. Split roles when scaling (optional)

By default a single container runs both `web` and `worker` (`Aronia:Roles=web,worker`). You can split responsibilities across deployments using the same image (not with [SQLite storage](aronia:$sqlite), where one process has every role):

| Setting | What it runs |
|---|---|
| `Aronia__Roles=web` | Horizontally scaled API, admin, and Razor rendering pods without background worker loops. |
| `Aronia__Roles=worker` | Dedicated background worker for scheduled publishes, chunked plan runs, event handlers, webhooks, jobs, and search indexing. |
| `Aronia__Roles=site` | Read-only `Aronia.Razor` front-end host that serves only the public website (no `/admin`, `/api`, or `/mcp`) and can connect with a read-only PostgreSQL user. See [Serve the site from site-only hosts](aronia:$site-only-hosts). |

## 8. Verify the deployment

1. Check readiness via the built-in health probes:
   - `GET /health/live`: Process is alive.
   - `GET /health/ready`: Startup completed, the database is reachable, the schema is applied, and no event consumer lags behind. It returns `503` while any of these fails, including when a consumer's oldest pending event is older than `Aronia:Health:MaxOutboxLag` (10 minutes by default). A consumer that waits on an outside service, such as a vector indexer calling its embedding provider, only reports degraded and stays ready.
2. Run the diagnostic check from your workstation against the deployed environment:
   ```sh
   dotnet aronia login --env production
   dotnet aronia doctor --env production
   ```
   `doctor` verifies reachability, sign-in, schema status, site origins, event-consumer lag, parked handler failures, and preview URLs.

For a complete working Docker Compose setup running Postgres 18 and an `Aronia.Razor` host behind a reverse proxy on the same machine, see [the example `docker-compose.yml` in this site's repository](https://github.com/oal/aronia-website/blob/main/docker-compose.yml).
