Your application often keeps its own tables alongside Aronia's in the same PostgreSQL database: orders, reviews, and bookings. `Aronia.EntityFrameworkCore` lets an EF Core `DbContext` in the host refer to entries from those tables and read published content in the same SQL statement, so you can join, filter, and sort across both without a second round trip.

The bridge is read-only. Entries change through operations (the [Authoring API](aronia:$apis), the admin, or plans), never through EF Core, and nothing from Aronia appears in your migrations. It suits your application's own screens, reports, and APIs. Pages your front end renders should continue reading through the [Query API](aronia:$query-api) or a Razor `SiteReader`, which provide previews, URLs, and cache tags (see [What the bridge leaves out](#what-the-bridge-leaves-out)).

The bridge needs PostgreSQL. It refuses a host on [SQLite storage](aronia:$sqlite).

The examples use this model: localized articles with an optional reference to a shared author.

```csharp
[Site("main", "en", "nb")]
public sealed partial class MainSite : ISite;

[Page("article"), Localized]
public sealed partial record Article : IPage<Article>
{
    [Title, MaxLength(120)]
    public required string Heading { get; init; }

    [MaxLength(300)]
    public string? Summary { get; init; }

    [Invariant, Filterable, Sortable]
    public required DateOnly PublishedOn { get; init; }

    [Invariant]
    public Ref<Author>? Author { get; init; }
}

[Entry("author")]
public sealed partial record Author : IEntry
{
    [Title]
    public required string Name { get; init; }
}
```

## Install the package

Add `Aronia.EntityFrameworkCore` at the same version as your other Aronia packages. In a project made from the template, add it to `Directory.Packages.props`:

```xml
<PackageVersion Include="Aronia.EntityFrameworkCore" Version="$(AroniaVersion)" />
```

and reference it from the host project (`MySite.Cms.csproj`):

```xml
<PackageReference Include="Aronia.EntityFrameworkCore" />
```

It brings in `Npgsql.EntityFrameworkCore.PostgreSQL`. Add `Microsoft.EntityFrameworkCore.Design` too if you use `dotnet ef` for your own migrations.

## Add Aronia to your DbContext

Your context remains an ordinary EF Core context. Put your tables in a separate schema to keep them apart from Aronia's `aronia` schema:

```csharp
using Aronia;
using Microsoft.EntityFrameworkCore;

public sealed class Review
{
    public int Id { get; set; }
    public Ref<Article> Article { get; set; } = null!;   // a uuid column
    public int Rating { get; set; }
}

public sealed class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("shop");
        modelBuilder.Entity<Review>().ToTable("reviews");
    }
}
```

Register it in the host's `Program.cs`, calling `UseAronia` after `UseNpgsql`:

```csharp
using Aronia.EntityFrameworkCore;

builder.AddAronia(cms => cms
    .UsePostgres(connectionString)
    .AddContentModel<ShopModel>()
    .AddSite<MainSite>());

builder.Services.AddDbContext<ShopDb>((sp, o) => o.UseNpgsql(connectionString).UseAronia(sp));
```

`AddDbContextPool` works the same way. `UseAronia` takes the host's service provider, because the content model and the name of Aronia's schema come from the Aronia host. That has some consequences:

- **The context runs in the Aronia host.** A separate application without `AddAronia` can't use the bridge; read the Query API there instead.
- **Npgsql only.** `UseAronia` refuses a context on any other provider when it is validated.
- **The same database.** The context's connection string must point at the database the host uses, so that a statement can join your tables with Aronia's read model.
- **Read access to Aronia's read model.** The bridge reads `published_documents` in Aronia's schema (`aronia` unless you configured another) and calls its `visibility_admits` function. Connecting as the user the host connects as covers that. If the context connects as a separate user, that user needs read access, granted by the user that owns Aronia's tables:

```sql
GRANT USAGE ON SCHEMA aronia TO shop_app;
GRANT SELECT ON aronia.published_documents TO shop_app;
```

## Refer to entries from your own tables

A `Ref<T>` property on your own entity maps to a `uuid` column. It is a plain scalar property, never a navigation, and compares, joins, and indexes as a `uuid`:

```csharp
db.Reviews.Add(new Review { Article = new Ref<Article>(articleId), Rating = 5 });
await db.SaveChangesAsync();
```

