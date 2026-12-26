Payload is a headless CMS that runs inside a Next.js app. This page compares Payload v3.97.0 with Aronia. The version check used GitHub releases from 16 December 2026. This page was checked on 26 December 2026.

Aronia is in preview at 0.1.0-preview.23.

## How Payload works

Payload uses MIT for the repository. The licence names Payload CMS, LLC, for 2018 to 2026. Payload has no `ee/` carve-out in the licence checked.

Payload is self-hosted in a Next.js app. You deploy it anywhere Next.js runs. Payload Cloud deployment of new projects is currently paused. Existing Payload Cloud projects continue to run.

The Payload team joined Figma on 17 June 2025. Payload said it remains open source and self-hostable.

Payload is TypeScript-first and runs inside Next.js. The installation page lists Next.js 15.2.9 to 15.4.x ranges for the version checked.

Payload uses one database adapter at a time per project. Adapters include MongoDB with Mongoose, PostgreSQL with Drizzle and SQLite with Drizzle.

Content types are code-first only in the primary sources checked. Collections and Globals are defined in `payload.config.ts` in TypeScript. No visual schema builder was verified. TypeScript interfaces are auto-generated from the config.

Payload has a Local API, REST at `/api` and GraphQL with a playground at `/api/graphql-playground`. The three surfaces share the same query language.

The editor is a React admin. The editor uses Lexical rich text, Blocks fields and live preview. Localization is opt-in in config. Localized fields use `localized`, with `locale` and `fallbackLocale` in REST and GraphQL. Upload collections use Sharp for resizing and focal points. Storage adapters include Amazon S3, Vercel Blob, Google Cloud Storage and Uploadthing. Auth-enabled collections use HTTP-only cookies, JWT and API keys. SSO is Enterprise only on marketing pages. Passkeys were not found in the docs checked on 26 December 2026. Webhooks were only mentioned on a use-cases page. No primary webhook API specification was verified.

Aronia runs on ASP.NET Core on .NET 10 and uses PostgreSQL 18 or a SQLite file. Content types are C# records with types generated into TypeScript. See [Content model](aronia:$content-model). Aronia can render in-process with Razor or serve a headless front end. See [Headless front ends](aronia:$headless). One operation catalog backs the admin, the Authoring API, the CLI and MCP. See [APIs](aronia:$apis).

## Editing, drafts and review

The setting `versions.drafts` enables draft and published states. Drafts support autosave. The `schedulePublish` setting supports publish and unpublish jobs.

Multi-step Publishing Workflows and SSO appear on Payload marketing pages as Enterprise items. No price or full primary specification was verified. This page does not state those items as core.

No equivalent to isolated changesets with field-level merge was verified in the primary sources checked. Payload uses versions and drafts. This page treats any changeset comparison as inference, not as a verified match.

