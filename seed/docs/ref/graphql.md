GraphQL is an alternate query syntax on top of the [Query API](aronia:$query-api) engine, not a separate runtime. Every GraphQL query compiles to the same execution plan as a REST request, honoring identical visibility rules, limits, and cache tags.

```graphql
query Post($path: String!) {
  resolve(site: "main", path: $path) {
    ... on Post { heading publishedOn authors { name } }
  }
}
```

## Schema generation

Building your model project writes the GraphQL schema to `aronia.graphql` alongside `aronia.schema.json`. To customize a type's pluralized listing field name, pass `Plural` on the attribute: `[Entry("person", Plural = "people")]`.

## Trusted documents

In production, the GraphQL endpoint accepts **trusted documents** only. `aronia codegen` extracts the query documents used by your front end, your deployment registers them via [`aronia graphql register`](aronia:$cli), and runtime requests execute them by hash over cacheable HTTP GET:

```http
GET /api/query/v1/graphql?id=<sha256>
```

Run `aronia graphql ls` to validate every registered document against the host's current schema and flag any queries broken by a model change. Ad-hoc queries and schema introspection remain enabled in development.

GraphQL is strictly read-only. All content writes go through the [Authoring API](aronia:$apis).
