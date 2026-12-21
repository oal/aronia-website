Remove a site from a [multi-site](aronia:$sites) installation (for example, the help centre from [Add a second site](aronia:$add-a-site)) after you have moved its content elsewhere. Because removing a site deletes everything stored for it, you do it in two stages:

1. Take the site down through normal review while it is still in the code.
2. Remove the site from the code, then apply the `removeSite` step in the [schema plan](aronia:$schema-migrations). If anything was stored for the site, the step is destructive and requires human approval. If nothing was ever stored for it, the step applies automatically.

Shared entries, such as authors used by multiple sites, stay because they belong to no site.

## 1. Take the site down

The plan refuses to remove a site while any of its entries are live, held by a scheduled changeset, or referenced from outside the site. Clear all three while the site is still in the code. If you deploy the removal first, the plan is refused and the host does not start.

### Unpublish live entries

Find the site's `published` and `changed` entries:

```sh
dotnet aronia find --site help --status published
dotnet aronia find --site help --status changed
```

Unpublish them in one changeset so the whole site goes down together after review. Putting them in one changeset also unpublishes pages together with their live children:

```sh
dotnet aronia cs new "Take down the help centre"
dotnet aronia unpublish <entry> --changeset <changeset>   # each of the site's live entries
dotnet aronia cs review <changeset>
```

Publish the changeset (`dotnet aronia cs publish <changeset>`) once approved, if your site requires approval. The site's addresses now return `404`. Add redirects in your proxy if visitors still request them.

### Unschedule changesets

List scheduled changesets that touch the site and unschedule them:

```sh
dotnet aronia cs ls --site help --state scheduled
dotnet aronia cs unschedule <changeset>
```

### Point shared entries elsewhere

A shared entry may link to one of the site's entries, such as an author page linking to a guide. Find references with `dotnet aronia refs <entry>` and update those fields before removing the site.

## 2. Remove the site from code and configuration

In one change and one deploy:

- Delete the site's class and its `AddSite<HelpSite>()` line.
- Remove `HelpSite` from every `[AllowedIn<…>]` attribute. If a type was only allowed in that site, either remove the type (which creates its own `prune` step) or keep it for another site.
- For a Razor site, remove the templates and views of the types you removed. For a headless front end, regenerate its types (`dotnet aronia codegen`) and remove code that references the site.
- Remove `Aronia:Sites:help` and everything under it from configuration in every environment. The host stops at startup if configuration contains a site it no longer serves.

Build the project, then commit `aronia.schema.json` and `aronia.graphql` with the change.

## 3. Review and apply the plan

Run the new code against a staging copy of the production database first (see [Backups, restores, and staging copies](aronia:$backups)). If the site still has live entries, the host stops at startup in staging instead of in production.

The plan includes a `removeSite` step. If nothing was ever stored for the site, the step is not destructive and applies automatically. Otherwise, it is destructive and its description lists what will be removed:

```sh
dotnet aronia schema plan
```

- In development, run `dotnet aronia schema apply --allow-destructive`.
- In production, the host starts with the plan pending. The Query API keeps serving while authoring waits. Have a person approve the plan in the browser after stepping up (`dotnet aronia schema approve`), then run `dotnet aronia schema apply --plan <planHash>`.

## What the step removes

- The site's entries, along with their drafts, versions, checkpoints, routes, route history, redirects, search documents, and sync bookkeeping.
- Their drafts and changes in open changesets. Those changesets keep any changes to other sites and shared entries, and lose any existing approval just as after a content edit. Abandon any changeset left empty.
- Read and preview tokens for the site, which are revoked along with any tokens derived from them.
- Grants limited to the site or to a page in it.
- The site from webhooks' site filters. A webhook filtered only to that site is disabled with a reason and keeps its filter, so re-enabling it does not widen it to every site.
- Shared entries' documents in any locale that no remaining site uses.

Files stay with their assets because assets are shared; the `blobs.collect` job removes unreferenced files later. The step also purges the site's cache tags so any tag-based CDN drops its pages.

## Check that it worked

- `dotnet aronia schema status` shows nothing pending, and the admin no longer offers the site.
- **Settings → Sites** in the admin and `dotnet aronia doctor` show only the remaining sites.
- In the admin under **System**, check any webhooks that were filtered to the site.

Removing a single locale from a site is not supported yet.
