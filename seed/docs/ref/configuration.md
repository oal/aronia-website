Aronia binds configuration from ASP.NET Core's standard providers (`appsettings.json`, environment variables with `__` separators, and user secrets) under the `Aronia` section. Configuration is validated at startup so misconfigurations fail fast rather than silently degrading in production.

## Core host (`Aronia`)

| Key | Default | Purpose |
|---|---|---|
| `ConnectionStrings:aronia` | *(required)* | PostgreSQL connection string passed to `UsePostgres(...)`. |
| `Aronia:Environment` | From ASP.NET Core environment | One of `development`, `test`, `staging`, or `production`; any other value stops the host from starting. Unset, it follows the ASP.NET Core environment: `Development`, `Staging`, `Test` or `Testing` map to their kind, and any other name to `production`. |
| `Aronia:EnvironmentName` | Same as `Environment` | Distinct environment identifier (lowercase letters, digits, hyphens) stamped into the database to detect restored copies. |
| `Aronia:Roles` | `"web,worker"` | Comma-separated process roles: `web` (HTTP surfaces) and `worker` (background loops), or `site` alone for a read-only `Aronia.Razor` front-end host. |
| `Aronia:Authoring:DevelopmentToken` | `null` | Loopback-only bearer token (min 16 chars) signing in as the local developer. Rejected at startup outside `development`. |
| `Aronia:Worker:ScheduledPublishingInterval` | `00:00:05` | Polling interval for due scheduled changesets when no `NOTIFY` wake-up arrives. |
| `Aronia:Worker:RunInterval` | `00:00:02` | Polling interval for chunked plan and migration runs. |
| `Aronia:Worker:SearchIndexInterval` | `00:00:02` | Polling interval for the full-text search indexer. |
| `Aronia:Plans:DryRunStepLimit` | `500` | Maximum steps applied in a single transaction (and eligible for dry run); larger [plans](aronia:$plans) run in chunks. |
| `Aronia:Plans:ChunkSize` | `100` | Steps per transaction during a chunked plan run. |

## Sites (`Aronia:Sites:{site}`)

Hostnames live strictly in environment configuration, never in the database or model code (see [Pages and routes](aronia:$routes)):

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Sites:{site}:Origin` | `null` | Canonical public origin (`https://www.example.com`, no path). Used for absolute URLs, sitemaps, canonicals, and `GET /api/query/v1/resolve?url=`. |
| `Aronia:Sites:{site}:Aliases` | `[]` | Secondary hostnames (e.g. `example.com`) that `resolve?url=` redirects with `308` to `Origin`. Requires `Origin`. |
| `Aronia:Sites:{site}:Indexable` | `true` in `production`, `false` elsewhere | Controls `robots.txt` and `<meta name="robots" content="noindex">` in front ends so staging and preview copies stay out of search engines. |
| `Aronia:Sites:{site}:Locales:{locale}:Origin` | `null` | Per-locale origin for sites using `UrlStrategy.HostPerLocale` (replaces the site-level `Origin`). |
| `Aronia:Sites:{site}:Locales:{locale}:Aliases` | `[]` | Per-locale alias hostnames redirecting to that locale's origin. |

## Identity and OAuth (`Aronia:Identity`)

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Identity:Issuer` | Request host in dev; **required** elsewhere | Public base URL of the CMS host (`https://cms.example.com`). Used for OAuth metadata, passkey relying party, and invitation/recovery links. |
| `Aronia:Identity:BuiltInUsers` | `true` | Enable built-in passkey users and email invitations. Set `false` for OIDC-only installations. |
| `Aronia:Identity:Passwords` | `false` | Allow passwords alongside passkeys for built-in users (min 12 chars, PBKDF2-SHA512, lockout after 5 failures). |
| `Aronia:Identity:SessionCookie` | `aronia_session` (`aronia_session_{port}` in development) | Name of the sign-in session cookie, used as given in every environment. When unset, development on a port other than 80 or 443 adds the port, so two hosts on one machine don't sign each other out (browsers keep cookies per host name, not per port). A `__Host-` or `__Secure-` prefix and the names of Aronia's other cookies are refused. A name is no security boundary: anything served on the same host name can read the cookie. |
| `Aronia:Identity:AccessTokenLifetime` | `01:00:00` | Lifetime of OAuth access tokens (`aro_…`). |
| `Aronia:Identity:RefreshTokenLifetime` | `30.00:00:00` | Idle lifetime of rotating refresh tokens (`aror_…`). |
| `Aronia:Identity:MaxConnectionLifetime` | `90.00:00:00` | Maximum lifetime of an OAuth connection before re-consent. |
| `Aronia:Identity:InvitationLifetime` | `7.00:00:00` | Lifetime of emailed invitation links. |
| `Aronia:Identity:RecoveryLifetime` | `01:00:00` | Lifetime of emailed recovery links. |
| `Aronia:Identity:HandedLinkLifetime` | `1.00:00:00` | Lifetime of links printed via `--link` or the server `recovery-link` command. |
| `Aronia:Identity:Recovery:AllowLinkedUsers` | `false` | Whether users linked to an OIDC provider may register a passkey via email recovery. |
| `Aronia:Identity:Registration:Enabled` | `true` | Serve `POST /oauth/register` for dynamic MCP client registration. |
| `Aronia:Identity:Registration:RedirectHosts` | `[]` | Extra HTTPS hosts (`claude.ai`, `*.example.com`) or app schemes allowed for dynamically registered clients beyond loopback. |

