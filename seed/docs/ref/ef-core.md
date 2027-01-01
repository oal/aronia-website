This page is the reference for the EF Core bridge: how `d.Field(...)` translates to SQL, which field kinds can be filtered and sorted, how field renames behave, and the differences on SQLite. For setup steps, joins, visibility, and tests, see [Query published content from EF Core](aronia:$ef-core).

## Filter and sort on fields

`d.Field(x => x.Property)` reads a single field inside a LINQ query. On PostgreSQL, it translates to the read model's SQL expression, `NULLIF(doc -> 'fields' -> 'key', 'null'::jsonb)`, matching the Query API's `where` expression. On SQLite, it reads a scalar with `doc -> 'fields' ->> 'key'`. Filtering on a `[Filterable]` field uses its value index for a single-locale query. Sorting on any field other than a `[Sortable]` text field compares stored values and uses the database's collation; a field with neither `[Filterable]` nor `[Sortable]` has no index for it.

A boolean field works wherever a condition is expected:

- **What works.** `f`, `!f`, `&&`, `||`, `? :`, `Count`, `Any`, `All`, `p.Value`, `p ?? false`, and comparing with another condition.
- **Null or missing.** It matches neither `== true` nor `== false`, so `Where(!f)` leaves it out. `All(f)` is true over rows that match neither.
- **Projections.** `Select(f)` reads the stored value, and `Select(!p)` is null for a null or missing value. Reading that into a non-nullable `bool` throws.
- **Not translated.** Write `p ?? false` instead of `p.GetValueOrDefault()`.
- **Refused.** A join key that compares the field with your own `bool` column, and on PostgreSQL a list compared with both, throw `InvalidOperationException`. Compare the field with `== true`, or read the value first. On PostgreSQL a field also can't be compared with, mixed with, or set into your own `bool` column that has a converter.

