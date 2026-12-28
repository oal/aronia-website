Aronia signs people in through any OpenID Connect provider, such as Microsoft Entra ID, Okta, Keycloak, or Google, alongside or instead of its built-in passkey users. This guide shows how to register the host with a provider, map the provider's groups to Aronia roles, set up step-up authentication for approvals, and test sign-in locally.

Sign-in comes from `Aronia.Identity`, which `AddAdmin()` and `AddMcp()` add to the host automatically. The rest is configuration under `Aronia:Identity`. The [Configuration reference](aronia:$configuration) lists every key, and [Identity, access, and security](aronia:$security) explains roles and grants.

## How a provider sign-in works

Each provider uses the authorization code flow with PKCE, run by ASP.NET Core's OpenID Connect handler.

:::callout{tone=note title="Aronia reads only the ID token"}
Aronia does not call the provider's userinfo endpoint, so every claim it uses (`sub`, `email`, `email_verified`, `name`, your role claim, `amr`, `acr`, and `auth_time`) must be in the ID token itself.
:::

When someone signs in, Aronia looks for the user in this order:

1. The user this provider's subject (`sub`) was linked to at an earlier sign-in.
2. The user whose ID is the token's email, if the email is trusted (see [Link sign-ins by email](#link-sign-ins-by-email)).
3. Otherwise, when just-in-time provisioning is enabled (`Provisioning`, on by default), Aronia creates a new user. Their ID is the trusted email, or the provider's subject when there is no trusted email. A subject that looks like an email address is never used as an ID, so without a trusted email, that sign-in is refused. A subject that is one of Aronia's reserved IDs (the local developer, `system`, or an ID starting `system:`, `service:`, or `deleted-user:`) is likewise never used as an ID, so without a trusted email that sign-in is refused too.

A bare subject never matches an existing user directly. Subjects are unique per provider only, so another provider's user with the same subject is treated as a different user.

## 1. Register the host with the provider

Create an OIDC client (often called a "web application") at the provider. You need:

- **The redirect URI**: `https://cms.example.com/oauth/callback/{name}`, where `cms.example.com` is the CMS's public address (`Aronia:Identity:Issuer`) and `{name}` is the name you give the provider in step 2. In development, use the host's local address, such as `http://localhost:5180/oauth/callback/{name}`.
- **The response type**: authorization code, with PKCE. Aronia sends a client secret too when you configure one.
- **The scopes**: `openid profile email` by default.

Provider names are 1 to 32 characters, starting with a lowercase letter or digit, followed by lowercase letters, digits, and dashes. A provider named `oidc` uses the older callback `/oauth/callback` without a name, and cannot be combined with the older single-provider key `Aronia:Identity:Oidc`. New setups should use `Aronia:Identity:Providers`.

The provider's callback is handled on the CMS's own hostname only. Behind a reverse proxy, [trust the proxy](aronia:$deploy) so the host sees `https` and builds the redirect URI the provider expects.

## 2. Configure the provider

Add the provider under `Aronia:Identity:Providers:{name}`. `Authority` is the provider's issuer URL, from which the host fetches `{Authority}/.well-known/openid-configuration`. Keep `ClientSecret` in user secrets or environment variables, not in `appsettings.json`.

```json
{
  "Aronia": {
    "Identity": {
      "Issuer": "https://cms.example.com",
      "Providers": {
        "entra": {
          "Authority": "https://login.microsoftonline.com/<tenant-id>/v2.0",
          "ClientId": "<application-id>",
          "DisplayName": "Entra ID"
        }
      }
    }
  }
}
```

```text
Aronia__Identity__Providers__entra__ClientSecret=<secret>
```

The sign-in page then shows a "Sign in with Entra ID" button. Without `DisplayName`, the button uses the authority's hostname.

The `Authority` depends on the provider:

| Provider | `Authority` |
|---|---|
| Microsoft Entra ID | `https://login.microsoftonline.com/<tenant-id>/v2.0`, for a single tenant |
| Okta | `https://<your-org>.okta.com`, or an authorization server such as `https://<your-org>.okta.com/oauth2/default` |
| Keycloak | `https://keycloak.example.com/realms/<realm>` |
| Google | `https://accounts.google.com` |

Each provider is independent, so you can configure several side by side (for example, `entra` for staff and `partners` for an agency). Each gets its own callback and button. The host validates the configuration at startup and refuses to start if a provider other than `oidc` has `Authority` without `ClientId` (or the reverse), or if a name is invalid. A partial legacy `Aronia:Identity:Oidc` (or `Providers:oidc`) configuration is not fatal: the scheme stays registered with inert values and nothing challenges it.

## 3. Map provider groups to roles

To manage roles in the provider, set `RoleClaim` to the ID token claim that contains groups or roles, and map its values to Aronia roles:

