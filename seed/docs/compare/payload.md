Payload is a headless CMS that runs inside a Next.js app. This page compares Payload with Aronia. Aronia is in preview, and Payload is a stable release.

## How Payload works

### Licence and hosting

Payload uses MIT, with no enterprise carve-out in the licence checked.

Payload is self-hosted in a Next.js app. Payload Cloud is paused for new projects. Existing Cloud projects continue. Payload joined Figma and remains open source and self-hostable. Enterprise is quote only. A public Enterprise price list was not found in the documentation checked.

### Runtime and database

Payload is TypeScript-first inside Next.js, with one database adapter at a time. Adapters include MongoDB, PostgreSQL and SQLite.

### Content model and delivery

Content types are code-first only, defined in TypeScript. A visual schema builder was not found in the documentation checked. Interfaces are auto-generated from the config.

Payload has a Local API, REST and GraphQL. The three surfaces share the same query language.

### Editor, media and localization

The editor is a React admin with Lexical rich text, Blocks fields and live preview. Payload recommends Lexical for new projects and still supports Slate. Localization is opt-in in config.

Storage adapters include S3, Vercel Blob, Google Cloud Storage and Uploadthing. Auth-enabled collections use cookies, JWT and API keys. SSO is Enterprise only. Passkeys were not found in the documentation checked.

### Aronia

Aronia runs on ASP.NET Core and uses PostgreSQL or a SQLite file. Content types are C# records with generated TypeScript, per [Content model](aronia:$content-model). Aronia renders with Razor or serves a headless front end, per [Headless front ends](aronia:$headless). One operation catalog backs the admin, the Authoring API, the CLI and MCP, per [APIs](aronia:$apis).

The editor has autosave, live preview, rich text, media and review. Localization is per entry, per [Localization](aronia:$localization). Media supports S3 and Azure blob storage, per [Media](aronia:$media). Aronia supports passkeys and OIDC, per [Security](aronia:$security), and vector and semantic search, per [Semantic search](aronia:$semantic-search).

Aronia has no managed hosting, marketplace or multi-tenant isolation. GraphQL in Aronia is read-only.

## Editing, drafts and review

Payload supports drafts with autosave. Scheduled publish and unpublish need a jobs runner set up.

Publishing Workflows and SSO are Enterprise features on marketing pages. No price for either was found in the documentation checked.

An equivalent to isolated changesets with field-level merge was not found in the documentation checked. Payload uses versions and drafts.

Aronia has a shared draft and isolated changesets that publish atomically with field-level merge, per [Changesets](aronia:$changesets). Aronia supports scheduling and human review, and approval can be required, by default only for agent publishing in production, per [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

create-payload-app scaffolds a new Payload app. The Payload CLI generates types, runs migrations and runs jobs.

Payload has a first-party MCP plugin at `/api/mcp`. Requests use API-key bearer auth, with permissions per collection and per global.

A human review and approval step before MCP writes was not found in the documentation checked.

Aronia generates CLI verbs and MCP tools from the operation catalog, per [Agents](aronia:$agents) and [MCP tools](aronia:$mcp-tools). Agent writes land in an isolated changeset by default, and approval can be required, by default only for agent publishing in production. Agent writes do not touch live content, per [Changesets](aronia:$changesets).

## What they have in common

Both are code-first, type-generating, open source and self-hostable. Both ship REST and GraphQL, drafts and scheduled publish, localization and media storage adapters. Both ship a CLI and MCP.

## If you use Payload today

Moving from Payload to Aronia means mapping TypeScript collection config to C# records and rebuilding Lexical rich text JSON. It also means database migrations, hooks, and replacing Next.js front-end code. Moving back means mapping C# records to TypeScript collection config and Razor templates to a separate Next.js front end. Changesets have no equivalent in Payload's version and draft system.

## Checked

Checked 26 December 2026 against primary sources.
Absence findings mean the feature was not in the documentation checked.
