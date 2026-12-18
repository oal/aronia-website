Aronia binds configuration from ASP.NET Core's standard providers (`appsettings.json`, environment variables with `__` separators, and user secrets) under the `Aronia` section. Configuration is validated at startup so misconfigurations fail fast rather than silently degrading in production.

## Core host (`Aronia`)

| Key | Default | Purpose |
|---|---|---|
| `ConnectionStrings:aronia` | *(required with PostgreSQL)* | PostgreSQL connection string passed to `UsePostgres(...)`. |
| `Aronia:Environment` | From ASP.NET Core environment | One of `development`, `test`, `staging`, or `production`; any other value stops the host from starting. Unset, it follows the ASP.NET Core environment: `Development`, `Staging`, `Test`, or `Testing` map to their kind, and any other name to `production`. |
| `Aronia:EnvironmentName` | Same as `Environment` | Distinct environment identifier (lowercase letters, digits, hyphens) stamped into the database to detect restored copies. |
| `Aronia:Roles` | `"web,worker"` | Comma-separated process roles: `web` (HTTP surfaces) and `worker` (background loops), or `site` alone for a read-only `Aronia.Razor` front-end host. |
| `Aronia:Authoring:DevelopmentToken` | `null` | Loopback-only bearer token (min 16 chars) signing in as the local developer. Rejected at startup outside `development`. |
| `Aronia:Worker:ScheduledPublishingInterval` | `00:00:05` | Polling interval for due scheduled changesets when nothing wakes the worker sooner. |
| `Aronia:Worker:RunInterval` | `00:00:02` | Polling interval for chunked plan and migration runs. |
| `Aronia:Worker:SearchIndexInterval` | `00:00:02` | Polling interval for the full-text search indexer. |
| `Aronia:Plans:DryRunStepLimit` | `500` | Maximum steps applied in a single transaction (and eligible for dry run); larger [plans](aronia:$plans) run in chunks. |
| `Aronia:Plans:ChunkSize` | `100` | Steps per transaction during a chunked plan run. |
| `Aronia:Health:MaxOutboxLag` | `00:10:00` | How old an event consumer's oldest pending event can be. Past it, `/health/ready` reports unhealthy and names the lagging consumers. A consumer that waits on something outside the host (an advisory one, such as a vector indexer calling its provider) only reports degraded, which stays ready. |

### PostgreSQL storage options

`UsePostgres(connectionString, options => …)` takes these options in code. They aren't read from configuration:

| Option | Default | Purpose |
|---|---|---|
| `Schema` | `"aronia"` | The PostgreSQL schema Aronia's tables live in, so the host app can keep its own tables alongside them. |
| `MaxConnections` | The connection string's `Maximum Pool Size` if it sets one, else 6 per processor (at least 10, at most 65) | Pooled connections this process opens in total, split between Query API reads (most) and operations (about a quarter, at least 2). The default leaves room under PostgreSQL's default `max_connections` of 100. Idle connections close after a minute unless the connection string sets `Connection Idle Lifetime`. |

### Storage (`Aronia:Storage`)

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Storage:AllowNewerDatabase` | `false` | Starts the host on a database that a newer version of Aronia has migrated, logging a warning once per host, instead of refusing to. See [Upgrade Aronia](aronia:$upgrading). |
| `Aronia:Storage:EntriesWait` | `00:00:30` | How long a write waits for the entries lock before returning `entriesBusy` with `Retry-After: 5`. Added in 0.1.0-preview.10. |

### SQLite storage options (`Aronia:Storage:Sqlite`)

For a host that calls `UseSqlite(path)` ([Keep a small site in SQLite](aronia:$sqlite)). What you set in code, with `UseSqlite(path, options => …)`, wins over configuration:

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Storage:Sqlite:Durability` | `Full` | `Full`: a confirmed write survives a power cut. `Normal`: a power cut can undo the last seconds of writes, and the file stays sound. For disks where each commit is slow. |
| `Aronia:Storage:Sqlite:MaxConnections` | `16` | Sessions open at once, with as many concurrent reads. At least 2. |
| `Aronia:Storage:Sqlite:LockTimeout` | `00:00:45` | How long startup waits for the old host to let go of the file. |
| `Aronia:Storage:Sqlite:Backup:Schedule` | `45 2 * * *` (UTC); off in `development` | When `storage.backup` runs: a cron expression, an interval such as `12h`, or `off`. |
| `Aronia:Storage:Sqlite:Backup:Folder` | `backups` next to the database | Where the copies go. Give each site its own folder. |
| `Aronia:Storage:Sqlite:Backup:Keep` | `7` | How many copies are kept. |

