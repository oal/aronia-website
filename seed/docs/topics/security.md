Aronia enforces every authentication, authorization, and approval rule in one place: the domain core's operation executor. The admin UI, Authoring API, [CLI](aronia:$cli), [MCP](aronia:$agents), and [event handlers](aronia:$event-handlers) all pass through the same executor, so no surface can bypass a permission check or approval rule.

Effective rights for any operation are always the intersection of three layers:

```text
effective rights = grants(user) ∩ scopes(token) ∩ policy(client kind, environment)
```

## Identity

### Built-in users and passkeys

By default (`Aronia:Identity:BuiltInUsers: true`), Aronia maintains a minimal built-in user store with **passkeys first** (WebAuthn discoverable credentials with user verification):

- **Invitations:** Administrators invite users via `/admin` → People or `dotnet aronia users invite <email> --role editor`. With SMTP configured, Aronia emails a single-use passkey registration link (valid 7 days). Without SMTP, pass `--link` to print a single-use 24-hour link (or `--open` for your own passkey).
- **Recovery:** Users who lose access can request an emailed recovery link at `/auth/recover` (valid 1 hour), or an administrator can issue one via `dotnet aronia users recover <user>`. For the first administrator on a host without email, run `dotnet MySite.Cms.dll recovery-link <email>` directly on the server.
- **Passwords:** Off by default. Enable `Aronia:Identity:Passwords: true` if your installation needs passwords alongside passkeys (minimum 12 characters, PBKDF2-SHA512, lockout after 5 failures).

### OIDC providers and SSO

Configure one or more OpenID Connect providers (Microsoft Entra ID, Google, Okta, Keycloak, and others) under `Aronia:Identity:Providers:{name}` (or the legacy single-provider key `Aronia:Identity:Oidc`). Each provider gets a callback at `/oauth/callback/{name}` and supports:

- **Just-in-time provisioning** (`Provisioning: true` by default) or invite-only sign-in (`Provisioning: false`).
- **Role mapping** via `RoleClaim` (`roles` or `groups`) and `RoleMappings`, re-evaluated on every sign-in so removing someone from an identity-provider group revokes their CMS role on their next login.
- **Account-linking protection:** By default, a provider only matches a user by verified email when that user has no existing sign-in method yet. Enable `LinkByEmail: true` only for your organization's own workforce directory (and `TrustEmailWithoutVerification: true` only for single-tenant directories such as Entra ID that omit `email_verified`).
- **OIDC-only mode:** Set `Aronia:Identity:BuiltInUsers: false` to disable local passkeys and route straight to your provider.

### OAuth 2.1 and tokens

Aronia embeds its own OAuth 2.1 authorization server for first-party and agent clients:

| Client | Authentication flow |
|---|---|
| Admin UI and approval pages | Server session cookie (`aronia_session`, `aronia_session_{port}` in development, or [`Aronia:Identity:SessionCookie`](aronia:$configuration)) exchanging for short-lived session-bound bearer tokens |
| CLI | Authorization code + PKCE on loopback (`dotnet aronia login`), or device flow (`--device`) |
| Remote MCP hosts | Authorization code + PKCE via Client ID Metadata Documents (CIMD) or dynamic registration |
| CI and backend services | OAuth client credentials (`dotnet aronia clients create`, secret `arcs_…` → hour-long `aro_…` tokens), or service tokens (`ars_…`) |
| Personal scripts | Personal access tokens (`aru_…`) with explicit scopes and expiry |

Every token carries a typed prefix (`aru_` user, `ars_` service, `arr_` read, `arp_` preview, `aro_` OAuth access, `aror_` OAuth refresh, `arcs_` service client secret) so secret scanners can identify leaks. Tokens are stored hashed in PostgreSQL and validated with a short in-process cache, so revoking a token or OAuth connection takes effect within seconds.

:::callout{tone=note title="Local developer isolation"}
In `development`, loopback requests can sign in as the local developer without setting up passkeys or OIDC. Every token, role grant, invitation, or scheduled changeset created by the local developer is stamped and unconditionally refused outside `development`, so restoring a local database into staging or production never grants access.
:::

## Roles, permissions, and grants

Aronia ships with four built-in roles:

