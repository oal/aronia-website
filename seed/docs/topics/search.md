Aronia has full-text search built in, with no external search cluster, on both PostgreSQL and [SQLite storage](aronia:$sqlite). On PostgreSQL you can add semantic and hybrid vector search, powered by `pgvector` and `Microsoft.Extensions.AI`.

## Marking fields as searchable

Every entry's `[Title]` field is indexed automatically at weight `A` (highest). Add `[Searchable]` to any text, slug, or rich-text field you want included in search results, with an optional `SearchWeight` (`A`, `B`, `C`, or `D`; default `B`):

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

When content is published, a background search indexer in the worker role extracts plain text from rich-text nodes and updates the search index in the database, following the language rules of each locale.

## Full-text search and snippets

Query published content through the [Query API](aronia:$query-api) (`GET /api/query/v1/search`) or [GraphQL](aronia:$graphql) (`search(...)`):

```http
GET /api/query/v1/search?site=main&locale=en&q="field-level"+merge+-draft&type=article&snippet=true
```

- `q` supports web-search syntax: keywords, quoted `"phrases"`, `or`, and `-excluded` terms (1–256 characters).
- Results come best match first (PostgreSQL ranks them with `ts_rank_cd`), honor visitor visibility rules, and support `select` projection and cursor pagination. Search reads a single locale with no cross-locale fallback.
- Passing `prefix=true` (or `prefix: true` in GraphQL) enables search-as-you-type prefix matching on the last term.
- Passing `snippet=true` (or selecting `hits { node snippet { text section matches { start end } } }` in GraphQL) returns plain-text excerpts with the matching `section` and UTF-16 `start`/`end` offsets rather than raw HTML, keeping rendering safe against XSS.
- For editors and agents searching unpublished work, `dotnet aronia search <words>` (Authoring API `entries.search`) searches across drafts and unpublished entries in the active changeset or shared draft, filtered by the caller's permissions.
- On [SQLite storage](aronia:$sqlite), search takes the same queries and ranks by the same rules. Word forms work in 28 languages, stop words only in English.

## Semantic and hybrid vector search

Add the `Aronia.Search.Vector` package to enable meaning-based (`mode=semantic`) and combined (`mode=hybrid`, reciprocal-rank fusion of full-text and vector results) search on PostgreSQL with the `pgvector` extension:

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

- **Chunking:** Long rich-text documents are split into overlapping chunks (`ChunkCharacters: 1500`, `ChunkOverlap: 200`, up to `MaxChunksPerDocument: 64`) and indexed in an HNSW index (up to 2,000 dimensions). Changing `Model` or `Dimensions` triggers an automatic index rebuild on startup.
- **Visibility-safe ranking:** Each chunk stores its entry's visibility so semantic nearest-neighbor scans only consider documents the caller is allowed to see.
- **Graceful fallback:** Query embeddings are cached in memory (`QueryCacheSize: 1024`) and bounded by per-replica rate and concurrency budgets (`MaxQueryEmbeddingsPerMinute: 120`, `MaxConcurrentQueryEmbeddings: 4`). If the embedding budget is exhausted, `semantic` and `hybrid` queries automatically fall back to full-text search (`Aronia-Search-Fallback: fts`, `Cache-Control: no-store`) instead of returning an error. A provider that fails or returns the wrong dimensions is an error, though: `503` `unavailable`/`embeddingsUnavailable`. See [Add semantic search](aronia:$semantic-search).
- **Preview stacks:** Inside a preview session, drafted entries rank by full text while published entries keep their vector scores.