A direct `OrderBy`, `OrderByDescending`, `ThenBy`, or `ThenByDescending` with key selector `d.Field(x => x.SomeText)` on a `[Sortable]` text field sorts by that field's stored language key (on PostgreSQL, `nullif(sort_keys ->> 'field', '!!') COLLATE "C"`; on SQLite, `sort_keys ->> '$."key"'` with `COLLATE BINARY`) and uses its key index (`aronia_s_{type}_{field}`), matching the Query API's `sort` (see [Sorting text](aronia:$field-types#sorting-text)). Missing, null, and empty text sort last ascending and first descending.

This works after joins, over several `Published<T>` in one query, through the fallback chain's `DISTINCT ON`, with `Skip`/`Take`, inside a subquery, and in a compiled query. Through a multi-locale fallback chain on PostgreSQL, a filter or sort is applied after `DISTINCT ON` and does not use the field index; SQLite's chain is the exception.

For a type that can hold shared entries, no index gives one order across the site's and the shared documents, so a sort with `Take` reads all of them for the site and sorts. These listings can be slower than they were when they returned only the shared entries.

On SQLite, a join by entry ID seeks each entry through an index, in one locale and through a fallback chain. A filter on a `[Filterable]` field uses its index in both too. In one locale, a sorted listing, a count or a filter that no field index narrows also skips through the other sites' index entries of the type. Through a fallback chain a listing reads the type's documents in the chain's locales, the site's and the shared ones, and nothing of other types or sites. Without `OrderBy`, the order of its rows isn't defined.

A join from very many rows of your own, such as 100,000, looks each one up through the chain, whether or not it filters on a field, unless it asks for one value of an indexed field. That is slower than reading a type with few entries once.

A schema plan applied while the app runs changes the applied keys and sort keys: a compiled query (`EF.CompileAsyncQuery`) and an `IQueryable` built before the plan keep their old SQL, so build the query again, or restart the app for a compiled query. The same holds when another host applies a newer model and this host follows it.

All other expressions sort by the stored value and database collation, including comparisons, `==`, `Where`, `Contains`, `GroupBy`, sorting after a projection, other field kinds, and non-`[Sortable]` text fields. `Max` on a text field is not supported on PostgreSQL (`max(jsonb)` does not exist). The bridge does not expose `sys.title` ordering; `Field` on a `[Title]` text field sorts by its stored value unless it is also `[Sortable]`.

What `Field` reads:

| Field kind | In a query |
|---|---|
| Text, slug, number, boolean, date, time, instant | Compare, sort, test for `null`, or check `Contains` on a collection of values. A `[Sortable]` text field sorts by its language key in a direct `OrderBy`; other sorts use the value. |
| Decimal | Equality only. Decimals are stored as JSON strings, so `<`, `<=`, `>`, `>=`, sorting, `Min`, `Max`, `Sum`, `Average`, arithmetic, and functions are rejected, except `Count`, `Distinct`, `GroupBy`, null checks, and `??` (via `COALESCE`), which stay. Select the value and compute in memory. |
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

## Comparing your columns with content

SQLite stores dates, decimals, and IDs as text, and EF Core formats some of these types differently from Aronia. To prevent silent query mismatches, the bridge rejects SQL comparisons between incompatible types:

| Your column type | SQL comparison with content |
|---|---|
| `Ref<T>`, `string`, `bool`, numeric types, `DateOnly` | Supported. Your own columns compare when the same converter, or none, writes both. Against content, any converter on a `string` column is rejected, and one on `bool` or `DateOnly` if it changes the form |
| `DateTimeOffset`, `DateTime`, `decimal`, `TimeOnly`, `Guid` | Rejected with `NotSupportedException` against content unless a converter on `DateTimeOffset`, `decimal`, `TimeOnly` or `Guid` writes Aronia's own form |

The same applies to joins, `??`, `Union` and `ExecuteUpdate`:

- **Your own values.** Two values of your own compare when the same converter, or none, writes both, and a `??` or `? :` of values written the same way keeps that form. A converted column is rejected against content in another form, a computed value, or a differently written column. A converter that takes arguments and is made twice counts as two, even with equal arguments, so make it once and share the instance. Instants, times, and IDs go by what is written instead, so the usual converters that only set a `DateTime`'s kind compare with each other and with a plain column. A `bool` that a converter writes as other than `1` or `0` can't be negated, or be a condition as a `??` or `? :`.
- **Values computed from a converted column.** In a query that reads content, `r.Email.ToLower() == mail`, `Substring`, `string.IsNullOrWhiteSpace(r.Note)`, `r.Note ?? r.Slug` (even when only selected) or a `Sum` compared with a number are rejected when the column is a converted `string`, `bool`, `DateOnly` or `decimal`. Compare the column itself, run that part as a separate query that reads no content and pass the result in, or compute in memory. The exception is a `decimal` with `HasConversion<double>()` on a `REAL` column: `+`, `-`, `*`, `/`, `Sum` and `Average` work, computed as doubles, and so does a cast such as `(double)r.Price` or `(int)r.Price`. `%`, rounding functions and converters to `float`, `int` or `long` don't.
- **Lists.** A collection variable or `new[] { … }` has one form for all its values. Comparing one list with both content and your own column is rejected when the two write the type differently. Beside content, a list takes only a column or a value with a known form, not a computed one. `new[] { r.At, d.PublishedAt }.Contains(v)` is rejected too, because `v` takes only one form. Compare each side on its own.
- **Decimals.** Your own decimal column multiplied by a content number works. Arithmetic on a stored decimal field is rejected.

Read the content value first, then pass it as a local variable:

```csharp
var published = await db.Published<Article>(MainSite.Definition, "en")
    .Where(d => d.Id == id).Select(d => d.PublishedAt).SingleAsync();
var synced = await db.Syncs.AnyAsync(s => s.At == published);
```

## Other differences on SQLite

- **Single process.** SQLite storage supports only one host process, and your `DbContext` runs inside it.
- **Separate commits.** A transaction on your `DbContext` never spans changes to Aronia content.
- **Sort order.** Content fields sort null and empty values last in ascending order, matching PostgreSQL. Your own columns keep SQLite's default order (nulls first). Text fields without `[Sortable]` sort byte-by-byte.
- **Long reads.** Holding an open read transaction over content prevents SQLite from checkpointing Aronia's WAL file, so the log grows until the transaction ends.
- **Open connections.** If you pass a `SqliteConnection` instance to `UseSqlite`, pass it closed.
- **Unqualified names.** Unqualified names resolve to your app's file first, then to the attached `aronia` schema, so raw SQL naming a table your app's file lacks can read (never write) an Aronia table.
