`Aronia.Razor` renders your site inside the CMS host with static Razor components typed against your C# model. This guide registers the site, sets up its document and templates, reads lists and menus, and shows how to check the result. [Razor sites](aronia:$razor-sites) explains how the pieces fit, and [Razor reference](aronia:$razor-reference) lists every option, query method, and component.

You need an ASP.NET Core host with an Aronia content model. The project template includes one, with tests.

## Set up a project

Scaffold a project with `dotnet new aronia --frontend razor` (add `--starter blog` for a finished blog to take apart), or add the `Aronia.Razor` package to an existing host and register the site with `AddRazorSite<App>()`:

```csharp
builder.AddAronia(cms => cms
    .UsePostgres(builder.Configuration.GetConnectionString("aronia")!)
    .AddContentModel<SiteModel>()
    .AddSite<MainSite>()
    .AddAdmin()
    .AddRazorSite<App>(site => site.SiteName = "Example"));

var app = builder.Build();
app.MapStaticAssets();
app.MapAronia();
app.Run();
```

`App` is the site's document, `App.razor`, shown under [The catch-all page](#the-catch-all-page). Every `RazorSiteOptions` option and its default is in [Razor reference](aronia:$razor-reference#razorsiteoptions).

## Register the site in the host

`AddRazorSite<App>(options => …)` registers the site in the host's services. `MapAronia()` maps the site behind every other endpoint of the app, so a page never hides your own endpoint or static file, and the CMS's own addresses (`/admin`, `/api`, `/mcp`) are never pages.

### Your own endpoints

An endpoint you map yourself runs on every host name unless you restrict it. Use `RequireHostName` from `Aronia.AspNetCore` to name the one host it answers on:

```csharp
app.MapGet("/search", () => Results.Text("Search")).RequireHostName("www.example.com");
app.MapGet("/preview", () => Results.Text("Preview")).RequireHostName("www.example.no", 8443);
```

`RequireHostName` names one host per endpoint, and a later call replaces an earlier one. A name without a port matches any port; a name with a port matches that port, or the request scheme's default port (80 for HTTP, 443 for HTTPS) when the `Host` header names none, and wins over the same name without a port.

IPv6 addresses keep their brackets (`[::1]`), and an internationalized name matches in either its Unicode or its ASCII (`xn--…`) form. A request on another host falls through to the next matching endpoint, such as the site's page route. Prefer it to ASP.NET Core's `RequireHost`, which throws on IPv6 hosts.

## The catch-all page

