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

Each site has:

- **its locales**, URL strategy, and fallbacks, from `[Site]` (see [Localization](aronia:$localization));
- **its own tree**, routes, and redirects: both sites can have a page at `/about` (see [Pages and routes](aronia:$routes));
- **its own singletons**, such as menus and site settings;
- **its addresses in each environment**, from configuration and never from the database: its origin and aliases, whether search engines may index it, and where it is previewed (`Aronia:Sites:{site}:Origin`, `:Aliases`, `:Indexable`, `:PreviewUrl`; see [Configuration](aronia:$configuration)).

Everything else is the install's, and every site shares it: the content model, users, roles and approvals, the media library, webhooks, jobs, and the deploy itself.

## Site entries and shared entries

Every entry either belongs to one site or is **shared**. Pages always belong to a site. Other entries, such as authors, tags, or a shared component, can be created without a site, and then every site can refer to them: an author writes for both the shop's journal and the help centre, and is one entry. `[AllowedIn<TSite>]` on a type limits its entries to some sites, which also means they can't be shared.

A site's entries can refer to their own site's entries and to shared ones, never to another site's. A shared entry is served on every site, so it can point to a site's entry only through an optional reference or a link, which resolves only where that site is read. Anything else is refused when it is written (`crossSite`).

Shared entries are their own place for permissions too. A grant limited to a site never changes a shared entry, whichever site uses it, because the change would show on every other site as well. Only a grant without a site limit does, such as one for the types `author` and `tag`. Everyone who can read a site can still read and pick shared entries. See [Identity, access, and security](aronia:$security).

## How a request finds its site

Sites are told apart by host name. A Razor site in the host, and a headless app on `@aronia-cms/astro` or `@aronia-cms/tanstack-start`, both pick the site of a request the same way: in preview the preview token's site, else the site whose origin (or alias) is the request's host name. A site can also be named explicitly, which pins a front end to it. Pages picked by host name are sent with `Vary: Host`, so the page cache keeps one copy per site; CDNs key their cache on the host name already. See [Add a second site](aronia:$add-a-site) for each front end.

The [Query API](aronia:$query-api) and [GraphQL](aronia:$graphql) take the site in each read (`site=`, `/sites/{site}/…`, a `site:` argument), and `resolve?url=` picks it from a full URL, so any other front end can serve several sites the same way.

## Preview per site

Each site is previewed at its own **preview address**: by default its origin with the standard route, `/__aronia/preview`, and `Aronia:Sites:{site}:PreviewUrl` when previews run somewhere else. The host builds every preview link from it, so the admin's preview pane, MCP's preview links, `dotnet aronia cs preview`, and the assistant all open the right site's front end. See [Live preview](aronia:$preview).

## In the admin

With more than one site, the admin's switcher offers each site, and **All sites** for someone who can reach several. Home, the Changesets list, and search follow the choice; the media library, People, and System cover every site. Content is one site's: under All sites it asks you to choose one. A changeset can hold entries of several sites, and the list names the sites each one touches. See [The admin UI](aronia:$admin).

## Adding and removing sites

Sites come and go through the [schema plan](aronia:$schema-migrations). Adding one is a safe step that applies on its own. Removing one is refused while anything of it is live, scheduled, or referred to from outside the site; once nothing is, it is a destructive step that deletes the site's entries and their history, revokes its tokens, and removes the grants limited to it. Shared entries stay. See [Add a second site](aronia:$add-a-site) and [Remove a site](aronia:$remove-a-site).

## When to use separate installs instead

Several sites in one install suit **one organisation's related sites**: brands, markets, or sub-sites that the same people look after, that share content, and that can take a model change on the same day. A change to the content model ships to every site at once, and so does an upgrade of Aronia.

Use **separate installs** for unrelated tenants, such as sites you host for different customers, and for teams whose model must move on its own schedule. Aronia doesn't isolate sites from each other the way a multi-tenant platform would: they share a database, a user list, and a media library, and an administrator without a site limit administers all of them.

Two things are the same for every site today: assets are served from one origin (`Aronia:Media:BaseUrl`), and approval rules (four-eyes, who may approve) hold for every site alike. Approvals can be required for changes to some sites only (`Aronia:Approvals:Sites`).
