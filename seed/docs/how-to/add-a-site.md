This guide adds a second site to a single-site project: a help centre at `help.example.com` beside a shop at `www.example.com`, using the same install, team, and front end. Read [Sites](aronia:$sites) first if you aren't sure the second site belongs in this install rather than a separate one.

You need a project with a working site and front end, such as one made with `dotnet new aronia`.

## 1. Declare the site in the model

Add a class for the site next to the first one. Give both a label, the name the admin shows:

```csharp
[Site("main", "en", "nb", UrlStrategy = UrlStrategy.LocalePrefixExceptDefault), Display("Shop")]
public sealed partial class MainSite : ISite;

[Site("help", "en", "nb", UrlStrategy = UrlStrategy.LocalePrefixExceptDefault), Display("Help centre")]
public sealed partial class HelpSite : ISite;
```

Choose the ID with care: it never changes, and grants, plans, configuration, and the APIs name the site by it. To translate the label, add the key `site:help` to your `Labels.{language}.resx` files.

Every type can be used in every site unless it says otherwise. Limit the types that belong to one site with `[AllowedIn<…>]`, so that the admin offers them only there and the host refuses them elsewhere:

```csharp
[Page("guide"), Localized, AllowedIn<HelpSite>, Display("Guide")]
public sealed partial record Guide : IPage<Guide> { /* … */ }

[Entry("siteSettings"), Singleton, AllowedIn<MainSite>]
public sealed partial record SiteSettings : IEntry<SiteSettings> { /* … */ }
```

Types that aren't pages, singletons, or redirects and have no `[AllowedIn]`, such as authors and tags, can be shared: one entry, used by both sites.

Build the model project, and commit the rewritten `aronia.schema.json` and `aronia.graphql` with the change. For a headless front end, regenerate its types (`dotnet aronia codegen`, which `dotnet aronia dev` runs for you): the schema now has two sites, and `SiteId` is `"main" | "help"`.

## 2. Register it on the host

Add the site in `Program.cs`, beside the first:

```csharp
builder.AddAronia(cms => cms
    .UsePostgres(builder.Configuration.GetConnectionString("aronia")!)
    .AddContentModel<SiteModel>()
    .AddSite<MainSite>()
    .AddSite<HelpSite>()
    .AddAdmin());
```

## 3. Give each site its addresses

A front end tells the sites apart by host name, so each site needs an origin in every environment. `dotnet aronia dev` sets a site's origin only for a model with one site, and Aspire's `WithAronia` only for the site you name, so set both in `appsettings.Development.json`. Names under `localhost`, such as `help.localhost`, reach your own machine in browsers:

:::variant{for=razor}
```json
{
  "Aronia": {
    "Sites": {
      "main": { "Origin": "http://localhost:5180" },
      "help": { "Origin": "http://help.localhost:5180" }
    }
  }
}
```

The Razor site runs in the host, so both origins are on the host's port.
:::

:::variant{for=headless}
```json
{
  "Aronia": {
    "Sites": {
      "main": { "Origin": "http://localhost:5181" },
      "help": { "Origin": "http://help.localhost:5181" }
    }
  }
}
```

Both origins are on the front end's port (`dev.webPort` in `aronia.json`), since one app serves both sites.
:::

In production, set the same keys in the environment:

```sh
Aronia__Sites__main__Origin=https://www.example.com
Aronia__Sites__help__Origin=https://help.example.com
Aronia__Sites__help__Aliases__0=help.example.org
```

Point both host names at the front end (for a Razor site, at the host) in your DNS and proxy, and keep the original `Host` header through the proxy: a host name that is no site's origin or alias gets a 404.

Each site is previewed at its own origin, so preview needs nothing more. Set `Aronia:Sites:help:PreviewUrl` only if the help centre's previews run somewhere else (see [Live preview](aronia:$preview)).

## 4. Start the host

On start, the [schema plan](aronia:$schema-migrations) has an `addSite` step. It is safe, so it applies on its own, in every environment. If the new site brings a locale no other site had, shared entries of types without variants get their documents in it at the same time.

Check what the host made of the configuration:

```sh
dotnet aronia doctor   # lists where each site is previewed
```

The admin shows the same under **Settings → Sites**: each site's label, locales, origin, aliases, and preview address, or a warning naming the key to set.

## 5. Give the site its first page

The new site has an empty tree. Create its root page, a page without a parent, in the admin (pick the help centre in the site switcher, then **Content**) or in your seed plan, with `site:` naming it:

```yaml
- create: landingPage
  key: help-home
  site: help
  locale: en
  fields:
    slug: home
    heading: Help centre
```

Publish it, and the site answers at its origin.

## 6. Serve both sites from the front end

:::variant{for=razor}
`AddRazorSite<App>()` already serves every site the host serves: a request's host name picks the site, and a preview shows the site its token is for. Pages are sent with `Vary: Host`. Add a template for each new page type (`ARN0034` names a type without one).

