Aronia enforces every authentication, authorization, and approval rule in one place: the domain core's operation executor. The admin UI, Authoring API, [CLI](aronia:$cli), [MCP](aronia:$agents), and [event handlers](aronia:$event-handlers) all pass through the same executor, so no surface can bypass a permission check or approval rule.

Effective permissions for any operation are always the intersection of three layers:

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
- **Role mapping** via `RoleClaim` (`roles` or `groups`) and `RoleMappings`, re-evaluated on every sign-in so removing someone from an identity-provider group revokes their CMS role on their next sign-in.
- **Account-linking protection:** By default, a provider only matches a user by verified email when that user has no existing sign-in method yet. Enable `LinkByEmail: true` only for your organization's own workforce directory (and `TrustEmailWithoutVerification: true` only for single-tenant directories such as Entra ID that omit `email_verified`).
- **OIDC-only mode:** Set `Aronia:Identity:BuiltInUsers: false` to disable local passkeys: with one provider configured, sign-in goes straight to it; with several, the sign-in page lists them.

### OAuth 2.1 and tokens

Aronia embeds its own OAuth 2.1 authorization server for first-party and agent clients:

| Client | Authentication flow |
|---|---|
| Admin UI and approval pages | Server session cookie (`aronia_session`, `aronia_session_{port}` in development, or [`Aronia:Identity:SessionCookie`](aronia:$configuration)) exchanging for short-lived session-bound bearer tokens |
| CLI | Authorization code + PKCE on loopback (`dotnet aronia login`), or device flow (`--device`) |
| Remote MCP hosts | Authorization code + PKCE via Client ID Metadata Documents (CIMD) or dynamic registration |
| CI and backend services | OAuth client credentials (`dotnet aronia clients create`, secret `arcs_…` → hour-long `aro_…` tokens), or service tokens (`ars_…`) |
| Personal scripts | Personal access tokens (`aru_…`) with explicit scopes and expiration |

Every token starts with a typed prefix (`aru_` user, `ars_` service, `arr_` read, `arp_` preview, `aro_` OAuth access, `aror_` OAuth refresh, `arcs_` service client secret) so secret scanners can identify leaks. Tokens are stored hashed in the database and validated with a short in-process cache, so revoking a token or OAuth connection takes effect within seconds.

:::callout{tone=note title="Local developer isolation"}
In `development`, loopback requests can sign in as the local developer without setting up passkeys or OIDC. Every token, role grant, invitation, or scheduled changeset created by the local developer is stamped and unconditionally refused outside `development`, so restoring a local database into staging or production never grants access.
:::

## Roles, permissions, and grants

Permissions are fine-grained (`content.write`, `content.publish`, `content.visibility`, `users.manage`, and so on), and roles bundle them. Aronia ships with four built-in roles: `admin` (every permission except the explicit `content.backdate` and `sync.readPersonalData`), `editor` (content, publishing, visibility, and approvals), `author` (writing drafts and uploading), and `viewer` (reading). Define more in `Aronia:Access:Roles`; roles live in configuration so they deploy consistently across environments. [Permissions and scopes](aronia:$permissions) lists every permission, the operations it gates, and what each scope covers.

Grants come from three sources combined:

1. **Configuration** (`Aronia:Access:Grants`) — used for initial administrators and `system:{name}` code actors (event handlers and jobs).
2. **Assigned grants** — managed via `/admin` → People or `dotnet aronia users set-roles`.
3. **Provider grants** — synced from an OIDC provider's `RoleMappings` on sign-in.

To prevent privilege escalation, no actor can grant a role, issue a service client/token, or disable, recover, or delete a user who holds permissions the actor does not hold themselves.

### Giving an editor one section or language

A grant can be limited so a user gets a role for only part of the content: one site, one page and everything under it, some content types, some locales, or only the entries they created. Every limit on a grant applies, and grants add up, so an author of the blog who also keeps the tags holds two grants. A site limit narrows reading too; the other limits narrow what the user can change, so they can still read the rest of the site and pick references outside their part.

To let Kari edit and publish the blog section, and Ola translate into Norwegian, give them limited grants from the CLI (signed in with `dotnet aronia login --admin`), or in the admin under People:

```sh
dotnet aronia tree main   # find the blog page's id
dotnet aronia users invite kari@example.com --grant "editor,site=main,subtree=0195f3a2-5b1c-7d2e-8f3a-4b5c6d7e8f90"
dotnet aronia users set-roles ola@example.com --grant "editor,site=main,locales=nb"
```