## Sites (`Aronia:Sites:{site}`)

Hostnames and preview addresses live strictly in environment configuration, never in the database or model code (see [Pages and routes](aronia:$routes) and [Sites](aronia:$sites)). Each site the host serves (`AddSite<T>()`) has its own keys, under its ID:

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Sites:{site}:Origin` | `null` | Canonical public origin (`https://www.example.com`, no path). Used for absolute URLs, sitemaps, canonicals, and `GET /api/query/v1/resolve?url=`. |
| `Aronia:Sites:{site}:Aliases` | `[]` | Secondary hostnames (e.g. `example.com`) that `resolve?url=` redirects with `308` to `Origin`. Requires `Origin`. |
| `Aronia:Sites:{site}:Indexable` | `true` in `production`, `false` elsewhere | Controls `robots.txt` and `<meta name="robots" content="noindex">` in front ends so staging and preview copies stay out of search engines. |
| `Aronia:Sites:{site}:PreviewUrl` | The site's `Origin` with `/__aronia/preview?path=/#token={token}` | Where the site is [previewed](aronia:$preview): the admin's preview pane and full screen, `preview.createToken`'s `url`, MCP's `preview_link`, `dotnet aronia cs preview`, and the assistant all open it. Either an origin (`https://preview.example.com`), to which the standard route `/__aronia/preview?path=/#token={token}` is added, or an `http`/`https` URL with `{token}` where the preview token goes (`https://preview.example.com/preview#token={token}`). Set it only when the site is previewed somewhere other than its origin. Without it and without an `Origin`, a Razor site the host renders itself previews on the CMS's address, and any other site has no preview (the admin says so). |
| `Aronia:Sites:{site}:Locales:{locale}:Origin` | `null` | Per-locale origin for sites using `UrlStrategy.HostPerLocale` (replaces the site-level `Origin`). |
| `Aronia:Sites:{site}:Locales:{locale}:Aliases` | `[]` | Per-locale alias hostnames redirecting to that locale's origin. |
| `Aronia:Sites:{site}:Locales:{locale}:PreviewUrl` | The site's `PreviewUrl`, else the locale's `Origin` with the standard route | Where the locale is previewed, on a `HostPerLocale` site only. The same forms as the site's. |

The host stops at startup on a setting it can't use: an origin with a path, an alias without an origin, a host name given to two sites, a site the host doesn't serve, a key a site doesn't take (a typo), `Locales` on a site without a host per locale, a `PreviewUrl` that is neither an origin nor a URL with `{token}`, and the removed `Aronia:Admin:PreviewUrl` and `Aronia:Mcp:PreviewUrl`. `GET /api/authoring/v1/sites` (`sites.list`) shows what each site resolved to, its `preview` included, and the admin shows the same under **Settings → Sites**.

