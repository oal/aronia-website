Aronia's built-in [search](aronia:$search) matches words. `Aronia.Search.Vector` adds search by meaning: a search for "automobile" finds the article about picking a family car. It keeps embeddings of your published content in PostgreSQL with the `pgvector` extension, and adds two modes to the Query API's search: `semantic`, which ranks by meaning alone, and `hybrid`, which combines meaning with full text.

The embeddings come from a model you choose: OpenAI's, a model served by Ollama on your own machine, any other OpenAI-compatible endpoint, or any embedding generator you register yourself. This guide shows how to set one up, query it, and test it. Every setting it mentions is listed in [Configuration](aronia:$configuration).

## What it needs

- **PostgreSQL with pgvector**, not [SQLite storage](aronia:$sqlite). The host creates the `vector` extension at startup (`CREATE EXTENSION IF NOT EXISTS vector`, in Aronia's schema). pgvector isn't a trusted extension, so the user the host connects as must be a superuser, or a superuser must create the extension in the database first; the host then finds it in whatever schema it is in. Locally, use the `pgvector/pgvector:pg18` image instead of `postgres:18`. Managed PostgreSQL services usually offer pgvector as an extension you enable.
- **An embedding model.** Every published document is embedded once and again when it changes, and every new search text is embedded once. With a hosted model that costs money per call; the budgets below bound it.
- **The worker role.** The indexer that keeps the embeddings runs in hosts with the `worker` role, as the full-text indexer does. A site-only host reads the index the CMS host created.

Hosts without the package need none of this: the extension and tables are created only when `AddVectorSearch()` is called.

## Install and register it

Add the package at the same version as your other Aronia packages. In a project made from the template, add it to `Directory.Packages.props`:

```xml
<PackageVersion Include="Aronia.Search.Vector" Version="$(AroniaVersion)" />
```

and reference it from the host project:

```xml
<PackageReference Include="Aronia.Search.Vector" />
```

Then call `AddVectorSearch()` in the host's `Program.cs`:

```csharp
using Aronia.Search.Vector;

builder.AddAronia(cms => cms
    .UsePostgres(connectionString)
    .AddContentModel<SiteModel>()
    .AddSite<MainSite>()
    .AddVectorSearch());
```

`AddVectorSearch` reads `Aronia:Search:Vector`. It also takes a callback that runs after the configuration is bound, for settings you'd rather keep in code:

```csharp
cms.AddVectorSearch(o => o.MaxChunksPerDocument = 16);
```

What gets embedded is the same text full-text search indexes: each entry's `[Title]` and its `[Searchable]` fields. Mark meaningful fields, such as a summary and body, with `[Searchable]`.

## Choose a model

`Model` and `Dimensions` are required, and the host doesn't start without them. `Dimensions` is the length of the model's embeddings (1 to 2000): an embedding of a different length causes an error. Models that can shorten their embeddings, such as OpenAI's `text-embedding-3` models, are asked for that many.

### OpenAI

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

Put the API key in the environment or a secret store rather than `appsettings.json`:

```sh
Aronia__Search__Vector__ApiKey=sk-...
```

The key is sent as a bearer token and never logged.

### Ollama

To embed on your own machine, run [Ollama](https://ollama.com), pull a model, and point the host at it:

```sh
ollama pull nomic-embed-text
```

```json
{
  "Aronia": {
    "Search": {
      "Vector": {
        "Provider": "ollama",
        "Model": "nomic-embed-text",
        "Dimensions": 768
      }
    }
  }
}
```

`Provider: ollama` calls Ollama's own `/api/embed` at `Endpoint`, which defaults to `http://localhost:11434`.

### Other OpenAI-compatible endpoints

`Provider: openai` works with any service that implements OpenAI's `POST /embeddings`: Azure OpenAI's v1 API, vLLM, LM Studio, and Ollama's own `/v1`. Set `Endpoint` to the base URL, the part before `/embeddings`:

```json
{
  "Aronia": {
    "Search": {
      "Vector": {
        "Provider": "openai",
        "Endpoint": "http://localhost:1234/v1",
        "Model": "text-embedding-nomic-embed-text-v1.5",
        "Dimensions": 768
      }
    }
  }
}
```

### Private networks

The host refuses to call a provider on a private network or loopback unless the endpoint explicitly specifies one: `localhost`, or a literal loopback or private IP address. An endpoint using a hostname that resolves to a private address, such as `http://ollama:11434` in a Compose network, needs `AllowPrivateNetworks: true`.

### Your own embedding generator

The embeddings come through `IEmbeddingGenerator<string, Embedding<float>>` from `Microsoft.Extensions.AI`. Register one in the host's services and Aronia uses it instead of `Provider`, `Endpoint`, and `ApiKey`. Any generator that implements the interface works, such as one from OpenAI's SDK through `Microsoft.Extensions.AI.OpenAI`:

```csharp
using Microsoft.Extensions.AI;
using OpenAI.Embeddings;

builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(
    new EmbeddingClient("text-embedding-3-small", builder.Configuration["OpenAI:ApiKey"]).AsIEmbeddingGenerator());
```

`Model` and `Dimensions` are still required: Aronia records the model the index was built for, and checks every embedding's length against `Dimensions`.

## How the index is built

When the host starts with vector search for the first time, it creates the index, and the worker's indexer embeds every published document. After that, the indexer embeds the entries included in each publish a few seconds later, and removes those that are no longer published. Until a document has been embedded, a semantic search doesn't find it, so vector search trails publishing as full text does.

Long text is cut into chunks (`ChunkCharacters`, `1500`), at paragraph breaks where it can, and a document ranks by its nearest chunk. Text past `MaxChunksPerDocument` chunks (`64`) isn't embedded; full text still finds it.

- **Changing `Model` or `Dimensions`** drops the index at the next startup and builds it again from the published documents.
- **Unchanged text costs nothing.** A chunk's embedding is stored with the hash of the model and its text, so republishing an entry, or rebuilding after a schema change, asks the provider only for text it hasn't embedded.
- **A failing provider** fails the indexer's pass; it tries again on the next one, and nothing is lost. The indexer then lags, and `/health/ready` reports it as degraded while the host stays ready.

## Query it

Pass `mode` to the Query API's search. `fts` is full text, and the default; `semantic` ranks by meaning; `hybrid` merges the full-text and semantic results by reciprocal rank, so an entry found both ways ranks above one found one way:

```http
GET /api/query/v1/search?site=main&locale=en&q=automobile&mode=semantic
GET /api/query/v1/search?site=main&locale=en&q=automobile&mode=hybrid&snippet=true
```

The other parameters work as for a full-text search (`type`, `select`, `limit`, `cursor`, `snippet`), and the same visibility rules hold: a reader finds only what it is allowed to read. A semantic search ranks at most `Candidates` documents (`200`), the nearest ones, so its pages end there.

In [GraphQL](aronia:$graphql), `search` takes `mode` as an enum:

```graphql
query {
  search(site: "main", q: "automobile", mode: SEMANTIC) {
    nodes { id }
  }
}
```

A search in a [batch](aronia:$query-api) takes `mode` too.

The JavaScript client's `search` and the Razor `SiteReader`'s `Search` ask for full text only. To search by meaning from a front end, call the REST endpoint or GraphQL.

In a preview, drafted entries rank by full text only, since their embeddings aren't computed per request: `hybrid` finds them, and `semantic` shows the published entries the preview doesn't replace.

### Errors

| Response | When |
|---|---|
| `400` `usage`, reason `notSupported` | The host has no vector search, or startup hasn't created the index yet. |
| `400` `usage`, reason `badInput` | `mode` isn't `fts`, `semantic`, or `hybrid`. |
| `503` `unavailable`, reason `embeddingsUnavailable` | The provider failed to embed the search text. Try again, or search with `mode=fts`. |

## Budgets and fallback

Every search text the host hasn't seen costs a provider call, and anyone can send a search. These settings limit what the host can request from the provider:

| Key | Default | What it bounds |
|---|---|---|
| `MaxRequestsPerMinute` | `300` | The indexer's requests per minute (`0` is no limit). It waits when it reaches it. |
| `BatchSize` | `64` | Texts per indexer request. |
| `MaxQueryEmbeddingsPerMinute` | `120` | Provider calls for search text per replica per minute (`0` is no limit). |
| `MaxConcurrentQueryEmbeddings` | `4` | Provider calls for search text at once per replica. |
| `QueryCacheSize` | `1024` | Search texts whose embeddings each replica keeps in memory, so a repeated search costs nothing. |
| `RequestTimeout` | `00:01:00` | How long a provider call can take. |

The rate limit policy `Search` (`Aronia:RateLimits:Search`, 300 per actor and 30 per network by default) also counts the search texts each caller sends to the provider.

The indexer's and the searches' budgets are separate, and both spend the same provider key: their sum is what one replica can request from it.

A search that finds no room in its budgets, or in its caller's `Search` limit, doesn't fail. It ranks by full text instead, and says so:

- the `Aronia-Search-Fallback: fts` response header (REST and batch),
- a warning with the code `searchFallback` in `meta.warnings` (REST, and each batch sub-query), or in `extensions.warnings` (GraphQL),
- `Cache-Control: no-store`, so no cache keeps the full-text response under the semantic URL.

The next page of a search that fell back continues in full text. A front end can show the results as they are, or tell the visitor that results are ranked by words for now.

## Restored databases

A database restored from another environment runs in [restored mode](aronia:$sync) until someone adopts it with `dotnet aronia env adopt`. In restored mode the host doesn't call the embedding provider: the indexer pauses, and semantic and hybrid searches fall back to full text, with the header and warning above. Once the copy is adopted, the indexer catches up.

## Test it

A [test](aronia:$testing) shouldn't call a real model. Register a deterministic generator instead, and start the test host on the pgvector server `Aronia.Testing` provides, with `server: await AroniaPostgres.GetVectorAsync()`. The first test that asks for it starts a second container from `docker.io/pgvector/pgvector:pg18` (`ARONIA_TEST_PGVECTOR_IMAGE` changes the image, and `ARONIA_TEST_PGVECTOR` points to your own server instead).

This generator puts words about the same thing on the same axis, which is enough to show a search finding a page by meaning:

```csharp
using Microsoft.Extensions.AI;

/// <summary>Words about cars on one axis, about baking on another, everything else on a third.</summary>
public sealed class TopicEmbeddings : IEmbeddingGenerator<string, Embedding<float>>
{
    private static readonly string[][] Topics =
    [
        ["car", "cars", "automobile", "vehicle", "driving"],
        ["cake", "baking", "bread", "oven"],
    ];

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(values.Select(text => new Embedding<float>(Embed(text)))));

    private static float[] Embed(string text)
    {
        var vector = new float[Topics.Length + 1];
        foreach (var word in text.ToLowerInvariant().Split(' ', '.', ','))
        {
            var topic = Array.FindIndex(Topics, t => t.Contains(word));
            vector[topic >= 0 ? topic : Topics.Length] += topic >= 0 ? 1f : 0.1f;
        }
        return vector;
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose()
    {
    }
}
```

The test registers it, publishes two pages, runs the indexers, and searches:

```csharp
using System.Text.Json.Nodes;
using Aronia.Search;
using Aronia.Search.Vector;
using Aronia.Testing;
using Example.Model;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

[Fact]
public async Task A_search_finds_a_page_by_meaning()
{
    await using var host = await AroniaTestHost.StartAsync<StarterModel>(cms =>
    {
        cms.AddSite<MainSite>().AddVectorSearch(o =>
        {
            o.Model = "topics";
            o.Dimensions = 3;
            o.MaxRequestsPerMinute = 0;
        });
        cms.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(new TopicEmbeddings());
    }, server: await AroniaPostgres.GetVectorAsync());

    var home = await host.CreateAsync(new Page { Heading = "Home" }, MainSite.Definition, slug: "home");
    await host.PublishAsync(home.Entry.Id);
    var cars = await host.CreateAsync(new Page { Heading = "Picking a family car" }, MainSite.Definition, slug: "cars", parent: home.Entry.Id);
    await host.PublishAsync(cars.Entry.Id);
    var bread = await host.CreateAsync(new Page { Heading = "Baking bread at home" }, MainSite.Definition, slug: "bread", parent: home.Entry.Id);
    await host.PublishAsync(bread.Entry.Id);

    // The indexers run on the worker, which the test host doesn't run.
    await host.WaitForEventsAsync(Ct);
    await host.Services.GetRequiredService<VectorIndexer>().RunAsync(Ct);
    await host.Services.GetRequiredService<SearchIndexer>().RunAsync(Ct);

    var found = JsonNode.Parse(await host.Query.GetStringAsync(
        new Uri("search?site=main&q=automobile&mode=semantic", UriKind.Relative), Ct))!;
    Assert.Equal(cars.Entry.Id.ToString(), (string?)found["items"]![0]!["id"]);
}
```

No page says "automobile", so a full-text search for it finds nothing; the semantic search ranks the car page first. Keep the generator's dimensions and `Dimensions` the same.

## Try it locally

The local database needs pgvector too. `dotnet aronia dev` always runs `postgres:18`, so under it the host can't create the extension. With [Aspire](aronia:$aspire), set the pgvector image on the PostgreSQL server created by `AddAronia`:

```csharp
var aronia = builder.AddAronia<Projects.Example_Cms>("cms");
builder.CreateResourceBuilder(aronia.Database.Resource.Parent).WithImage("pgvector/pgvector", "pg18");
```

The pgvector image is the PostgreSQL 18 image with the extension added, so the existing volume keeps working. Then run Ollama with a model, as in [Ollama](#ollama), and configure the host for it.