`App.razor` is the document that every page renders in. It puts `<SiteHead />` in the `<head>` (in place of Blazor's `HeadOutlet`) and `<PageView />` in the `<body>`, which renders the page's template in its layout:

```razor
@inject SiteRequest Request
<!DOCTYPE html>
<html lang="@Request.Locale">
<head>
    <meta charset="utf-8" />
    <link rel="stylesheet" href="@Assets["site.css"]" />
    <SiteHead />
</head>
<body>
    <PageView DefaultLayout="typeof(MainLayout)" />
</body>
</html>
```

A template names its own layout with `@layout`, as any Razor component does; `DefaultLayout` is the layout of one that doesn't.

Serve static files with `MapStaticAssets()`. `@Assets["site.css"]` then gives a file's fingerprinted URL from the root, which works for pages at any depth. If you use `UseStaticFiles()` instead, call it before an explicit `UseRouting()`: it skips a request that an endpoint matched, and the site's endpoint matches every path.

`NotFoundTemplate` and `ErrorTemplate` define the site's 404 and error pages. A component that inherits either one is picked up automatically. The error page is shown outside development and should not read content, as reading might be what failed. Both, and the rest of the built-in components, are listed in [Razor reference](aronia:$razor-reference#built-in-components).

### Page endpoints

A page endpoint serves requests below every page of a type: a feed, a calendar, JSON, or an HTML fragment that a script loads.

```csharp
app.MapPageEndpoint<BlogIndex>("feed.xml", async (SitePage<BlogIndex> blog) =>
{
    var posts = await blog.Site.Query<Post>().OrderByDescending(p => p.PublishedOn).Take(20).ToListAsync();
    // … build the feed, with links from blog.Request.AbsoluteUrl(blog.Request.UrlOf(post))
    return Results.Text(xml, "application/rss+xml; charset=utf-8");
});
app.MapPageEndpoint<Home>("more", (string? after) => new SiteFragmentResult<MoreStories>(new { After = after }));
```

The handler is a minimal-API handler that can bind `SitePage<TPage>` (`Entry`, `Resolved`, `Site`, `Request`, `Name`). It responds to `GET` and `HEAD` at `{page}/{name}`, such as `/en/blog/feed.xml`, only where no page has that path. A name with a dot cannot clash with a slug, whereas a child page named `more` hides the `more` endpoint.

Endpoints read the same way as their page: preview, visitor groups, hosts, redirects, members-only responses, and cache tags all follow the page. Return `SiteFragmentResult<TComponent>` to render a component without the document or layout, `SitePageResult<TComponent>` for a page in the site's document, or any other minimal-API result. A `404` without a body renders the site's 404 page. Both result types are described in [Razor reference](aronia:$razor-reference#page-results).

Link to an endpoint with `Request.EndpointUrl("feed.xml")`. Use `Request.AbsoluteUrl(path)` for absolute URLs such as feed links. It uses the site's configured origin, or the request's address in development when no origin is set. Authorization attributes on the handler are refused because an endpoint shares its page's visibility. Stega marks are off in page endpoints so feeds and JSON stay clean, while `Edit(...)` still works in a fragment.

## Templates

A template renders the pages of one type. Inheriting `PageTemplate<T>` is all it takes to be found:

```razor
@inherits PageTemplate<BlogPost>
@attribute [Include(nameof(BlogPost.Author))]

<PageHead Title="@Entry.Heading" Description="@Entry.Summary" />
<article>
    <h1 @attributes="Edit(p => p.Heading)">@Entry.Heading@Hint(p => p.Heading)</h1>
    @if (Entry.Author?.Entry is { } author)
    {
        <p>By @author.Name</p>
    }
    <RichTextView Value="Entry.Body" Field="@nameof(BlogPost.Body)" />
    <ComponentList Items="Entry.Sections" Field="@nameof(BlogPost.Sections)" />
</article>
```

`Entry` is the page's entry, typed as your model's record. `T` can also be an interface: `PageTemplate<IPage>` renders every page type without its own template.

A type renders with its own template when one exists, else with the template for the nearest interface or base type it has. Two templates for one type, or two templates for equally near types, stop the host at startup. Add a template for the type itself to settle the second case.

The members templates get, such as `Site`, `Page`, `Request`, `UrlOf`, `Edit`, and `Hint`, are in [Razor reference](aronia:$razor-reference#sitecomponent-members). A layout is a `LayoutComponentBase`, not a template: it reads the request with `@inject SiteRequest Request` and uses `Request.Site` for site reads.

### Naming conventions

Name templates `{Type}Template.razor` and component views `{Type}View.razor` (such as `ArticleTemplate` and `QuoteView`) so the component's class does not hide your model type. When that name is already taken, pick another (the blog starter's `Page` template is `StandardPage.razor`). Do not give model types names used by `Aronia.Razor`, such as `Picture`, `PageHead`, `RichTextView`, or `PageTemplate`.

### Compile-time view checks

`Aronia.Razor.Analyzers` warns when a page or component type has no template or view (`ARN0034`). The project template treats `ARN0034` as an error. Opt out with `[assembly: WithoutView(typeof(T))]` for a component rendered inside another view or a page type the site has no pages for. The analyzer also reports an error on invalid `[Include]` paths (`ARN0035`). The analyzer codes are listed in [Razor reference](aronia:$razor-reference#build-diagnostics).

## Lists and menus

`Site` reads the site as the request's visitor sees it, or as its preview shows it. Everything it reads adds its cache tags to the page's `Cache-Tag` header, including what wasn't found, so a publish purges the pages that read it. [Razor reference](aronia:$razor-reference#typed-queries) lists every `SiteReader` method, filter, sort, projection, include, and search option.

A query is built like LINQ and read with `ToListAsync()`, or `ToPageAsync()` for a page. This blog index reads 20 posts at a time with a cursor:

```razor
@inherits PageTemplate<BlogIndex>

<PageHead Canonical="@(string.IsNullOrEmpty(_after) ? null : $"?after={Uri.EscapeDataString(_after)}")" />
@foreach (var post in _posts.Items)
{
    <h2><a href="@UrlOf(post)">@post.Entry.Heading</a></h2>
}
@if (_posts.Next is { } next)
{
    <a href="?after=@next">Older posts</a>
}

@code {
    private EntryPage<Post> _posts = null!;
    private string? _after;

    protected override async Task OnInitializedAsync()
    {
        _after = Request.HttpContext.Request.Query["after"];
        _posts = await Site.Query<Post>()
            .Where("parent", Page!.Page.Id)
            .OrderByDescending(p => p.PublishedOn)
            .Take(20)
            .After(_after)
            .ToPageAsync();
    }
}
```

`Canonical` gives each older page its own canonical URL, so search engines don't treat it as a duplicate of the first. Use a cursor for "Older posts" paging, exports, and reading everything.

For numbered pages, combine `Skip`, `Take` and `WithTotal`. Validate the page value before any read, and return 404 for a value that isn't a positive whole number without leading zeros, or for a page past the end:

```razor
<PageHead
    Canonical="@(_page == 1 ? null : $"?page={_page}")"
    Title="@(_page == 1 ? null : $"{Page!.Page.Title ?? Page!.Page.Id.ToString()}, page {_page}")" />
@foreach (var post in _posts.Items)
{
    <h2><a href="@UrlOf(post)">@post.Entry.Heading</a></h2>
}
@if (_pages > 1)
{
    <nav class="wrap pager" aria-label="Pages">
        @for (var n = 1; n <= _pages; n++)
        {
            if (n == _page)
            {
                <span aria-current="page">@n</span>
            }
            else
            {
                <a href="@(n == 1 ? Request.UrlOf(Page!.Page) : $"{Request.UrlOf(Page!.Page)}?page={n}")">@n</a>
            }
        }
    </nav>
}

@code {
    private const int Size = 20;
    private EntryPage<Post> _posts = null!;
    private int _page = 1;
    private int _pages = 1;

    protected override async Task OnInitializedAsync()
    {
        var raw = Request.HttpContext.Request.Query["page"].FirstOrDefault() ?? "1";
        if (raw.Length is < 1 or > 5 || raw[0] is < '1' or > '9' || raw.Any(c => c is < '0' or > '9')
            || !int.TryParse(raw, out _page) || (_page - 1) * Size > 10_000)
        {
            NavigationManager.NotFound();
            return;
        }
        _posts = await Site.Query<Post>()
            .Where("parent", Page!.Page.Id)
            .OrderByDescending(p => p.PublishedOn)
            .Skip((_page - 1) * Size)
            .Take(Size)
            .WithTotal()
            .ToPageAsync();
        _pages = Math.Max(1, ((_posts.Total ?? 0) + Size - 1) / Size);
        if (_page > 1 && _posts.Items.Count == 0)
        {
            NavigationManager.NotFound();
        }
    }
}
```

The blog starter's `PostPages.razor`, `AroniaStarter.Cms/Paging.cs` and `web-shared/src/paging.ts` implement these rules, including a pager shortened with `…` and `aria-current="page"` on the current page.

For a menu, footer, or settings block, start the independent reads together and await them once:

```razor
@code {
    private SiteSettings? _settings;
    private Menu? _main, _footer;

    protected override async Task OnInitializedAsync()
    {
        var settings = Request.Site.SingletonAsync<SiteSettings>();
        var main = Request.Site.SingletonAsync<Menu>("main");
        var footer = Request.Site.SingletonAsync<Menu>("footer");
        await Task.WhenAll(settings, main, footer);
        (_settings, _main, _footer) = ((await settings)?.Entry, (await main)?.Entry, (await footer)?.Entry);
    }
}
```

Await every read you start. The page's cache tags are the same whichever read finishes first.

For search, use `Site.Search<T>(text)` with `.AsYouType()`, `.WithSnippets()`, and `Take`; for hierarchical navigation, use `TreeAsync()`. Both are described in [Razor reference](aronia:$razor-reference#search).

## Component views

A component view renders one component type wherever `<ComponentList>`, `<ComponentItem>`, or `<RichTextView>` finds one, by inheriting `ComponentView<T>`:

```razor
@inherits ComponentView<Quote>

<blockquote id="@Key">
    <p @attributes="Edit(q => q.Text)">@Value.Text@Hint(q => q.Text)</p>
    <cite>@Value.Source</cite>
</blockquote>
```

`Value` holds the component's fields, and `Key` its key, which stays the same for its whole life (for an `id` to link to). A component in a list without a view is omitted, with a warning logged.

Views from packages: a package registers its assembly with `cms.AddComponentViews(assembly)` from its own builder method; the site needs no registration. A site view for the same model type replaces a package view. Two views for one type (in the site, or in two packages where the site has none) and any page template in a package assembly stop the host at startup.

`<RichTextView>` also takes `<Node>` to render a kind of block another way and `<Mark>` to render a kind of mark. Both examples are in [Razor reference](aronia:$razor-reference#built-in-components).

## Several sites

`AddRazorSite<App>()` serves every site registered on the host. Set `options.Site` to render one site ID on a multi-site host. Without it, the request hostname selects the site by its origin or alias, previews use the token's site, and multi-site hosts send `Vary: Host`. Templates read the active site from `SiteRequest.Site.Scope.Site.Id`.

A host with several sites needs origins for each site, or an alias. See [Sites](aronia:$sites) and [Add a second site](aronia:$add-a-site) for the model, the configuration keys, and the preview origins. `RequireHostName` restricts your own endpoints to one host when several sites share the host.

## Check that it works

Start the project with `dotnet aronia dev` and open the site at `http://localhost:5180`. Open the admin at `http://localhost:5180/admin` and edit a page in preview; the badge and click-to-edit work without extra configuration.

Check these addresses:

- A page with a template renders its template in `App.razor`'s layout.
- A path with no page renders the 404 page (`NotFoundTemplate`).
- `/sitemap.xml` and `/robots.txt` are served by the site.
- A page endpoint answers below its page's path, such as `/en/blog/feed.xml`.

To test a site against a real host and database, see [Test your site](aronia:$testing). For editor-built forms, see [Add a contact form](aronia:$add-a-form). For caching in the host and at a CDN, see [Caching](aronia:$caching).

### Sitemap and robots.txt

The site serves its own `/sitemap.xml` and `/robots.txt`. Your own endpoint or static file at the same address takes precedence.

`sitemap.xml` lists every published page anyone can see, with its other locales and its last change timestamp. Sites with a host per locale list only the request host's locale; other sites list every locale. It excludes the pages `HiddenFromSearch` names and includes the routes' cache tags, so a publish purges it.

A sitemap holds at most 50,000 URLs (the sitemaps.org limit). A larger site logs a warning and should map its own sitemap index at `/sitemap.xml`.

`robots.txt` allows everything and names the sitemap when the site is indexable, and disallows everything otherwise. `Aronia:Sites:{site}:Indexable` controls where a site is indexable: by default, in production only (see [Deploy](aronia:$deploy)). When a site is not indexable, `sitemap.xml` is sent with `X-Robots-Tag: noindex`.
