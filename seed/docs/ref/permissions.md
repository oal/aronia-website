This page lists every permission Aronia checks and the operations it gates, the built-in roles, how to define roles and grants in configuration, the limits a grant can have, and the OAuth scopes a token includes. For how identity, approvals, and the audit trail fit around them, read [Identity, access, and security](aronia:$security) first.

Every operation runs through one executor, whatever surface calls it: the admin, the Authoring API, the [CLI](aronia:$cli), MCP, or an [event handler](aronia:$event-handlers). Before the handler runs, the executor checks the token's scopes, then the actor's permissions:

```text
effective rights = grants(user) ∩ scopes(token) ∩ policy(client kind, environment)
```

A user with no grants has no permissions, regardless of a token's scopes. A refusal is the problem `refused` with the reason `missingScope` or `missingPermission`, and it is recorded in the audit trail as `operation.refused`.

## Permissions

Every operation needs the permission its scope implies (`content:write` implies `content.write`, for example), plus any it declares, plus any its input implies. Operations under the `admin` scope imply no default permission and always declare one.

| Permission | What it gates |
|---|---|
| `content.read` | Reading drafts, versions, and history through the Authoring API: `entries.get`, `entries.singleton`, `entries.getVersion`, `entries.find`, `entries.search`, `entries.versions`, `entries.diff`, `entries.whereUsed`, `entries.events`, `sites.list`, `sites.tree`, `changesets.get`, `changesets.list`, `changesets.diff`, `changesets.validate`, `schema.get`, `schema.plan`, `sync.changes`, `sync.sources`, `uploads.get`, `uploads.file`. Also `preview.createToken`, and the operations on a user's own resources: their tokens, connections, passkeys, runs, and preferences, `access.mine`, `roles.list`, and `system.status`. |
| `content.write` | Creating entries and writing drafts: `entries.create`, `entries.update`, `entries.addLocale`, `entries.duplicate`, `entries.replacePart`, `entries.restoreVersion`, the `drafts.*` operations but `drafts.list` (which needs `content.read`), `components.extract` and `components.inline`, creating and editing changesets (`changesets.create`, `update`, `addEntry`, `removeEntry`, `requestReview`, `abandon`), `plans.apply`, `migrations.run`, `sync.push`, and `sync.fetchFiles`. A [field permission](#field-permissions) narrows it. |
| `content.publish` | `entries.publish`, `entries.unpublish`, `entries.move`, `changesets.publish`, `changesets.schedule`, and `changesets.unschedule`, and `sync.pull` (which needs `content.write` too). A plan or content migration with `publish: true` needs it too. |
| `content.delete` | `entries.delete` and `entries.restore`. Publishing a changeset that deletes an entry needs it too. |
| `content.visibility` | Changing who can read an entry: `entries.setVisibility`, `visibility` on `entries.create` (anything but `public`), a plan's or a sync's visibility change, and any move or publish that makes pages more public. See [Members-only content](aronia:$visibility). |
| `content.backdate` | Creating an entry with its original publish time (`publishedAt` on `entries.create` and on a plan's `create` step). An [explicit permission](#explicit-permissions). |
| `changesets.approve` | `changesets.approve` and `changesets.reject`, with `content.publish`. Approving also requires a person in a browser session with a recent step-up. |
| `assets.upload` | `uploads.create`. |
| `assistant.use` | Using the [admin assistant](aronia:$admin-assistant), which spends the host's model budget. It grants no other permissions: the assistant can change only what the user can. |
| `schema.apply` | `schema.apply` and `schema.approve`. |
| `users.manage` | `users.list`, `users.get`, `users.invite`, `users.recover`, `users.revokeInvitation`, `users.disable`, `users.enable`, and `users.delete`. Recovering, disabling, enabling, or deleting a user, or revoking their invitation, also needs every permission that user holds. |
| `roles.manage` | `users.setRoles`, and `users.invite` with roles or grants. Giving or taking away a role also needs every permission the role grants. |
| `settings.manage` | `environment.adopt` (`aronia env adopt`), and with `content.delete`, `system.reset` (`aronia reset`). |
| `webhooks.manage` | The `webhooks.*` operations and `events.types`. |
| `jobs.run` | `jobs.list`, `jobs.get`, `jobs.getRun`, and `jobs.run`. |
| `handlers.manage` | `handlers.list`, `handlers.failures`, `handlers.replay`, `handlers.skip`, and `handlers.forget`. |
| `tokens.manage` | The `clients.*` operations (service clients), creating service and read tokens, and listing or revoking other users' tokens and connections (`--all`). |
| `audit.read` | Other users' runs (`runs.list` with `all`, `runs.get`), and all events of an entry in `entries.events` (by default, a caller sees only the entry's own events, its changesets' events, and their own events). |
| `graphql.register` | `graphql.registerDocuments` and `graphql.listDocuments`: what a front end's deploy pipeline needs to register trusted documents. |
| `sync.readPersonalData` | Reading `[PersonalData]` values unscrubbed from `sync.changes` where `Aronia:Sync:RequireScrub` is off. An [explicit permission](#explicit-permissions). |

The operation catalog (`GET /operations` on the Authoring API) lists each operation's scope and permissions; `aronia ops <name>` describes one.

### Explicit permissions

`content.backdate` and `sync.readPersonalData` are explicit: `*` doesn't stand for them, so not even the `admin` role has them. A role has them only by naming them, and no built-in role does. Backdating makes content look older than it is, and unscrubbed personal data shouldn't leave production by accident, so both have to be given on purpose. Name one in a [custom role](#custom-roles) for the import or sync that needs it.

The local developer, the identity a development host signs you in as over loopback, holds every permission, the explicit ones included.

### Field permissions

A field with `[RequiresPermission<T>]` changes only for an actor with the permission `T`, where `T` is a type that implements `IPermission`. The permission's name is the type's name:

```csharp
public sealed class SeoPermission : IPermission;

[Page("article")]
public sealed partial record Article : IPage<Article>
{
    [RequiresPermission<SeoPermission>]
    public SeoMeta Seo { get; init; } = new();
}
```

The core checks it on every write at any depth, including inside a plain object, a list, or a component. Sending a value back unchanged needs no permission. A field permission narrows `content.write`: the `content:write` scope covers it, and `*` stands for every field permission. Give it by naming it in a role (`"SeoPermission"`).

## Built-in roles

| Role | Permissions |
|---|---|
| `admin` | `*`: every permission except the explicit ones (`content.backdate`, `sync.readPersonalData`) |
| `editor` | `content.read`, `content.write`, `content.publish`, `content.delete`, `content.visibility`, `changesets.approve`, `assets.upload`, `assistant.use` |
| `author` | `content.read`, `content.write`, `assets.upload`, `assistant.use` |
| `viewer` | `content.read` |

An `editor` has no field permissions, so it can't change a field with `[RequiresPermission]`. `aronia roles` lists the roles a host has, with their permissions.

## Custom roles

Roles are defined in configuration only, under `Aronia:Access:Roles`, so they deploy with the code and are the same in every environment. Each key is a role name and its value is a list of permissions:

```json
{
  "Aronia": {
    "Access": {
      "Roles": {
        "seoEditor": [ "content.read", "content.write", "SeoPermission" ],
        "importer": [ "content.read", "content.write", "content.publish", "content.backdate" ],
        "frontEndDeploy": [ "graphql.register" ]
      }
    }
  }
}
```

A role named like a built-in role replaces it. A name that isn't a built-in permission is taken as a field permission, so a misspelled permission grants nothing: check the result with `aronia roles`.

## Grants

A grant gives a user a role. Grants come from three places, and they add up:

1. **Configuration**, under `Aronia:Access:Grants:{name}`. Use it for the first administrators and for the site's own code: an event handler or job acts as `system:{name}` and holds what a grant to that ID gives, plus `content.read`.
2. **Assigned grants**, set in the admin under People, or with `aronia users invite --role` and `aronia users set-roles`.
3. **Provider grants**, from an OIDC provider's `RoleMappings`, replaced on each sign-in.

| Key | What it is |
|---|---|
| `Aronia:Access:Grants:{name}:User` | The user: an email address (matched in lowercase) or an identity provider's subject. Omit it to use `{name}`. |
| `Aronia:Access:Grants:{name}:Roles` | The roles granted. A grant without roles stops the host at startup. |

A plain name for the grant keeps every key valid as an environment variable:

```sh
Aronia__Access__Grants__ops__User=ops@example.com
Aronia__Access__Grants__ops__Roles__0=admin
```

Two grants of the same user with the same limits stop the host at startup: merge them. Grants with different limits are allowed.

No one can give more than they hold. Granting a role needs `roles.manage` and every permission the role grants (except `assistant.use`, which adds no other permissions). Issuing a service token or client needs every permission of its roles, everywhere. Disabling, recovering, or deleting a user needs every permission that user holds. Neither `users.setRoles`, `users.disable`, nor `users.delete` removes `roles.manage` from the last user who can assign roles, except on a development host.

## Grant limits

A grant can be limited to part of the content. Every limit that is set applies (they combine with "and"). Grants add up across each other (they combine with "or"), and there is no deny. A blog author who also manages authors and tags holds two grants: `author` under the blog's page, and `author` for the types `author` and `tag`.

| Limit | Configuration key | `--grant` | What it narrows |
|---|---|---|---|
| Site | `Aronia:Access:Grants:{name}:Site` | `site=main` | Everything the grant gives, reading included. Entries of another site are `not_found`. Shared entries (of no site) stay readable but are never changed through a site-limited grant: see below. |
| Subtree | `Aronia:Access:Grants:{name}:Subtree` | `subtree=<page id>` | Changes to the page, its descendants, and the entries whose routes are anchored under them (a collection mounted there, or a reference anchor in the subtree). The page is referenced by ID, so the limit stays attached when the page is moved or renamed. |
| Types | `Aronia:Access:Grants:{name}:Types` | `types=article\|tag` | Changes to entries of these content types. Entries without a route (authors, tags, settings) are never in a subtree, so a types limit is how you cover them. It covers asset types too. |
| Locales | `Aronia:Access:Grants:{name}:Locales` | `locales=en\|nb` | Changes to these locales' variants. A locale limit never covers the invariant part: shared fields, the entry's place, deleting, or moving it. |
| Own entries | `Aronia:Access:Grants:{name}:OwnOnly` | `own` | Changes to entries the holder created. |

The subtree, types, locales, and own-entries limits narrow what the grant lets its holder change: writing drafts, creating, moving, deleting, setting visibility, publishing, and approving. Reading stays across the site, so a user limited to the blog still sees the rest of the tree, read-only in the admin, and can pick references outside it. An empty `Types` or `Locales` list would give nothing, so it stops the host at startup.

In configuration, the limits sit alongside `Roles`:

```json
{
  "Aronia": {
    "Access": {
      "Grants": {
        "kari": {
          "User": "kari@example.com",
          "Roles": [ "editor" ],
          "Site": "main",
          "Locales": [ "nb" ]
        }
      }
    }
  }
}
```

On the command line, `aronia users invite` and `aronia users set-roles` take `--grant`, which you can repeat. The value is the role first, then the limits, separated by commas. Separate the values of a list with `|`, and quote the whole value so the shell doesn't read the `|`:

```sh
dotnet aronia users set-roles kari@example.com --grant "editor,site=main,locales=nb"
dotnet aronia users set-roles ola@example.com author --grant "editor,subtree=0195f3a2-5b1c-7d2e-8f3a-4b5c6d7e8f90"
```

The roles named as arguments hold everywhere, each `--grant` only within its limits, and together they replace the user's assigned grants. Roles from configuration and identity providers stay.

The checks that apply to limited grants:

- **Shared entries are their own place.** An entry of no site (an author, a tag, a shared component that several sites use) is outside every site limit's reach for changes, whichever site refers to it. Only a grant without a site limit changes it, such as `editor,types=author|tag`. `entries.get`'s `sys.rights` says so for a site-limited actor, and the admin opens the entry read-only.
- **Content permissions only.** A limited grant gives only permissions about content: `content.*`, `changesets.approve`, `assets.upload`, `assistant.use`, and field permissions. It never gives `schema.apply`, `users.manage`, `roles.manage`, `settings.manage`, `webhooks.manage`, `jobs.run`, `handlers.manage`, `tokens.manage`, `audit.read`, `graphql.register`, or `sync.readPersonalData`, even when its role is `admin`.
- **Where a page is** depends on the layer written: a write to the shared draft takes the page's drafted place, a write to a changeset its place in that changeset, and a publish each entry's place after the publish. `aronia tree` shows the place for a layer.
- **Moves are checked at both ends.** Moving a page, creating one under a parent, or changing a reference that anchors a route requires permission both where the entry is and where it goes.
- **Changesets are checked per entry.** Publishing, scheduling, approving, or rejecting a changeset requires permission for every entry in it, so a reviewer never approves only the part they could see. A refusal names up to 20 of the entries in its `errors`.
- **No escalation.** Giving a grant needs `roles.manage`, every permission the role grants, and your own grant with those permissions and limits no narrower than the new grant's. A grant limited to your own entries contains no other grant, so it can't be given onward.

## Scopes

A token includes OAuth scopes. They are coarse, and each covers a set of permissions; an actor's effective permissions are those their grants give that the token's scopes cover.

| Scope | Operations it allows | Permissions it covers |
|---|---|---|
| `content:read` | Reading, and a user's own tokens, connections, and preferences | `content.read`, `sync.readPersonalData` |
| `content:write` | Writing drafts and changesets, uploads, visibility | `content.write`, `assets.upload`, `content.visibility`, `content.backdate`, `assistant.use`, every field permission |
| `content:publish` | Publishing, scheduling, moving, approving | `content.publish` |
| `content:delete` | Deleting and restoring | `content.delete` |
| `schema:apply` | Applying and approving schema plans | `schema.apply` |
| `admin` | Every operation | Every permission the grants give |

No scope but `admin` covers `changesets.approve` or the platform permissions (`users.manage`, `tokens.manage`, `webhooks.manage`, and the rest). An `admin` user whose token has only `content:read` and `content:write` acts with `content.read`, `content.write`, `assets.upload`, `content.visibility`, `assistant.use`, and every field permission, and nothing more.

Who can ask for which scopes:

| Client | Scopes |
|---|---|
| The admin, in a browser session | Every scope. |
| `aronia login` | `content:read`, `content:write`, `content:publish`, `content:delete`, and `schema:apply`. `--admin` adds `admin`, offered only to a user whose grants go beyond content. |
| Other OAuth clients (remote MCP hosts) | `content:read`, `content:write`, `content:publish`, and `content:delete` only; `content:read` and `content:write` when they ask for none. The consent page offers only the scopes the user's grants allow. |
| Personal access tokens (`aronia token create --scope`) | Any scope the creating token includes (asking for another is refused with `missingScope`); the creating token's scopes when none is given. |
| Read tokens (`arr_…`) | None: a read token reads the Query API only, for one site and the visibility groups it was created with. |

`aronia whoami` shows the scopes the stored token includes, and the `access.mine` operation reports the actor's effective permissions per site and type, with any limited grants.

## Agents

An agent acts with its user's grants, narrowed by its token's scopes, under the same checks. Remote MCP hosts are always agents; the CLI is one when it runs under a coding agent (`ARONIA_AGENT`, or the markers coding agents set) and then uses the agent token `aronia login --agent` stores. Beyond that:

- An agent's writes go to its own per-client changeset unless it names a changeset or the shared draft.
- Every change an agent makes to published content, and every destructive operation, needs the confirm token from a dry run.
- The [admin assistant](aronia:$admin-assistant) writes to a changeset per conversation instead, and only there. It can't publish or approve at all.
- In production, publishing what an agent wrote needs a person's approval by default (`Aronia:Approvals`).
- An agent can't approve a changeset or a schema plan, can't receive an invitation or recovery link (`--link`), can't change passkeys, and can't change its user's preferences. These are refused as `refused`/`personRequired`.

Approving needs a person in a browser session on the host's own pages with a recent step-up, so no token with API scopes alone can approve, whatever its kind. See [Approvals and passkey step-up](aronia:$security).
