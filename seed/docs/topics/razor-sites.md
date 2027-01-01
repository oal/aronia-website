`Aronia.Razor` renders a site inside the CMS host using static Razor components typed against your C# model. Pages render as server-side HTML; add interactivity with `<script>` tags or custom elements. Because the site runs inside the host, there is no Node.js runtime, no second deployment, and no codegen step, and preview and click-to-edit work without extra configuration.

## Setting up a site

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

A template names its own layout with `@layout`, as any Razor component does; `DefaultLayout` is the layout of one that doesn't. `MapAronia()` maps the site behind every other endpoint of the app, so a page never hides your own endpoint or static file, and the CMS's own addresses (`/admin`, `/api`, `/mcp`) are never pages.

An endpoint you map yourself runs on every host name unless you restrict it. Use `RequireHostName` from `Aronia.AspNetCore` to name the one host it answers on:

```csharp
app.MapGet("/search", () => Results.Text("Search")).RequireHostName("www.example.com");
app.MapGet("/preview", () => Results.Text("Preview")).RequireHostName("www.example.no", 8443);
```

`RequireHostName` names one host per endpoint, and a later call replaces an earlier one. A name without a port matches any port; a name with a port matches that port, or the request scheme's default port (80 for HTTP, 443 for HTTPS) when the `Host` header names none, and wins over the same name without a port.

IPv6 addresses keep their brackets (`[::1]`), and an internationalized name matches in either its Unicode or its ASCII (`xn--…`) form. A request on another host falls through to the next matching endpoint, such as the site's page route. Prefer it to ASP.NET Core's `RequireHost`, which throws on IPv6 hosts.

Serve static files with `MapStaticAssets()`. `@Assets["site.css"]` then gives a file's fingerprinted URL from the root, which works for pages at any depth. If you use `UseStaticFiles()` instead, call it before an explicit `UseRouting()`: it skips a request that an endpoint matched, and the site's endpoint matches every path.

## Templates and component views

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

Templates, component views, and any component with `@inherits SiteComponent` get these members:

