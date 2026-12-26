Strapi is a headless CMS that runs as a standalone Node.js service. This page compares Strapi v5.68.0 with Aronia. The version check used GitHub releases from 23 December 2026. This page was checked on 26 December 2026.

Aronia is in preview at 0.1.0-preview.23.

## How Strapi works

Strapi uses MIT for code outside `ee/` directories. The MIT condition requires the user to have no registered Strapi Cloud account. Code under `ee/` falls under Enterprise Edition and a separate agreement.

Strapi Cloud hosting is a separate plan from the CMS licence. You can self-host Strapi on any Node.js host. You can also use Strapi Cloud.

Strapi runs on Node.js v22, v24 or v26. Those versions sit in Active LTS or Maintenance LTS. Strapi supports TypeScript.

Strapi supports PostgreSQL 14 or later, MySQL 8.0 or later, MariaDB 10.3 or later and SQLite 3. Strapi has no MongoDB or NoSQL database support in the docs checked.

The visual Content-type Builder writes `schema.json`. The `strapi generate` CLI also writes `schema.json`. The builder and CLI cover collection types, single types and components.

REST is the default API. GraphQL comes from the built-in GraphQL plugin. You install the plugin as `@strapi/plugin-graphql`. The `status` and `publicationFilter` settings select draft or published content.

Internationalization is core and works per content type and per field. The Media Library is core. Upload providers include Amazon S3, S3-compatible services and Cloudinary. Strapi also supports user-defined webhooks in `config/server`. Admin roles and API tokens work in Community. SSO is a Growth add-on or part of Enterprise. Passkeys were not found in the docs checked on 26 December 2026.

Aronia runs on ASP.NET Core on .NET 10 and uses PostgreSQL 18 or a SQLite file. Content types are C# records with types generated into TypeScript. See [Content model](aronia:$content-model). Aronia can render in-process with Razor or serve a headless front end. See [Headless front ends](aronia:$headless). One operation catalog backs the admin, the Authoring API, the CLI and MCP. See [APIs](aronia:$apis).

## Editing, drafts and review

The Content Manager supports Draft and Publish. Draft and Publish is core and works on all plans. You enable it per content type.

Content History is a paid tier. Growth keeps history for 14 days. Enterprise keeps history for 30 days, up to 90 days. Community does not include Content History.

Releases work on Growth and Enterprise. Releases publish or unpublish a batch. Releases also support scheduling.

Review Workflows work on Enterprise only. Review Workflows use multi-stage pipelines. A required stage gates publishing.

The primary sources checked confirm the Content Manager structure. Rich text editor details were only found in secondary sources. This page does not state Blocks or Markdown support from primary sources.

