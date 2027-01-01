Aronia includes built-in full-text search on both PostgreSQL and [SQLite storage](aronia:$sqlite), with no external search cluster. On PostgreSQL, you can also enable semantic and hybrid vector search using `pgvector` and `Microsoft.Extensions.AI`.

## Marking fields as searchable

Every entry's `[Title]` field is indexed automatically at weight `A` (highest). Add `[Searchable]` to any text, slug, rich-text, or reference field you want included in search results, with an optional `SearchWeight` (`A`, `B`, `C`, or `D`; default `B`):

```csharp
[Page("article"), Localized]
public sealed partial record Article : IPage<Article>
{
    [Title, MaxLength(120)]
    public required string Heading { get; init; }

    [MaxLength(300), Searchable(SearchWeight.B)]
    public string? Summary { get; init; }

    [Searchable(SearchWeight.C)]
    public RichText Body { get; init; } = RichText.Empty;
}
```

You can also place `[Searchable]` on fields inside embedded components and plain objects at any depth, including components embedded in rich text. Their text is indexed into the parent entry with each field's own weight, up to 100,000 characters of nested text per entry, cut in document order.

Rich text stops at an embedded component: its text is searched only through the component's own `[Searchable]` fields.

Upgrading to a version with this rule rebuilds the search index, and rich text inside an embedded component now needs `[Searchable]` on the component's field. On PostgreSQL, a word split by a mark (`Half**word**`) is now indexed as `Halfword` rather than `Half` and `word`, even in models without components (matching SQLite). Stop old hosts before starting new ones in a rolling deploy, because old hosts disagree on the index fingerprint.

Shared components are separate entries and are never followed, so their text stays out of the page's index. A field with a visibility, a nested field inside a component or plain object that asks for a permission, and everything nested below such a field are excluded from the index. An entry's own searchable field that asks for an edit permission is still indexed.

### Searchable references

Marking a `Ref<T>` or `Refs<T>` field with `[Searchable]` indexes the target's **published title** one level deep in the reader's locale (following its fallback chain). Asset references are rejected at build time, shared components are not followed, and self-references are skipped. A title is indexed only when the referrer's effective visibility is at least as restrictive as the target's. Each entry stores up to 1,000 referenced titles and 10,000 characters in document order. Referenced titles are excluded from snippets; a match found only via a referenced title shows the start of the entry's own text.

Renaming, first publishing, unpublishing, deleting, restoring, changing visibility on, or moving an ancestor of a target updates the search index for its referrers. A newly restricted target can still match until the next indexer pass, though the target itself is hidden immediately.

Full-text search indexes personal data too, so an entry can be found by a searchable personal field. Vector search never sends personal data to an embedding provider, and it drops a title that is a personal-data field's text. Semantic ranking therefore does not use personal data, and neither does the vector side of hybrid ranking; hybrid's full-text half is ranked from the personal-inclusive full-text index. Only an `entries.search` snippet read as an actor that withholds personal data is cut from the other searchable fields.

When content is published, a background search indexer in the worker role extracts plain text from rich-text nodes and updates the database search index using each locale's language rules.

## Full-text search and snippets

Query published content through the [Query API](aronia:$query-api) (`GET /api/query/v1/search`) or [GraphQL](aronia:$graphql) (`search(...)`):

```http
GET /api/query/v1/search?site=main&locale=en&q="field-level"+merge+-draft&type=article&snippet=true
```

The `q` parameter (1–256 characters) accepts web-search syntax: keywords, quoted `"phrases"`, `or`, and `-excluded` terms.

Results are ranked best match first (using `ts_rank_cd` on PostgreSQL) and honor visitor visibility rules. Search reads a single locale with no cross-locale fallback, and supports `select` projection and cursor pagination. On [SQLite storage](aronia:$sqlite), search takes the same queries and ranks by the same rules; word forms work in 28 languages, while stop words apply only in English.

Search accepts a listing's [`where` filter](aronia:$query-api) to narrow results to a section, a category, a date range, or any other filterable field:

```http
GET /api/query/v1/search?site=main&locale=en&q=merge&type=article&where[ancestor]=<section-id>&where[publishedOn][gte]=2026-01-01
```

The filter runs before candidates are chosen (the newest 1,000 full-text matches or the nearest vector documents), so excluded documents do not crowd out matches. A vector search ranks at most `Candidates` documents, each by its nearest matching chunk; if its approximate index scan returns too few chunks, or groups them into fewer documents while more matching chunks exist, Aronia ranks every matching document by its nearest matching chunk instead, within `Aronia:Query:ExactSearchTimeout` (default 1 second) or the search's remaining statement timeout. If that runs out, the approximate scan's answer is returned with a `searchApproximate` warning.

Content fields must be `[Filterable]` in every searched type. Filtering on a hidden field returns `fieldHidden`, and filtering on a field with a visibility marks the response `private`. The filter is also bound to the pagination cursor.

