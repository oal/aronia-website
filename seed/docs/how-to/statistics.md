Turn on statistics to see how people and AI find and read your site: views, searches, missing pages, and what bots fetch. This guide adds the module to the host, gives the front end a token, puts the components on the site's pages, and checks that counts arrive.

You need a host with the [admin](aronia:$admin) and a site rendered with TanStack Start, Astro, or `Aronia.Razor`. A fully static site has no server to send counts from, so it isn't supported. For what is counted and stored, see [How statistics are counted](aronia:$statistics).

:::callout{tone=note title="Version"}
Statistics need a later version of Aronia than 0.1.0-preview.15, on the host and in the npm packages.
:::

Projects created from that version's template already have the package, `AddStatistics()`, and the components. They need only the [token](#2-give-the-front-end-a-token).

## 1. Add the module to the host

Add `Aronia.Statistics` at the same version as your other Aronia packages. In template projects, add the version to `Directory.Packages.props`:

```xml
<PackageVersion Include="Aronia.Statistics" Version="$(AroniaVersion)" />
```

Reference the package from the host project:

```xml
<PackageReference Include="Aronia.Statistics" />
```

Then call `AddStatistics()` in the host's `Program.cs`:

```csharp
using Aronia.Statistics;

builder.AddAronia(cms => cms
    .UsePostgres(connectionString)
    .AddContentModel<SiteModel>()
    .AddSite<MainSite>()
    .AddAdmin()
    .AddStatistics());
```

