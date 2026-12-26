Strapi is a headless CMS that runs as a standalone Node.js service. This page compares Strapi with Aronia. Strapi is a stable release. Aronia is in preview.

## How Strapi works

### Licence and hosting

Code outside `ee/` directories is MIT when you have no registered Strapi Cloud account. Enterprise code sits under a separate agreement.

Strapi Cloud is a separate hosting plan. The CMS plan and the hosting plan are separate choices. You can self-host Strapi on a Node.js host. Community is free. Growth costs $45 per month. Enterprise is quote only.

### Runtime and database

Strapi runs on Node.js. It supports TypeScript. Supported databases are PostgreSQL, MySQL, MariaDB and SQLite. A MongoDB or NoSQL option was not found in the documentation checked.

### Content model and delivery

The Content-type Builder and the CLI create content types. Both write `schema.json` for collection types and single types. Components are created in the Content-type Builder or manually.

REST is the default API. GraphQL comes from the built-in plugin, installed as `@strapi/plugin-graphql`. GraphQL queries use `status` and `publicationFilter` to select draft or published content.

### Editor, media and localization

Internationalization is core. Enable it per content type and per field. The Media Library is core. Upload providers include S3 and Cloudinary.

Admin roles and API tokens work in Community. SSO is a Growth add-on or part of Enterprise. Passkeys were not found in the documentation checked.

### Aronia

Aronia runs on ASP.NET Core on .NET and uses PostgreSQL or a SQLite file. Content types are C# records with generated TypeScript, per [Content model](aronia:$content-model). Aronia renders with Razor or serves a headless front end, per [Headless front ends](aronia:$headless). One operation catalog backs the admin, the Authoring API, the CLI and MCP, per [APIs](aronia:$apis).

The editor has autosave, live preview, rich text, media and review. Localization is per entry, per [Localization](aronia:$localization). Media supports S3 and Azure blob storage, per [Media](aronia:$media). Aronia supports passkeys and OIDC, per [Security](aronia:$security), and vector and semantic search, per [Semantic search](aronia:$semantic-search).

Aronia has no managed hosting, marketplace or multi-tenant isolation. GraphQL in Aronia is read-only.

## Editing, drafts and review

Draft and Publish is core on all plans. Enable it per content type.

Content History is paid, not in Community. Releases on Growth and Enterprise publish or unpublish a batch with scheduling. Review Workflows work on Enterprise only. A required stage gates publishing.

Aronia has a shared draft and isolated changesets that publish atomically with field-level merge, per [Changesets](aronia:$changesets). Aronia supports scheduling and human review, and approval can be required, by default only for agent publishing in production, per [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Strapi has a CLI and a built-in MCP server at `/mcp`. The MCP server is generally available. It is free on all plans, including Community.

Admin token permissions gate access. MCP tools create, read, update, delete, publish and unpublish content.

A human review and approval step before MCP publish was not found in the documentation checked.

Aronia generates CLI verbs and MCP tools from the operation catalog, per [Agents](aronia:$agents) and [MCP tools](aronia:$mcp-tools). Agent writes land in an isolated changeset by default, and approval can be required, by default only for agent publishing in production. Agent writes do not touch live content, per [Changesets](aronia:$changesets).

## What they have in common

Both are open source and self-hostable, with REST, GraphQL and a CLI. Both support draft and publish, localization, media storage with S3, webhooks and MCP.

## If you use Strapi today

Moving from Strapi to Aronia means exporting through REST or GraphQL, mapping attributes to C# records, and re-expressing components and rich text as Aronia types and templates. Draft and Publish, Releases, and Review Workflows need rebuilding. Media can move through S3.

In the other direction, C# records become a visual content model, Razor templates become a separate front end, and changesets have no equivalent in Strapi's draft and version systems.

## Checked

Checked 26 December 2026 against primary sources.
Absence findings mean the feature was not in the documentation checked.
