`Aronia.Razor` renders a site inside the CMS host using static Razor components typed against your C# model. Every page is server-rendered HTML; a `<script>` tag or a custom element is how a page gets interactive. There is no Node.js, no second deployment, and no codegen step, and preview and click-to-edit work on the host without configuration.

## Set up a site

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

`App` is the site's document, `App.razor`. It puts `<SiteHead />` in the `<head>` (in place of Blazor's `HeadOutlet`) and `<PageView />` in the `<body>`, which renders the page's template in its layout:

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

A template names its own layout with `@layout`, as any Razor component does; `DefaultLayout` is the layout of one that doesn't. `MapAronia()` maps the site behind every other endpoint of the app, so a page never hides an endpoint or a static file of your own, and the CMS's own addresses (`/admin`, `/api`, `/mcp`) are never pages.

## Templates and component views

A template renders the pages of one type. Inheriting `PageTemplate<T>` is all it takes to be found:

```razor
@inherits PageTemplate<BlogPost>
@attribute [Include(nameof(BlogPost.Author))]

<PageHead Title="@Entry.Heading" Description="@Entry.Summary" />
<article>
    <h1 @attributes="Edit(p => p.Heading)">@Entry.Heading</h1>
    @if (Entry.Author?.Entry is { } author)
    {
        <p>By @author.Name</p>
    }
    <RichTextView Value="Entry.Body" Field="@nameof(BlogPost.Body)" />
    <ComponentList Items="Entry.Sections" Field="@nameof(BlogPost.Sections)" />
</article>
```

`Entry` is the page's entry, typed as your model's record. `T` may also be an interface: `PageTemplate<IPage>` renders every page type without a template of its own.

A component view renders one component type wherever `<ComponentList>`, `<ComponentItem>`, or `<RichTextView>` finds one, by inheriting `ComponentView<T>`:

```razor
@inherits ComponentView<Quote>

<blockquote id="@Key">
    <p @attributes="Edit(q => q.Text)">@Value.Text</p>
    <cite>@Value.Source</cite>
</blockquote>
```

`Value` holds the component's fields, and `Key` its key, which stays the same for its whole life (for an `id` to link to). A component in a list without a view is left out, with a warning in the log.

Templates, component views, and any component with `@inherits SiteComponent` get these members:

| Member | What it is |
|---|---|
| `Site` | The `SiteReader` for the request: see [Typed queries](#typed-queries). |
| `Page` | The resolved page: its `Page` (the entry read, with `Id`, `Title`, `Url`), `Path`, `Locale`, `Breadcrumbs`, and canonical URL. Null on a not-found or error page. |
| `Request` | The `SiteRequest`: its `Locale`, `Culture`, `Preview` session, `Address`, `HttpContext`, `CanonicalUrl`, `Alternates()`, `EndpointUrl(name)`, and `AbsoluteUrl(url)`. |
| `UrlOf(…)` | Where a `Ref<T>`, a `Link`, an `EntryRead<T>`, or a breadcrumb goes; null for one without a page. |
| `Edit(…)` | The attributes that make an element open a field in the admin's preview pane; null outside preview. See [Live preview](aronia:$preview). |

A layout (a `LayoutComponentBase`) isn't a `SiteComponent`; it reads with `@inject SiteRequest Request` and `Request.Site`.

**Naming:** Name templates `{Type}Template.razor` and component views `{Type}View.razor` (`ArticleTemplate`, `QuoteView`), so the component's class doesn't hide your model type; where that name is taken, pick another (the starter's `Page` template is `StandardPage.razor`). Don't give model types `Aronia.Razor`'s names, such as `Picture`, `PageHead`, `RichTextView`, or `PageTemplate`.

**Compile-time view checks:** `Aronia.Razor.Analyzers` warns when a page or component type has no template or view (`ARN0034`; opt out with `[assembly: WithoutView(typeof(T))]`, for a component rendered inside another's view or a page type the site has no pages for) and errors on invalid `[Include]` paths (`ARN0035`). The template treats `ARN0034` as an error.

## Typed queries

`Site` reads the site as the request's visitor sees it, or as its preview shows it. Everything it reads adds its cache tags to the page's `Cache-Tag` header, also what wasn't found (it may be published later), so a publish purges exactly the pages that read it.

| Method | What it reads |
|---|---|
| `Query<T>()` | A list of entries of a type, or of every type with an interface, with the [Query API](aronia:$query-api)'s filters, sorts, and limits. |
| `EntryAsync<T>(id, include)` | One entry by id, or null. A live one the visitor isn't admitted to throws a `ProblemException` with the reason `restricted`. |
| `EntriesAsync<T>(ids, include)` | Entries by id in the order given, leaving out any that aren't live or readable. Up to 500 ids. |
| `SingletonAsync<T>(key, include)` | The site's singleton of a type, by key for a keyed one: `SingletonAsync<Menu>("main")`. |
| `Search<T>(text)` | A [full-text search](aronia:$search) in the page's locale, best match first. |
| `TreeAsync(root, depth, limit, after)` | Pages in the order editors gave them, depth first: for navigation that follows the tree. |
| `ResolveAsync(path)` | What is at a path: a `ResolvedPage`, `ResolvedRedirect`, `ResolvedNothing`, or `ResolvedRestricted`. The site resolves the request's own path for you; this is for other paths. |

Entries come back as `EntryRead<T>`: the record in `Entry`, and what the system knows about it in `Id`, `Type`, `Locale`, `Title`, `Url`, `Alternates`, `PublishedAt`, `FirstPublishedAt`, and `UpdatedAt`.

A query is built like LINQ and read with `ToListAsync()`, or `ToPageAsync()` for a page with a cursor:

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

`Canonical` gives each older page a canonical URL of its own, so search engines don't take it for a copy of the first.

- **Filters:** `.Where(p => p.Field, value)` compares for equality, and `.Where(p => p.PublishedOn, Is.AtLeast, from)` with `Is.EqualTo`, `NotEqualTo`, `GreaterThan`, `AtLeast`, `LessThan`, `AtMost`, or `StartingWith`. `.WhereIn(p => p.Field, values)` takes up to 100 values, `.WhereContains(p => p.Tags, tag)` finds entries whose list holds every value given, and `.WhereExists(p => p.Image)` those with a value (`false` for those without). Every filter has to hold.
- **System fields** are named by key: `.Where("parent", id)` finds a page's children, `.Where("ancestor", id)` every page below it at any depth, and `.Where("publishedAt", Is.AtLeast, from)` compares a date. `.WhereIn("id", ids)` and `.WhereIn("parent", ids)` filter on ids, `.WhereIn("type", …)` and `.WhereIn("locale", …)` on names.
- **Sorts:** `OrderBy` and `OrderByDescending`, with a lambda or a system field (`publishedAt`, `updatedAt`, `createdAt`, `firstPublishedAt`, `title`); further calls break ties, up to four. Without one, the newest published come first.
- **Paging:** `Take(n)` reads 1 to 500 entries (50 by default). `ToPageAsync()` returns an `EntryPage<T>` whose `Next` is the cursor of the page after, or null on the last; it is safe in a query string, and `.After(cursor)` reads from there. `.WithTotal()` fills `EntryPage<T>.Total` with the number of entries the query matches, at the cost of one more query.
- **Counts:** `.CountByAsync(p => p.Tags)` says how many of the matching entries have each value of a `[Filterable]` reference, list, enum, or boolean, largest first: `Items` with `Value` (a reference's has its `Title` and `Url`) and `Count`, and `More` when values were left out.
- **Checked at build time:** a filter or sort the engine would refuse, such as on a field without `[Filterable]` or `[Sortable]`, or on a misspelled system field, fails the build (`ARN0038`) rather than every read.

Searching works the same way. `Search<T>(text)` takes web-search syntax (words, `"phrases"`, `or`, `-word`); `.AsYouType()` lets the last word match the words it begins, `.WithSnippets()` gives each hit a `Snippet` with its `Matches` and the `Section` (the heading above the first match), and `Take` (1 to 50, default 20), `After`, and `ToPageAsync()` page through the hits:

```csharp
var hits = await Site.Search<DocPage>(q).AsYouType().WithSnippets().Take(8).ToListAsync();
```

`TreeAsync()` reads from the site's root page down, every level, up to 50 pages by default (`limit`, at most 500); `TreeAsync(root: id, depth: 1)` reads a page and its children. Pages that aren't live in the locale are left out with what is below them. Each `TreeItem` has its `Id`, `Type`, `Title`, `Url`, `ParentId`, `Depth`, and `HasChildren`; pass `TreePage.Next` as `after` to read on. For a menu editors choose, read a `Menu` singleton instead, and for a listing by date, a query.

## Includes

A reference holds the referenced entry's id, title, and URL. To read its fields through `Ref<T>.Entry`, declare an include: `[Include(nameof(BlogPost.Author))]` on the template, or on a component view for a reference inside its component. Each further name goes a level deeper (`[Include("Author", "Company")]`), through plain objects and components too, at most three references deep. Without one, `Entry` throws a `NotIncludedException` that names the include to add, so a template never reads references one at a time by accident (an N+1).

Queries and reads name theirs as arguments: `Site.Query<Post>().Include("Author")`, `Site.EntryAsync<Post>(id, ["Author.Company"])`.

## Built-in components

| Component | What it does |
|---|---|
| `<SiteHead />` | Goes in `App.razor`'s `<head>`. Writes what `<PageHead>` says, Blazor's `PageTitle` and `HeadContent`, and the structured data. |
| `<PageView DefaultLayout="…" />` | Goes in `App.razor`'s `<body>`. Renders the page's template (or the 404, error, or app page) in its layout, and in preview the overlay. |
| `<PageHead Title Description Canonical NoIndex XDefault>` | The page's title, description, canonical URL, `hreflang` alternates, and `noindex` where search engines shouldn't have it (a preview, any environment but production, a 404). `Canonical` replaces the page's own URL: `?after=…` for an older page of a paged list goes after the page's path, and a path or a whole URL works too. Its child content adds more tags (Open Graph, a feed link). The last one rendered counts. |
| `<RichTextView Value Field Class>` | A rich-text field as HTML, with its embedded components rendered by their views. `<Node>` renders a kind of block another way, and `<Mark>` a kind of mark. |
| `<ComponentList Items Field>`, `<ComponentItem Value Field>` | A component field's components (or its one component), each with its view. `Field` lets their fields be edited on the page. |
| `<Picture Source Preset Sizes Alt Priority Class>` | An image as a responsive `<picture>` in the model's formats and the host's widths, with its size, alternative text, and focal point. An SVG is an `<img>`. |

`<Node>` is how these docs highlight code blocks, with a highlighting component of their own (`CodeBlockView` here):

```razor
<RichTextView Value="Entry.Body" Field="@nameof(DocPage.Body)">
    <Node Context="node">
        @if (node.Type == "codeBlock")
        {
            <CodeBlockView Code="@node.PlainText" Language="@node.Language" />
        }
        else
        {
            @node.Default
        }
    </Node>
</RichTextView>
```

`NotFoundTemplate` and `ErrorTemplate` are the site's 404 and error pages: a component that inherits one is found by that alone. `NotFoundTemplate.Gone` says whether something was published at the path once; `ErrorTemplate.TraceId` is the identifier the host's log has too. The error page is shown outside development, and should read nothing, as reading may be what failed.

Structured data is on by default: every page has a JSON-LD graph of the site and the page. A template adds what the page is about by overriding `JsonLd(JsonLdContext context)` with schema.org nodes, the main one first; null and empty values are left out.

## Page endpoints

A page endpoint answers below every page of a type: a feed, a calendar, JSON, or an HTML fragment that a script loads.

```csharp
app.MapPageEndpoint<BlogIndex>("feed.xml", async (SitePage<BlogIndex> blog) =>
{
    var posts = await blog.Site.Query<Post>().OrderByDescending(p => p.PublishedOn).Take(20).ToListAsync();
    // … build the feed, with links from blog.Request.AbsoluteUrl(blog.Request.UrlOf(post))
    return Results.Text(xml, "application/rss+xml; charset=utf-8");
});
app.MapPageEndpoint<Home>("more", (string? after) => new SiteFragmentResult<MoreStories>(new { After = after }));
```

The handler is a minimal-API handler that can bind `SitePage<TPage>` (`Entry`, `Resolved`, `Site`, `Request`, `Name`). It answers `GET` and `HEAD` at `{page}/{name}`, such as `/en/blog/feed.xml`, but only where no page has that path. A name with a dot can never clash with a slug, while a child page named `more` hides the `more` endpoint. It reads as its page does: preview, visitor groups, hosts, redirects, members-only answers, and cache tags all follow the page. Return `SiteFragmentResult<TComponent>` to render a component without the document or layout, `SitePageResult<TComponent>` for a page in the site's document, or any other minimal-API result. A `404` without a body gives the site's 404 page. Link to an endpoint with `Request.EndpointUrl("feed.xml")`; `Request.AbsoluteUrl(path)` makes links absolute, as feeds need: on the site's configured origin, or in development, without one, on the request's own address. Authorization attributes on the handler are refused, because an endpoint is as visible as its page. Stega marks are off in page endpoints, as a mark in a feed or JSON would be junk; `Edit(...)` still works in a fragment.

## The page's culture

A page renders in its locale's culture. `CurrentCulture` and `CurrentUICulture` are set for its template, layout, and components, so `IStringLocalizer` with `.resx` files (`Text.resx`, `Text.nb.resx`) speaks the page's locale, and numbers and dates are written its way. By default the culture is the one .NET knows by the locale's name (`RazorSiteOptions.CultureOf`). Set `options.Culture` in `AddRazorSite` to choose another (for example to write `en` as `en-GB`), or set it to `null` to keep the host's culture. `SiteRequest.Culture` says which was chosen. Write what machines read (`datetime` attributes, JSON-LD) with `CultureInfo.InvariantCulture`, and keep words editors should change in a localized [singleton](aronia:$content-model).

## Sitemap and robots.txt

The site serves its own `/sitemap.xml` and `/robots.txt`; an endpoint or static file of your own at the same address wins.

- **`sitemap.xml`** lists every published page anyone may see, with its other locales and its last change: every locale's, or with a host per locale, the request host's. It leaves out the pages `HiddenFromSearch` names, and carries the routes' cache tags, so a publish purges it. It holds at most 50,000 URLs (the sitemaps.org limit); a larger site logs a warning and should map its own sitemap index at `/sitemap.xml`.
- **`robots.txt`** allows everything and names the sitemap where the site is indexable, and disallows everything elsewhere. `Aronia:Sites:{site}:Indexable` says where a site is indexable: by default in production only (see [Deploy](aronia:$deploy)). `sitemap.xml` is sent with `X-Robots-Tag: noindex` where it isn't.

## `RazorSiteOptions`

`AddRazorSite<App>(options => …)` configures the site:

| Option | Default | What it does |
|---|---|---|
| `Assemblies` | The assembly of `App` | Where templates and component views are looked for. Add an assembly to use views from a library. |
| `Site` | none | The site to render, by id, for a host that serves several. Without it the request's host name picks one (its origin or an alias), and a preview shows the site its token is for. |
| `VisitorGroups` | none | `HttpContext → groups`: the visibility groups a visitor signed in with the app's own ASP.NET Core sign-in may read. Null for one who isn't signed in, an empty list for one in no group. What they get is never stored by a shared cache. See [visitor visibility](aronia:$security). |
| `VisitorScheme` | none | The authentication scheme visitors sign in with. A members-only page a visitor isn't admitted to answers with its challenge (not signed in) or forbid (not in a group that admits them). Without it, a plain `401` or `403`. |
| `OnRestricted` | none | Answers such a page itself instead, for a "sign in to read this" page of your own, given the `ResolvedRestricted` (`SignedIn`, `Visibility`). The response is `private, no-store`. |
| `HiddenFromSearch` | none | `(SiteReader, CancellationToken) → entry ids`: the pages an editor hid from search engines, left out of `sitemap.xml`. Asked once per locale. Give those pages `<PageHead NoIndex>` too. |
| `SiteName` | none | The site's name in the pages' structured data. |
| `Organization` | none | Who publishes the site, as a schema.org `Organization` `JsonObject`, in the structured data. |
| `StructuredData` | `true` | Whether pages have a JSON-LD graph. `false` for a site that writes its own. |
| `CacheControl` | `public, max-age=0, s-maxage=31536000, stale-while-revalidate=60` | `Cache-Control` of pages anyone may see, and of their redirects and 404s. A CDN keeps them until a publish purges them by tag; shorten `s-maxage` where nothing purges the CDN. Preview and visitors' pages are never public. |
| `SecurePreviewCookies` | `true` | Whether preview's cookies are `Secure`, which the admin's preview pane on another origin needs. Browsers treat `http://localhost` as secure; `false` only for a development host on plain HTTP under another name. |
| `Culture` | The culture named as the locale (`CultureOf`) | `SiteRequest → CultureInfo?`: the culture a page renders in. Returning null leaves the culture as it is; setting the option to null leaves it for every page. |

## Site-only hosts

To run dedicated front-end instances without exposing `/admin`, `/api`, or `/mcp`, set `Aronia:Roles` to `site` and connect with a read-only PostgreSQL user. The same image serves both roles, so the site instances scale on their own. See [Split roles when scaling](aronia:$deploy) in the deployment guide.