The module creates its own tables at startup, on PostgreSQL and SQLite. It counts in every environment except `development`, where it is off unless you [turn it on](#try-it-in-development).

## 2. Give the front end a token

A Razor site in the same host as the CMS counts in process and needs no token. Continue with [the components](#3-put-the-components-on-the-site).

Astro and TanStack Start sites send their counts to the CMS with a service token. Its one scope, `statistics:collect`, lets it send counts and nothing else. Making it needs the `tokens.manage` permission, which the `admin` role has:

```sh
dotnet aronia login --admin --env production
dotnet aronia op tokens.create kind=service name="Website statistics" scopes='["statistics:collect"]' --env production
```

The result's `secret` (`ars_…`) is shown once. Set it in the environment of the front end's server, beside `ARONIA_URL`:

```sh
ARONIA_STATISTICS_TOKEN=ars_...
```

Keep it on the server. Never put it in a variable that your bundler exposes to the browser.

:::callout{tone=warning title="Revoking the sign-in stops the counting"}
The token belongs to the sign-in that made it. It keeps working when that sign-in expires, but it is revoked when you run `dotnet aronia logout`, revoke the CLI's connection in the admin's Settings, or disable the user. Then the site stops counting until you give it a new token.
:::

## 3. Put the components on the site

One component counts a page being read, and the not-found page has it too, to count addresses that don't exist. The components render nothing visible, and they count nothing in a preview.

### TanStack Start

Add `AroniaStatistics` to the catch-all route, `src/routes/$.tsx`:

```tsx
import { PageTemplate, AroniaPreview, AroniaStatistics } from "@aronia-cms/tanstack-start";

function CatchAll() {
  const { page, preview } = Route.useLoaderData();
  return (
    <AroniaPreview session={preview}>
      <AroniaStatistics page={page} preview={preview} />
      <PageTemplate<Schema> templates={templates} page={page} />
    </AroniaPreview>
  );
}
```

Add it to the not-found component with `missing`:

```tsx
<AroniaStatistics missing />
```

`aroniaHandler` in `src/server.ts` does the server's part. It needs no change.

### Astro

Add `AroniaStatistics.astro` to the catch-all page, `src/pages/[...path].astro`. It finds the page by itself:

```astro
---
import AroniaStatistics from "@aronia-cms/astro/AroniaStatistics.astro";
---
<Layout head={head} preview={preview}>
  <PageTemplate templates={templates} page={page} />
  <AroniaStatistics />
</Layout>
```

Add `<AroniaStatistics missing />` to `src/pages/404.astro`. `aroniaMiddleware` does the server's part.

### Razor

Add `<SiteStatistics />` once, at the end of `<body>` in `App.razor`. It covers both pages and the 404 page:

```razor
<body>
    <PageView DefaultLayout="typeof(MainLayout)" />
    <SiteStatistics />
</body>
```

## 4. Count searches

If the site has a search page, wrap its results so that each search is counted with how many results it gave and whether one was opened. Pass the locale you searched in.

In Astro, use `SearchStatistics.astro`, and put `data-aronia-entry` with the entry's ID on each result:

```astro
---
import SearchStatistics from "@aronia-cms/astro/SearchStatistics.astro";
---
{query !== "" && (
  <SearchStatistics term={query} locale="en" results={posts.length}>
    <ul>
      {posts.map((post) => <li data-aronia-entry={post.id}><a href={post.sys.url}>{post.fields.heading}</a></li>)}
    </ul>
  </SearchStatistics>
)}
```

In Razor, use `<SearchStatistics>` the same way. `Locale` defaults to the request's:

```razor
<SearchStatistics Term="@_text" Results="_pages.Count">
    <ul>
        @foreach (var match in _pages)
        {
            <li data-aronia-entry="@match.Id"><a href="@match.Url">@match.Title</a></li>
        }
    </ul>
</SearchStatistics>
```

In both, keep the wrapper when there are no results: a search that finds nothing is the one you most want to see.

In TanStack Start, use `countSearches()` from `@aronia-cms/client/statistics`. `settled: true` means that the search was submitted:

```tsx
import { countSearches } from "@aronia-cms/client/statistics";
import { useEffect, useState } from "react";

function SearchPage() {
  const { q } = Route.useLoaderDeps();
  const { pages, preview } = Route.useLoaderData();
  const [searches] = useState(() => countSearches());
  const count = preview === null ? pages?.length : undefined; // null before a search
  useEffect(() => {
    if (count !== undefined) searches.results({ term: q, locale: "en", results: count, settled: true });
  }, [searches, q, count]);

  return (
    <ul>
      {pages?.map((page) => (
        <li key={page.id}>
          <a href={page.url} onClick={() => searches.clicked(page.id)}>{page.title}</a>
        </li>
      ))}
    </ul>
  );
}
```

For a box that searches as people type, in any framework, call `results` each time results are shown and leave out `settled`. The search is counted after two seconds without another term, when a result is opened, or when the visitor leaves the page.

## Razor on site-only hosts

A [site-only host](aronia:$site-only-hosts) writes nothing to the database, so it sends its counts to the CMS host over HTTP. Make a token [as above](#2-give-the-front-end-a-token), and give the site-only host the token and the CMS's origin:

```text
Aronia__Statistics__Forward__Url=https://cms.example.com
Aronia__Statistics__Forward__Token=ars_...
```

Set both on site-only hosts only. A host that has the CMS refuses to start with either of them. Without them a site-only host counts nothing, and says so in its log at startup.

## Check that it works

1. Open a page on the site in a browser and keep it visible.
2. Fetch the same page as a bot. This counts as a real fetch, by GPTBot:

   ```sh
   curl -s -o /dev/null -A "GPTBot/1.4" https://www.example.com/
   ```

3. Wait half a minute. The front end sends its counts every ten seconds, and the CMS writes them every ten seconds.
4. Open **Statistics** in the admin, or ask for the site's numbers:

   ```sh
   dotnet aronia op statistics.site site=main --env production
   ```

`views` and `fetches` are each at least 1, and `collecting` says which kinds are counted and when each last was.

If a number stays at zero:

| What you see | Likely cause |
|---|---|
| `collecting.off` is `disabled` | The host doesn't count: it is a development host, or `Aronia:Statistics:Enabled` is `false`. |
| `collecting.off` is `restored` | The database was restored from another environment. It counts once [adopted](aronia:$sync). |
| The front end logs that the CMS didn't take the statistics, with status 401 or 403 | The token is wrong or revoked, or isn't a service token with the scope `statistics:collect`. After such an answer the front end waits five minutes before it sends again. |
| No log, and no views | The front end has no `ARONIA_STATISTICS_TOKEN`, or the page lacks the component. The browser's network panel shows a `POST` to `/__aronia/collect` for each view. It answers 204 without a token too. |
| Views, but no fetches | A CDN answered the bot from its cache. See [what a CDN hides](aronia:$statistics). |

## Try it in development

A development host counts nothing by default, so that your own clicks don't mix with real numbers. To try the module locally, set this for the host:

```sh
Aronia__Statistics__Enabled=true
```

With Astro or TanStack Start, also make a token against the local host and set it for the front end. A token made by the local developer works in development only.

## Turn parts off

`Aronia:Statistics:People`, `Search`, and `Bots` turn off one kind of counting each. How long counts are kept, and the other settings, are in the [configuration reference](aronia:$configuration).

To leave out the front end's endpoint altogether, pass `statistics: false` to `aroniaMiddleware` or `aroniaHandler`.

## Next

- [Statistics in the admin](aronia:$admin-statistics) explains the section to editors.
- [How statistics are counted](aronia:$statistics) explains why the numbers differ from other tools'.