## Identity and OAuth (`Aronia:Identity`)

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Identity:Issuer` | Request host in dev; **required** elsewhere | Public base URL of the CMS host (`https://cms.example.com`). Used for OAuth metadata, passkey relying party, and invitation/recovery links. |
| `Aronia:Identity:BuiltInUsers` | `true` | Enable built-in passkey users and email invitations. Set `false` for OIDC-only installations. |
| `Aronia:Identity:Passwords` | `false` | Allow passwords alongside passkeys for built-in users (min 12 chars, PBKDF2-SHA512, lockout after 5 failures). |
| `Aronia:Identity:SessionCookie` | `aronia_session` (`aronia_session_{port}` in development) | Name of the sign-in session cookie, used as given in every environment. When unset, development on a port other than 80 or 443 adds the port, so two hosts on one machine don't sign each other out (browsers keep cookies per hostname, not per port). A `__Host-` or `__Secure-` prefix and the names of Aronia's other cookies are refused. A name is no security boundary: anything served on the same hostname can read the cookie. |
| `Aronia:Identity:AccessTokenLifetime` | `01:00:00` | Lifetime of OAuth access tokens (`aro_…`). |
| `Aronia:Identity:RefreshTokenLifetime` | `30.00:00:00` | Idle lifetime of rotating refresh tokens (`aror_…`). |
| `Aronia:Identity:MaxConnectionLifetime` | `90.00:00:00` | Maximum lifetime of an OAuth connection before re-consent. |
| `Aronia:Identity:RefreshReuseGrace` | `00:00:10` | How soon after a refresh token was used a second use counts as a client's retry (refused, connection kept) rather than a stolen token (connection revoked). |
| `Aronia:Identity:DeviceCodeLifetime` | `00:10:00` | How long a device code (`aronia login --device`) waits for approval. Must be between 1 minute and 1 hour. |
| `Aronia:Identity:AllowLoopbackClients` | `true` in `development`, `false` elsewhere | Accept Client ID Metadata Documents on `http://` loopback URLs. Setting it to `true` outside `development` stops the host from starting; elsewhere a client ID must be an `https` URL on the public internet. |
| `Aronia:Identity:InvitationLifetime` | `7.00:00:00` | Lifetime of emailed invitation links. |
| `Aronia:Identity:RecoveryLifetime` | `01:00:00` | Lifetime of emailed recovery links. |
| `Aronia:Identity:HandedLinkLifetime` | `1.00:00:00` | Lifetime of links printed via `--link` or the server `recovery-link` command. |
| `Aronia:Identity:Recovery:AllowLinkedUsers` | `false` | Whether users linked to an OIDC provider can register a passkey via email recovery. |
| `Aronia:Identity:Registration:Enabled` | `true` | Serve `POST /oauth/register` for dynamic MCP client registration. |
| `Aronia:Identity:Registration:RedirectHosts` | `[]` | Extra HTTPS hosts (`claude.ai`, `*.example.com`) or app schemes allowed for dynamically registered clients beyond loopback. |
| `Aronia:Identity:Registration:PerIpPerHour` | `10` | Registrations accepted from one IP address per hour. |
| `Aronia:Identity:Registration:MaxUnused` | `500` | Registered clients that haven't connected yet, at most. When full, a new registration removes the oldest unused one from the network holding the most. |
| `Aronia:Identity:Registration:MaxUnusedPerNetwork` | `20` | Unused registrations from one network (an IPv4 address or an IPv6 /64); more are refused until some connect or expire. |
| `Aronia:Identity:Registration:UnusedLifetime` | `1.00:00:00` | How long a registration that never connects is kept. |

### OIDC providers (`Aronia:Identity:Providers:{name}`)

Configure one or more OpenID Connect providers (each gets callback `/oauth/callback/{name}`; the legacy single-provider key `Aronia:Identity:Oidc` uses `/oauth/callback`):