### OIDC providers (`Aronia:Identity:Providers:{name}`)

Configure one or more OpenID Connect providers (each gets callback `/oauth/callback/{name}`; the legacy single-provider key `Aronia:Identity:Oidc` uses `/oauth/callback`):

| Key | Default | Purpose |
|---|---|---|
| `Authority`, `ClientId`, `ClientSecret` | `null` | Provider issuer URL and client credentials. |
| `Scopes` | `"openid profile email"` | Space-separated OIDC scopes. |
| `DisplayName` | Provider host | Button label on the sign-in page. |
| `Provisioning` | `true` | Just-in-time user creation on first sign-in. |
| `TrustEmailWithoutVerification` | `false` | Trust `email` when `email_verified` is omitted (only for single-tenant directories such as Entra ID). |
| `LinkByEmail` | `false` | Automatically link sign-ins by trusted email to existing users who already have another sign-in method. |
| `RoleClaim`, `RoleMappings` | `null`, `{}` | Map an ID token claim (such as `roles` or `groups`) to Aronia roles on every sign-in. |
| `StepUpAmr`, `StepUpAcr`, `StepUpAnySignIn` | `["mfa"]`, `[]`, `false` | Control which fresh provider sign-ins satisfy approval step-up checks. |

## Access and approvals (`Aronia:Access`, `Aronia:Approvals`)

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Access:Roles:{name}` | Built-in: `admin`, `editor`, `author`, `viewer` | Define additional roles as arrays of permission names (e.g. `content.read`, `content.write`, `content.publish`). |
| `Aronia:Access:Grants:{name}:User` | Key `{name}` | User email (lowercase) or subject, or `system:{handlerOrJob}` for code actors. Use a plain key name when setting via environment variables (`Aronia__Access__Grants__owner__User`). |
| `Aronia:Access:Grants:{name}:Roles` | `[]` | Roles granted to the user from configuration. |
| `Aronia:Approvals:Required` | `false` | Require human approval for every changeset publish and schedule. |
| `Aronia:Approvals:FourEyes` | `false` | Prevent anyone who authored edits in a changeset (directly or via an agent) from approving it. |
| `Aronia:Approvals:StepUpWindow` | `00:10:00` | How recent a passkey or MFA step-up must be to approve changesets, destructive schema plans, or browser-minted tokens. |
| `Aronia:Approvals:AgentChangesets` | `false` | Require approval on any changeset an agent wrote to, even when a human editor publishes it. |
| `Aronia:Approvals:Clients` | `["agent"]` in `production`, `[]` elsewhere | Client kinds (`agent`, `service`, `person`) that require approval to publish. |
| `Aronia:Approvals:Sites`, `Types` | `[]` | Require approval whenever a changeset touches entries in these sites or content types. |

## Reverse proxy and rate limits

| Key | Default | Purpose |
|---|---|---|
| `Aronia:ForwardedHeaders:KnownProxies` | `[]` | Exact IP addresses of trusted reverse proxies allowed to supply `X-Forwarded-For` and `X-Forwarded-Proto`. |
| `Aronia:ForwardedHeaders:KnownNetworks` | `[]` | Trusted proxy CIDR ranges (for example `10.0.2.0/24` or `172.20.0.0/14`). |
| `Aronia:RateLimits:Enabled` | `false` in `development`, `true` elsewhere | Enable per-actor, per-client, and per-network rate limiting. |
| `Aronia:RateLimits:Window` | `00:01:00` | Fixed rate-limit window duration. |
| `Aronia:RateLimits:ExemptLoopback` | `true` in `development`, `false` elsewhere | Exempt direct loopback calls (requests carrying unapplied forwarding headers are never exempt). |
| `Aronia:RateLimits:ExemptNetworks` | `[]` | CIDR ranges whose requests aren't rate-limited at all (such as internal SSR front-end servers). |
| `Aronia:RateLimits:{Policy}` | Built-in defaults | Override `PerActor`, `PerClient`, `PerNetwork`, `PerPrefix`, or `PerHost` for `Query`, `GraphQL`, `Authoring`, `Identity`, `Mcp`, `Search`, and `Cimd` (`Cimd` has only `PerHost`, default `30`). |
| `Aronia:RateLimits:MaxKeys` | `100000` | Keys a policy counts exactly; past it, new keys share `OverflowBuckets` counters by hash. |
| `Aronia:RateLimits:OverflowBuckets` | `4096` | Shared counters for keys past `MaxKeys` (collisions only make a limit stricter). |
| `Aronia:RateLimits:PrefixFactor` | `16` | A network prefix's (IPv4 /24, IPv6 /48) default limit as a multiple of the per-network one. |

## Email (`Aronia:Email`)

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Email:From` | `null` | Sender address (`Aronia <no-reply@example.com>`). Required when using SMTP. |
| `Aronia:Email:Sender` | `smtp` if `Smtp:Host` is set, else `development` in dev, else none | Explicit sender override (`smtp` or `development`). |
| `Aronia:Email:Directory` | `null` | Directory where the development sender writes `.eml` files. |
| `Aronia:Email:Smtp:Host`, `Port`, `Security`, `UserName`, `Password`, `Timeout` | `null`, `587`, `"auto"`, `null`, `null`, `00:00:30` | SMTP relay settings (`Security`: `auto`, `starttls`, `tls`, or `none`). |

