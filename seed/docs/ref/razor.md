`Aronia.Razor` renders a site inside the CMS host. Use this reference for its site options, the `SiteReader` queries, the components and helpers that templates and component views can use, and the build diagnostics. For the steps, see [Render a site with Razor](aronia:$razor-front-end); for the design, see [Razor sites](aronia:$razor-sites).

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
| `ContentSecurity` | none | What pages may load beyond the site itself, sent as their `Content-Security-Policy`: `new() { Scripts = ["https://plausible.io"] }`, or `new()` for nothing more. Also `Styles`, `Images`, `Media`, `Fonts`, `Connect`, `Frames`, and `Forms`. The starter sets it. See [the site's own headers](aronia:$cms-hostname#the-site-s-own-headers). |
| `FrameAncestors` | `[]` | Who may show the site in a frame beside the site itself: `["https://partner.example.com"]`. |
| `SecurePreviewCookies` | `true` | Whether preview's cookies are `Secure`, which the admin's preview on another origin needs. Browsers treat `http://localhost` as secure; `false` only for a development host on plain HTTP under another name. |
| `PageTimeout` | 10 seconds | Maximum total time for a page view across all template, layout, component, and search reads. Exceeding it returns the error page with `503`, `Retry-After: 1`, `Cache-Control: no-store`, and security headers, logging `Aronia.Reading.PageTimeoutException` (even if a template caught it). Pass `TimeSpan.Zero` to disable. Preview routes, sitemaps, `robots.txt`, and statistics are exempt; pass `SiteRequest.CancellationToken` to custom reads. |
| `Culture` | The culture named as the locale (`CultureOf`) | `SiteRequest → CultureInfo?`: the culture a page renders in. Returning null leaves the culture as it is; setting the option to null leaves it for every page. |

`PageTimeoutException` derives from `TimeoutException` so Blazor does not treat it as component cancellation. Disconnected visitors are never logged as failed pages, even at the timeout boundary. Requests carrying a preview cookie are never cached publicly (`private, no-store` for valid previews, at least `private, max-age=0` otherwise) and bypass the page cache. `SiteRequest.CancellationToken` cancels cooperatively when the timeout expires or the visitor disconnects (for example, a raw Npgsql read may outlive the limit, while the page response itself remains bounded).

## SiteComponent members

Templates, component views, and any component with `@inherits SiteComponent` get these members:

| Member | What it is |
|---|---|
| `Site` | The `SiteReader` for the request: see [Typed queries](#typed-queries). |
| `Page` | The resolved page: its `Page` (the entry read, with `Id`, `Title`, `Url`), `Path`, `Locale`, `Breadcrumbs`, and canonical path (`Canonical`, with `CanonicalLocale`). Null on a not-found or error page. For the URL, use `Request.CanonicalUrl` or `Request.OwnCanonicalUrl`. |
| `Request` | The `SiteRequest`: its `Locale`, `Culture`, `Preview` session, `Address`, `HttpContext`, `CanonicalUrl`, `Alternates()`, `EndpointUrl(name)`, and `AbsoluteUrl(url)`. |
| `UrlOf(…)` | Where a `Ref<T>`, a `Link`, an `EntryRead<T>`, or a breadcrumb goes; null for one without a page. |
| `Edit(…)` | The attributes that make an element open a field in the admin's preview; null outside preview. See [Live preview](aronia:$preview). |
| `Hint(…)` | A placeholder hint for an empty field in preview: `@Hint(a => a.Heading)` on a page, `@Hint(b => b.Text)` in a component view, or `@Hint(entry, a => a.Heading)` for an entry read in a listing. Null outside preview or when the read has no hint for the field. See [Placeholders in empty fields](aronia:$field-placeholders#show-placeholders-on-the-previewed-page). |

A layout (a `LayoutComponentBase`) isn't a `SiteComponent`; it reads with `@inject SiteRequest Request` and `Request.Site`.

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

`Query<T>()` is built like LINQ and read with `ToListAsync()`, or `ToPageAsync()` for a page.

### Filters and sorting

Filters require every condition to hold. `.Where(p => p.Field, value)` checks equality, and `.Where(p => p.PublishedOn, Is.AtLeast, from)` accepts `Is.EqualTo`, `NotEqualTo`, `GreaterThan`, `AtLeast`, `LessThan`, `AtMost`, `StartingWith`, or `ContainingText`. `StartingWith` and `ContainingText` ignore case and Unicode composition; `EqualTo` stays exact. `.WhereIn(p => p.Field, values)` accepts up to 100 values, `.WhereContains(p => p.Tags, tag)` matches entries whose list holds every given value, and `.WhereExists(p => p.Image)` matches entries with a value (`false` for those without).

System fields are named by key: `.Where("parent", id)` finds a page's children, `.Where("ancestor", id)` finds every page below it at any depth, and `.Where("publishedAt", Is.AtLeast, from)` compares a date. `.WhereIn("id", ids)` and `.WhereIn("parent", ids)` filter on IDs, while `.WhereIn("type", …)` and `.WhereIn("locale", …)` filter on names.

Sort with `OrderBy` and `OrderByDescending`, passing a lambda or a system field (`publishedAt`, `updatedAt`, `createdAt`, `firstPublishedAt`, `title`). Titles and `[Sortable]` text fields follow the language's alphabet, as in the Query API. Up to four calls break ties. Without a sort, the newest published entries come first.

### Paging

`Take(n)` reads 1 to 500 entries (50 by default). `Skip(n)` skips the first `n` matches, up to `Aronia:Query:MaxOffset` (10,000 by default); it cannot be combined with `.After(cursor)`. `ToPageAsync()` returns an `EntryPage<T>` whose `Next` is a query-string-safe cursor for the next page (or `null` on the last). Pass it to `.After(cursor)` to resume from that point. `.WithTotal()` populates `EntryPage<T>.Total` with the total match count, at the cost of one extra query; it ignores `Skip`.

For numbered pages, combine `Skip`, `Take` and `WithTotal`. Validate the page value before any read, and return 404 for a value that isn't a positive whole number without leading zeros, or for a page past the end. The cursor and numbered-page examples are in [Render a site with Razor](aronia:$razor-front-end#lists-and-menus).

### Counting by a field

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

## Search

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

## Tree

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

Templates and component views have `ShareImageOf` as a member; other components call it on an injected `SiteRequest`. For an image that isn't in the CMS, pass one of your own: `new ShareImage("/share.jpg", "A jar of jam", 1200, 630)`. The JavaScript front ends have the same helper, [`shareImageOf`](aronia:$js-client).

## Page results

A component rendered by an endpoint returns in a `SitePageResult<TComponent>`, which renders it in the site's document and layout, or in a `SiteFragmentResult<TComponent>`, which renders it without the document or layout. Any other minimal-API result works too. A `404` without a body renders the site's 404 page.

## Forms

For a form that editors build in the admin, such as a contact form, see [Add a contact form](aronia:$add-a-form) and [Change how a form looks](aronia:$customize-forms). A form that your own code acts on is an ordinary endpoint of your app. Return its page with `SitePageResult<TComponent>`, which renders a component in the site's document and layout:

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

## Build diagnostics

| Code | What it reports |
|---|---|
| `ARN0034` | A page or component type has no template or view. `Aronia.Razor.Analyzers` warns; the project template treats `ARN0034` as an error. Opt out with `[assembly: WithoutView(typeof(T))]` for a component rendered inside another view or a page type the site has no pages for. |
| `ARN0035` | An invalid `[Include]` path. |
| `ARN0038` | A filter or sort the engine would refuse, such as on a field without `[Filterable]` or `[Sortable]`, or on a misspelled system field. It fails the build instead of failing on every read. |
