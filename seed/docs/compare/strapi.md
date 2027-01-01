Strapi is a stable, headless CMS that runs as a standalone Node.js service with a visual content-type builder.

## How Strapi works

Code outside Strapi's `ee/` directories is MIT-licensed when you do not have a registered Strapi Cloud account; enterprise code sits under a separate agreement. You can self-host Strapi on Node.js or use Strapi Cloud, which is billed separately from the CMS licence plan. Community is free, Growth costs $45 per month, and Enterprise is quote-only.

Strapi runs on Node.js with TypeScript support and connects to PostgreSQL, MySQL, MariaDB, or SQLite (no MongoDB or NoSQL option is documented). Aronia runs on ASP.NET Core with PostgreSQL or a [SQLite](aronia:$sqlite) file, is licensed under MPL-2.0 across the whole codebase, and has no managed hosting, marketplace, or multi-tenant isolation.

In Strapi, the visual Content-type Builder and CLI define collection types and single types by writing `schema.json` files, with reusable components created in the Builder or by hand. REST is the default API, and GraphQL comes from the built-in `@strapi/plugin-graphql` plugin, which uses `status` and `publicationFilter` to query draft or published content. Aronia defines content types as C# records with generated TypeScript ([Content model](aronia:$content-model)), renders in process with [Razor](aronia:$razor-sites) or serves [headless front ends](aronia:$headless) through the [Query API](aronia:$query-api) and read-only [GraphQL](aronia:$graphql).

Internationalization and the Media Library are in Strapi core, with upload providers including S3 and Cloudinary. Admin roles and API tokens are included in Community; SSO is a Growth add-on or part of Enterprise, and passkeys are not documented. Aronia's [entry editor](aronia:$admin-editor) includes [live preview with click-to-edit](aronia:$preview) (stega marks), per-entry [localization](aronia:$localization), [S3 and Azure Blob Storage](aronia:$blob-storage) ([Media](aronia:$media)), passkeys and [OIDC](aronia:$sso) ([Security](aronia:$security)), and full-text search in core on PostgreSQL; on SQLite it needs the `Aronia.Sqlite` package. Semantic and hybrid [search](aronia:$semantic-search) is an opt-in `Aronia.Search.Vector` package that requires PostgreSQL, the pgvector extension, and an embedding provider.

## Editing, drafts and review

Draft and Publish is in Strapi core on all plans and enabled per content type.

Content History requires a paid plan. Releases (Growth and Enterprise) publish or unpublish batches on a schedule, and Review Workflows are Enterprise-only, with required stages that gate publishing.

Aronia includes a shared draft and isolated [changesets](aronia:$changesets) in core. Changesets preview together, publish atomically with field-level merge, and support scheduling and [human review](aronia:$admin-review). Approval can be required (on by default for agent publishing in production). See [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Strapi ships a CLI and a built-in MCP server at `/mcp` that is generally available and free on all plans, including Community. It is off until `mcp.enabled` is set in server configuration.

Admin token permissions gate access, and the MCP tools can create, read, update, delete, publish, and unpublish content. The documentation checked does not describe a human review and approval gate before MCP publishes.

The [Authoring API](aronia:$authoring-api) and its OpenAPI projection are projected from Aronia's [operation catalog](aronia:$apis) ([Agents](aronia:$agents)). [MCP tools](aronia:$mcp-tools) project only `[McpTool]`-marked operations plus hand-written composites (`whoami`, `describe_schema`, `preview_link`; stdio adds `upload_asset`, `schema_status`, `schema_plan`, `codegen`). [CLI](aronia:$cli) verbs are curated wrappers plus the generic `aronia op`. Agent writes land in an isolated changeset by default and do not touch live content until published.

## What they have in common

Both are self-hostable, support PostgreSQL and SQLite, include internationalization and media libraries in core, and support webhooks.

## If you use Strapi today

Moving from Strapi to Aronia means exporting content through REST or GraphQL, mapping attributes to C# records, and rebuilding components and rich text as Aronia types and templates. Draft and Publish, Releases, and Review Workflows need to be re-expressed using changesets. Media stored on S3 can stay on S3. See [Import content](aronia:$import-content).

In the other direction, C# records become a visual content model in `schema.json`, Razor templates become a separate front end, and Aronia's field-level changesets have no direct equivalent in Strapi's draft and release system.

## Checked

Facts checked against primary sources on 26 December 2026. Where a feature is noted as not documented or not found, it did not appear in the documentation checked.

Primary sources:

- [Strapi releases](https://github.com/strapi/strapi/releases)
- [Strapi licence](https://github.com/strapi/strapi/blob/main/LICENSE)
- [Strapi plans and tiers](https://docs.strapi.io/cms/features)
- [Content-type Builder](https://docs.strapi.io/cms/features/content-type-builder)
- [Draft and Publish](https://docs.strapi.io/cms/features/draft-and-publish)
- [GraphQL API](https://docs.strapi.io/cms/api/graphql)
- [Strapi MCP server](https://docs.strapi.io/cms/features/strapi-mcp-server)
- [Strapi CLI](https://docs.strapi.io/cms/cli)
- [Strapi deployment](https://docs.strapi.io/cms/deployment)
- [Database configuration](https://docs.strapi.io/cms/configurations/database)
- [Media Library](https://docs.strapi.io/cms/features/media-library)
- [CMS pricing](https://strapi.io/pricing-cms)
- [Hosting pricing](https://strapi.io/pricing)
- [GraphQL plugin](https://docs.strapi.io/cms/plugins/graphql)
- [Models](https://docs.strapi.io/cms/backend-customization/models)
- [Strapi MCP server general availability](https://strapi.io/blog/the-strapi-mcp-server-is-now-ga)