| Role | Permissions |
|---|---|
| `admin` | `*` (every permission except `sync.readPersonalData` and `content.backdate`, which must always be granted explicitly) |
| `editor` | `content.read`, `content.write`, `content.publish`, `content.delete`, `content.visibility`, `changesets.approve`, `assets.upload` |
| `author` | `content.read`, `content.write`, `assets.upload` |
| `viewer` | `content.read` |

Define additional roles in `Aronia:Access:Roles` using fine-grained permissions (`content.visibility`, `schema.apply`, `users.manage`, `roles.manage`, `settings.manage`, `tokens.manage`, `webhooks.manage`, `jobs.run`, `handlers.manage`, `graphql.register`, `audit.read`, `sync.readPersonalData`, `content.backdate`). `content.visibility` changes who may read an entry (`entries.setVisibility`, or `visibility` on `entries.create`); `settings.manage` adopts a restored copy (`dotnet aronia env adopt`) and, with `content.delete`, resets a development or test environment (`dotnet aronia reset`). `content.backdate` lets a plan or `entries.create` give imported content its original publish date (see [Plans](aronia:$plans)); like `sync.readPersonalData`, no built-in role has it. Roles live in configuration so they deploy consistently across environments.

Grants come from three sources combined:

1. **Configuration** (`Aronia:Access:Grants`) — used for initial administrators and `system:{name}` code actors (event handlers and jobs).
2. **Assigned grants** — managed via `/admin` → People or `dotnet aronia users set-roles`.
3. **Provider grants** — synced from an OIDC provider's `RoleMappings` on sign-in.

To prevent privilege escalation, no actor can grant a role, issue a service client/token, or disable, recover, or delete a user who holds permissions the actor does not hold themselves.

### Field-level permissions

Restrict editing of sensitive fields (such as SEO overrides or pricing) in your C# [content model](aronia:$content-model) using a marker type implementing `IPermission`:

```csharp
public sealed class SeoPermission : IPermission;

[Page("article")]
public sealed partial record Article : IPage<Article>
{
    [RequiresPermission<SeoPermission>]
    public SeoMeta Seo { get; init; } = new();
}
```

The core enforces the permission on every authoring write across the admin UI, API, CLI, and MCP.

## Approvals and passkey step-up

Sensitive actions require a fresh step-up verification in a browser session (a passkey ceremony, or a fresh MFA sign-in from an OIDC provider matching `StepUpAmr`/`StepUpAcr`) within `Aronia:Approvals:StepUpWindow` (10 minutes by default):

- Approving [changesets](aronia:$changesets) (`dotnet aronia cs approve`)
- Approving destructive [schema plans](aronia:$schema-migrations) outside development (`dotnet aronia schema approve`)
- Creating personal tokens or service clients, or rotating secrets from a browser session
- Running destructive background jobs from the admin UI

Configure when changeset publishing requires approval under `Aronia:Approvals`:

- **Default:** Only `agent` clients require human approval, and only in `production`.
- **`AgentChangesets: true`:** Any changeset an agent wrote to requires approval, even when a human editor publishes it.
- **`FourEyes: true`:** Anyone who authored edits in a changeset (directly or via an agent) cannot approve it—a second reviewer must sign off.
- **`Required: true` / `Sites` / `Types` / `Clients`:** Enforce approval globally or for specific sites, content types, or client kinds.

Every approval binds cryptographically to the changeset's `contentHash` (or schema plan's `planHash`); any subsequent edit invalidates the approval automatically.

## Audit trail and visitor visibility

- **Audit log:** Every write, publish, approval, role change, token creation, and refused operation is appended to the event log inside the same PostgreSQL transaction as the change. Audit-class events are retained indefinitely, while draft-level events prune after 90 days. Deleting a user pseudonymizes their actor references in the audit trail while preserving history.
- **Private sites and visitor visibility:** By default, published content on the [Query API](aronia:$query-api) is public. Add a site ID to `Aronia:Query:PrivateSites` to require a read token (`arr_…`) for every Query API call to that site. In `Aronia.Razor`, configure `RazorSiteOptions.VisitorGroups` to map your ASP.NET Core visitor identity to visibility groups so gated entries stay hidden from anonymous visitors and shared caches.
