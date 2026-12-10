Aronia has two APIs, and they are separate on purpose.

## The Query API

The **Query API** serves published content to websites: REST and read-only GraphQL, compiled by one query engine, cacheable and tagged for invalidation. No token is needed for published content. A preview token lets it read drafts too. See the [Query API reference](/docs/ref/query-api).

## The Authoring API

The **Authoring API** is how tools change content: the CLI, MCP, the SDK and the admin. Every operation is defined once in an **operation catalog** (`entries.create`, `changesets.publish`, `plans.apply` and so on), and the HTTP routes, CLI verbs, MCP tools and SDK methods are generated from it. A rule enforced once holds everywhere.

Operations describe themselves: their effect, scope, whether they're idempotent, and examples.

```sh
dotnet aronia ops                         # the catalog
dotnet aronia ops entries.update          # one operation's input
dotnet aronia op entries.update --input '{…}'
```

## Dry runs and confirmations

Every write supports a **dry run**, which is the real run rolled back. Publishing and destructive operations need the confirm token a dry run returns, so what goes live is what you saw.

Errors are typed, with a `reason`, a `hint` and often a `fix` you can run.