There is no foreign key into Aronia's schema, on purpose: a deleted entry can be restored, an entry created in a [changeset](aronia:$changesets) disappears outright if the changeset drops it, and a database [synced](aronia:$sync) from another environment may lack the entry. A row that refers to an entry that isn't published doesn't join. If you want to tidy your rows when entries go away, write an [event handler](aronia:$event-handlers) for `entry.unpublished` or `entry.deleted`.

## Query published content

`db.Published<T>(site, locale)` is a query over the published documents of `T`, which you can compose like any `IQueryable`:

```csharp
var articles = await db.Published<Article>(MainSite.Definition, "en")
    .Where(d => d.Field(a => a.PublishedOn) >= new DateOnly(2027, 1, 1))
    .OrderByDescending(d => d.Field(a => a.PublishedOn))
    .Select(d => new { Id = d.Id.Id, Heading = d.Field(a => a.Heading), d.Locale })
    .ToListAsync();
```

Name the site by its class's generated definition (`MainSite.Definition`), so the compiler and find-references follow it. When the site is known only at runtime, such as from the request, pass its ID instead: `db.Published<Article>("main", "en")`. Both throw an `ArgumentException` for a site the host doesn't serve, a locale the site doesn't have, or a type that isn't allowed in the site (`[AllowedIn]`).

Each row is a `PublishedDocument<T>`, keyless and never tracked:

| Property | What it is |
|---|---|
| `Id` | The entry, as a `Ref<T>`: join on it from your own `Ref<T>` columns. |
| `SiteId` | The site, or `null` for a shared type (one document per locale serves every site). |
| `Locale` | The locale the document is in: the requested one, or the first locale of its fallback chain the entry is live in. |
| `Visibility` | Who can see it: `public`, `signedIn`, a group, or combined requirements (`"a|b"` for any, `"a&b"` for all) on tree pages. Use `visibility_admits` rather than comparing the string directly. |
| `PublishedAt` | When it was published (`sys.publishedAt`). |
| `Document` | The stored JSON (`sys` and `fields`). Prefer `Field` or `Entry`. |
| `Entry` | The entry as its C# type, read in memory. |

## Join with your own tables

Join on `Id` from a `Ref<T>` column, and the database does the whole query in one statement:

```csharp
var rows = await (
    from r in db.Reviews
    where r.Rating >= 4
    join d in db.Published<Article>(MainSite.Definition, "en") on r.Article equals d.Id
    orderby d.Field(a => a.PublishedOn) descending
    select new { r.Rating, Heading = d.Field(a => a.Heading), On = d.Field(a => a.PublishedOn) }).ToListAsync();
```

A reference field reads as the target's `Ref<T>`, so two published types join the same way. With .NET 10's `LeftJoin`, articles without an author are kept:

```csharp
var rows = await db.Reviews
    .Join(db.Published<Article>(MainSite.Definition, "en"), r => r.Article, d => d.Id, (r, d) => new { r, d })
    .LeftJoin(db.Published<Author>(MainSite.Definition, "en"), x => x.d.Field(a => a.Author), au => au.Id,
        (x, au) => new { x.r.Rating, Heading = x.d.Field(a => a.Heading), Author = au!.Field(a => a.Name) })
    .ToListAsync();
```

`Author` is a shared type, so its documents have no site; `Published<Author>` reads them for whichever site you name.

## Filter and sort on fields

`d.Field(x => x.Property)` reads one field inside a query. It becomes the read model's own SQL expression, `NULLIF(doc -> 'fields' -> 'key', 'null'::jsonb)`, the same expression the Query API's filters and sorts use. A filter or sort on a `[Filterable]` or `[Sortable]` field therefore uses the index the schema plan created for it. Compared values are written as the stored JSON, so comparisons and sorts behave as the Query API's `where` and `sort` do.

What `Field` reads:

| Field kind | In a query |
|---|---|
| Text, slug, number, boolean, date, time, instant | Compare, sort, test for `null`, `Contains` on a collection of values. |
| Decimal | Equality only. Decimals are stored as JSON strings, so `<`, `>`, sorts, `Min`, and `Max` on one are refused, as the Query API refuses them. |
| Reference (`Ref<T>`) | The target's `Ref<T>`, for joins and `null` tests. Not indexed. |
| Enums, lists, components, assets, rich text | Refused when the query compiles: select `Entry` instead. |

