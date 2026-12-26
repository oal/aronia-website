Strapi is a headless CMS that runs as a standalone Node.js service. This page compares Strapi v5.68.0 with Aronia, checked on 26 December 2026. Aronia is in preview at 0.1.0-preview.23. Strapi v5.68.0 is a stable release.

## How Strapi works

### Licence and hosting

Strapi uses MIT for code outside `ee/` directories. The MIT condition requires the user to have no registered Strapi Cloud account. Code under `ee/` falls under Enterprise Edition and a separate agreement.

Strapi Cloud hosting is a separate plan from the CMS licence. You can self-host Strapi on any Node.js host. You can also use Strapi Cloud. Community is free. Growth costs $45 per month. Enterprise is quote only.

### Runtime and database

Strapi runs on Node.js v22, v24 or v26. Those versions sit in Active LTS or Maintenance LTS. Strapi supports TypeScript.

Strapi supports PostgreSQL 14 or later, MySQL 8.0 or later, MariaDB 10.3 or later and SQLite 3. A MongoDB or NoSQL database option was not found in the documentation checked.

### Content model and delivery

The visual Content-type Builder writes `schema.json`. The `strapi generate` CLI also writes `schema.json`. The builder and CLI cover collection types, single types and components.

REST is the default API. GraphQL comes from the built-in GraphQL plugin. You install the plugin as `@strapi/plugin-graphql`. The `status` and `publicationFilter` settings select draft or published content.

### Editor, media and localization

Internationalization is core and works per content type and per field. The Media Library is core. Upload providers include Amazon S3, S3-compatible services and Cloudinary. Strapi also supports user-defined webhooks in `config/server`.

Admin roles and API tokens work in Community. SSO is a Growth add-on or part of Enterprise. Passkeys were not found in the documentation checked on 26 December 2026.

### Aronia

Aronia runs on ASP.NET Core on .NET 10 and uses PostgreSQL 18 or a SQLite file. Content types are C# records with types generated into TypeScript. See [Content model](aronia:$content-model). Aronia can render in-process with Razor or serve a headless front end. See [Headless front ends](aronia:$headless). One operation catalog backs the admin, the Authoring API, the CLI and MCP. See [APIs](aronia:$apis).

The Aronia admin entry editor has autosave, live preview, rich text, a media library and review. Aronia supports localized variants per entry. See [Localization](aronia:$localization). The media library supports S3 and Azure blob storage. See [Media](aronia:$media). Aronia supports passkeys and OIDC. See [Security](aronia:$security). Aronia supports vector and semantic search. See [Semantic search](aronia:$semantic-search).

Aronia has no managed hosting, no marketplace, no commerce and no multi-tenant isolation. GraphQL in Aronia is read-only.

## Editing, drafts and review

The Content Manager supports Draft and Publish. Draft and Publish is core and works on all plans. You enable it per content type.

Content History is a paid tier. Growth keeps history for 14 days. Enterprise keeps history for 30 days, up to 90 days. Community does not include Content History.

Releases work on Growth and Enterprise. Releases publish or unpublish a batch. Releases also support scheduling.

Review Workflows work on Enterprise only. Review Workflows use multi-stage pipelines. A required stage gates publishing.

The primary sources checked confirm the Content Manager structure. Rich text editor details were only found in secondary sources. This page does not state Blocks or Markdown support from primary sources.

Aronia has a shared draft and isolated changesets. Changesets publish atomically and use field-level merge. See [Changesets](aronia:$changesets). Aronia also supports scheduling and human review. Approval can be required, by default only for agent publishing in production. See [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Strapi has a full CLI. Commands include `develop`, `start`, `build`, `generate` and `ts:generate-types`. The `create-strapi-app` tool scaffolds a new project.

Strapi has a built-in MCP server from v5.47.0. The server uses Streamable HTTP at `/mcp`. Admin token permissions gate access. The server is listed on all plans, including Community. The server is in beta. MCP tools can create, read, update and delete content. MCP tools can also publish and unpublish content.

The docs MCP at `https://strapi-docs.mcp.kapa.ai` is third-party powered. Kapa powers that docs server. Strapi AI on Growth includes 1,000 credits per month. Strapi AI on Growth covers the Content-type Builder, internationalization and media alt text. Strapi AI on Enterprise is a paid add-on that uses your own model.

Verified fact: MCP access is gated by admin token permissions. A human review and approval step before MCP publish was not found in the documentation checked. This page treats the approval gap as inference, not as proof that no gate exists.

Aronia generates CLI verbs and MCP tools from the operation catalog. See [Agents](aronia:$agents) and [MCP tools](aronia:$mcp-tools). Agent writes land in an isolated changeset by default. Agent writes do not touch the shared draft or live content. See [Changesets](aronia:$changesets). Approval can be required, by default only for agent publishing in production.

## What they have in common

Both systems are open source and self-hostable. Both ship REST and GraphQL. Both support draft and publish. Both support localization and media storage with S3. Both support webhooks. Both ship a CLI and MCP support.

## If you use Strapi today

The migration pain below is inference. No vendor migration guide between Strapi and Aronia was found. No importer claim is made in this section.

Moving from Strapi to Aronia is medium to high pain by inference. You would export content through REST or GraphQL. You would map `schema.json` attributes to C# records. You would re-express components and rich text as Aronia types and templates. You would rebuild Draft and Publish and Releases as changesets. You would re-implement Review Workflows. Media binaries can move through S3. Folder and metadata mapping stays manual.

Moving from Aronia to Strapi is similar pain by inference. C# records become `schema.json`. Razor templates become a separate front end. The changeset model has no direct equivalent in the draft and version systems verified here.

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

Absence findings, not proof that a feature does not exist:

- Rich text editor specifics were not found in the documentation checked on 26 December 2026.
- Passkeys were not found in the documentation checked on 26 December 2026.
- An equivalent to isolated changesets with field-level merge was not found in the documentation checked on 26 December 2026.
- A human approval step before MCP publish was not found in the documentation checked on 26 December 2026.
