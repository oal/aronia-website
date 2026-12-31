Remove a site from a [multi-site](aronia:$sites) installation (for example, the help center from [Add a second site](aronia:$add-a-site)) after you have moved its content elsewhere. Because removing a site deletes everything stored for it, you do it in two stages:

1. Take the site down through normal review while it is still in the code.
2. Remove the site from the code, then apply the `removeSite` step in the [schema plan](aronia:$schema-migrations). If the site still has anything stored for it, the step is destructive and, outside development, requires human approval. Stored items include entries, routes, redirects, live (unexpired, unrevoked) tokens, grants, or webhook filters. A locale no remaining site uses does not by itself make the step destructive. Applying the step still deletes that locale and shared entries' documents in it. If nothing is stored for it, the step applies automatically, even when it has such a locale.

Shared entries, such as authors used by multiple sites, stay because they belong to no site.

## 1. Take the site down

The plan refuses to remove a site while any of its entries are live, held by a scheduled or publishing changeset, referenced from outside the site, or a shared entry has a variant in a locale the site was the last to have. Clear all four while the site is still in the code.

:::callout{tone=warning title="Deploying the removal first stops the host"}
If you deploy the removal first, the plan is refused and the host does not start. The last refusal has no workaround yet: removing a locale isn't supported, so a shared entry with a variant in a locale only the removed site has blocks the removal.
:::

### Unpublish live entries

Find the site's `published` and `changed` entries:

```sh
dotnet aronia find --site help --status published
dotnet aronia find --site help --status changed
```

Unpublish them in one changeset so the whole site goes down together after review. Record each live child explicitly in the same changeset: unpublishing a page is refused while it has live children, so a parent recorded alone fails to publish until its children are recorded too:

```sh
dotnet aronia cs new "Take down the help center"
dotnet aronia unpublish <entry> --changeset <changeset>   # each of the site's live entries
dotnet aronia cs review <changeset>
```

Publish the changeset (`dotnet aronia cs publish <changeset>`) once approved, if your site requires approval. The site's addresses now return `404`. Add redirects in your proxy if visitors still request them.

### Unschedule changesets

List scheduled and publishing changesets that touch the site. A publishing changeset also blocks the removal, but only scheduled (or failed) changesets can be unscheduled:

```sh
dotnet aronia cs ls --site help --state scheduled
dotnet aronia cs ls --site help --state publishing
dotnet aronia cs unschedule <changeset>
```

### Point shared entries elsewhere

A shared entry may link to one of the site's entries, such as an author page linking to a guide. Find references with `dotnet aronia refs <entry>` and update those fields before removing the site.

## 2. Remove the site from code and configuration

In one change and one deploy:

- Delete the site's class and its `AddSite<HelpSite>()` line, and remove the `site:help` key from every `Labels.{language}.resx` file.
- Remove `HelpSite` from every `[AllowedIn<…>]` attribute. If a type was only allowed in that site, either remove the type (which creates its own `prune` step, but only after deleting the type's entries first, not merely unpublishing them, or in a separate later step once the site's entries are gone) or write `[AllowedIn<RemainingSite>]` for the site it should stay in. Dropping the attribute entirely makes the type allowed in every site.
- For a Razor site, remove the templates and views of the types you removed. For a headless front end, regenerate its types (`dotnet aronia codegen`) and remove code that references the site.
- Remove `Aronia:Sites:help` and everything under it from configuration in every environment.

:::callout{tone=warning title="The host stops on stale site configuration"}
The host stops at startup if configuration contains a site it no longer serves.
:::

Build the project, then commit `aronia.schema.json` and `aronia.graphql` with the change (and the regenerated `aronia.gen.ts` for a headless front end).

## 3. Review and apply the plan

Run the new code against a staging copy of the production database first (see [Backups, restores, and staging copies](aronia:$backups)). If the site still has live entries, the host stops at startup in staging instead of in production.

The plan includes a `removeSite` step. If nothing is stored for the site, the step is not destructive and applies automatically. A locale no remaining site uses does not change that, but applying the step deletes the locale and shared entries' documents in it. Otherwise, it is destructive. Use `--json` to see its description listing what will be removed and the removal counts; the terminal text only flags the step as destructive:

```sh
dotnet aronia schema plan --json
```

- In development, run `dotnet aronia schema apply --allow-destructive`.
- In any non-development environment, including staging and production, `--allow-destructive` alone is refused. The host starts with the plan pending. The Query API keeps serving while authoring waits. Have a person approve the plan in the browser after stepping up (`dotnet aronia schema approve`), then run `dotnet aronia schema apply --plan <planHash>`.

## What the step removes

- The site's entries, along with their drafts, versions, checkpoints, parts, published and draft documents, routes, draft routes, route history, placements, drafted places, leases, presence, find keys, reference index, redirects, search documents, and sync bookkeeping, plus vector chunks when vector search is enabled.
- Their drafts and changes in changesets still under way, and the history rows finished changesets kept of them. Those changesets keep any changes to other sites and shared entries, and lose any existing approval just as after a content edit. Abandon any changeset left empty.
- Read and preview tokens for the site, which are revoked along with any tokens derived from them.
- Grants limited to the site or to a page in it.
- The site from webhooks' site filters. A webhook filtered only to that site is disabled with a reason and keeps its filter, so re-enabling it does not widen it to every site.
- Shared entries' documents in any locale that no remaining site uses.

Files stay with their assets because assets are shared; the `blobs.collect` job removes unreferenced files later. The step also purges the site's cache tags so any tag-based CDN drops its pages.

## Check that it worked

- `dotnet aronia schema status` shows nothing pending, and the admin no longer offers the site.
- **System → Sites** in the admin and `dotnet aronia doctor` show only the remaining sites.
- In the admin under **System**, check any webhooks that were filtered to the site.

Removing a single locale from a site is not supported yet.