| Key | Default | Purpose |
|---|---|---|
| `Authority`, `ClientId`, `ClientSecret` | `null` | Provider issuer URL and client credentials. |
| `Scopes` | `"openid profile email"` | Space-separated OIDC scopes. |
| `RequireHttpsMetadata` | `true` | Fetch the provider's discovery document over HTTPS only. Turn it off only for a local provider in development. |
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
| `Aronia:Access:Grants:{name}:Roles` | *(required)* | Roles granted to the user from configuration. A grant without roles, or two grants naming the same user with the same limits, stops the host from starting. |
| `Aronia:Access:Grants:{name}:Site` | `null` (every site) | Limit the grant to one site. This limit narrows reading as well as changing. |
| `Aronia:Access:Grants:{name}:Subtree` | `null` (whole site) | Limit what the grant lets its holder change to one page (by ID) and the pages below it. |
| `Aronia:Access:Grants:{name}:Types`, `Locales` | `null` (all) | Limit what the grant lets its holder change to these content types or locales. An empty list is refused. |
| `Aronia:Access:Grants:{name}:OwnOnly` | `false` | Limit what the grant lets its holder change to entries they created. |

Every limit that is set applies, and a limited grant gives only content permissions, never ones that administer the platform. Grants of the same user with different limits add up. See [Identity, access, and security](aronia:$security) for roles and permissions.

| Key | Default | Purpose |
|---|---|---|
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
| `Aronia:RateLimits:ExemptLoopback` | `true` in `development`, `false` elsewhere | Exempt direct loopback calls (requests with unapplied forwarding headers are never exempt). |
| `Aronia:RateLimits:ExemptNetworks` | `[]` | CIDR ranges whose requests aren't rate-limited at all (such as internal SSR front-end servers). |
| `Aronia:RateLimits:{Policy}` | Built-in defaults | Override `PerActor`, `PerClient`, `PerNetwork`, `PerPrefix`, or `PerHost` for `Query`, `GraphQL`, `Authoring`, `Identity`, `Mcp`, `Search`, `Cimd`, and `Assistant`. Defaults per window: `Query` 6000 per actor, 3000 per network; `GraphQL` 3000, 1200; `Authoring` 1200 per actor, 12000 per client, 300 per network; `Identity` 300 per network; `Mcp` 600 per actor, 6000 per client, 120 per network; `Search` 300 per actor, 30 per network; `Cimd` 30 per host; `Assistant` 20 per actor (turns), 20 per network. `PerPrefix` defaults to `PrefixFactor` times `PerNetwork`. |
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
| `Aronia:Query:StatementTimeout` | `00:00:05` | How long a Query API read can take in the database (`0` disables). PostgreSQL enforces it as `statement_timeout`. |
| `Aronia:Query:MaxWhereTerms`, `MaxRequestBytes` | `1000`, `65536` | Upper bounds on `where` filter terms and `POST` body size (`batch` / GraphQL). |
| `Aronia:Query:CursorKey` | `null` | Key that signs pagination cursors (any string, hashed with SHA-256). Unset, a random key is created once and kept in the database (`system_keys`), so every replica shares it. If you set it, set the same value on every replica. |
| `Aronia:Query:PrivateSites` | `[]` | Site IDs that require a read token (`arr_…`) on the [Query API](aronia:$query-api). |
| `Aronia:Query:BatchConcurrency`, `OverlayLimit`, `TreeBudget` | `4`, `200`, `2000` | Concurrency for batched sub-queries, max overlapping entries merged in preview stacks, and hidden-page scan budget in trees. |
| `Aronia:Query:PreviewStreamsPerToken`, `PreviewStreams` | `4`, `200` | SSE `/preview/stream` connection limits per token and per replica. |
| `Aronia:Cache:TagHeader` | `"Cache-Tag"` | Response header containing cache tags (for example `Surrogate-Key` for Fastly). |
| `Aronia:Cache:MaxTags` | `200` | Maximum tags per response before collapsing to `s:{site}`. |
| `Aronia:Cache:SharedMaxAge`, `StaleWhileRevalidate` | `60`, `300` | `s-maxage` and `stale-while-revalidate` seconds for public Query API responses. |
| `Aronia:Preview:Stega` | `true` | Allow `Aronia-Stega: 1` click-to-edit markers on preview reads. |
| `Aronia:GraphQL:Sites:{site}:AdHoc` | `false` | Permit ad-hoc [GraphQL](aronia:$graphql) queries outside development when presenting a read or preview token. |