## Query API, caching, preview, and GraphQL

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Query:DefaultLimit`, `MaxLimit` | `50`, `500` | Default and maximum page sizes for listings and trees. |
| `Aronia:Query:StatementTimeout` | `00:00:05` | PostgreSQL `statement_timeout` for Query API reads (`0` disables). |
| `Aronia:Query:MaxWhereTerms`, `MaxRequestBytes` | `1000`, `65536` | Upper bounds on `where` filter terms and `POST` body size (`batch` / GraphQL). |
| `Aronia:Query:PrivateSites` | `[]` | Site IDs that require a read token (`arr_…`) on the [Query API](aronia:$query-api). |
| `Aronia:Query:BatchConcurrency`, `OverlayLimit`, `TreeBudget` | `4`, `200`, `2000` | Concurrency for batched sub-queries, max overlapping entries merged in preview stacks, and hidden-page scan budget in trees. |
| `Aronia:Query:PreviewStreamsPerToken`, `PreviewStreams` | `4`, `200` | SSE `/preview/stream` connection limits per token and per replica. |
| `Aronia:Cache:TagHeader` | `"Cache-Tag"` | Response header carrying cache tags (for example `Surrogate-Key` for Fastly). |
| `Aronia:Cache:MaxTags` | `200` | Maximum tags per response before collapsing to `s:{site}`. |
| `Aronia:Cache:SharedMaxAge`, `StaleWhileRevalidate` | `60`, `300` | `s-maxage` and `stale-while-revalidate` seconds for public Query API responses. |
| `Aronia:Preview:Stega` | `true` | Allow `Aronia-Stega: 1` click-to-edit markers on preview reads. |
| `Aronia:GraphQL:Sites:{site}:AdHoc` | `false` | Permit ad-hoc [GraphQL](aronia:$graphql) queries outside development when presenting a read or preview token. |

## Media and blob storage

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Media:BaseUrl` | `null` | Optional CDN or separate asset origin prepended to asset URLs. |
| `Aronia:Media:MaxImageBytes`, `MaxVideoBytes`, `MaxAudioBytes`, `MaxFileBytes` | `30 MB`, `1 GB`, `200 MB`, `100 MB` | Upload size caps per asset kind. |
| `Aronia:Media:MaxPixels`, `MaxDimension`, `MaxDecodedBytes` | `64000000`, `8192`, `536870912` | Decode and output dimension safeguards (checked from headers before decoding). |
| `Aronia:Media:Widths`, `DefaultQuality` | `[64..3840]`, `80` | Allowed unsigned width buckets and default encoding quality. |
| `Aronia:Media:MaxConcurrentTransforms`, `LibvipsThreads` | CPU count, auto | Image transform parallelism (see [Run Aronia on a small server](aronia:$small-server)). |
| `Aronia:Media:BlobGracePeriod`, `TransformCacheRetention` | `1 day`, `30 days` | Retention before unreferenced blobs and cached transforms are collected. |
| `Aronia:Blobs:S3:*` | — | `Aronia.Blobs.S3`: `Bucket` (required), `Prefix`, `Region`, `ServiceUrl`, `ForcePathStyle`, `AccessKey`, `SecretKey`, `CreateBucket`, `PartSize` (16 MiB). |
| `Aronia:Blobs:Azure:*` | — | `Aronia.Blobs.Azure`: `Container` (required), `ConnectionString` or `ServiceUri` (`DefaultAzureCredential`), `Prefix`, `CreateContainer`, `BlockSize` (8 MiB). |