A layout or template that differs per site can ask which site it renders:

```razor
@inject SiteRequest Request

@if (Request.Site.Scope.Site.Id == "help")
{
    <span class="wordmark">Help centre</span>
}
```

Menus, singletons, and listings read through `SiteRequest` are the request's site's already. To render only one site in this host, set `options.Site` in `AddRazorSite`. On [site-only hosts](aronia:$site-only-hosts), route both host names to them.
:::

:::variant{for=tanstack}
Create the client without a `site`, as the starter does. With two sites in the schema it has none of its own (`cms.siteId` is `null`), and `loadPage` and `withRequest` pick each request's site: the preview token's in preview, else the site whose origin is the request's host name. The client your server functions get is bound to that site, so menus, singletons, and listings read it without naming it:

```ts
export const siteChrome = createServerFn({ method: "GET" })
  .validator((locale: string) => locale)
  .handler(({ data: locale }) =>
    withRequest(cms, async (client) => {
      // The request's site: "main" on www.example.com, "help" on help.example.com.
      const menu = await client.run(client.q.singleton("menu", { key: "main", locale }));
      return { site: client.siteId, menu };
    }),
  );
```

A singleton of a type the site doesn't allow (`[AllowedIn]`) is refused with `unknownType`, so read the main site's settings only when `client.siteId === "main"`.

Server routes outside a page's server function, such as `/sitemap.xml` and `/robots.txt`, take a client for the request's site from `clientForRequest`:

```ts
import { clientForRequest } from "@aronia-cms/tanstack-start/server";

export async function robotsResponse(request: Request): Promise<Response> {
  const site = await (await clientForRequest(cms, request)).site();
  return new Response(robots(site, { sitemap: "/sitemap.xml" }), { headers: { "Content-Type": "text/plain" } });
}
```

A GraphQL document follows the request's site when it declares `$site` and passes it on; the bound client fills it in:

```graphql
query ArticleDetails($id: ID!, $site: String, $locale: String) {
  entry(id: $id, site: $site, locale: $locale) { __typename }
}
```

Pages whose site the request picked are sent with `Vary: Host`, and the page cache keeps one per site. To serve only one site from this app, pass `site` in the adapter's options.
:::

:::variant{for=astro}
Create the client without a `site`, as the starter does. With two sites in the schema it has none of its own (`cms.siteId` is `null`), and the middleware picks each request's site: the preview token's in preview, else the site whose origin is the request's host name. `Astro.locals.aronia.client` is bound to that site, so menus, singletons, and listings read it without naming it:

```astro
---
import { aroniaOf } from "@aronia-cms/astro";
const { client } = aroniaOf(Astro.locals);
const menu = await client.run(client.q.singleton("menu", { key: "main", locale: Astro.currentLocale ?? "en" }));
const isHelp = client.siteId === "help";
---
```

A singleton of a type the site doesn't allow (`[AllowedIn]`) is refused with `unknownType`, so read the main site's settings only when `client.siteId === "main"`. Endpoints such as `/sitemap.xml` take the same client from `Astro.locals.aronia.client`.

Pages whose site the request picked are sent with `Vary: Host`, and the page cache keeps one per site. A prerendered page has no request to pick from: it reads the middleware's `site` option, else the client's own, so prerender only in an app pinned to one site. To serve only one site from this app, pass `site` to `aroniaMiddleware`.
:::

A front end on another framework picks the site the same way, with `siteOfRequest(cms, request, { preview })` from `@aronia-cms/preview`, and reads through `cms.forSite(site)`. See the [JavaScript packages reference](aronia:$js-client).

A front end that reads with a read token (`arr_…`), for members-only content or a private site, reads only that token's site: read tokens are for one site.

## 7. Give people access

People and roles are the install's, so everyone already in it can work on the new site as far as their grants reach. A grant without a site limit covers both sites. To let someone work on the help centre only, limit their grant to it:

```sh
dotnet aronia users invite writer@example.com --grant "editor,site=help"
```

A grant limited to a site never changes shared entries, such as the authors both sites use. Give a grant without a site limit for those, such as `--grant "editor,types=author|tag"`. See [Permissions and scopes](aronia:$permissions).

## Check that it works

- Open each origin: the shop at `http://localhost:5181` and the help centre at `http://help.localhost:5181` (on the host's port for Razor). Each shows its own pages.
- `curl -sI http://help.localhost:5181/` shows `Vary: Host` among the headers.
- In the admin, the site switcher lists both sites by their labels, each with its favicon when its origin serves `/favicon.ico` or `/favicon.svg`, else its initials. Open a page of each: the preview pane shows it on its own site.
- `dotnet aronia cs ls --site help` lists the changesets that touch the help centre.

To take a site out again, see [Remove a site](aronia:$remove-a-site).