| Member | What it is |
|---|---|
| `Site` | The `SiteReader` for the request: see [Typed queries](#typed-queries). |
| `Page` | The resolved page: its `Page` (the entry read, with `Id`, `Title`, `Url`), `Path`, `Locale`, `Breadcrumbs`, and canonical path (`Canonical`, with `CanonicalLocale`). Null on a not-found or error page. For the URL, use `Request.CanonicalUrl` or `Request.OwnCanonicalUrl`. |
| `Request` | The `SiteRequest`: its `Locale`, `Culture`, `Preview` session, `Address`, `HttpContext`, `CanonicalUrl`, `Alternates()`, `EndpointUrl(name)`, and `AbsoluteUrl(url)`. |
| `UrlOf(…)` | Where a `Ref<T>`, a `Link`, an `EntryRead<T>`, or a breadcrumb goes; null for one without a page. |
| `Edit(…)` | The attributes that make an element open a field in the admin's preview; null outside preview. See [Live preview](aronia:$preview). |
| `Hint(…)` | A placeholder hint for an empty field in preview: `@Hint(a => a.Heading)` on a page, `@Hint(b => b.Text)` in a component view, or `@Hint(entry, a => a.Heading)` for an entry read in a listing. Null outside preview or when the read has no hint for the field. See [Placeholders in empty fields](aronia:$preview#placeholders-in-empty-fields). |

A layout (a `LayoutComponentBase`) isn't a `SiteComponent`; it reads with `@inject SiteRequest Request` and `Request.Site`.

### Naming conventions

Name templates `{Type}Template.razor` and component views `{Type}View.razor` (such as `ArticleTemplate` and `QuoteView`) so the component's class does not hide your model type. When that name is already taken, pick another (the blog starter's `Page` template is `StandardPage.razor`). Do not give model types names used by `Aronia.Razor`, such as `Picture`, `PageHead`, `RichTextView`, or `PageTemplate`.

### Compile-time view checks

`Aronia.Razor.Analyzers` warns when a page or component type has no template or view (`ARN0034`). The project template treats `ARN0034` as an error. Opt out with `[assembly: WithoutView(typeof(T))]` for a component rendered inside another view or a page type the site has no pages for. The analyzer also reports an error on invalid `[Include]` paths (`ARN0035`).

## Typed queries

`Site` reads the site as the request's visitor sees it, or as its preview shows it. Everything it reads adds its cache tags to the page's `Cache-Tag` header, including what wasn't found (since it might be published later), so, within the 200-tag budget (`Aronia:Cache:MaxTags`), a publish purges exactly the pages that read it; over the budget the header collapses to the site's `s:`/`x:` catch-alls and a publish purges the whole site.

| Method | What it reads |
|---|---|
| `Query<T>()` | A list of entries of a type, or of every type with an interface, with the [Query API](aronia:$query-api)'s filters, sorts, and limits. |
| `EntryAsync<T>(id, include)` | One entry by ID, or null. A live entry the visitor can't access throws a `ProblemException` with the reason `restricted`. |
| `EntriesAsync<T>(ids, include)` | Entries by ID in the order given, omitting any that aren't live or readable. Duplicate IDs come back once, and the 500 limit counts distinct IDs; more than 500 distinct IDs is refused with a `usage` problem. Read in chunks of 100. |
| `SingletonAsync<T>(key, include)` | The site's singleton of a type, by key for a keyed one: `SingletonAsync<Menu>("main")`. A type that is not a singleton throws `InvalidOperationException`. |
| `Search<T>(text)` | A [full-text search](aronia:$search) in the page's locale, best match first. |
| `TreeAsync(root, depth, limit, after)` | Pages in the order editors gave them, depth first: for navigation that follows the tree. |
| `ResolveAsync(path)` | What is at a path: a `ResolvedPage`, `ResolvedRedirect`, `ResolvedGone` (a manual redirect with status `410`), `ResolvedNothing`, or `ResolvedRestricted`. The site resolves the request's own path automatically; this is for other paths. |

Entries come back as `EntryRead<T>`: the record in `Entry`, and what the system knows about it in `Id`, `Type`, `Locale`, `RequestedLocale`, `Title`, `Url`, `UrlLocale`, `Alternates`, `PublishedAt`, `FirstPublishedAt`, `UpdatedAt`, and `Document`.

A query is built like LINQ and read with `ToListAsync()`, or `ToPageAsync()` for a page:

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

Filters require every condition to hold. `.Where(p => p.Field, value)` checks equality, and `.Where(p => p.PublishedOn, Is.AtLeast, from)` accepts `Is.EqualTo`, `NotEqualTo`, `GreaterThan`, `AtLeast`, `LessThan`, `AtMost`, `StartingWith`, or `ContainingText`. `StartingWith` and `ContainingText` ignore case and Unicode composition; `EqualTo` stays exact. `.WhereIn(p => p.Field, values)` accepts up to 100 values, `.WhereContains(p => p.Tags, tag)` matches entries whose list holds every given value, and `.WhereExists(p => p.Image)` matches entries with a value (`false` for those without).

System fields are named by key: `.Where("parent", id)` finds a page's children, `.Where("ancestor", id)` finds every page below it at any depth, and `.Where("publishedAt", Is.AtLeast, from)` compares a date. `.WhereIn("id", ids)` and `.WhereIn("parent", ids)` filter on IDs, while `.WhereIn("type", …)` and `.WhereIn("locale", …)` filter on names.

Sort with `OrderBy` and `OrderByDescending`, passing a lambda or a system field (`publishedAt`, `updatedAt`, `createdAt`, `firstPublishedAt`, `title`). Titles and `[Sortable]` text fields follow the language's alphabet, as in the Query API. Up to four calls break ties. Without a sort, the newest published entries come first.

`Take(n)` reads 1 to 500 entries (50 by default). `Skip(n)` skips the first `n` matches, up to `Aronia:Query:MaxOffset` (10,000 by default); it cannot be combined with `.After(cursor)`. `ToPageAsync()` returns an `EntryPage<T>` whose `Next` is a query-string-safe cursor for the next page (or `null` on the last). Pass it to `.After(cursor)` to resume from that point. `.WithTotal()` populates `EntryPage<T>.Total` with the total match count, at the cost of one extra query; it ignores `Skip`.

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

`.CountByAsync(p => p.Tags)` counts how many matching entries have each value of a `[Filterable]` reference, list, enum, or boolean, largest first. It returns `Items` with `Value` (a reference's includes `Title` and `Url`) and `Count`, plus `More` when values were omitted. Pass a `limit` (1 to 500, default 50) to cap how many values come back. The filters hold; the sort, `Take`, `Skip`, `After`, and `Include` do not count.

### Reading several things at once

Reads that don't depend on each other can run at the same time. A layout that shows the settings and two menus starts all three, then waits for them together:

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

## Projections

`.Select(...)` reads only the fields the selector uses and returns `EntryValue<TResult>`. It has the projected `Value`, the entry's `Id`, `Type`, `Title`, `Url`, `UrlLocale`, `Alternates`, `Locale`, `RequestedLocale`, `PublishedAt`, `FirstPublishedAt`, `UpdatedAt`, and the cut `Document`. `ToPageAsync()` returns `EntryValuePage<TResult>` with `Items`, `Next`, and `Total`. A bare member selector (`Select(p => p.Summary)`) works too.

```csharp
var cards = await Site.Query<Post>()
    .Where("parent", Page!.Page.Id)
    .OrderByDescending(p => p.PublishedOn)
    .Select(p => new { p.Heading, p.Summary, Author = p.Author.Entry!.Name })
    .Take(10)
    .ToListAsync();

foreach (var card in cards)
{
    Console.WriteLine($"{card.Value.Heading} by {card.Value.Author}");
}
```

`Select` can come before or after `Where`, `OrderBy`, `Take`, `Skip`, `Include`, `After`, and `WithTotal`. Filters and sorts may name fields the selector does not return, because the engine still filters and sorts on the stored document.

A selector can follow references through `Entry` (`p.Author.Entry!.Name` reads `author{name}`), plain objects, components, and lists, and can call methods on field values such as `p.Body.ToPlainText()`. A reference stays a stub unless the selector reads through `Entry` or the query adds it with `Include`. `Include("Author")` adds the whole reference even when the selector does not name it, while `Value` contains only what the selector returns.

Selectors can chain LINQ operators that keep or return entries (`Where`, `OrderBy`, `Select`, `SelectMany`, `First`, `ToList`, and their variants), as well as scalar operations and aggregates (`Any`, `All`, `Count`, `LongCount`, `Sum`, `Min`, `Max`, `Average`, `Contains`, `SequenceEqual`).

Operators that regroup or combine collections of entries are refused. This includes `GroupBy`, `ToDictionary`, `ToLookup`, `Aggregate`, `Concat`, `Union`, `Intersect`, `Except` (and their `By` forms), `Join`, `GroupJoin`, `Zip`, `Chunk`, and similar operators.

The query throws an `ArgumentException` naming the member, method, or path if a selector:

- returns or passes the entry itself;
- calls a method on the entry, a reference, or a component;
- passes an entry, reference, component, or collection or container of them to a helper; or
- coalesces or switches on one.

A computed property returns its stored published value, which is the same value REST and GraphQL return. Under a pending schema plan that has not stored a new computed property yet, its getter is evaluated from the fields the reader can see. A computed value can have [a `[Visibility]` of its own](aronia:$visibility); a visitor it doesn't admit gets `null` or an empty list, including on an entry read whole.

:::callout{tone=warning title="Computed values do not inherit source visibility"}
Computed values are public stored fields unless you give them a `[Visibility]` of their own, so they are not restricted by the visibility of the fields they derive from. Give a computed value its own `[Visibility]` if it derives from restricted fields, or narrow the entry's visibility.
:::

When a selector reads a subset of fields, the host parses only the selected fields and the type's computed values, and the returned `Document` is cut to the selection. A field the reader isn't admitted to is never read or included in the model or `Document`.

A filter or sort the engine would refuse, such as on a field without `[Filterable]` or `[Sortable]` or on a misspelled system field, fails the build (`ARN0038`) instead of failing on every read.

Searching works the same way. `Search<T>(text)` takes web-search syntax (words, `"phrases"`, `or`, `-word`). Chain `.AsYouType()` to make the last word also match by prefix, unless ending in a space, `.WithSnippets()` to populate each hit's `Snippet` (`Matches` and `Section`, the heading above the first match), and `Take` (1 to 50, default 20), `Skip`, `After`, `WithTotal`, and `ToPageAsync()` to page through the hits. `Skip(n)` is not allowed with `After`. `.WithTotal()` fills `Total` and `TotalKind` (`SearchTotalKind`). Search takes the same filters as a listing: `.Where(...)`, `.WhereIn(...)`, `.WhereContains(...)`, `.WhereExists(...)`, and `.Include(...)`. The filter runs before ranking, so excluded entries do not crowd out matches.

```csharp
var hits = await Site.Search<DocPage>(q).AsYouType().WithSnippets().Take(8).ToListAsync();
```

A results list rarely needs the full document. Add `.Select(...)` to load only the fields you display:

```csharp
var hits = await Site.Search<DocPage>(q)
    .Select(p => p.Summary)
    .WithSnippets()
    .Take(8)
    .ToListAsync();
```

Each hit carries the projected value in `Entry.Value` alongside `Entry.Title`, `Entry.Url`, and the snippet. Matching, ranking, and snippets still run against all searchable text.

`TreeAsync()` reads from the site's root page down across every level, returning up to 50 pages by default (`limit`, at most 500). `TreeAsync(root: id, depth: 1)` reads a page and its children. Pages that aren't live in the locale are omitted along with their descendants.

Each `TreeItem` has `Id`, `Type`, `Title`, `Url`, `UrlLocale`, `ParentId`, `Depth`, and `HasChildren`. Pass `TreePage.Next` as `after` to read on. For a menu editors choose, read a `Menu` singleton instead; for a listing by date, use a query.

## Includes

A reference holds the referenced entry's ID, title, and URL. To read its fields through `Ref<T>.Entry`, declare an include: `[Include(nameof(BlogPost.Author))]` on the template, or on a component view for a reference inside its component. Each further name goes a level deeper (`[Include("Author", "Company")]`), through plain objects and components too, at most three references deep. Without one, `Entry` throws a `NotIncludedException` that names the include to add, so a template never reads references one at a time by accident (an N+1).

Queries and reads name theirs as arguments: `Site.Query<Post>().Include("Author")`, `Site.EntryAsync<Post>(id, ["Author.Company"])`. A path into a component reads that component whole, with the named reference expanded inside it.

## Built-in components

| Component | What it does |
|---|---|
| `<SiteHead />` | Goes in `App.razor`'s `<head>`. Writes what `<PageHead>` says, Blazor's `PageTitle` and `HeadContent`, and the structured data. |
| `<PageView DefaultLayout="…" />` | Goes in `App.razor`'s `<body>`. Renders the page's template (or the 404, error, or app page) in its layout, and in preview the overlay. |
| `<PageHead Title Description Canonical NoIndex XDefault Image>` | Sets the page's title, description, canonical URL, `hreflang` alternates, [share image](#share-images) (`Image`), and `noindex` (automatic for previews, non-production environments, off-origin hosts, and any status of 400 or more, not just 404s). The last `<PageHead>` rendered counts. |
| `<RichTextView Value Field Class>` | A rich-text field as HTML, with its embedded components rendered by their views. `<Node>` renders a kind of block another way, and `<Mark>` a kind of mark; a link mark has `Href`, `Title`, and `NewTab`. |
| `<ComponentList Items Field>`, `<ComponentItem Value Field>` | A component field's components (or its one component), each with its view. `Field` lets their fields be edited on the page. |
| `<Picture Source Preset Sizes Alt Priority Class>` | An image as a responsive `<picture>` in the model's formats and the host's widths, with its size, alternative text, and focal point. An SVG is an `<img>`. Extra attributes pass through to the element. |
| `<SiteStatistics />` | Place at the end of `<body>` in `App.razor`. Records page views and 404s on hosts with [statistics](aronia:$add-statistics) enabled. |
| `<SearchStatistics Term Locale Results>` | Wraps search results, with `data-aronia-entry` on each item. Records the search term, result count, and clicked result. |

On `<PageHead>`, `Canonical` replaces the page's own URL: `?after=…` or `?page=2` for an older page of a paged list goes after the page's path, and a path or a whole URL works too. Its child content adds extra tags such as additional Open Graph tags or a feed link.

`<Node>` is how these docs highlight code blocks, using a custom highlighting component (`CodeBlockView` here):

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

`<Mark>` renders a kind of mark another way. A link mark has `Type`, `Href`, `Title`, `NewTab`, `Content`, and `Default`. `Href` is null when the link's target has no page or its URL isn't safe, which renders as text:

```razor
<RichTextView Value="Entry.Body" Field="@nameof(DocPage.Body)">
    <Mark Context="mark">
        @if (mark.Type == "link" && mark.Href is { } href)
        {
            <a href="@href" title="@mark.Title" target="@(mark.NewTab ? "_blank" : null)" rel="@(mark.NewTab ? "noopener" : null)">@mark.Content</a>
        }
        else
        {
            @mark.Default
        }
    </Mark>
</RichTextView>
```

`NotFoundTemplate` and `ErrorTemplate` define the site's 404 and error pages: a component that inherits one is picked up automatically. `NotFoundTemplate.Gone` indicates whether something was once published at the path. `ErrorTemplate.TraceId` is the identifier recorded in the host's log. The error page is shown outside development and should not read content, as reading might be what failed.

Structured data is on by default: every entry page with an absolute canonical URL has a JSON-LD graph of the site and the page. A canonical URL is absolute when a configured origin makes it so, or when the page's own canonical URL is already absolute. Without an absolute canonical URL, no graph is emitted. A template adds what the page is about by overriding `JsonLd(JsonLdContext context)` with schema.org nodes, placing the main one first. Null and empty values are omitted.

### Share images

`ShareImageOf(source, preset)` makes the image that a link to the page shows, and `PageHead` writes its tags:

```razor
<PageHead Description="@Entry.Summary" Image="@ShareImageOf(Entry.Hero, "card")" />
```

`ShareImageOf` renders the preset as a JPEG, or as a PNG if the preset allows PNG but not JPEG, because many link-preview readers do not support AVIF or WebP. Without a preset, it renders the whole image as a JPEG at the largest host width up to 1200 that does not exceed the source file.

It returns `null` (and `<PageHead>` writes no share image tags) when the field is empty, when the file is an SVG or another type the host does not transform, or when the preset allows neither JPEG nor PNG. Passing a preset name not in the model throws.

`<PageHead>` writes `og:image`, `og:image:alt`, `og:image:width`, `og:image:height`, and `twitter:card` using an absolute URL on the origin of the locale the page's content is in (`Page.Page.Locale`, falling back to the request locale), that is `Aronia:Sites:{site}:Origin`, or `Aronia:Sites:{site}:Locales:{content-locale}:Origin` with a host per locale. A site with no configured origin gets no share image tags, even in development.

Templates and component views have `ShareImageOf` as a member; other components call it on an injected `SiteRequest`. For an image that isn't in the CMS, pass one of your own: `new ShareImage("/share.jpg", "A jar of jam", 1200, 630)`. The JavaScript front ends have the same helper, [`shareImageOf`](aronia:$headless).

## Forms

For a form that editors build in the admin, such as a contact form, see [Add a contact form](aronia:$add-a-form). A form that your own code acts on is an ordinary endpoint of your app. Return its page with `SitePageResult<TComponent>`, which renders a component in the site's document and layout:

```razor
@using Microsoft.AspNetCore.Components.Forms
@inherits SiteComponent
<PageHead Title="Contact us" />
<h1>Contact us</h1>
@if (Sent)
{
    <p role="status">Thank you. We answer by email.</p>
}
else
{
    <form method="post" action="/contact">
        <AntiforgeryToken />
        <label>Your email <input type="email" name="email" value="@Email" required aria-describedby="problem" /></label>
        <p id="problem" role="alert">@Problem</p>
        <label>Message <textarea name="message" required>@Message</textarea></label>
        <button>Send</button>
    </form>
}

@code {
    [Parameter] public bool Sent { get; set; }
    [Parameter] public string? Email { get; set; }
    [Parameter] public string? Message { get; set; }
    [Parameter] public string? Problem { get; set; }
}
```

```csharp
using Microsoft.AspNetCore.Mvc; // [FromForm]

app.UseAntiforgery();
app.MapMethods("/contact", ["GET", "HEAD"], (bool sent = false) => new SitePageResult<ContactPage>(new { Sent = sent }));
app.MapPost("/contact", IResult ([FromForm] string email, [FromForm] string message) =>
{
    if (!email.Contains('@'))
    {
        return new SitePageResult<ContactPage>(
            new { Email = email, Message = message, Problem = "Write an email address we can answer." },
            StatusCodes.Status422UnprocessableEntity);
    }
    // … send or store the message
    return Results.LocalRedirect("/contact?sent=true");
});
```

`AntiforgeryToken` writes a hidden field, and `UseAntiforgery()` refuses a post without it. The token belongs to one visitor, so ASP.NET Core sends a page that has one as `no-store`. If a page is read a lot, link to the form instead of putting it on the page.

## Page endpoints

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

Endpoints read the same way as their page: preview, visitor groups, hosts, redirects, members-only responses, and cache tags all follow the page. Return `SiteFragmentResult<TComponent>` to render a component without the document or layout, `SitePageResult<TComponent>` for a page in the site's document, or any other minimal-API result. A `404` without a body renders the site's 404 page.

Link to an endpoint with `Request.EndpointUrl("feed.xml")`. Use `Request.AbsoluteUrl(path)` for absolute URLs such as feed links. It uses the site's configured origin, or the request's address in development when no origin is set. Authorization attributes on the handler are refused because an endpoint shares its page's visibility. Stega marks are off in page endpoints so feeds and JSON stay clean, while `Edit(...)` still works in a fragment.

## The page's culture

A page renders in its locale's culture. `CurrentCulture` and `CurrentUICulture` are set for its template, layout, and components, so `IStringLocalizer` with `.resx` files (`Text.resx`, `Text.nb.resx`) matches the page's locale and formats numbers and dates accordingly.

By default, the culture is the one .NET knows for the locale's name (`RazorSiteOptions.CultureOf`). Set `options.Culture` in `AddRazorSite` to choose another (for example, `en-GB` for `en`), or set it to `null` to keep the host's culture. `SiteRequest.Culture` reports the chosen culture. Write machine-readable values (`datetime` attributes, JSON-LD) with `CultureInfo.InvariantCulture`, and keep editor-editable text in a localized [singleton](aronia:$content-model).

## Sitemap and robots.txt

The site serves its own `/sitemap.xml` and `/robots.txt`. Your own endpoint or static file at the same address takes precedence.

### sitemap.xml

`sitemap.xml` lists every published page anyone can see, with its other locales and its last change timestamp. Sites with a host per locale list only the request host's locale; other sites list every locale. It excludes the pages `HiddenFromSearch` names and includes the routes' cache tags, so a publish purges it.

A sitemap holds at most 50,000 URLs (the sitemaps.org limit). A larger site logs a warning and should map its own sitemap index at `/sitemap.xml`.

### robots.txt

`robots.txt` allows everything and names the sitemap when the site is indexable, and disallows everything otherwise. `Aronia:Sites:{site}:Indexable` controls where a site is indexable: by default, in production only (see [Deploy](aronia:$deploy)). When a site is not indexable, `sitemap.xml` is sent with `X-Robots-Tag: noindex`.

## Page cache

The host can keep finished pages in memory for a site with no CDN in front of it. Set `Aronia:PageCache:Megabytes` to the memory they may take (`0`, the default, keeps none). A kept page is answered from memory with the headers it was rendered with, and `X-Aronia-Cache` says `hit`, or `miss` for a page that may be kept now.

A page that shows something no publish purges can [shorten its own lifetime](aronia:$cdn#shorten-one-page-s-lifetime) with `CacheAtMost`.

A host follows the event log, so publishing drops the pages that read what changed on every host, usually within milliseconds and at most about two seconds where no signal comes. A host that stops reading the log stops answering from the cache after a minute. A page is kept for as long as its `Cache-Control` says, at most an hour, and a path holds at most eight variants.

Some responses are always rendered fresh and never cached: previews, visitors' and signed-in pages, off-origin hosts, search results, pages with a `nonce`, pages whose `Cache-Control` is `private` or `no-store` or that set a cookie, redirects, 404 and 410 responses, page endpoints, and the app's own pages.

Finished pages also carry a weak `ETag` (`W/`, the first 32 hex characters of the SHA-256 of the HTML), and a request whose `If-None-Match` matches it gets a `304` without the page. It is skipped for previews, `no-store`, responses that set a cookie, an `ETag` the app set itself, and page endpoints; kept pages replay the stored `ETag`.

## `RazorSiteOptions`

`AddRazorSite<App>(options => …)` configures the site:

| Option | Default | What it does |
|---|---|---|
| `Assemblies` | The assembly of `App` | Where templates and component views are looked for. Add an assembly to use views from a library the site itself looks in; package component views are registered separately with `AddComponentViews`. |
| `Site` | none | Site ID to render on a multi-site host. Without it, the request hostname selects a site (by origin or alias), previews use the token's site, and multi-site hosts send `Vary: Host`. Templates read the active site from `SiteRequest.Site.Scope.Site.Id`. See [Sites](aronia:$sites). |
| `VisitorGroups` | none | `HttpContext → groups`: the visibility groups a visitor signed in with the app's own ASP.NET Core sign-in can read. Null for an anonymous visitor, or an empty list for one in no group. What they get is never stored by a shared cache. See [visitor visibility](aronia:$security). |
| `VisitorScheme` | none | The authentication scheme visitors sign in with. A members-only page a visitor can't access responds with its challenge (not signed in) or forbid (not in an allowed group). Without it, a plain `401` or `403`. |
| `OnRestricted` | none | Handles restricted pages directly instead, for a custom "sign in to read this" page, given the `ResolvedRestricted` (`SignedIn`, `Visibility`). The response is `private, no-store` unless you set a `private` header of your own; it is never public. |
| `HiddenFromSearch` | none | `(SiteReader, CancellationToken) → entry IDs`: the pages an editor hid from search engines, omitted from `sitemap.xml`. Asked once per locale. Give those pages `<PageHead NoIndex>` too. |
| `SiteName` | none | The site's name in the pages' structured data. |
| `Organization` | none | Who publishes the site, as a schema.org `Organization` `JsonObject`, in the structured data. |
| `StructuredData` | `true` | Whether pages have a JSON-LD graph. `false` for a site that writes its own. |
| `CacheControl` | `public, max-age=0, s-maxage=31536000, stale-while-revalidate=60` | `Cache-Control` of tagged pages anyone can see, and their tagged redirects, 404s, and 410s. Untagged answers get `no-store`. A CDN keeps them until a publish purges them by tag; shorten `s-maxage` where nothing purges the CDN. Preview and visitors' pages are never public, even if a page or endpoint sets a public header. |
| `ContentSecurity` | none | What pages may load beyond the site itself, sent as their `Content-Security-Policy`: `new() { Scripts = ["https://plausible.io"] }`, or `new()` for nothing more. Also `Styles`, `Images`, `Media`, `Fonts`, `Connect`, `Frames`, and `Forms`. The starter sets it. See [the site's own headers](aronia:$security#the-site-s-own-headers). |
| `FrameAncestors` | `[]` | Who may show the site in a frame beside the site itself: `["https://partner.example.com"]`. |
| `SecurePreviewCookies` | `true` | Whether preview's cookies are `Secure`, which the admin's preview on another origin needs. Browsers treat `http://localhost` as secure; `false` only for a development host on plain HTTP under another name. |
| `PageTimeout` | 10 seconds | Maximum total time for a page view across all template, layout, component, and search reads. Exceeding it returns the error page with `503`, `Retry-After: 1`, `Cache-Control: no-store`, and security headers, logging `Aronia.Reading.PageTimeoutException` (even if a template caught it). Pass `TimeSpan.Zero` to disable. Preview routes, sitemaps, `robots.txt`, and statistics are exempt; pass `SiteRequest.CancellationToken` to custom reads. |
| `Culture` | The culture named as the locale (`CultureOf`) | `SiteRequest → CultureInfo?`: the culture a page renders in. Returning null leaves the culture as it is; setting the option to null leaves it for every page. |

`PageTimeoutException` derives from `TimeoutException` so Blazor does not treat it as component cancellation. Disconnected visitors are never logged as failed pages, even at the timeout boundary. Values too large for a timer are capped at about 49.7 days. Requests carrying a preview cookie are never cached publicly (`private, no-store` for valid previews, at least `private, max-age=0` otherwise) and bypass the page cache. `SiteRequest.CancellationToken` cancels cooperatively when the timeout expires or the visitor disconnects (for example, a raw Npgsql read may outlive the limit, while the page response itself remains bounded).

## Site-only hosts

To run dedicated front-end instances without exposing `/admin`, `/api`, or `/mcp`, set `Aronia:Roles` to `site` and connect with a read-only PostgreSQL user. The same image serves both roles, so the site instances scale independently. See [Split roles when scaling](aronia:$deploy) in the deployment guide.
