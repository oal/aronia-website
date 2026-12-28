Payload is a stable, code-first headless CMS in TypeScript that runs directly inside a Next.js app.

## How Payload works

Payload's repository is MIT-licensed. You self-host it inside a Next.js app. Payload Cloud is paused for new projects while existing Cloud projects continue. Payload joined Figma and remains open-source and self-hostable; Enterprise plans are quote-only with no published price list.

Payload is TypeScript-first and uses one database adapter at a time, supporting MongoDB (Mongoose), PostgreSQL (Drizzle), and SQLite (Drizzle). Aronia runs on ASP.NET Core with PostgreSQL or a [SQLite](aronia:$sqlite) file, is licensed under MPL-2.0, and has no managed hosting, marketplace, or multi-tenant isolation.

Content types in Payload are code-first only, defined as Collections and Globals in `payload.config.ts` with auto-generated TypeScript interfaces and no visual schema builder. Payload exposes a Local API inside Next.js alongside REST (`/api`) and GraphQL, all sharing one query language. Aronia defines content types as C# records with generated TypeScript ([Content model](aronia:$content-model)), renders in process with [Razor](aronia:$razor-sites) or serves [headless front ends](aronia:$headless) through the [Query API](aronia:$query-api) and read-only [GraphQL](aronia:$graphql).

Payload's React admin uses Lexical rich text (recommended over Slate for new projects), Blocks fields, and live preview. Localization is opt-in in config, and storage adapters include S3, Vercel Blob, Google Cloud Storage, and Uploadthing. Auth-enabled collections support cookies, JWT, and API keys; SSO is Enterprise-only and passkeys are not documented. Aronia's [entry editor](aronia:$admin-editor) includes [live preview with click-to-edit](aronia:$preview) (stega marks), per-entry [localization](aronia:$localization), [S3 and Azure Blob Storage](aronia:$blob-storage) ([Media](aronia:$media)), passkeys and [OIDC](aronia:$sso) ([Security](aronia:$security)), and [semantic search](aronia:$semantic-search).

## Editing, drafts and review

Payload supports versions and drafts with autosave. Scheduled publish and unpublish (`schedulePublish`) require setting up a jobs runner.

Publishing Workflows and SSO are listed as Enterprise features without published pricing. Payload does not document an equivalent to isolated changesets with field-level merge.

Aronia includes a shared draft and isolated [changesets](aronia:$changesets) that publish atomically with field-level merge, scheduling, and [human review](aronia:$admin-review). Approval can be required (on by default for agent publishing in production). See [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

`create-payload-app` scaffolds a new project, and the Payload CLI generates types, runs migrations, and executes jobs.

Payload ships a first-party MCP plugin (`@payloadcms/plugin-mcp`) at `/api/mcp`. Requests use API-key bearer auth with permissions scoped per collection and per global. The documentation checked does not describe a human approval gate before MCP writes.

Aronia's [Authoring API](aronia:$authoring-api) and OpenAPI projection come from one [operation catalog](aronia:$apis) ([Agents](aronia:$agents)); [CLI](aronia:$cli) verbs are curated wrappers over that catalog (plus generic `aronia op`), and [MCP tools](aronia:$mcp-tools) are the catalog's `[McpTool]` subset plus hand-registered composites (`whoami`, `describe_schema`, `preview_link`; stdio adds `upload_asset`, `schema_status`, `schema_plan`, `codegen`). Agent writes land in an isolated changeset by default and do not touch live content until published.

## What they have in common

Both are open-source, self-hostable, code-first, support PostgreSQL and SQLite, and ship REST APIs alongside generated TypeScript types.

## If you use Payload today

Moving from Payload to Aronia means translating TypeScript collection configs to C# records, converting Lexical rich text JSON, migrating the database and hooks, and replacing Next.js front-end integration code. See [Import content](aronia:$import-content).

Moving from Aronia to Payload means translating C# records to TypeScript collection configs and replacing Razor templates with a Next.js front end.

## Checked

Facts checked against primary sources on 26 December 2026. Where a feature is noted as not documented or not found, it did not appear in the documentation checked.

Primary sources:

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
- [Storage adapters](https://payloadcms.com/docs/upload/storage-adapters)
- [Authentication overview](https://payloadcms.com/docs/authentication/overview)
- [MCP plugin](https://payloadcms.com/docs/plugins/mcp)
- [Payload joins Figma](https://payloadcms.com/posts/blog/payload-is-joining-figma)
- [Payload Cloud update](https://payloadcms.com/payload-has-joined-figma)
- [Publishing Workflows](https://payloadcms.com/enterprise/publishing-workflows)
- [Single Sign-On](https://payloadcms.com/enterprise/single-sign-on-sso)