Aronia has a shared draft and isolated changesets. Changesets publish atomically and use field-level merge. See [Changesets](aronia:$changesets). Aronia also supports scheduling and human review, with approval that can be required. See [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Strapi has a full CLI. Commands include `develop`, `start`, `build`, `generate` and `ts:generate-types`. The `create-strapi-app` tool scaffolds a new project.

Strapi has a built-in MCP server from v5.47.0. The server uses Streamable HTTP at `/mcp`. Admin token permissions gate access. The server is listed on all plans, including Community. MCP tools can create, read, update and delete content. MCP tools can also publish and unpublish content.

The docs MCP at `https://strapi-docs.mcp.kapa.ai` is third-party powered. Kapa powers that docs server. Strapi AI on Growth includes 1,000 credits per month. Strapi AI on Growth covers the Content-type Builder, internationalization and media alt text. Strapi AI on Enterprise is a paid add-on that uses your own model.

Verified fact: MCP access is gated by admin token permissions. No human review and approval step before MCP publish was verified. This page treats the approval gap as inference, not as proof that no gate exists.

Aronia generates CLI verbs and MCP tools from the operation catalog. See [Agents](aronia:$agents) and [MCP tools](aronia:$mcp-tools). Agent writes land in an isolated changeset by default. Agent writes do not touch the shared draft or live content. See [Changesets](aronia:$changesets). Production publishing by agent clients requires approval by default.

## Side by side

| Dimension | Aronia | Strapi |
|---|---|---|
| Licence | MPL-2.0. No `ee/` carve-out. | MIT outside `ee/`. `ee/` code is Enterprise Edition under a separate agreement. |
| Hosting | Self-host only. No managed hosting. | Self-host on any Node.js host or use Strapi Cloud. Licence and hosting plans are separate. |
| Runtime | ASP.NET Core on .NET 10. | Node.js v22, v24 or v26. TypeScript support. |
| Database | PostgreSQL 18 or a SQLite file. | PostgreSQL 14 or later, MySQL 8.0 or later, MariaDB 10.3 or later, SQLite 3. |
| Content model | C# records. Types generate into TypeScript. | Visual builder or CLI writes `schema.json`. Collection, single and component types. |
| Delivery | Headless Query API and GraphQL read-only. In-process Razor is also available. | REST by default. GraphQL via the built-in GraphQL plugin. |
| Editor | Admin entry editor with autosave, live preview, rich text, media library and review. | Content Manager with Draft and Publish. Rich text details not verified from primary sources. |
| Drafts and review | Shared draft and changesets. Field-level merge. Scheduling. Approval can be required; by default, only for agent publishing in production. | Draft and Publish is core. History and releases are paid. Review Workflows are Enterprise only. |
| Agents | One operation catalog for admin, Authoring API, CLI and MCP. Agent writes land in an isolated changeset by default. | Built-in MCP from v5.47.0 at `/mcp`. Permission-gated. No approval step verified. |
| CLI and MCP | `dotnet aronia` CLI and MCP tools from the same catalog. | Full project CLI. Built-in MCP server on all plans. |
| Localization | Localized variants per entry. See [Localization](aronia:$localization). | Core internationalization, per content type and per field. |
| Media | Media library with S3 and Azure blob storage. See [Media](aronia:$media). | Media Library is core. Providers include Amazon S3 and Cloudinary. |

## What Strapi does better

Strapi has managed hosting. Strapi Cloud runs the CMS for you. The hosting plan is separate from the licence plan. If you need managed hosting, Strapi provides it. Aronia has no managed hosting.

Strapi has a longer production history. The repository dates to 2015 and the release history runs to v5.68.0. Strapi has a larger ecosystem and a larger Node.js and TypeScript hiring pool. Aronia has a smaller ecosystem and a smaller hiring pool.

Strapi has a visual content-type builder. Editors and developers can change the model in the admin panel. The builder writes `schema.json` for you. If you need visual modelling, Strapi provides it. Aronia requires C# records.

Strapi includes MCP in Community. The built-in MCP server needs no paid tier. Aronia is in preview at 0.1.0-preview.23. Strapi gives you a stable release today.

Strapi publishes licence prices. Community is free. Growth costs $45 per month. Enterprise is quote only. If you need public licence prices, Strapi provides them. Aronia has no published prices.

Strapi supports MySQL and MariaDB. Aronia supports PostgreSQL 18 and SQLite only. If you need MySQL or MariaDB, Strapi provides both.

## What Aronia does better

Aronia defines content types as typed C# records. An unknown or incompatible field type fails C# compilation. Codegen generates TypeScript types from the C# model. See [Content model](aronia:$content-model). Strapi stores the model in `schema.json`.

Aronia uses one operation catalog. The admin, Authoring API, CLI and MCP run through the same operations. See [APIs](aronia:$apis). Strapi ships REST by default and GraphQL as a plugin install.

Aronia isolates agent writes in changesets. Field-level patches merge edits to different fields on the same entry. A human reviews and approves the changeset before publish when approval is required. See [Changesets](aronia:$changesets). By inference, Strapi uses draft rows and history rather than isolated changesets. Strapi review workflows are Enterprise only.

Aronia uses MPL-2.0 with no `ee/` carve-out. Strapi keeps Enterprise Edition code under `ee/` on a separate agreement. Aronia also supports passkeys and OIDC. See [Security](aronia:$security). Aronia also supports vector and semantic search. See [Semantic search](aronia:$semantic-search). Passkeys and vector search were not verified for Strapi in the docs checked.

Aronia has clear limits. Aronia is in preview at 0.1.0-preview.23. Aronia has no customers and no testimonials. Aronia has no managed hosting and no marketplace. GraphQL in Aronia is read-only. Aronia has no commerce and no multi-tenant isolation. Aronia has a smaller ecosystem and a smaller hiring pool.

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

- Rich text editor specifics were not found in the primary sources checked on 26 December 2026.
- Passkeys were not found in the primary sources checked on 26 December 2026.
- An equivalent to isolated changesets with field-level merge was not found in the primary sources checked on 26 December 2026.
- A human approval step before MCP publish was not found in the primary sources checked on 26 December 2026.
