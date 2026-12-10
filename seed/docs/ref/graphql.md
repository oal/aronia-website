GraphQL is a second syntax for the Query API's engine, not a second engine. A GraphQL field compiles to the same plan a REST call makes, with the same visibility rules, limits and cache tags.

```graphql
query Post($path: String!) {
  resolve(site: "main", path: $path) {
    ... on Post { heading publishedOn authors { name } }
  }
}
```

## The schema

The model build writes the schema as `aronia.graphql`, next to the manifest. A type can name the plural its listing uses: `[Entry("person", Plural = "people")]`.

## Trusted documents

In production, GraphQL runs **trusted documents** only. `aronia codegen` extracts the documents your front end uses, your deploy registers them (`aronia graphql register`), and requests send a document's id over a cacheable GET:

```http
GET /api/query/v1/graphql?id=<sha256>
```

`aronia graphql ls` checks every registered document against the schema the host serves now, and shows one a schema change broke. Ad-hoc documents and introspection are on in development.

GraphQL is read-only. Writes go through the Authoring API.