Aronia has a shared draft and isolated changesets. Changesets publish atomically and use field-level merge. See [Changesets](aronia:$changesets). Aronia also supports scheduling and human review, with approval that can be required. See [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Payload has a `create-payload-app` tool to scaffold a project. The Payload CLI provides `generate:types`, `generate:importmap`, `migrate:create`, `migrate`, `migrate:status`, `jobs:run` and custom `bin` scripts.

Payload has a first-party MCP plugin. The package is `@payloadcms/plugin-mcp` in the Payload monorepo. The server uses Streamable HTTP at `/api/mcp`. Access uses API-key bearer auth. Permissions work per collection and per global. The plugin supports custom tools, prompts and resources. A `payload-mcp` stdio binary is also available.

The npm package `payload-mcp-toolkit` is a third-party Payload v3 plugin. It is not first-party. No first-party in-admin AI assistant was verified. The MCP plugin is the agent surface found.

Verified fact: the MCP plugin checks per-collection and per-global operation permissions. No human review and approval step before MCP writes was verified. This page treats the approval gap as inference, not as proof that no gate exists.

Aronia generates CLI verbs and MCP tools from the operation catalog. See [Agents](aronia:$agents) and [MCP tools](aronia:$mcp-tools). Agent writes land in an isolated changeset by default. Agent writes do not touch the shared draft or live content. See [Changesets](aronia:$changesets). Production publishing by agent clients requires approval by default.

## Side by side

| Dimension | Aronia | Payload |
|---|---|---|
| Licence | MPL-2.0. No `ee/` carve-out. | MIT. No `ee/` carve-out in the licence checked. |
| Hosting | Self-host only. No managed hosting. | Self-host in a Next.js app. Payload Cloud new-project deployment is paused. |
| Runtime | ASP.NET Core on .NET 10. | TypeScript-first inside Next.js 15.2.9 to 15.4.x. |
| Database | PostgreSQL 18 or a SQLite file. | One adapter at a time. MongoDB, PostgreSQL or SQLite. |
| Content model | C# records. Types generate into TypeScript. | Code-first TypeScript in `payload.config.ts`. Auto-generated interfaces. No visual builder verified. |
| Delivery | Headless Query API and GraphQL read-only. In-process Razor is also available. | Local API, REST at `/api` and GraphQL. Same query language. |
| Editor | Admin entry editor with autosave, live preview, rich text, media library and review. | React admin with Lexical, Blocks fields and live preview. |
| Drafts and review | Shared draft and changesets. Field-level merge. Scheduling. Approval can be required; by default, only for agent publishing in production. | `versions.drafts` with autosave and `schedulePublish`. Publishing Workflows are Enterprise, price unverified. |
| Agents | One operation catalog for admin, Authoring API, CLI and MCP. Agent writes land in an isolated changeset by default. | First-party MCP plugin at `/api/mcp`. Per-collection permissions. No approval step verified. |
| CLI and MCP | `dotnet aronia` CLI and MCP tools from the same catalog. | `create-payload-app` plus type, migration and `bin` CLI. First-party MCP plugin. |
| Localization | Localized variants per entry. See [Localization](aronia:$localization). | Opt-in `localization` config. Per-field `localized` fields. |
| Media | Media library with S3 and Azure blob storage. See [Media](aronia:$media). | Upload collections with Sharp. Adapters include S3, Vercel Blob and Google Cloud Storage. |

## What Payload does better

Payload has a longer production history. The repository dates to 2021 and the release history runs to v3.97.0. Payload has a larger TypeScript ecosystem and a larger TypeScript hiring pool. Aronia has a smaller ecosystem and a smaller hiring pool.

Payload supports MongoDB. Payload also supports PostgreSQL and SQLite through Drizzle. Aronia supports PostgreSQL 18 and SQLite only. If you need MongoDB, Payload provides it.

Payload ships a React admin with Lexical rich text, Blocks fields, and live preview. Aronia's admin covers a smaller surface at preview stage.

Payload has a Local API. Local calls skip HTTP overhead. Aronia also has an in-process host, but Payload documents the Local API as a core surface. If you need a local API inside the app, Payload provides it.

Self-hosted use costs $0 under MIT. Payload Cloud is paused for new projects. Enterprise is quote only through a demo. No public Enterprise price list was found. If you need a published self-hosted licence cost, Payload provides it. Aronia has no published prices.

Payload has a first-party MCP plugin with granular permissions. The plugin checks permissions per collection and per global. Aronia is in preview at 0.1.0-preview.23. Payload gives you a stable release today.

## What Aronia does better

Aronia defines content types as typed C# records. An unknown or incompatible field type fails C# compilation. Codegen generates TypeScript types from the C# model. See [Content model](aronia:$content-model). Payload defines types in TypeScript config and generates interfaces from that config.

Aronia uses one operation catalog. The admin, Authoring API, CLI and MCP run through the same operations. See [APIs](aronia:$apis). Payload ships a Local API, REST and GraphQL as separate surfaces.

Aronia isolates agent writes in changesets. Field-level patches merge edits to different fields on the same entry. A human reviews and approves the changeset before publish when approval is required. See [Changesets](aronia:$changesets). Payload uses versions and drafts. No changeset isolation was verified for Payload.

Aronia is not tied to Next.js. Aronia can render in-process with Razor or serve any JS front end. See [Headless front ends](aronia:$headless). Aronia also supports passkeys and OIDC. See [Security](aronia:$security). Aronia also supports vector and semantic search. See [Semantic search](aronia:$semantic-search). Passkeys and vector search were not verified for Payload in the docs checked.

Aronia has clear limits. Aronia is in preview at 0.1.0-preview.23. Aronia has no customers and no testimonials. Aronia has no managed hosting and no marketplace. GraphQL in Aronia is read-only. Aronia has no commerce and no multi-tenant isolation. Aronia has a smaller ecosystem and a smaller hiring pool.

## What they have in common

Both systems are code-first and generate types. Both ship REST and GraphQL. Both support drafts and scheduled publish. Both support localization and media storage adapters. Both ship a CLI and MCP support. Both are open source and self-hostable.

## If you use Payload today

The migration pain below is inference. No vendor migration guide between Payload and Aronia was found. No importer claim is made in this section.

Moving from Payload to Aronia is medium pain by inference. TypeScript collection config maps conceptually to C# records. Lexical rich text JSON needs conversion. Database migrations and hooks need rebuild. Next.js-specific front-end code needs replacement. This is the most type-friendly migration in the set by inference.

Moving from Aronia to Payload is similar pain by inference. C# records become TypeScript collection config. Razor templates become a separate Next.js front end. The changeset model has no direct equivalent in the version and draft system verified here.

## Checked

Version checked: Payload v3.97.0, released 16 December 2026. Date checked: 26 December 2026. Aronia baseline: 0.1.0-preview.23.

Primary sources for the main claims:

- [Payload releases](https://github.com/payloadcms/payload/releases)
- [Payload licence](https://raw.githubusercontent.com/payloadcms/payload/main/LICENSE.md)
- [Installation](https://payloadcms.com/docs/getting-started/installation)
- [Concepts](https://payloadcms.com/docs/getting-started/concepts)
- [Configuration overview](https://payloadcms.com/docs/configuration/overview)
- [Collections](https://payloadcms.com/docs/configuration/collections)
- [Database overview](https://payloadcms.com/docs/database/overview)
- [Versions and drafts](https://payloadcms.com/docs/versions/drafts)
- [Localization](https://payloadcms.com/docs/configuration/localization)
- [Upload overview](https://payloadcms.com/docs/upload/overview)
- [Authentication overview](https://payloadcms.com/docs/authentication/overview)
- [MCP plugin](https://payloadcms.com/docs/plugins/mcp)
- [Payload joins Figma](https://payloadcms.com/posts/blog/payload-is-joining-figma)

Absence findings, not proof that a feature does not exist:

- A visual schema builder was not found in the primary sources checked on 26 December 2026.
- Passkeys were not found in the primary sources checked on 26 December 2026.
- A primary webhook API specification was not found in the primary sources checked on 26 December 2026.
- An equivalent to isolated changesets with field-level merge was not found in the primary sources checked on 26 December 2026.
- A human approval step before MCP writes was not found in the primary sources checked on 26 December 2026.
- A public Enterprise price list was not found in the sources checked on 26 December 2026.