Other limits:

- **The value is the stored JSON, not text.** String functions on a text field (`StartsWith`, `Contains` on the string, `EF.Functions.Like`) are refused. Equality works, and so does `Contains` on a collection.
- **Write the property inline.** `Field` takes a property of `T` written in the lambda (`d.Field(a => a.Heading)`), optionally cast to its nullable form, and nothing else.
- **`null` means either.** A field stored as JSON `null` and a field missing from the document (written before the field existed) both read as `null`.
- **Only in a query.** Calling `Field` in memory throws.
- **Renames are handled.** `Field` reads the field's current key; documents published before a rename are found under the new name.

A refused use throws a `NotSupportedException` naming the field when EF Core compiles the query. This happens on the first run or on `ToQueryString()`, so a test that runs the query catches it.

## Read the whole entry

`d.Entry` is the entry as its C# type. The stored fields are brought to your code's current shape (renamed fields, new defaults), then read with the model's generated reader, as the Query API does. During a rolling deploy with a pending schema plan, the bridge reads the applied model while `Entry` follows the code shape:

```csharp
var id = new Ref<Article>(articleId);
var document = await db.Published<Article>(MainSite.Definition, "en").SingleOrDefaultAsync(d => d.Id == id);
var article = document?.Entry;
```

`Entry` is read in memory, so selecting it fetches the whole document. For a list that shows a few fields, select them with `Field`. A document keeps no reference to its `DbContext`, so `Entry` can be read after the context is disposed.

## Visibility: what the bridge reads

- **Published content only.** Drafts, changesets, and previews are never read, whatever reader you pass.
- **The site's documents.** For a site-scoped type, that site's documents; for a shared type, the shared ones.
- **The locale's fallback chain.** Each entry is read in the first locale of the requested locale's chain that it is live in, so with `nb` falling back to `en`, an article published only in English is read in English. `Locale` tells you which.
- **Public entries by default.** The optional third argument is a `Reader` (from `Aronia.Query`) that says which visibilities to admit. The default, `Reader.Anonymous`, admits `public` only. `Reader.WithGroups(groups)` admits `public`, `signedIn`, and the groups given, as a read token with those groups does. `Reader.Preview` admits every visibility, but still reads published documents only.

```csharp
var forMembers = db.Published<Article>(MainSite.Definition, "en", Reader.WithGroups(["members"]));
```

The reader filters entries, not fields. A document contains every field, including fields with a `[Visibility]` attribute that the Query API omits for readers it doesn't admit, and fields kept for authoring only. If your code shows such a field to a visitor, it must check the visitor itself.

## What the bridge leaves out

The bridge reads published documents and nothing more. These belong to the Query API (or `SiteReader` in a Razor site):

- Previews of drafts and changesets.
- Routes and URLs.
- Reference expansion (includes) and per-field locale fallback.
- Cache tags. A page rendered from a bridge query has nothing to revalidate it by when content is published, which is why the front end should read through the Query API.

## Migrations and compiled models

The bridge adds a keyless `PublishedDocument<T>` type to your context's model for every entry type, mapped to no table or view. `dotnet ef migrations add` creates nothing of Aronia's. The model snapshot lists them as unmapped types, so it gains one when the content model gains an entry type, with no migration operation and no pending model change.

A compiled model (`dotnet ef dbcontext optimize`) holds the content types it was compiled with. Optimize again after adding an entry type.

## Test it

In a [test](aronia:$testing), build the context over the test host's database and services:

```csharp
await using var host = await AroniaTestHost.StartAsync<ShopModel>(cms => cms.AddSite<MainSite>());
await using var db = new ShopDb(new DbContextOptionsBuilder<ShopDb>()
    .UseNpgsql(host.ConnectionString).UseAronia(host.Services).Options);
await db.Database.ExecuteSqlRawAsync(db.Database.GenerateCreateScript(), TestContext.Current.CancellationToken);   // your own tables
```

Seed and publish content through the host, then assert on your queries. `ToQueryString()` shows the SQL a query becomes.
