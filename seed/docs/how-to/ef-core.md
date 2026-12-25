Applications often keep their own tables (such as orders, reviews, and bookings) beside Aronia's content. The EF Core bridge lets an EF Core `DbContext` in the host reference Aronia entries from those tables and query published content in the same SQL statement, so you can join, filter, and sort across both in a single round trip.

The bridge is read-only: entries are modified only through Aronia operations (the [Authoring API](aronia:$apis), admin, or plans), never via EF Core, and no Aronia tables are added to your EF Core migrations. Use this bridge for application screens, reports, and internal APIs. Front-end pages should continue reading through the [Query API](aronia:$query-api) or a Razor `SiteReader` for previews, URLs, and cache tags (see [What the bridge leaves out](#what-the-bridge-leaves-out)).

The bridge supports both PostgreSQL and [SQLite storage](aronia:$sqlite), with a separate package for each. The examples below use PostgreSQL; queries work the same on both, and [On SQLite storage](#on-sqlite-storage) covers the SQLite differences.

The examples below use this model of localized articles with an optional reference to a shared author:

```csharp
public sealed partial class ShopModel : IContentModel;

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

Install the package for your host's storage at the same version as your other Aronia packages:

| Storage | Package | EF Core provider |
|---|---|---|
| PostgreSQL | `Aronia.EntityFrameworkCore.Postgres` | `Npgsql.EntityFrameworkCore.PostgreSQL` |
| SQLite | `Aronia.EntityFrameworkCore.Sqlite` | `Microsoft.EntityFrameworkCore.Sqlite.Core` |

Both packages depend on `Aronia.EntityFrameworkCore` for their shared types. In template projects, add the version to `Directory.Packages.props`:

```xml
<PackageVersion Include="Aronia.EntityFrameworkCore.Postgres" Version="$(AroniaVersion)" />
```

Reference the package from the host project (`MySite.Cms.csproj`):

```xml
<PackageReference Include="Aronia.EntityFrameworkCore.Postgres" />
```

Add `Microsoft.EntityFrameworkCore.Design` as well if you run `dotnet ef` for your own migrations, pinning its version separately from `$(AroniaVersion)` and marking the reference `PrivateAssets="all"`:

```xml
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" PrivateAssets="all" />
```

## Add Aronia to your DbContext

Your `DbContext` remains a standard EF Core context. Place your own tables in a separate schema to keep them isolated from Aronia's `aronia` schema:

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

Register the context in `Program.cs` and pass `UseAronia(sp)` inside `UseNpgsql`:

```csharp
using Aronia.EntityFrameworkCore;

builder.AddAronia(cms => cms
    .UsePostgres(connectionString)
    .AddContentModel<ShopModel>()
    .AddSite<MainSite>());

builder.Services.AddDbContext<ShopDb>((sp, o) => o.UseNpgsql(connectionString, x => x.UseAronia(sp)));
```

:::callout{tone=note title="Changed in 0.1.0-preview.22"}
Through `0.1.0-preview.21`, there was a single `Aronia.EntityFrameworkCore` package registered with `UseNpgsql(connectionString).UseAronia(sp)`. Switch to the storage-specific package and move `UseAronia(sp)` into the `UseNpgsql` options callback.
:::

`AddDbContextPool` works the same way. `UseAronia` requires the host's `IServiceProvider` so it can read the content model and Aronia's schema name, which carries four requirements:

- **Host-only execution.** The `DbContext` must run inside the Aronia host with `AddAronia`. Separate applications should query the Query API instead.
- **Matching storage.** `UseAronia` from the PostgreSQL package rejects a SQLite host, and vice versa.
- **Same database.** On PostgreSQL, the context's connection string must point to the same PostgreSQL database as Aronia so SQL queries can join both schemas.
- **Read access to Aronia's read model.** On PostgreSQL, the bridge queries `published_documents` and calls `visibility_admits` in Aronia's schema (`aronia` by default). Using the host's database user grants this automatically; if your context connects as a separate user, grant read access from the owner of Aronia's tables:

```sql
GRANT USAGE ON SCHEMA aronia TO shop_app;
GRANT SELECT ON aronia.published_documents TO shop_app;
```

:::callout{tone=warning title="Do not publish the bridge host with PublishAot"}
The bridge builds types and queries at runtime, so it does not run trimmed or as native AOT. Publish this host without `PublishAot`.
:::

## Refer to entries from your own tables

A `Ref<T>` property on your entity maps to a `uuid` column. It behaves as a scalar property rather than an EF navigation, and supports comparisons, joins, and indexes as a `uuid`:

```csharp
db.Reviews.Add(new Review { Article = new Ref<Article>(articleId), Rating = 5 });
await db.SaveChangesAsync();
```

By design, there is no foreign key into Aronia's schema: deleted entries can be restored, entries created in a [changeset](aronia:$changesets) disappear if the changeset is abandoned, and a [synced](aronia:$sync) database may not include every entry. Rows referencing an unpublished entry simply do not match in joins. If you want to clean up your own rows when entries are removed, write an [event handler](aronia:$event-handlers) for `entry.unpublished` or `entry.deleted`.

## Query published content

Call `db.Published<T>(site, locale)` to query published documents of `T` using standard `IQueryable` operators:

```csharp
var articles = await db.Published<Article>(MainSite.Definition, "en")
    .Where(d => d.Field(a => a.PublishedOn) >= new DateOnly(2027, 1, 1))
    .OrderByDescending(d => d.Field(a => a.PublishedOn))
    .Select(d => new { Id = d.Id.Id, Heading = d.Field(a => a.Heading), d.Locale })
    .ToListAsync();
```

Pass the site's generated definition (`MainSite.Definition`) so the compiler and IDE refactoring track it. When the site is known only at runtime, pass its string ID instead: `db.Published<Article>("main", "en")`. Both overloads throw `ArgumentException` if the host does not serve the site, the site lacks that locale, or the type is excluded from the site by `[AllowedIn]`.

Each row returns a keyless, untracked `PublishedDocument<T>`:

| Property | What it is |
|---|---|
| `Id` | The entry ID as a `Ref<T>`, for joining with your own `Ref<T>` columns. |
| `SiteId` | The site ID, or `null` for a shared type (one document per locale serves every site). |
| `Locale` | The document's locale: the requested locale, or the first live locale in its fallback chain. |
| `Visibility` | Who can see the entry: `public`, `signedIn`, a group, or combined requirements (`"a\|b"` for any name in one requirement, `"a&b"` for all requirements, combining the entry's own visibility, its type's minimum, and (for tree pages) ancestors' visibilities). Use `visibility_admits` instead of comparing this string directly. |
| `PublishedAt` | When it was published (`sys.publishedAt`). |
| `Document` | The raw stored JSON (`sys` and `fields`). Prefer `Field` or `Entry`. |
| `Entry` | The entry materialized as its C# type in memory. |

## Join with your own tables

Join on `Id` against your `Ref<T>` column so the database runs the entire query as one SQL statement:

```csharp
var rows = await (
    from r in db.Reviews
    where r.Rating >= 4
    join d in db.Published<Article>(MainSite.Definition, "en") on r.Article equals d.Id
    orderby d.Field(a => a.PublishedOn) descending
    select new { r.Rating, Heading = d.Field(a => a.Heading), On = d.Field(a => a.PublishedOn) }).ToListAsync();
```

Reference fields evaluate to the target entry's `Ref<T>`, so you can join across two published content types the same way. With .NET 10's `LeftJoin`, articles without an author are preserved:

```csharp
var rows = await db.Reviews
    .Join(db.Published<Article>(MainSite.Definition, "en"), r => r.Article, d => d.Id, (r, d) => new { r, d })
    .LeftJoin(db.Published<Author>(MainSite.Definition, "en"), x => x.d.Field(a => a.Author), au => au.Id,
        (x, au) => new { x.r.Rating, Heading = x.d.Field(a => a.Heading), Author = au!.Field(a => a.Name) })
    .ToListAsync();
```

:::callout{tone=note title="Shared types have no site"}
Because `Author` is a shared type, its documents have no site, and `Published<Author>` returns them for any served site in a locale that site has (site and locale are still validated, as above).
:::

For a complete example with a table, endpoints, and a sorted list, see [Add likes and other counters](aronia:$likes-and-counters).

## Filter and sort on fields

`d.Field(x => x.Property)` reads a single field inside a LINQ query. It translates to the read model's SQL expression, `NULLIF(doc -> 'fields' -> 'key', 'null'::jsonb)`, matching the Query API's `where` expression. Filtering on a `[Filterable]` field uses its value index. Sorting on any field other than a `[Sortable]` text field compares stored values and uses the database's collation; a field with neither `[Filterable]` nor `[Sortable]` has no index for it.

A boolean field works wherever a condition is expected: `d.Field(x => x.Featured)`, `!d.Field(x => x.Featured)`, `f && …`, `f || …`, `f ? … : …`, `Count(f)`, `Any(f)`, `All(f)`, `g.Count(f)`, `p.Value`, `p ?? true`, `p ?? false`, and as either side of a comparison with a computed condition (`f == (d.Field(x => x.ReadingMinutes) == 1)`). In a filter position (WHERE, JOIN ON, HAVING, an aggregate FILTER or a searched CASE test, and what AND/OR reach from there) a bare stored field is compared with JSON true or false as a plain equality: PostgreSQL writes `NULLIF(…) = 'true'::jsonb` (never a cast, so the field's index still matches), SQLite writes its stored `1`/`0`. Everywhere else SQL needs a boolean on PostgreSQL (under `!`, beside a computed boolean, in a mixed CASE, COALESCE, IN or set operation, or a setter into your own column), the field goes through the built-in `jsonb_eq(value, 'true'::jsonb)`, which EF Core treats as nullable, so EF Core's null handling applies. SQLite changes nothing else about booleans, since its stored form is already its boolean. A null or missing value matches neither `== true` nor `== false`, `!f` as a filter matches the same rows as `f == false` (null and missing left out), `All(f)` is true over null or missing rows (they match neither `f` nor `!f`), and `p ?? true` and `p ?? false` mean what C# says. A plain projection `Select(f)`, a sort or a grouping reads the stored value; a negated projection `Select(!p)` is null for a null or missing value (materializing a non-nullable `bool` from one throws, as selecting any missing scalar does). `p.GetValueOrDefault()` is not translated by EF Core: use `p ?? false`.

A direct `OrderBy`, `OrderByDescending`, `ThenBy`, or `ThenByDescending` with key selector `d.Field(x => x.SomeText)` on a `[Sortable]` text field sorts by that field's stored language key (`nullif(sort_keys ->> 'field', '!!') COLLATE "C"`) and uses its key index (`aronia_s_{type}_{field}`), matching the Query API's `sort` (see [Sorting text](aronia:$field-types#sorting-text)). Missing, null, and empty text sort last ascending and first descending. This works after joins, over several `Published<T>` in one query, through the fallback chain's `DISTINCT ON`, with `Skip`/`Take`, inside a subquery, and in a compiled query.

A schema plan applied while the app runs changes the applied keys and sort keys: a compiled query (`EF.CompileAsyncQuery`) and an `IQueryable` built before the plan keep their old SQL, so build the query again, or restart the app for a compiled query. The same holds when another host applies a newer model and this host follows it.

All other expressions sort by the stored value and database collation, including comparisons, `==`, `Where`, `Contains`, `GroupBy`, sorting after a projection, other field kinds, and non-`[Sortable]` text fields. `Max` on a text field is not supported (`max(jsonb)` does not exist). The bridge does not expose `sys.title` ordering; `Field` on a `[Title]` text field sorts by its stored value unless it is also `[Sortable]`.

What `Field` reads:

| Field kind | In a query |
|---|---|
| Text, slug, number, boolean, date, time, instant | Compare, sort, test for `null`, or check `Contains` on a collection of values. A `[Sortable]` text field sorts by its language key in a direct `OrderBy`; other sorts use the value. |
| Decimal | Equality only. Decimals are stored as JSON strings, so `<`, `<=`, `>`, `>=`, sorting, `Min`, `Max`, `Sum`, `Average`, arithmetic, and functions are rejected. Select the value and compute in memory. |
| Reference (`Ref<T>`) | Evaluates to the target's `Ref<T>` for joins and `null` checks. Not indexed. |
| Enums, links, reference lists, assets, components, objects, lists, geo, JSON, blobs, and rich text | Rejected when the query compiles; select `Entry` instead. |

Other limits:

- **Indexed text length.** See [Sorting text](aronia:$field-types#sorting-text) for the bound on value indexes versus sortable-only text.
- **Stored JSON comparisons.** String methods such as `StartsWith`, `string.Contains`, `EF.Functions.Like`, and `.Length` are not supported. Equality checks and `Contains` over a collection of values are supported.
- **Inline property expressions.** Pass a direct property access on `T` in the lambda (optionally cast to nullable), such as `d.Field(a => a.Heading)`.
- **Null semantics.** A JSON `null` value and a field missing from an older document both read as `null`.
- **Query-only.** Calling `Field` in memory (outside an EF Core expression tree) throws an exception.
- **Field renames.** `Field` automatically resolves the field's current key, so documents published before a rename are still matched, and a `[Sortable]` text field sorts by the key stored under its current name. See [Field renames](#field-renames) below for rolling deploys.

Unsupported `Field` usage throws when EF Core compiles the query (on first execution or on `ToQueryString()`), so integration tests running the query catch errors immediately. Most such errors are `NotSupportedException` naming the field; a property that isn't a content field throws `InvalidOperationException` instead, and decimal refusals name the translated SQL expression.

### Field renames

On a host running an older model than the one the database has applied, `Field` follows the applied model: the field is found by key history under its applied key and with the applied model's kind and sort rule. A field the applied model removed, or one that can't be told apart, is refused when the query compiles with an error naming the field and saying the host runs an older model, never returned as empty once the host has followed the plan.

Between another host applying a plan and this host noticing it (the schema follower checks every ten seconds), the host still reads with its previous view: a field the plan just renamed reads as null, and filters on it match nothing, for that window.

## Read the whole entry

`d.Entry` materializes the entry as its C# type. Stored JSON fields are upgraded to match your current code shape (applying renamed fields and new defaults) and read by the model's generated reader, matching the Query API. During a rolling deployment with a pending schema plan, the bridge reads the currently applied model while `Entry` uses your code's shape:

```csharp
var id = new Ref<Article>(articleId);
var document = await db.Published<Article>(MainSite.Definition, "en").SingleOrDefaultAsync(d => d.Id == id);
var article = document?.Entry;
```

:::callout{tone=tip title="Project fields for list views"}
Selecting `Entry` materializes it in memory and loads the full JSON document. For list views that only need a few fields, project them with `Field` instead.
:::

`d.Entry` and `d.Field` can differ once a stored key has gone to another field: `Field` resolves the field by key history and reads that field's value, while `Entry` reads what is stored under the key now (through your code manifest's upgrade), so on a host running an older model it can show another field's value.

Each `PublishedDocument<T>` holds no reference to its `DbContext`, so you can read `Entry` after the context is disposed.

## Visibility: what the bridge reads

- **Published content only.** Drafts, changesets, and previews are never returned, regardless of the `Reader` passed.
- **Site scoping.** Site-scoped types return that site's documents; shared types return shared documents.
- **Locale fallback.** Each entry resolves in the first locale along the requested locale's fallback chain where it is live. For example, if `nb` falls back to `en`, an article published only in English is returned in English, and `d.Locale` reports `"en"`.
- **Visibility filtering.** The optional third parameter accepts a `Reader` from `Aronia.Query`. By default, `Reader.Anonymous` admits only `public` entries. `Reader.WithGroups(groups)` admits `public`, `signedIn`, and the listed groups (matching a read token with those groups). `Reader.Preview` admits all visibilities while still reading only published documents.

```csharp
var forMembers = db.Published<Article>(MainSite.Definition, "en", Reader.WithGroups(["members"]));
```

:::callout{tone=warning title="Reader filters entries, not fields"}
Each returned document contains all stored fields, including fields marked `[Visibility]` (which the Query API omits for unauthorized readers) and authoring-only fields. The bridge does not check a field's visibility or required permission when filtering or sorting either; check the visitor's permissions in your own code before displaying restricted fields.
:::

The stored sort keys stay internal to the bridge.

## What the bridge leaves out

The bridge only reads published documents. Use the Query API (or `SiteReader` in Razor sites) when you need:

- Drafts, changesets, and previews.
- Routes and URLs.
- Reference expansion (includes) and per-field locale fallback.
- Cache tags. Pages rendered directly from bridge queries have no cache tags to purge on publish, so front-end pages should read through the Query API.

## On SQLite storage

Install `Aronia.EntityFrameworkCore.Sqlite` and point your `DbContext` at its own SQLite file:

```csharp
builder.Services.AddDbContext<ShopDb>((sp, o) =>
    o.UseSqlite("Data Source=data/shop.db", x => x.UseAronia(sp)));
```

The bridge attaches Aronia's database file read-only to each connection opened by your context, so a single SQL query can join your tables with published content. Keeping your tables in a separate file means your app's writes and CMS writes do not block each other. The bridge rejects configurations that point directly at Aronia's database file.

You can run `dotnet ef migrations add` and `dotnet ef database update` before starting the host for the first time. Until the host starts and creates Aronia's database file, calling `Published<T>` throws an error indicating that no published content exists yet.

:::callout{tone=warning title="Back up your own file"}
The `storage.backup` job backs up Aronia's database only. Configure a separate backup for your own database file.
:::

### Comparing your columns with content

SQLite stores dates, decimals, and IDs as text, and EF Core formats some of these types differently from Aronia. To prevent silent query mismatches, the bridge rejects SQL comparisons between incompatible types:

| Your column type | SQL comparison with content |
|---|---|
| `Ref<T>`, `string`, `bool`, numeric types, `DateOnly` | Supported; any custom value converter on a `string` column, or one on a `bool` or `DateOnly` column that changes its form, is rejected with `NotSupportedException` |
| `DateTimeOffset`, `DateTime`, `decimal`, `TimeOnly`, `Guid` | Rejected with `NotSupportedException`, unless a converter on `DateTimeOffset`, `decimal`, `TimeOnly` or `Guid` writes Aronia's own form |

This restriction also applies to joins, `??`, `Union`, and setting a column in `ExecuteUpdate`. A computed string or date from an unconverted column (such as `Trim`, `Substring`, concatenation or `AddDays`) is that type's ordinary form and is allowed; only a converted column, or a list whose stored form differs, causes a refusal. A collection parameter or an inline list (`new[] { … }`) has one form for all its values, so a list compared with both content and one of your own columns in the same query (`ats.Any(v => v == r.At && v == d.PublishedAt)`) is rejected too. Compare each side with `ats.Contains(…)` on its own. Arithmetic on your own decimal column with a content field of another kind (`l.Price * d.Field(p => p.ReadingMinutes)`) is allowed and stays in EF Core's decimal form; a decimal setter is allowed only when the target column uses EF Core's own decimal mapping, and arithmetic on a stored decimal field is still rejected.

Read the content value first, then pass it as a local variable:

```csharp
var published = await db.Published<Article>(MainSite.Definition, "en")
    .Where(d => d.Id == id).Select(d => d.PublishedAt).SingleAsync();
var synced = await db.Syncs.AnyAsync(s => s.At == published);
```

### Other differences

- **Single process.** SQLite storage supports only one host process, and your `DbContext` runs inside it.
- **Separate commits.** A transaction on your `DbContext` never spans changes to Aronia content.
- **Sort order.** Content fields sort null and empty values last in ascending order, matching PostgreSQL. Your own columns keep SQLite's default order (nulls first). Text fields without `[Sortable]` sort byte-by-byte.
- **Long reads.** Holding an open read transaction over content prevents SQLite from checkpointing Aronia's WAL file, so the log grows until the transaction ends.
- **Open connections.** If you pass a `SqliteConnection` instance to `UseSqlite`, pass it closed.

## Migrations and compiled models

The bridge registers a keyless `PublishedDocument<T>` entity type in your model for each entry type, mapped to no table or view. `dotnet ef migrations add` ignores them and creates no Aronia tables or migrations. The model snapshot records them as unmapped types, so adding a content type updates the snapshot without generating a migration operation or pending model changes.

If you use a compiled EF Core model (`dotnet ef dbcontext optimize`), re-run it whenever you add or remove a content entry type.

## Test it

In an integration [test](aronia:$testing), configure your `DbContext` using the test host's connection string and service provider:

```csharp
await using var host = await AroniaTestHost.StartAsync<ShopModel>(cms => cms.AddSite<MainSite>());
await using var db = new ShopDb(new DbContextOptionsBuilder<ShopDb>()
    .UseNpgsql(host.ConnectionString, x => x.UseAronia(host.Services)).Options);
await db.Database.ExecuteSqlRawAsync(db.Database.GenerateCreateScript(), TestContext.Current.CancellationToken);   // your own tables
```

On SQLite, pass the context a temporary database file of its own instead of `host.ConnectionString`.

Seed and publish content through the test host, then run your queries and assertions. Call `ToQueryString()` to inspect the generated SQL.