### GraphQL limits (`Aronia:GraphQL`)

A document's size is checked before it is parsed, its shape before it is validated, and its cost after its variables are bound:

| Key | Default | Purpose |
|---|---|---|
| `Aronia:GraphQL:MaxDocumentLength` | `16384` | Longest document, in characters. |
| `Aronia:GraphQL:MaxTokens` | `4000` | Lexical tokens the parser reads. |
| `Aronia:GraphQL:MaxNodes` | `4000` | Syntax nodes the parser builds. |
| `Aronia:GraphQL:MaxFields` | `500` | Field selections a document can include. |
| `Aronia:GraphQL:MaxSelections` | `1000` | Field selections once fragments are expanded where they are spread. |
| `Aronia:GraphQL:MaxAliases` | `64` | Aliases a document can define. |
| `Aronia:GraphQL:MaxDepth` | `16` | Deepest selection set, counted from the root fields. |
| `Aronia:GraphQL:MaxRootFields` | `10` | Root fields one operation runs. |
| `Aronia:GraphQL:CostBudget` | `10000` | Maximum work one operation can request, summed over its root fields: the entries each can return times what each entry expands. |

Introspection and ad-hoc documents without a token are on in `development` only; they can't be set from configuration.

## Media and blob storage

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Media:BaseUrl` | `null` | Optional CDN or separate asset origin prepended to asset URLs. |
| `Aronia:Media:MaxImageBytes`, `MaxVideoBytes`, `MaxAudioBytes`, `MaxFileBytes` | `30 MB`, `1 GB`, `200 MB`, `100 MB` | Upload size caps per asset kind. |
| `Aronia:Media:MaxPixels`, `MaxDimension`, `MaxDecodedBytes` | `64000000`, `8192`, `536870912` | Decode and output dimension safeguards (checked from headers before decoding). |
| `Aronia:Media:MaxFrames`, `MaxTotalPixels`, `MaxInputSide` | `256`, `1000000000`, `32768` | Further header checks before decoding: frames (pages) an animated or multi-page image can declare, total pixels across all frames, and the longest side it can declare. |
| `Aronia:Media:Widths`, `DefaultQuality` | `[64..3840]`, `80` | Allowed unsigned width buckets and default encoding quality. |
| `Aronia:Media:SigningKey` | `null` | Base64 key that signs (use at least 32 random bytes) transform URLs. Unset, a key is created once and kept in the database (`system_keys`), so every replica shares it. If you set it, set the same value on every replica. |
| `Aronia:Media:MaxConcurrentTransforms`, `LibvipsThreads` | CPU count, CPU count ÷ `MaxConcurrentTransforms` (at least 1) | Image transform parallelism (see [Run Aronia on a small server](aronia:$small-server)). |
| `Aronia:Media:MaxConcurrentAvifEncodes` | CPU count ÷ 4 (at least 1) | Concurrent AVIF encodes per process. When full, an AVIF request gets WebP (not cached by shared caches) and the AVIF is generated in the background. |
| `Aronia:Media:AvifEffort` | `4` | AVIF encoder effort, `0` (fastest) to `9` (smallest files). |
| `Aronia:Media:MaxQueuedTransforms` | `10000` | AVIF renders waiting to be generated in the background; past it, fallbacks queue nothing. |
| `Aronia:Media:PresetSweepImages` | `2000` | Published images one run of the `transforms.avif` job checks for missing AVIF preset renders, continuing where the last run stopped. |
| `Aronia:Media:StagingDirectory` | `aronia-uploads` in the system temp folder | Where uploads are staged while they stream in. |
| `Aronia:Media:BlobGracePeriod`, `TransformCacheRetention` | `1 day`, `30 days` | How long after its last upload an unreferenced blob is collected, and after its last use a cached transform. |
| `Aronia:Blobs:S3:*` | — | `Aronia.Blobs.S3`: `Bucket` (required), `Prefix`, `Region`, `ServiceUrl`, `ForcePathStyle`, `AccessKey`, `SecretKey`, `CreateBucket`, `PartSize` (16 MiB). |
| `Aronia:Blobs:Azure:*` | — | `Aronia.Blobs.Azure`: `Container` (required), `ConnectionString` or `ServiceUri` (`DefaultAzureCredential`), `Prefix`, `CreateContainer`, `BlockSize` (8 MiB). |

## Platform surfaces

| Section | Key settings & defaults |
|---|---|
| `Aronia:Admin` | `Origin` (the origin people open the admin at; defaults to the origin of `Identity:Issuer`, or the request's own when that is unset). Previews go to each site's `Aronia:Sites:{site}:PreviewUrl` (under Sites, above); the old `Aronia:Admin:PreviewUrl` stops the host at startup. |
| `Aronia:Mcp` | `Instructions` (extra guidance appended to MCP server instructions). Preview links come from each site's preview address; the old `Aronia:Mcp:PreviewUrl` stops the host at startup. |
| `Aronia:Jobs` | `Enabled` (`true`), `Interval` (`15s`), `Lease` (`1m`), `MaxConcurrent` (`4`). |
| `Aronia:EventHandlers` | `Enabled` (`true`), `Interval` (`5s`), `BatchSize` (`100`), `SlowAfter` (`5s`). |
| `Aronia:Assistant` | The admin assistant; see [below](#admin-assistant-aronia-assistant). |
| `Aronia:Sync` | `Sources:{name}:{Url, Token, ReadToken, AllowPrivateNetworks}` (`AllowPrivateNetworks` lets a source on a private network or loopback be used outside dev), `PageSize` (`100`, at most `500`), `RequireScrub` (`true` outside dev), `Timeout` (`30s`), `MaxResponseBytes` (`64 MiB`; a larger change feed page fails the step). |
| `Aronia:Retention` | `DraftEvents` (`90d`), `DraftCheckpoints` (`90d`), `WebhookDeliveries` (`30d`), `JobRuns` (`30d`). |
| `Aronia:History` | `AutosaveInterval` (`10m`; `0` disables autosave checkpoints). |
| `Aronia:Leases` | `RenewInterval` (`30s`), `Lifetime` (`2m`), `Blocking` (`false` — advisory by default). |
| `Aronia:RichText` | `MaxNodes` (`50000` rich-text nodes per entry part). |

## Webhooks (`Aronia:Webhooks`)

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Webhooks:AllowPrivateTargets` | `true` in `development`, `false` elsewhere | Allow targets on private, loopback, and link-local addresses. |
| `Aronia:Webhooks:MaxAttempts` | `8` | Attempts per delivery before it is dead (about 2 hours of exponential backoff). |
| `Aronia:Webhooks:FailureThreshold`, `FailurePeriod` | `20`, `1.00:00:00` | A webhook is disabled after this many failed attempts in a row that also span this period. |
| `Aronia:Webhooks:Timeout` | `00:00:10` | How long one attempt can take. |
| `Aronia:Webhooks:MaxTagsPerDelivery` | `250` | Cache tags per revalidation delivery; a publish with more is sent in several. |
| `Aronia:Webhooks:Interval` | `00:00:02` | How often the delivery loop looks for work when nothing wakes it sooner. |

