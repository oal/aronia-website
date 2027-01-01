Prismic is a proprietary, vendor-hosted headless CMS for marketing pages, priced per repository and built around visual slices.

## How Prismic works

Prismic is SaaS only, storing content in a hosted, proprietary store whose backend language and database are not disclosed. JavaScript and TypeScript front ends consume content over its APIs. Aronia runs on ASP.NET Core with PostgreSQL or a [SQLite](aronia:$sqlite) file, so you self-host the server and control the database; Aronia has no managed hosting.

Prismic models pages from reusable slices that editors assemble in a visual Page Builder. The Type Builder defines page types, custom types, and slices, and the CLI syncs models and generates TypeScript types. Aronia defines content types as C# records with typed section lists (`Components<T>`) and generates TypeScript from the same model, catching unknown or incompatible field types at compile time ([Content model](aronia:$content-model)).

Delivery in Prismic uses a REST Content API; its read-only GraphQL API is deprecated and not recommended for new projects. Aronia includes a [Query API](aronia:$query-api), read-only [GraphQL](aronia:$graphql), and in-process [Razor rendering](aronia:$razor-sites). Prismic also includes image processing and optimization on every plan, including Free; Aronia handles [media](aronia:$media) in core, and image transforms need the `Aronia.Media.NetVips` package.

## Editing, drafts and review

Prismic includes revision history on every tier. Releases bundle up to 200 page changes that can be previewed together (when the site is configured for previews) and published on demand or on a schedule.

Only Publishers, Administrators, and Repository Owners can publish a release or add pages to a release that already has a scheduled date; Writers can add pages only to unscheduled releases. No formal multi-stage approval sequence is documented.

Aronia's [entry editor](aronia:$admin-editor) includes [live preview with click-to-edit](aronia:$preview) (via stega marks) and [editing on the page](aronia:$admin-preview). It uses a shared draft and isolated [changesets](aronia:$changesets) that preview together and publish atomically with field-level merge. Scheduling and [human review](aronia:$admin-review) are built in, and approval can be required (on by default for agent publishing in production). See [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Prismic ships a first-party CLI and a hosted MCP server. Document edits made through MCP go to a release rather than straight to live content, though other writes such as asset uploads apply immediately. Publishing still requires a Publisher, Administrator, or Repository Owner role.

The [Authoring API](aronia:$authoring-api) and its OpenAPI projection are projected from Aronia's [operation catalog](aronia:$apis) ([Agents](aronia:$agents)). [CLI](aronia:$cli) verbs are curated wrappers plus generic `aronia op` / `aronia ops` over that catalog, and [MCP tools](aronia:$mcp-tools) expose the `[McpTool]`-marked operations plus hand-written composites (`whoami`, `describe_schema`, `preview_link`; stdio adds `upload_asset`, `schema_status`, `schema_plan`, `codegen`). Agent writes land in an isolated changeset by default and do not touch live content until published.

## What they have in common

Both generate TypeScript types from the content model, keep revision history, group multi-page changes for preview and scheduled publishing, and ship first-party CLIs and MCP servers.

## If you use Prismic today

Neither system has a built-in importer for the other.

Moving from Prismic to Aronia means translating page types and slices into C# records and templates, moving hosted content into PostgreSQL or SQLite, and mapping Prismic releases and publishing roles to changesets and Aronia roles. See [Import content](aronia:$import-content).

Moving from Aronia to Prismic means recreating C# records as page types and slices in the Type Builder, replacing Razor templates with a JavaScript or TypeScript front end, and moving self-hosted data into Prismic's hosted store.

## Checked

Facts checked against primary sources on 26 December 2026. Where a feature is noted as not documented or not found, it did not appear in the documentation checked.

Primary sources:

- [Prismic pricing](https://prismic.io/pricing)
- [Prismic documentation](https://prismic.io/docs)
- [Prismic releases](https://prismic.io/docs/releases)
- [Prismic REST API reference](https://prismic.io/docs/rest-api-technical-reference)
- [Prismic GraphQL API](https://prismic.io/docs/graphql)
