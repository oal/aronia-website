Aronia enforces every authentication, authorization, and approval rule in one place: the domain core's operation executor. The admin UI, Authoring API, [CLI](aronia:$cli), [MCP](aronia:$agents), and [event handlers](aronia:$event-handlers) all pass through the same executor, so no surface can bypass a permission check or approval rule.

Effective permissions for any operation are always the intersection of three layers:

```text
effective rights = grants(user) ∩ scopes(token) ∩ policy(client kind, environment)
```

## Identity

### Built-in users and passkeys

By default (`Aronia:Identity:BuiltInUsers: true`), Aronia maintains a minimal built-in user store centered on passkeys (WebAuthn discoverable credentials with user verification).

Administrators invite users via `/admin` → People or `dotnet aronia users invite <email> --role editor`. With SMTP configured, Aronia emails a single-use passkey registration link (valid 7 days). Pass `--link` to print a single-use 24-hour link instead of emailing it, or `--open` to open it in your browser to register your own passkey; both work whether or not SMTP is configured.

Users who lose access can request an emailed recovery link at `/auth/recover` (valid 1 hour, or until they next sign in), or an administrator can issue one via `dotnet aronia users recover <user>`. For the first administrator on a host without email, run `dotnet MySite.Cms.dll recovery-link <email>` directly on the server.

Removing a passkey signs out the browser sessions that were started, or last stepped up, with it; the session in use stays, unless it was started with the removed passkey. Connected apps and tokens are not affected.

Passwords are off by default. Enable `Aronia:Identity:Passwords: true` if your installation needs passwords alongside passkeys (minimum 12 characters, PBKDF2-SHA512, lockout after 5 failures).

### OIDC providers and SSO

Configure one or more OpenID Connect providers (such as Microsoft Entra ID, Google, Okta, or Keycloak) under `Aronia:Identity:Providers:{name}` (or the legacy single-provider key `Aronia:Identity:Oidc`). Named providers get a callback at `/oauth/callback/{name}`; the legacy `Aronia:Identity:Oidc` provider uses `/oauth/callback`. Each provider supports these behaviors:

Just-in-time provisioning is enabled by default (`Provisioning: true`). Set `Provisioning: false` for invite-only sign-in.

Role mapping reads `RoleClaim` (`roles` or `groups`) and applies `RoleMappings` on every sign-in. Removing someone from an identity-provider group revokes their CMS role on their next sign-in.

By default, account linking matches a user by verified email only when that user has no existing sign-in method yet. Enable `LinkByEmail: true` only for your organization's own workforce directory, and enable `TrustEmailWithoutVerification: true` only for single-tenant directories (such as Entra ID) that omit `email_verified`.

Roles mapped from a provider's groups count for seven days after a person's last sign-in through that provider (`Aronia:Identity:MappedRolesMaxAge`) for connections, personal tokens, work that runs later, and sessions started some other way. A session that sign-in started keeps them while it lives. Roles given in Aronia or in configuration always count. See [Single sign-on](aronia:$sso).

Set `Aronia:Identity:BuiltInUsers: false` for OIDC-only mode without local passkeys. With one provider configured, sign-in goes straight to it; with several, the sign-in page lists them.

### OAuth 2.1 and tokens

Aronia embeds its own OAuth 2.1 authorization server for first-party and agent clients:

| Client | Authentication flow |
|---|---|
| Admin UI and approval pages | Server session cookie (`aronia_session`, or `aronia_session_{port}` in development on a port other than 80 or 443, or [`Aronia:Identity:SessionCookie`](aronia:$configuration)) that exchanges for short-lived session-bound bearer tokens |
| CLI | Authorization code + PKCE on loopback (`dotnet aronia login`), or device flow (`--device`) |
| Remote MCP hosts | Authorization code + PKCE via Client ID Metadata Documents (CIMD) or dynamic registration |
| CI and backend services | OAuth client credentials (`dotnet aronia clients create`, secret `arcs_…` → hour-long `aro_…` tokens), or service tokens (`ars_…`) |
| Personal scripts | Personal access tokens (`aru_…`) with explicit scopes and expiration |

