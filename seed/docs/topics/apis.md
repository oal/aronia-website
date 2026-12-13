Aronia intentionally splits reading published content from authoring it across two distinct APIs.

## The Query API

The **Query API** delivers published content to [headless front ends](aronia:$front-ends) and external clients (in-process Razor sites read the same typed model directly). It exposes both REST and read-only [GraphQL](aronia:$graphql) backed by a single query engine, with built-in cache headers and tag-based invalidation. Published content requires no authentication token; passing a preview token overlays drafts for preview sessions. See the [Query API reference](aronia:$query-api).

## The Authoring API

The **Authoring API** powers every tool that creates or modifies content: the admin UI, the [CLI](aronia:$cli), [MCP](aronia:$agents), and the SDK. Every action is defined once in an **operation catalog** (`entries.create`, `changesets.publish`, [`plans.apply`](aronia:$plans), and so on), from which HTTP routes, CLI subcommands, MCP tools, and SDK methods are generated. Enforcing a rule once in the catalog enforces it everywhere.

Every operation is self-describing, advertising its effect, required scopes, idempotency guarantees, and usage examples:

```sh
dotnet aronia ops                         # list the operation catalog
dotnet aronia ops entries.update          # inspect one operation's input schema
dotnet aronia op entries.update --input '{…}'
```

## Dry runs and confirmations

Every write operation supports a **dry run**, executing the real operation inside a rolled-back transaction so you see exact results without side effects. Publishing and destructive operations require the confirmation token returned by that dry run, ensuring that what executes matches what you inspected.

Errors are strongly typed and structured with a machine-readable `reason`, a descriptive `hint`, and often an actionable `fix` command.
