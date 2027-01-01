Give someone a role that works only in part of your content: one site, one page and everything under it, specific content types, specific locales, or only the entries they created. This guide shows how to create and change limited grants in the CLI or the admin, and how to check what a person can do.

For the permission model and how limits combine, see [Identity, access, and security](aronia:$security). For every permission, built-in role, grant key and scope, see [Permissions and scopes](aronia:$permissions#grant-limits).

## What you need

- Someone who can manage roles in the environment, signed in with `dotnet aronia login --admin` or an administrator in `/admin` under **People**. Managing roles needs `roles.manage` and every permission the role grants, except `assistant.use` and `statistics.read`.
- The ID of the page a subtree limit starts at, if you use one. `dotnet aronia tree main` shows the tree and IDs.
- A role that exists: a built-in role (`admin`, `editor`, `author`, `viewer`) or one defined under `Aronia:Access:Roles`. See [Custom roles](aronia:$permissions#custom-roles).

## How the limits combine

A grant gives a user a role within limits. Every limit on one grant applies together, and multiple grants for the same user add up. For example, a blog author who also keeps the tags holds two grants: `author` under the blog's page, and `author` for the types `author` and `tag`.

A site limit narrows both reading and editing. The subtree, types, locales and own-entry limits narrow only what the user can change, so the user can still read the rest of the site and pick references outside their part.

- A locale limit does not cover data shared across every locale, such as invariant fields, the page's place in the tree, or deleting and moving it.
- Entries without a route, such as authors and tags, are not under any page, so give them a `types=` grant instead of a `subtree=` grant.
- Shared entries (those that belong to no site, such as authors used by [several sites](aronia:$sites)) sit outside any site. Because editing a shared entry affects every site that uses it, a grant limited to a site cannot change shared entries. Only a grant without a site limit (such as `editor,types=author`) allows editing them. Everyone who can read a site can still read and pick shared entries, and the admin opens them read-only for someone limited to a site, explaining why.

[Permissions and scopes](aronia:$permissions#grant-limits) lists each key and the full rules for changesets, filtered operations and delegating grants.

## Give a limited grant

1. Find the page ID for a subtree limit:

   ```sh
   dotnet aronia tree main
   ```

2. Invite someone with a limited grant, or change an existing user's assigned grants. For example, let Kari edit and publish the blog section, and Ola translate into Norwegian:

   ```sh
   dotnet aronia users invite kari@example.com --grant "editor,site=main,subtree=0195f3a2-5b1c-7d2e-8f3a-4b5c6d7e8f90"
   dotnet aronia users set-roles ola@example.com --grant "editor,site=main,locales=nb"
   ```

   `--grant` takes the role first, followed by `site=`, `subtree=` (a page ID), `types=`, `locales=` (lists separated by `|`), and `own`. You can repeat `--grant`. `set-roles` replaces the user's assigned grants with the roles and grants you give it; roles from configuration and identity providers stay.

3. In the admin, open **People** and edit the person's roles and grants if you prefer not to use the CLI.

4. To declare the same grant in configuration, put the limits next to `Roles`:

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

   [Configuration](aronia:$configuration#access-and-approvals-aronia-access-aronia-approvals) lists the grant keys and defaults. [Grants](aronia:$permissions#grants) describes the three sources of grants and how to set them with environment variables.

## What a limited grant allows

A limited grant gives content permissions only, not platform permissions such as `users.manage` or `schema.apply`, even with the `admin` role. It can include `content.*`, `changesets.approve`, `assets.upload`, `assistant.use`, `statistics.read`, `forms.readSubmissions` when named directly in the role (not through a limited `*` or `admin`), and field permissions.

You can only give a grant that one of your own grants contains. A grant limited to own entries (`own`) covers no other grant, so it cannot be delegated.

Changesets follow the site limit:

- A changeset whose entries are all in other sites is hidden from the user: operations naming it return `not_found`, and lists omit it. A changeset stays visible when it has no entries, holds an entry in a readable site, holds a shared entry, or when the user owns or wrote to it. Published and abandoned changesets keep the sites they had when they ended, which populate `sites` and the `site` filter.
- The changeset's owner, or a grant with `content.write` in one of its sites, can edit its title and description.
- A reviewer must be able to read every site the changeset touches to approve it; otherwise approval is refused before anything is recorded.
- Scheduled publishes, runs, and webhooks re-check the actor's current access and rights when they run, and fail or stop if the actor can no longer act or has lost the needed rights.

[Rules for limited grants](aronia:$permissions#rules-for-limited-grants) has the complete rules for changesets, events, history, sync, and stored run results.

## Check it worked

1. Run `dotnet aronia whoami` to see the signed-in actor, its scopes, and its permissions.
2. Run `dotnet aronia op access.mine` to see effective permissions per site and content type, with any limited grants.
3. Sign in as the limited user and confirm that entries outside their scope are read-only in the admin, and that entries in other sites are not listed.