Every token starts with a typed prefix (`aru_` user, `ars_` service, `arr_` read, `arp_` preview, `aro_` OAuth access, `aror_` OAuth refresh, `arcs_` service client secret) so secret scanners can identify leaks. Tokens are stored hashed in the database and validated with a short in-process cache, so revoking a token or OAuth connection takes effect within seconds.

:::callout{tone=note title="Local developer isolation"}
In `development`, loopback requests can sign in as the local developer without setting up passkeys or OIDC. Every token, role grant, and invitation created by the local developer is stamped and refused outside `development`, so restoring a local database into staging or production does not grant access through them. A scheduled changeset it made is not stamped; outside `development`, the publisher re-checks its scheduler and fails it.
:::

## Roles, permissions, and grants

Permissions are fine-grained (`content.write`, `content.publish`, `content.visibility`, `users.manage`, and so on), and roles group them. Aronia ships with four built-in roles:

| Role | Permissions included |
|---|---|
| `admin` | All permissions except `content.backdate`, `sync.readPersonalData`, and `forms.readSubmissions` |
| `editor` | `content.read`, `content.write`, `content.publish`, `content.delete`, `content.visibility`, `changesets.approve`, `assets.upload`, `assistant.use`, `statistics.read` |
| `author` | `content.read`, `content.write`, `assets.upload`, `assistant.use`, `statistics.read` |
| `viewer` | `content.read`, `statistics.read` |

Define more roles in `Aronia:Access:Roles`; keeping roles in configuration deploys them consistently across environments. [Permissions and scopes](aronia:$permissions) lists every permission, the operations it gates, and what each scope covers.

Grants come from three sources combined:

1. Configuration (`Aronia:Access:Grants`): used for initial administrators and `system:{name}` code actors (event handlers and jobs).
2. Assigned grants: managed via `/admin` → People or `dotnet aronia users set-roles`.
3. Provider grants: synced from an OIDC provider's `RoleMappings` on sign-in.

To prevent privilege escalation, no actor can grant a role, issue a service client or token, or disable, recover, or delete a user who holds permissions the actor does not hold themselves. Granting a role may add `assistant.use` or `statistics.read` without holding them, and issuing a service client or token does not require holding `statistics.read`.

### Giving an editor one section or language

A grant can restrict a role to part of your content: one site, one page and everything under it, specific content types, specific locales, or only entries the user created. Every limit on a grant applies together, and multiple grants add up. For example, an author of the blog who also keeps the tags holds two grants.

A site limit narrows both reading and editing. The other limits narrow only what the user can change, so the user can still read the rest of the site and pick references outside their part.

To let Kari edit and publish the blog section, and Ola translate into Norwegian, give them limited grants from the CLI (signed in with `dotnet aronia login --admin`), or in the admin under People:

```sh
dotnet aronia tree main   # find the blog page's id
dotnet aronia users invite kari@example.com --grant "editor,site=main,subtree=0195f3a2-5b1c-7d2e-8f3a-4b5c6d7e8f90"
dotnet aronia users set-roles ola@example.com --grant "editor,site=main,locales=nb"
```

`--grant` takes the role, followed by `site=`, `subtree=` (a page ID), `types=`, `locales=` (lists separated by `|`), and `own`. You can repeat `--grant`. `set-roles` replaces the user's assigned grants with the roles and grants you give it.

A locale limit does not cover data shared across every locale, such as invariant fields, the page's place in the tree, or deleting and moving it. Entries without a route, such as authors and tags, are not under any page, so give a `types=` grant for those.

Shared entries (those that belong to no site, such as authors used by [several sites](aronia:$sites)) sit outside any site. Because editing a shared entry affects every site that uses it, a grant limited to a site cannot change shared entries. Only a grant without a site limit (such as `editor,types=author`) allows editing them. Everyone who can read a site can still read and pick shared entries, and the admin opens them read-only for someone limited to a site, explaining why.