`--grant` takes the role, then `site=`, `subtree=` (a page ID), `types=`, and `locales=` (lists separated by `|`), and `own`. You can repeat it. `set-roles` replaces the user's assigned grants with the roles and grants you give it. A locale limit never covers what is shared by every locale (invariant fields, the page's place, deleting or moving it), and entries without a route, such as authors and tags, are never under a page: give a `types=` grant for those.

Shared entries (those that belong to no site, such as authors used by [several sites](aronia:$sites)) are their own place. A grant limited to a site never changes them, whichever site uses them, because a change would show on every other site too: only a grant without a site limit does, such as `editor,types=author`. Everyone who can read a site can still read and pick them, and the admin opens them read-only for someone limited to a site, saying why.

The same limits work in configuration, alongside `Roles`:

```json
{
  "Aronia": {
    "Access": {
      "Grants": {
        "ola": { "User": "ola@example.com", "Roles": [ "editor" ], "Site": "main", "Locales": [ "nb" ] }
      }
    }
  }
}
```

A limited grant gives content permissions only, never platform ones such as `users.manage` or `schema.apply`, even with the `admin` role. You can only give a grant that one of your own grants contains. See [Grant limits](aronia:$permissions) for every key and rule.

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
- **`FourEyes: true`:** Anyone who authored edits in a changeset (directly or via an agent) cannot approve it; a second reviewer must sign off.
- **`Required: true` / `Sites` / `Types` / `Clients`:** Enforce approval globally or for specific sites, content types, or client kinds.

Every approval binds cryptographically to the changeset's `contentHash` (or schema plan's `planHash`); any subsequent edit invalidates the approval automatically.

## Giving the CMS its own host name

A host that renders the site with `Aronia.Razor` serves the site and the CMS from one process, and so does a proxy that sends `/admin` and the APIs to the host and everything else to a front end. Both can share one hostname, including in production. That is simpler to run, but the browser then treats the site and the admin as one origin: a script injected into a public page, such as a third-party tag or an injection bug in a template, runs with the session of any editor who visits the page and can call the Authoring API as that editor, within their permissions. `HttpOnly` cookies and the admin's own Content Security Policy don't stop it. Approvals and other actions requiring step-up verification still require the user, unless they stepped up a moment ago.

Give the CMS its own hostname alongside the site's origin:

```json
{
  "Aronia": {
    "Sites": { "main": { "Origin": "https://www.example.com" } },
    "Admin": { "Origin": "https://cms.example.com" },
    "Identity": { "Issuer": "https://cms.example.com" }
  }
}
```

`Aronia:Admin:Origin` is where people open the CMS; when it isn't set, the issuer's origin is used. Set `Aronia:Identity:Issuer` to the same hostname, because sign-in, its links, and the OAuth metadata live at the issuer's hostname. With separate hostnames, each hostname serves only its own routes:

- The admin, the Authoring and Query APIs, sign-in, MCP, and `/.well-known` are served on the CMS hostname, and its cookies belong to that hostname alone.
- The site's pages are served on the site hostname, so their scripts never run on the admin's origin, and `/admin` or `/api` on the site hostname remain free for pages.
- Any other hostname, such as the IP address a load balancer probes, gets the site's pages and `/health`.
- The app's own endpoints and static files respond on every hostname, except that a page your app renders as the site from an endpoint (such as a search page) returns `404` on the CMS hostname.

Two hostnames under one domain (`www.example.com` and `cms.example.com`) are enough: they are two origins. The host goes by the `Host` header, so a proxy in front must pass it on. `dotnet aronia doctor` reports a site that shares the CMS's hostname as a note (`sharedHostName`), not as a warning. If you keep a single hostname, don't load third-party scripts on the site's pages and send a strict Content Security Policy there.

## Audit trail and visitor visibility

- **Audit log:** Every write, publish, approval, role change, token creation, and refused operation is appended to the event log inside the same database transaction as the change. Audit-class events are retained indefinitely, while draft-level events prune after 90 days. Deleting a user pseudonymizes their actor references in the audit trail while preserving history.
- **Private sites and visitor visibility:** By default, published content on the [Query API](aronia:$query-api) is public. Add a site ID to `Aronia:Query:PrivateSites` to require a read token (`arr_…`) for every Query API call to that site. To keep some pages for signed-in visitors or groups of them, give entries a visibility: see [Members-only content](aronia:$visibility).