```json
"entra": {
  "Authority": "https://login.microsoftonline.com/<tenant-id>/v2.0",
  "ClientId": "<application-id>",
  "RoleClaim": "roles",
  "RoleMappings": {
    "CMS.Editor": [ "editor" ],
    "CMS.Admin": [ "admin" ]
  }
}
```

- On every sign-in through the provider, Aronia replaces the roles that came from this provider with what the claim's values map to now. Removing someone from a group takes the role away at their next sign-in. Values without a mapping grant nothing.
- Mapped roles count for seven days after the last group-reading sign-in through the provider (`Aronia:Identity:MappedRolesMaxAge`). A passkey sign-in, another provider, a step-up at the provider, or a provider sign-in with no `RoleClaim` does not renew them. A session started through the provider keeps the roles the provider still gives in the current configuration, until the session ends, at most 12 hours. After that, sign in through the provider again, and the same connections and tokens work at once.
- Keep at least one administrator whose role doesn't come from the provider, assigned in Aronia or granted in configuration. If the provider is down for longer than the limit, mapped roles stop counting.
- These provider grants sit alongside roles assigned in the admin and roles granted in configuration. Mapping never touches the other two.
- Every role named in `RoleMappings` must exist, either as a built-in role (`admin`, `editor`, `author`, `viewer`) or under `Aronia:Access:Roles`. `RoleMappings` without `RoleClaim` also stops the host at startup.
- Without `RoleClaim`, the provider grants no roles, and people get them from Aronia alone (`/admin` → People, or `dotnet aronia users set-roles`).

The claim's values must match exactly what the token contains:

- **Entra ID:** App roles arrive in the `roles` claim as the role's value (`CMS.Editor` above). A `groups` claim contains group object IDs (GUIDs), so its mappings are keyed by GUID.
- **Okta:** Add a groups claim to the ID token in the app or authorization server settings, then set `RoleClaim` to that claim's name.
- **Keycloak:** Add a "Group Membership" mapper with "Add to ID token" on. With "Full group path" on, the values include a leading slash (`/cms-editors`).

In environment variables, a mapping is an indexed array: `Aronia__Identity__Providers__entra__RoleMappings__CMS.Editor__0=editor`. Some platforms disallow dots or dashes in variable names, so use a JSON configuration file for mappings whose values contain them.

## 4. Decide how sign-ins find existing users

### Trusting the email

Aronia trusts an email when the ID token says `email_verified: true`. A token that says `false` is never trusted. A token that omits `email_verified` is trusted only with `TrustEmailWithoutVerification: true`.

Entra ID omits `email_verified`. Turn on `TrustEmailWithoutVerification` only for a provider that issues verified addresses only, such as your own single-tenant workforce directory:

```json
"entra": {
  "TrustEmailWithoutVerification": true
}
```

Without a trusted email, a user is keyed by the provider's subject instead. Email-keyed grants in configuration (`Aronia:Access:Grants`) and invitations do not reach a subject-keyed user, but a configuration grant naming the provider's subject exactly does.

### Link sign-ins by email

By default, a trusted email matches an existing user only when that user has no way to sign in yet: someone invited who has not joined, or an address granted roles in configuration. Anyone who already signs in another way (a passkey, a password, or another provider) is told to sign in the way they usually do. This stops a second provider that vouches for an address from taking over an existing account.

For your organization's own directory, where addresses belong to your users, turn on `LinkByEmail`. A sign-in through the provider then links to the existing user with that address, regardless of how they signed in before:

```json
"entra": {
  "LinkByEmail": true
}
```

Leave it off for providers anyone can register with, such as consumer Google accounts.

### Only people you invited

With `Provisioning: false`, only existing users (invited or already linked) can sign in through the provider. Everyone else is refused.

:::callout{tone=warning title="Keep provisioning on for the first administrator"}
A configuration grant alone does not create a user, so with provisioning off, the first administrator's address is refused too. Leave provisioning enabled while bootstrapping the first administrator below.
:::

## 5. Bootstrap the first administrator

Grant the first administrator's address in configuration, as in [Deploy to production](aronia:$deploy):

```text
Aronia__Access__Grants__owner__User=admin@example.com
Aronia__Access__Grants__owner__Roles__0=admin
```

Then sign in at `/admin` through the provider with that address. If the provider's email is trusted, the new user's ID is `admin@example.com` and the grant applies. If the sign-in shows no admin permissions, the email was not trusted. Check `email_verified` in the provider's ID token, or set `TrustEmailWithoutVerification` where safe.

## 6. Set up step-up for approvals