Changesets follow the site limit. A changeset whose entries are all in other sites is hidden from the user: operations naming it return `not_found`, and lists omit it. A changeset stays visible when it has no entries, holds an entry in a readable site, holds a shared entry, or when the user owns or wrote to it. Published and abandoned changesets keep the sites they had when they ended, which populate `sites` and the `site` filter.

The changeset's owner, or a grant with `content.write` in one of its sites, can edit its title and description. A reviewer must be able to read every site the changeset touches to approve it; otherwise approval is refused before anything is recorded. Scheduled publishes, runs, and webhooks re-check the actor's current access and rights when they run, and fail or stop if the actor can no longer act or has lost the needed rights. See [Permissions and scopes](aronia:$permissions) for per-operation rules.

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

A limited grant gives content permissions only, not platform permissions such as `users.manage` or `schema.apply`, even with the `admin` role. You can only give a grant that one of your own grants contains. See [Grant limits](aronia:$permissions) for every key and rule.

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
- Giving someone access from a browser session: inviting them, creating a recovery link, changing their roles, or enabling or deleting an account
- Running destructive background jobs from the admin UI

Actions that only remove access, such as disabling an account, revoking an invitation, or revoking a token, do not require step-up. Tokens used outside a browser session, such as CLI tokens, do not require step-up either.

Configure when changeset publishing requires approval under `Aronia:Approvals`:

| Setting | Behavior |
|---|---|
| Default (no overrides) | Only `agent` clients require human approval, and only in `production`. |
| `AgentChangesets: true` | Any changeset an agent wrote to requires approval, even when a human editor publishes it. It covers changesets, not an agent's edits to the shared draft, which a person can publish directly. |
| `FourEyes: true` | Anyone who authored edits in a changeset (directly or via an agent) cannot approve it; a second reviewer must sign off. |
| `Required: true`, `Sites`, `Types`, `Clients` | Enforce approval globally or for specific sites, content types, or client kinds. |

Every approval binds cryptographically to the changeset's `contentHash` (or schema plan's `planHash`); any subsequent edit invalidates the approval automatically. An approval also counts only while the approver may still publish everything the changeset holds (and delete what it deletes), so one from a person whose role was removed no longer lets the changeset through.

## Giving the CMS its own hostname

A host that renders the site with `Aronia.Razor` serves the site and the CMS from one process. A proxy that sends `/admin` and the APIs to the host and everything else to a front end does the same.

Both can share one hostname, including in production, which is simpler to run.

:::callout{tone=warning title="A shared hostname lets page scripts act as the editor"}
The browser then treats the site and the admin as one origin. A script injected into a public page (such as a third-party tag or an injection bug in a template) runs with the session of any editor who visits the page and can call the Authoring API as that editor, within their permissions. `HttpOnly` cookies and the admin's Content Security Policy do not stop same-origin requests.
:::

Actions requiring step-up verification still require the user, unless they stepped up a moment ago.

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

`Aronia:Admin:Origin` is where people open the CMS; when it isn't set, the issuer's origin is used. Set `Aronia:Identity:Issuer` to the same hostname, because sign-in, its links, and the OAuth metadata live at the issuer's hostname. With separate hostnames, each hostname serves only its own routes, except that if `Identity:Issuer` is a different host from `Admin:Origin`, the issuer host also serves the CMS surfaces. The example above keeps them identical:

- The admin, the Authoring and Query APIs, sign-in, MCP, and `/.well-known` are served on the CMS hostname (and on the issuer hostname when it is a different host), and their cookies belong to those hostnames alone.
- The site's pages are served on the site hostname, so scripts on public pages cannot run on the admin's origin, and `/admin` or `/api` on the site hostname remain free for pages.
- Any other hostname, such as the IP address a load balancer probes, gets the site's pages and `/health`. If not every rendered site has an origin distinct from the CMS's, it also gets the CMS surfaces.
- The app's own endpoints and static files respond on every hostname, except that a page your app renders as the site from an endpoint (such as a search page) returns `404` on the CMS hostname.

