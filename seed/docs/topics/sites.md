One Aronia install can serve several **sites**: a shop and its help centre, one brand per market, a main site and a campaign site. Each site has its own pages, addresses, and settings, and they share one content model, one team, one media library, and one deploy. This guide explains what belongs to a site, what doesn't, and when several sites in one install is the wrong choice.

## What a site is

A site is a class in your [content model](aronia:$content-model), registered on the host:

```csharp
[Site("main", "en", "nb", UrlStrategy = UrlStrategy.LocalePrefixExceptDefault), Display("Shop")]
public sealed partial class MainSite : ISite;

[Site("help", "en", "nb", UrlStrategy = UrlStrategy.LocalePrefixExceptDefault), Display("Help centre")]
public sealed partial class HelpSite : ISite;
```

```csharp
builder.AddAronia(cms => cms
    .UsePostgres(builder.Configuration.GetConnectionString("aronia")!)
    .AddContentModel<SiteModel>()
    .AddSite<MainSite>()
    .AddSite<HelpSite>());
```

The ID (`main`, `help`) is how APIs, grants, plans, and configuration name the site, and it never changes. The label from `[Display]` is the name people see in the admin, and a `Labels.{language}.resx` file translates it under the key `site:{id}`.

Each site has its own:

| Setting | Source |
|---|---|
| Locales, URL strategy, and fallbacks | `[Site]` attribute (see [Localization](aronia:$localization)) |
| Page tree, routes, and redirects | Site content; both sites can have `/about` (see [Pages and routes](aronia:$routes)) |
| Singletons such as menus and site settings | Site content |
| Per-environment addresses and indexing | Configuration keys `Aronia:Sites:{site}:Origin`, `:Aliases`, `:Indexable`, and `:PreviewUrl`, never the database (see [Configuration](aronia:$configuration)) |

Everything else is shared across the install: the content model, users, roles, approvals, the media library, webhooks, jobs, and the deploy itself.

## Site entries and shared entries

Every entry either belongs to one site or is **shared**. Pages always belong to a site. Other entries, such as authors, tags, or a shared component, can be created without a site so every site can refer to them. For example, one author entry can serve both the shop's journal and the help centre.

Add `[AllowedIn<TSite>]` to a type to limit its entries to specific sites. Types with `[AllowedIn]` cannot be shared.

A site's entries can reference their own site's entries and shared entries, never another site's entries. A shared entry is served on every site, so it can only point to a site's entry through an optional reference or a link. That reference resolves only when reading that site. All other cross-site references are refused on write (`crossSite`).

Shared entries also follow their own permission rule. A grant limited to a site can never edit a shared entry, because the change would affect every other site too. Only a grant without a site limit (for example, `editor,types=author|tag`) can edit shared entries. Readers with access to a site can still read and select shared entries. See [Identity, access, and security](aronia:$security).

## How a request finds its site

Front ends identify sites by host name. A Razor site in the host, `@aronia-cms/astro`, and `@aronia-cms/tanstack-start` all pick a request's site the same way:

1. In preview, use the preview token's site.
2. Otherwise, use the site whose origin or alias matches the request's host name.

You can also pass a site name explicitly to pin a front end to one site. Pages whose site is picked by host name include `Vary: Host`, so the page cache keeps one copy per site. CDNs already key caches by host name. See [Add a second site](aronia:$add-a-site) for each front end.

The [Query API](aronia:$query-api) and [GraphQL](aronia:$graphql) take the site on each read (`site=`, `/sites/{site}/…`, or the `site:` argument). `resolve?url=` picks the site from a full URL, so other front ends can serve several sites the same way.

## Preview per site

Each site has its own **preview address**. By default it is the site's origin with the standard route (`/__aronia/preview`). Set `Aronia:Sites:{site}:PreviewUrl` when previews run on a different host.

The host builds every preview link from that address. The admin's preview pane, MCP's preview links, `dotnet aronia cs preview`, and the assistant all open the right site's front end. See [Live preview](aronia:$preview).

## In the admin

With more than one site, the admin's switcher lists each site plus **All sites** for users who can access several.

- Home, Changesets, and search follow the selected site.
- Media, People, and System cover every site.
- Content belongs to one site at a time; under **All sites**, the admin asks you to pick one.

A changeset can hold entries from several sites, and the Changesets list shows which sites each changeset touches. See [The admin UI](aronia:$admin).

## Adding and removing sites

Sites are added and removed through the [schema plan](aronia:$schema-migrations). Adding a site is a safe step that applies automatically.

Removing a site is refused while any of its entries are live, scheduled, or referenced from outside the site. Once clear, removal is a destructive step. It deletes the site's entries and their history, revokes its tokens, and removes grants limited to it. Shared entries stay. See [Add a second site](aronia:$add-a-site) and [Remove a site](aronia:$remove-a-site).

## When to use separate installs instead

Content model changes and Aronia upgrades ship to every site in an install at once, and sites share a database, user list, and media library. An administrator without a site limit manages all of them.

| Setup | Best for |
|---|---|
| Several sites in one install | One organisation's related sites (brands, markets, or sub-sites) managed by the same team, sharing content, and moving on the same model schedule. |
| Separate installs | Unrelated tenants (such as different customers) or teams whose content model must move independently. |

Two settings apply across every site today: assets are served from one origin (`Aronia:Media:BaseUrl`), and approval rules (four-eyes and who may approve) apply alike to every site. You can limit approval requirements to specific sites with `Aronia:Approvals:Sites`.