## Platform surfaces

| Section | Key settings & defaults |
|---|---|
| `Aronia:Admin` | `PreviewUrl` (template with `{token}` for the admin preview pane), `Origin` (CMS origin when separate from `Identity:Issuer`). |
| `Aronia:Mcp` | `PreviewUrl` (template with `{token}` returned by MCP preview tools), `Instructions` (extra guidance appended to MCP server instructions). |
| `Aronia:Jobs` | `Enabled` (`true`), `Interval` (`15s`), `Lease` (`1m`), `MaxConcurrent` (`4`). |
| `Aronia:EventHandlers` | `Enabled` (`true`), `Interval` (`5s`), `BatchSize` (`100`), `SlowAfter` (`5s`). |
| `Aronia:Webhooks` | `AllowPrivateTargets` (dev only by default), `MaxAttempts` (`8`), `FailureThreshold` (`20`), `FailurePeriod` (`24h`), `Timeout` (`10s`), `MaxTagsPerDelivery` (`250`), `Endpoints:{name}` (static config-defined webhooks). |
| `Aronia:Search:Vector` | `Provider` (`"openai"` or `"ollama"`), `Endpoint`, `ApiKey`, `Model` (required), `Dimensions` (1–2000, required), `BatchSize` (`64`), `ChunkCharacters` (`1500`), `MaxQueryEmbeddingsPerMinute` (`120`), `QueryCacheSize` (`1024`). |
| `Aronia:Sync` | `Sources:{name}:{Url, Token, ReadToken, AllowPrivateNetworks}`, `PageSize` (`100`), `RequireScrub` (`true` outside dev), `Timeout` (`30s`). |
| `Aronia:Retention` | `DraftEvents` (`90d`), `DraftCheckpoints` (`90d`), `WebhookDeliveries` (`30d`), `JobRuns` (`30d`). |
| `Aronia:History` | `AutosaveInterval` (`10m`; `0` disables autosave checkpoints). |
| `Aronia:Leases` | `RenewInterval` (`30s`), `Lifetime` (`2m`), `Blocking` (`false` — advisory by default). |
| `Aronia:RichText` | `MaxNodes` (`50000` rich-text nodes per entry part). |

## Project configuration (`aronia.json`) and CLI variables

`aronia.json` lives at the root of your repository, holds no secrets, and is committed to git:

```json
{
  "environments": {
    "local": { "url": "http://localhost:5280" },
    "production": { "url": "https://cms.example.com" }
  },
  "model": "MySite.Model",
  "seed": "seed/plan.yaml",
  "preview": { "url": "http://localhost:5280/__aronia/preview?path=/#token={token}" },
  "dev": { "host": "MySite.Cms", "web": "web", "webPort": 5181 },
  "codegen": {
    "output": "web/src/aronia.gen.ts",
    "graphql": { "documents": ["web/src/**/*.ts"] }
  }
}
```

The [CLI](aronia:$cli) also reads three environment variables:

- `ARONIA_ENV` — Default environment name from `aronia.json` (or a host URL) when `--env` is omitted.
- `ARONIA_TOKEN` — Bearer token used for CI or scripts, overriding stored sign-ins.
- `ARONIA_AGENT` — Set to `1` to force agent mode (agent token and per-client changeset) or `0` to force personal mode even when running inside a coding-agent environment.