`Aronia:Webhooks:Endpoints:{name}` declares a webhook in configuration. It is kept in step with the database at startup and is read-only through the API (see [Webhooks](aronia:$webhooks)):

| Key | Default | Purpose |
|---|---|---|
| `Url` | *(required)* | Target URL. Private addresses follow `AllowPrivateTargets`. |
| `Secret` | *(required)* | Signing secret, `whsec_` followed by base64 of at least 24 bytes. |
| `Kind` | `"events"` | `events` (each matching event) or `revalidate` (each publish's cache tags). |
| `Events` | `[]` (all) | Event types for an `events` webhook; `entry.*` and `*` match by prefix. Ignored for `revalidate`. |
| `Sites`, `Types`, `Locales` | `[]` (all) | Only events about these sites, content types, and locales. |
| `Include` | `null` | `document` to include the document each event is about. |
| `Where` | `null` | A Query API `where` as JSON text (`{"category":{"eq":"news"}}`), since configuration has no JSON values. |
| `Select` | `null` | A Query API `select` for the included document. |
| `Visibility` | `null` | `public` to deliver only what the public can read. Needs `Include`. |

## Vector search (`Aronia:Search:Vector`)

| Key | Default | Purpose |
|---|---|---|
| `Provider` | `"openai"` | `openai` (any OpenAI-compatible `/embeddings` endpoint) or `ollama` (Ollama's `/api/embed`). Ignored when the host registers its own `IEmbeddingGenerator<string, Embedding<float>>`. |
| `Endpoint` | `https://api.openai.com/v1` for `openai`, `http://localhost:11434` for `ollama` | The provider's base URL. |
| `ApiKey` | `null` | Sent as a bearer token; never logged. |
| `Model` | *(required)* | Embedding model (`text-embedding-3-small`, `nomic-embed-text`). Changing it rebuilds the index. |
| `Dimensions` | *(required)* | Embedding dimensions, 1 to 2000. Changing it rebuilds the index. |
| `AllowPrivateNetworks` | `false` | Let a provider whose endpoint names a public host resolve to a private network or loopback. A loopback or private IP literal, or `localhost`, is always allowed. |
| `BatchSize` | `64` | Texts per embedding request. |
| `MaxRequestsPerMinute` | `300` | Requests the indexer sends the provider per minute (`0` is no limit). |
| `ChunkCharacters`, `ChunkOverlap` | `1500`, `200` | Chunk length for long text, and how many characters the next chunk repeats when a paragraph is cut. |
| `MaxChunksPerDocument` | `64` | Chunks one document is embedded in; text past them is found by full-text search only. |
| `Candidates` | `200` | Documents a vector search ranks. |
| `IndexInterval` | `00:00:05` | How often the indexer looks for events when nothing wakes it. |
| `RequestTimeout` | `00:01:00` | How long a provider request can take. |
| `MaxQueryEmbeddingsPerMinute` | `120` | Provider calls per replica per minute for search queries (`0` is no limit); past it, searches rank by full text. |
| `MaxConcurrentQueryEmbeddings` | `4` | Provider calls for search queries at once per replica; a search finding none free ranks by full text. |
| `QueryCacheSize` | `1024` | Query embeddings kept in memory, least recently used out first. |

See [Search](aronia:$search) for how indexing and fallback work.

## Admin assistant (`Aronia:Assistant`)

Read by `Aronia.Assistant` (`AddAssistant()`); see [Add the admin assistant](aronia:$add-assistant). Without a model, the assistant is off.

| Key | Default | Purpose |
|---|---|---|
| `Aronia:Assistant:Instructions` | `null` | Text added to what every conversation starts with. Set this or `InstructionsFile`, not both. |
| `Aronia:Assistant:InstructionsFile` | `null` | A Markdown file with the instructions, relative to the host's content root. |
| `Aronia:Assistant:DailyBudget` | `null` (no limit) | Weighted tokens per user per day (UTC). |
| `Aronia:Assistant:MaxStepsPerTurn` | `25` | Tool calls in one turn. |
| `Aronia:Assistant:MaxToolResultTokens` | `8000` | Size of one tool result; a longer one is cut, with a note to the model. |
| `Aronia:Assistant:MaxConversationTokens` | `200000` | Size of a conversation; past it, the user starts a new one. |
| `Aronia:Assistant:MaxRequestBytes` | `4194304` | Largest turn request the host reads. |
| `Aronia:Assistant:CacheTtl` | `5m` | How long entries live in Anthropic's prompt cache: `5m` or `1h`. |
| `Aronia:Assistant:SendPersonalData` | `false` | Send `[PersonalData]` values to the model too. |
| `Aronia:Assistant:RequestTimeout` | `00:05:00` | How long to wait for the provider's response to start. |
| `Aronia:Assistant:StreamIdleTimeout` | `00:01:30` | How long a response stream can stay idle before the turn fails. |

Each model sits under a name of 1 to 40 letters, digits, dashes, or underscores. The one named `default` is the default; without one, the first by name.

| Key (`Aronia:Assistant:Models:{name}:`) | Default | Purpose |
|---|---|---|
| `Protocol` | *(required)* | `anthropic` (Messages API) or `openai` (Chat Completions). Not needed when the host registers its own `IChatClient` under the name. |
| `Model` | *(required)* | The provider's model ID. |
| `Endpoint` | The protocol's public API | Base URL, such as `https://api.openai.com/v1`. |
| `ApiKey` | `null` | The provider's key. Required for `anthropic`. |
| `Effort` | `null` | The model's reasoning effort, passed on to the provider. |
| `MaxOutputTokens` | `8000` | Output tokens per call to the model (256 to 128,000). |
| `Weights` | `Input` 1, `CacheWrite` 1.25 (2 with `CacheTtl` `1h`), `CacheRead` 0.1, `Output` 5 | What each kind of token counts against `DailyBudget`. |
| `AllowPrivateNetwork` | `false` | Let `Endpoint` be on loopback or a private network. Always allowed in development. |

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
  "dev": { "host": "MySite.Cms", "web": "web", "webPort": 5181 },
  "codegen": {
    "output": "web/src/aronia.gen.ts",
    "graphql": { "documents": ["web/src/**/*.ts"] }
  }
}
```

`aronia.json` has no preview setting: the CLI and the stdio MCP server print the link the host builds from the site's `Aronia:Sites:{site}:PreviewUrl` (or its origin). An older file's `preview` member is ignored.

`dev` sets up `dotnet aronia dev`. The Aspire AppHost reads `webPort` and `storage` from it too:

| Key | Default | Purpose |
|---|---|---|
| `host` | *(required by `aronia dev`)* | The host project's folder. |
| `web` | none | The front end's folder, if separate. |
| `webPort` | `5181` | The front end's port. |
| `storage` | `postgres` | `postgres` starts a database container. `sqlite` starts none, because the host opens [its own file](aronia:$sqlite). |

The [CLI](aronia:$cli) also reads these environment variables:

- `ARONIA_ENV` — Default environment name from `aronia.json` (or a host URL) when `--env` is omitted.
- `ARONIA_TOKEN` — Bearer token used for CI or scripts, overriding stored sign-ins.
- `ARONIA_AGENT` — Set to `1` to force agent mode (agent token and per-client changeset) or `0` to force personal mode even when running inside a coding-agent environment.
- `ARONIA_CONFIG_DIR` — Folder for stored credentials and per-project state. Defaults to `$XDG_CONFIG_HOME/aronia`, else the platform's application data folder.
- `ARONIA_KEYCHAIN` — `1` or `0` to store token secrets in the OS keychain or not. Defaults to the keychain unless `ARONIA_CONFIG_DIR` is set, in which case everything stays in that folder.
- `ARONIA_CONTAINER_CLI` — Container runtime `aronia dev` runs Postgres with (`podman`, `docker`, or a path). Defaults to `podman`, then `docker`, from the `PATH`.
- `ARONIA_DEV_HOST_NETWORK` — `1` or `0` to run the `aronia dev` Postgres container on the host's network or not. Defaults to on for rootless Podman on Linux, whose published ports stall mid-sized results.
- `ARONIA_COMMAND` — The command prefix the CLI prints in hints and fixes. Defaults to `dotnet aronia` when run as a .NET tool, else `aronia`; the `aronia-cms` npm wrapper sets it to `npx aronia-cms`.