Search pages with cursors by default: follow `next`. For numbered pages, pass `offset` with `count=exact` (see [Paging](aronia:$query-api#paging)). The answer then has `total` and `totalKind`:

- `exact`: every match is counted.
- `moreThan`: there are more than 1,000 matches (full text ranks at most the newest 1,000), so `total` is 1,000: show "more than 1 000 results".
- `ranked`: semantic and hybrid search return how many documents were ranked, not how many match.

For example, page 2 with 20 results per page:

```http
GET /api/query/v1/search?site=main&locale=en&q=hiking&limit=20&offset=20&count=exact
```

An offset past the ranked hits returns an empty list and, when asked, the real total. If a search falls back to full text (`searchFallback`) or exact ranking times out (`searchApproximate`), an offset page can repeat or miss hits from the page before; following `next` avoids that.

To find part of a text rather than ranked whole-word matches, use the `containsText` filter in `where` (see the [Query API](aronia:$query-api)). It ignores case and Unicode composition, combines with other filters and sorts, and reads every entry of the type, so it suits small and medium catalogs.

Two optional query parameters control matching and excerpts:

- `prefix=true` (`prefix: true` in GraphQL) enables search-as-you-type prefix matching on the last term.
- `snippet=true` (or selecting `hits { node snippet { text section matches { start end } } }` in GraphQL) returns plain-text excerpts with the matching `section` and UTF-16 `start`/`end` offsets instead of raw HTML, so your front end controls escaping. A match in a component's rich-text field names the nearest heading above it; a component embedded in rich text inherits the heading above it when its own field has none.

A results list that displays only titles, URLs, and snippets does not need full document fields. Pass `select=sys` to omit fields, or use `.Select(...)` on a [typed search in a Razor site](aronia:$razor-sites).

To search drafts and unpublished entries in the active changeset or shared draft, editors and agents can run `dotnet aronia search <words>` (Authoring API `entries.search`), which filters results by the caller's permissions. Words that are all stop words in a language, such as `about` in English, are looked for in titles in that language, so a page titled "About" is found. This does not apply to the public `GET /search`.

## Semantic and hybrid vector search

Add the `Aronia.Search.Vector` package to enable semantic (`mode=semantic`) and hybrid (`mode=hybrid`) search on PostgreSQL with the `pgvector` extension. Hybrid mode combines full-text and vector results using reciprocal-rank fusion. Referenced titles are never sent to the embedding provider, so renaming a referenced entry does not re-embed its referrers; hybrid search still finds them through its full-text half.

```csharp
builder.AddAronia(cms => cms
    .UsePostgres(connectionString)
    .AddContentModel<SiteModel>()
    .AddSite<MainSite>()
    .AddVectorSearch());
```

Configure an OpenAI-compatible endpoint (OpenAI, Azure OpenAI, vLLM, LM Studio) or Ollama under `Aronia:Search:Vector`:

```json
{
  "Aronia": {
    "Search": {
      "Vector": {
        "Provider": "openai",
        "Model": "text-embedding-3-small",
        "Dimensions": 1536
      }
    }
  }
}
```

Alternatively, register your own `IEmbeddingGenerator<string, Embedding<float>>` (`Microsoft.Extensions.AI`) in DI and Aronia will use it directly.

### How vector indexing and fallback work

Long rich-text documents are split into overlapping chunks (`ChunkCharacters`: `1500`, `ChunkOverlap`: `200`, up to `MaxChunksPerDocument`: `64`) and indexed in an HNSW index (up to 2,000 dimensions).

:::callout{tone=note title="Changing the model or dimensions rebuilds the index"}
Changing `Model` or `Dimensions` triggers an automatic index rebuild on startup.
:::

Each chunk stores its entry's visibility, so semantic nearest-neighbor scans only consider documents the caller is allowed to see.

Query embeddings are cached in memory (`QueryCacheSize`: `1024`). Each replica also limits calls with `MaxQueryEmbeddingsPerMinute` (`120`) and `MaxConcurrentQueryEmbeddings` (`4`). When that budget runs out, `semantic` and `hybrid` queries fall back to full-text search instead of failing. The REST Query API response includes `Aronia-Search-Fallback: fts` and `Cache-Control: no-store`; GraphQL instead adds a `searchFallback` warning to `extensions.warnings`. If the embedding provider fails or returns the wrong vector size, the REST Query API returns `503` (`unavailable` / `embeddingsUnavailable`); GraphQL returns the same problem in `errors` with HTTP 200. See [Add semantic search](aronia:$semantic-search).

A non-production host whose database was restored from another environment behaves the same way until it is adopted with `dotnet aronia env adopt`: the vector indexer makes no provider calls, and uncached query embeddings are skipped. A production host keeps calling providers on a restored database. Full-text indexing runs either way.

In a preview session, `hybrid` ranks drafted entries by full text while published entries keep their vector scores. In `semantic` mode, drafted entries are not returned: only published documents have embeddings.

To track what visitors search for and which queries return no results, [turn on statistics](aronia:$add-statistics).
