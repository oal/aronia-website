Code in the host can read content with `SiteReader`, the same typed reader a Razor template uses. Inject `SiteReaders`, open a reader for the site and visitor, and query the C# model directly. No HTTP request is made, and the read sees what the [Query API](aronia:$query-api) would return to the same visitor, including a preview stack when the reader is opened with a preview token.

Use `SiteReader` when the code runs inside the host and needs typed entries, URLs, or cache tags. Use the [EF Core bridge](aronia:$ef-core) instead when the query must join published content with your own tables in one SQL statement. Use the HTTP Query API or [GraphQL](aronia:$graphql) for clients outside the host.

## Open a reader

`AddAronia` registers `SiteReaders` as a singleton. Inject it into a handler, service, or job, and call `OpenAsync`:

```csharp
using Aronia.Reading;

var site = await readers.OpenAsync(new ReadRequest { Site = "main", Locale = "en" });
var articles = await site.Query<Article>()
    .OrderByDescending(a => a.PublishedOn)
    .Take(10)
    .ToListAsync();
```

`OpenAsync` with no request reads the host's only site in its default locale, as anyone sees it. A host with several sites needs `Site` named. Reads use the site's default locale when `Locale` is null, and `ResolveAsync` sets the locale from the path it resolves.

`ReadRequest` has seven properties:

| Field | Meaning |
|---|---|
| `Site` | The site's id. Optional when the host serves one site. |
| `Locale` | The locale to read in. Null reads the site's default locale. |
| `VisitorGroups` | The signed-in visitor's visibility groups. Null for a visitor who isn't signed in. An empty collection means signed in but in no group. |
| `PreviewToken` | A preview token (`arp_…`). The read shows its stack, every visibility, and the token wins over `VisitorGroups`. |
| `Stega`, `Hints` | Preview-only flags for the admin's preview pane: stega marks in preview texts and `sys.hints` in documents. Nothing outside a preview. |
| `AssetUrls` | The asset URLs to give, where a front end serves assets at addresses of its own. Null for the host's. |

`VisitorGroups` is trusted as given. Check who the visitor is in your own code before passing groups. A group the model does not declare is refused when the model declares any groups, so a typo does not quietly read as a visitor in no group.

A preview token is checked the same way as on the Query API. A token that is not a preview token is refused, as is one for another site.

## Read entries

The reader has the same methods as the `Site` member in a Razor template, and the query grammar is the same: filters, sorts, limits, projections, includes, and search. See [Typed queries](aronia:$razor-sites#typed-queries) for the full grammar.

| Method | What it reads |
|---|---|
| `Query<T>()` | A list of entries of a type, or of every type with an interface. |
| `EntryAsync<T>(id, include)` | One entry by ID, or null. A live entry the reader can't access throws a `ProblemException` with reason `restricted`. |
| `EntriesAsync<T>(ids, include)` | Entries by ID in the order given, omitting any that aren't live or readable. Up to 500 IDs; an ID given twice comes once. |
| `SingletonAsync<T>(key, include)` | The site's singleton of a type, by key for a keyed one. A type that is not a singleton throws `InvalidOperationException`. |
| `Search<T>(text)` | Full-text search in the reader's locale, best match first. |
| `TreeAsync(root, depth, limit, after)` | Pages in the order editors gave them, depth first. |
| `ResolveAsync(path)` | What is at a path: a page, redirect, gone, nothing, or restricted. Later reads use the path's locale. |

Entries come back as `EntryRead<T>`: the record in `Entry`, and `Id`, `Type`, `Locale`, `RequestedLocale`, `Title`, `Url`, `UrlLocale`, `Alternates`, `PublishedAt`, `FirstPublishedAt`, `UpdatedAt`, and `Document`.

Reads that do not depend on each other can run at the same time. Start them all, then await them together with `Task.WhenAll`. Await every read you start. Await `ResolveAsync` before starting other reads, since it sets the locale they read in.

## Declare includes

A reference holds the target entry's ID, title, and URL. Reading `Ref<T>.Entry` needs an include. Razor templates declare includes with `[Include]`. Code that opens a reader directly passes them as `ReadIncludes`:

```csharp
var includes = ReadIncludes.From([
    (typeof(Article), typeof(ArticleRenderer)),
]);

var site = await readers.OpenAsync(new ReadRequest { Site = "main" }, includes);
```

`ArticleRenderer` is a class that renders `Article` and carries the includes:

```csharp
[Include(nameof(Article.Author))]
internal sealed class ArticleRenderer;
```

Each further name goes a level deeper, at most three references deep. Check the includes at startup with `readers.Check(includes)` so a path that names no reference fails before requests arrive.

## What the reader collected

Every read adds its cache tags to `CacheTags`, including what wasn't found, since it may be published later. A response built from the reads carries those tags, so a publish purges exactly the responses that read what changed.

Check the reader's state before storing a response in a shared cache:

| Property | Meaning |
|---|---|
| `CacheTags` | The cache tags of everything read so far, in ordinal order. |
| `Searched` | Anything was searched for. The search index follows a publish a moment after its cache tags are purged, so a cache that keeps what is read just then would keep old results. |
| `Failed` | A read threw something other than a `badCursor` refusal. What was read may be incomplete, with no tag a later publish would purge. |
| `Cacheable` | Every read so far may be shared by caches. A vector search that ranked by full text instead, or returned its approximate scan, makes the answer uncacheable. |
| `Personal` | The response is for this visitor only: a preview, a visitor with groups, a private site, or content that isn't public. Never store it in a shared cache. |

:::callout{tone=warning title="A preview reader is never public"}
Opening a reader with a preview token reads drafts and bypasses public caching. Keep the token out of anything stored, logged, or returned to a visitor.
:::

## Check it worked

Open a reader in a test against a real host, as in [Test your site](aronia:$testing#read-it-back), and read the entry back:

```csharp
var site = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" });
var article = await site.EntryAsync<Article>(articleId);
Assert.Equal("Heading", article?.Entry.Heading);
```
