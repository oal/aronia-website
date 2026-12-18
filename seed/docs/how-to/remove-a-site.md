This guide takes a site out of an install that serves [several](aronia:$sites): the help centre of [Add a second site](aronia:$add-a-site), say, once its content has moved elsewhere. Removing a site deletes everything stored for it, so it happens in two stages. First you take the site down through the usual review, while it is still in the code. Then you remove it from the code, and the [schema plan](aronia:$schema-migrations) deletes what is left in one destructive step that a person approves.

Shared entries, such as the authors both sites use, stay: they belong to no site.

## 1. Take the site down

The plan refuses to remove a site while any of its entries is live, while a scheduled changeset holds one, or while an entry outside the site refers to one. Deal with all three while the site is still in the code. If you deploy the removal first, the plan is refused and the host doesn't start.

**Unpublish everything that is live.** Find the site's live entries, those `published` and those `changed` since:

```sh
dotnet aronia find --site help --status published
dotnet aronia find --site help --status changed
```

Unpublish them in one changeset, so the whole site goes down at once and goes through review like any other change. A page with live children can only be unpublished with them, which one changeset also takes care of:

```sh
dotnet aronia cs new "Take down the help centre"
dotnet aronia unpublish <entry> --changeset <changeset>   # each of the site's live entries
dotnet aronia cs review <changeset>
```

Publish it (`dotnet aronia cs publish <changeset>`), once it is approved where your environment requires approval. The site's addresses now answer 404. Redirect them elsewhere in your proxy if people still use them.

**Take its entries off the schedule.** List the scheduled changesets that touch the site, and unschedule them:

```sh
dotnet aronia cs ls --site help --state scheduled
dotnet aronia cs unschedule <changeset>
```

**Point shared entries elsewhere.** A shared entry may link to a site's entry, such as an author's page linking to a guide. Find them with `dotnet aronia refs <entry>`, and change those fields to point to something else.

## 2. Remove it from the code and the configuration

In one change, and one deploy:

- Delete the site's class and its `AddSite<HelpSite>()` line.
- Remove `HelpSite` from every `[AllowedIn<…>]`. A type that was allowed only in that site is now a type you remove too, with its own `prune` step, or one you keep for another site.
- For a Razor site, remove the templates and views of the types you removed. For a headless front end, regenerate its types (`dotnet aronia codegen`) and remove the code that names the site.
- Remove the site's configuration, `Aronia:Sites:help` and everything under it, in every environment. The host stops at startup on configuration for a site it doesn't serve.

Build, and commit `aronia.schema.json` and `aronia.graphql` with the change.

## 3. Review and apply the plan

Run the new code against a staging copy of the production database first (see [Backups, restores, and staging copies](aronia:$backups)): if the site still has something live, the host stops at startup there instead of in production.

The plan has a `removeSite` step. When nothing was ever stored for the site, it isn't destructive and applies on its own. Otherwise it is destructive, and its description lists what goes:

```sh
dotnet aronia schema plan
```

- **In development**, apply it with `dotnet aronia schema apply --allow-destructive`.
- **In production**, the host starts with the plan pending: the Query API keeps serving, and authoring waits. A person approves the plan in the browser after stepping up (`dotnet aronia schema approve`), and then `dotnet aronia schema apply --plan <planHash>` applies exactly what was approved.

## What the step removes

- The site's entries, with their drafts, versions, checkpoints, routes and route history, redirects, search documents, and sync bookkeeping.
- Their drafts and changes in changesets still under way. Those changesets stay with what they hold of other sites and shared entries, and lose an approval as after any change to their content; abandon one that is left empty.
- Read and preview tokens for the site, which are revoked (with the tokens made from them).
- Grants limited to the site, or to a page in it.
- The site in webhooks' site filters. A webhook filtered to that site alone is disabled with the reason, and keeps its filter, so enabling it again never widens it to every site.
- Shared entries' documents in a locale that no remaining site has.

Files stay with their assets, which are shared; the `blobs.collect` job removes those nothing refers to any more. The step purges the site's cache tags, so a CDN that purges by tag drops its pages.

## Check that it worked

- `dotnet aronia schema status` shows nothing pending, and the admin no longer offers the site.
- **Settings → Sites** in the admin, and `dotnet aronia doctor`, show only the remaining sites.
- In the admin under **System**, check the webhooks that were filtered to the site.

Removing one locale from a site isn't supported yet.