Approving a changeset, approving a schema plan, running a destructive job, adding or removing a passkey, giving someone access (inviting, recovery links, roles, enabling or deleting a user), and creating tokens and service clients (including rotating a service client's secret) from the admin all require a recent step-up (within `Aronia:Approvals:StepUpWindow`, 10 minutes by default). Connections are created by consenting in the OAuth flow and need no step-up; revoking one needs none either. Destructive schema steps additionally need an approved plan when applying outside development. A provider sign-in counts as a step-up only when both of these hold:

- The ID token meets the provider's rule. That means `amr` names one of `StepUpAmr` (default `["mfa"]`), or `acr` is one of `StepUpAcr`, or `StepUpAnySignIn` is `true`.
- The ID token includes `auth_time`, and it is within the last five minutes.

The step-up page offers a fresh sign-in at the provider the user is linked to. It redirects to the provider with `prompt=login` and `max_age=300`, then checks the response against both rules. A sign-in that starts a session also counts if it meets both checks. A single sign-on session whose second factor happened a day ago does not.

Choose one rule per provider, after decoding an ID token from it to see what it sends:

- **The provider sends `amr`:** Keep the default if it sends `mfa`, or list the methods it does send:
  ```json
  "okta": { "StepUpAmr": [ "mfa", "hwk" ] }
  ```
- **The provider sends an `acr` for strong sign-ins:** Name it in `StepUpAcr`. A Keycloak realm with a step-up flow, for example, sends the `acr` of the level its second factor reaches:
  ```json
  "keycloak": { "StepUpAcr": [ "gold" ] }
  ```
- **The provider says nothing about a second factor, but always asks for one:** Set `StepUpAnySignIn: true`, so any fresh sign-in through it counts. Use it only when the provider (or the directory it federates) enforces multi-factor sign-in for everyone who can reach the CMS.

:::callout{tone=warning title="Some providers can't step up"}
A provider whose ID tokens omit `auth_time` never steps up, whatever the rule, because `iat` says only when the token was made. Dex is one: it sends no `auth_time` even with `prompt=login` and `max_age`. A provider that sends neither `amr` nor `acr`, such as a Keycloak realm without a step-up flow, doesn't step up under the default rule either.

Users on those providers see a "Not confirmed" page when they try to approve a changeset or give someone access. Administrators can still manage people with the CLI, which does not require step-up. Those users can step up with a passkey instead, if built-in users are on and they have one. Their first passkey comes from an invitation accepted before they first sign in through the provider (that provider sign-in then links only with the provider's `LinkByEmail: true`, otherwise they are told to sign in the usual way), or from a recovery link, which for provider-linked users needs `Aronia:Identity:Recovery:AllowLinkedUsers: true`.
:::

## 7. Turn off built-in users (optional)

For an installation where everyone signs in through your provider, turn off built-in users:

```text
Aronia__Identity__BuiltInUsers=false
```

- Passkeys, passwords, and invitation and recovery links are off. An invitation email only tells the user to sign in through the provider. Recovery happens at the provider.
- With exactly one provider configured and built-in users off, sign-in goes straight to it without showing the sign-in page.
- `Aronia:Identity:Passwords: true` together with `BuiltInUsers: false` stops the host at startup.
- Passkeys are no longer offered for step-up, so every approver needs a provider that can step up (see above).

Offboarding then happens in the provider. Removing someone from a group clears their mapped roles at their next sign-in through it. A user you remove there can't sign in again, and their mapped roles stop counting seven days after their last sign-in through the provider (`Aronia:Identity:MappedRolesMaxAge`), including for connections, personal tokens, scheduled publishes, and approvals. To end their sessions and tokens at once, disable the user in Aronia (`dotnet aronia users disable <user>`).

## Test sign-in locally

To try a real provider on your machine, register `http://localhost:<port>/oauth/callback/{name}` as a redirect URI and put the provider's settings in user secrets. In development, the issuer comes from the request, so you don't need `Aronia:Identity:Issuer`. Once any provider is configured, the local developer sign-in is no longer offered.

For a provider that runs locally over plain HTTP, such as Keycloak in a container, turn off `RequireHttpsMetadata` for that provider. Leave it on everywhere else.

```json
"keycloak": {
  "Authority": "http://localhost:8080/realms/aronia",
  "ClientId": "aronia-cms",
  "RequireHttpsMetadata": false
}
```

With Aspire, `WithOidc` in the AppHost passes a provider to the host as `Aronia:Identity:Oidc` (the provider named `oidc`, with its callback at `/oauth/callback`):

```csharp
var aronia = builder.AddAronia<Projects.Example_Cms>("cms");
aronia.WithOidc("https://login.example.com", "aronia", builder.AddParameter("oidc-secret", secret: true));
```

For automated tests, `Aronia.Testing` has `FakeOidcProvider`, a small provider on a loopback port that signs a given user in at once. Its `ProviderConfiguration(name)` gives the host configuration for a named provider, and `FakeOidcUser.Claims` adds claims such as `groups` for role mapping, or `amr` and `auth_time` for step-up. See [Test your site](aronia:$testing).