Two hostnames under one domain (`www.example.com` and `cms.example.com`) are enough because browsers treat them as two origins. The host goes by the `Host` header, so a proxy in front must pass it on. `dotnet aronia doctor` reports a site that shares the CMS's hostname as a note (`sharedHostName`), not as a warning, and outside development the host logs a warning at startup for each site it renders at the CMS's own address. If you keep a single hostname, avoid loading third-party scripts on the site's pages and send a strict Content Security Policy there.

## The site's own headers

`Aronia.Razor` and the Astro and TanStack Start adapters send these headers with the site's pages, unless your app sets them itself:

- `X-Content-Type-Options: nosniff`
- `Referrer-Policy: strict-origin-when-cross-origin`
- `Content-Security-Policy: frame-ancestors 'self'`, so no other site can show your pages in a frame. In the admin's preview pane, the admin's origin is added automatically.

To let another site frame your pages, list it in `frameAncestors` (`FrameAncestors` in Razor).

With `contentSecurity` (`ContentSecurity` in Razor), pages get a full policy. The starters set it; an existing site gets it when you add the option. It allows the site's own files, inline styles, and images and media over `https`, and blocks other sites' scripts, styles, fonts, frames, and form targets until you [list them](aronia:$deploy#allow-scripts-from-other-sites). Inline scripts are blocked too, except the ones the framework writes, which are allowed by hash.

If your app sets a `Content-Security-Policy` on a response, that policy replaces the one from `contentSecurity`. It only gets a `frame-ancestors` added when it has none.

The exception is a page in Astro with `contentSecurity`: Astro writes its own policy over one set with `Astro.response.headers`. To forbid framing for one page, add this to the page's frontmatter:

```ts
Astro.csp?.insertDirective("frame-ancestors 'none'");
```

The rest of the policy stays, and `frameAncestors` isn't added. It has no effect under Astro's development server, which sends no policy. To send a whole policy of your own, set it on an endpoint's `Response`, or in a middleware that runs after `aroniaMiddleware` in a `sequence`.

A page nobody may frame can't be shown in the admin's preview pane either.

The headers don't cover:

- Files the front end's static server sends itself, such as stylesheets and `public/`.
- Pages Astro prerenders. Their policy is a `<meta>` element, which can't say who may frame them. Add the headers in the web server in front.
- `Strict-Transport-Security`, which belongs to your proxy.

If your images are served over plain `http` from another address, list that address in `images`.

## Audit trail and visitor visibility

Successful writes, publishes, approvals, role changes, and token creations append their events to the event log inside the same database transaction as the change. Refused operations are recorded as `operation.refused` in their own transaction, but not every repeat: at most once a minute for the same actor, operation, reason, entry, and changeset, and at most 30 a minute for one actor.

An event names the user, the client, and whether the admin assistant acted; it holds no IP address or session. Audit-class events are retained indefinitely, while draft-level events prune after 90 days. Deleting a user pseudonymizes their actor references in the audit trail while preserving history.

\`events.list\` (\`GET /events\`, \`dotnet aronia events\`, and the admin's **System → Events**) reads the whole event log and needs the \`admin\` scope and \`audit.read\`:

\`\`\`sh
dotnet aronia events --type operation.refused --since 2026-01-01T00:00:00Z --limit 20
\`\`\`

An actor with \`audit.read\` but a site-limited grant sees only events of changesets they can see and of entries in the sites they read (shared entries included). Platform events that name neither a changeset nor an entry are still shown, because \`audit.read\` is a platform permission. These rows are filtered in SQL before paging. For a limited reader, \`changeset.published\` payloads reduce unreadable entries to \`entry\` and \`type\`, and \`changeset.failed\` drops their places; legacy \`detail\` text is removed for every reader.

By default, published content on the [Query API](aronia:$query-api) is public. Add a site ID to `Aronia:Query:PrivateSites` to require a Query API token for that site on every Query API call to that site: a read token (`arr_…`) or a preview token (`arp_…`). To restrict specific pages to signed-in visitors or groups, set a visibility on those entries: see [Members-only content](aronia:$visibility).
