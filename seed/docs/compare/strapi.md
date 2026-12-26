Strapi is a headless CMS that runs as a standalone Node.js service. This page compares Strapi v5.68.0 with Aronia. Strapi v5.68.0 is a stable release. Aronia is in preview at 0.1.0-preview.23.

## How Strapi works

### Licence and hosting

Code outside `ee/` directories is MIT when you have no registered Strapi Cloud account. Enterprise code sits under a separate agreement.

Strapi Cloud is a separate hosting plan. The CMS plan and the hosting plan are separate choices. You can self-host Strapi on a Node.js host. Community is free. Growth costs $45 per month. Enterprise is quote only.

### Runtime and database

Strapi runs on Node.js v22, v24 or v26. It supports TypeScript. Supported databases are PostgreSQL 14 or later, MySQL 8.0 or later, MariaDB 10.3 or later and SQLite 3. A MongoDB or NoSQL option was not found in the documentation checked.

### Content model and delivery

The Content-type Builder and the CLI create content types. Both write `schema.json` for collection types and single types. Components are created in the Content-type Builder or manually.

REST is the default API. GraphQL comes from the built-in plugin, installed as `@strapi/plugin-graphql`. GraphQL queries use `status` and `publicationFilter` to select draft or published content.

### Editor, media and localization

Internationalization is core. Enable it per content type and per field. The Media Library is core. Upload providers include S3 and Cloudinary.

Admin roles and API tokens work in Community. SSO is a Growth add-on or part of Enterprise. Passkeys were not found in the documentation checked.

### Aronia

Aronia runs on ASP.NET Core on .NET 10 and uses PostgreSQL or a SQLite file. Content types are C# records with generated TypeScript, per [Content model](aronia:$content-model). Aronia renders with Razor or serves a headless front end, per [Headless front ends](aronia:$headless). One operation catalog backs the admin, the Authoring API, the CLI and MCP, per [APIs](aronia:$apis).

The editor has autosave, live preview, rich text, media and review. Localization is per entry, per [Localization](aronia:$localization). Media supports S3 and Azure blob storage, per [Media](aronia:$media). Aronia supports passkeys and OIDC, per [Security](aronia:$security), and vector and semantic search, per [Semantic search](aronia:$semantic-search).

Aronia has no managed hosting, marketplace or multi-tenant isolation. GraphQL in Aronia is read-only.

## Editing, drafts and review

Draft and Publish is core on all plans. Enable it per content type.

Content History is paid, not in Community. Releases on Growth and Enterprise publish or unpublish a batch with scheduling. Review Workflows work on Enterprise only. A required stage gates publishing.

Aronia has a shared draft and isolated changesets that publish atomically with field-level merge, per [Changesets](aronia:$changesets). Aronia supports scheduling and human review, and approval can be required, by default only for agent publishing in production, per [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Strapi has a CLI and a built-in MCP server at `/mcp`. The MCP server shipped in v5.47.0 and reached general availability in v5.49.0. It is free on all plans, including Community.

Admin token permissions gate access. MCP tools create, read, update, delete, publish and unpublish content.

A human review and approval step before MCP publish was not found in the documentation checked.

Aronia generates CLI verbs and MCP tools from the operation catalog, per [Agents](aronia:$agents) and [MCP tools](aronia:$mcp-tools). Agent writes land in an isolated changeset by default, and approval can be required, by default only for agent publishing in production. Agent writes do not touch live content, per [Changesets](aronia:$changesets).

## What they have in common

Both are open source and self-hostable, with REST, GraphQL and a CLI. Both support draft and publish, localization, media storage with S3, webhooks and MCP.

## If you use Strapi today

Moving from Strapi to Aronia means exporting through REST or GraphQL, mapping attributes to C# records, and re-expressing components and rich text as Aronia types and templates. Draft and Publish, Releases, and Review Workflows need rebuilding. Media can move through S3.

In the other direction, C# records become a visual content model, Razor templates become a separate front end, and changesets have no equivalent in Strapi's draft and version systems.

## Checked

Version checked: Strapi v5.68.0, released 23 December 2026. Date checked: 26 December 2026. Aronia baseline: 0.1.0-preview.23.

Primary sources for the main claims:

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

Absence findings, not proof that a feature does not exist:

- Rich text editor specifics were not found in the documentation checked.
- Passkeys were not found in the documentation checked.
- An equivalent to isolated changesets with field-level merge was not found in the documentation checked.
- A human approval step before MCP publish was not found in the documentation checked.
