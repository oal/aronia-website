Sanity is a headless CMS built around an open-source React studio (Sanity Studio) and a proprietary hosted backend (Content Lake).

## How Sanity works

Sanity Studio is MIT-licensed and can be self-hosted, but Content Lake is closed and hosted only by Sanity. Studio cannot connect to a different database.

Studio, schemas, plugins, and the CLI are written in TypeScript and JavaScript. Content Lake is a hosted, real-time JSON document store organized into datasets; schemas do not act as database constraints, and Sanity has no PostgreSQL or SQLite option.

Sanity uses a code-first schema in TypeScript with helpers such as `defineType` and `defineField`, and plugins can supply schema types. Aronia defines content types as C# records and generates typed TypeScript from them ([Content model](aronia:$content-model)).

Sanity queries content with GROQ through its HTTP Query API, applies changes with mutations and patches, can generate a GraphQL API from the schema, and streams updates through the Listen API. Aronia provides a [Query API](aronia:$query-api) and read-only [GraphQL](aronia:$graphql) without mutations, plus in-process [Razor rendering](aronia:$razor-sites) or [headless front ends](aronia:$headless) ([Front ends](aronia:$front-ends)).

Aronia runs on ASP.NET Core with PostgreSQL or a single [SQLite](aronia:$sqlite) file, so you control backups, retention, and data location. Aronia has no managed hosting, no commerce support, and no multi-tenant isolation.

## Editing, drafts and review

Sanity Studio includes a form editor, Portable Text, custom React field components, real-time multiplayer editing, comments, tasks, and Visual Editing. Live preview and visual editing are included on Free plans.

Each document has at most one draft. Content Releases group changes into version documents that can be previewed, validated, scheduled, and published as a unit. Review Changes drafts are kept 3 days on Free, 90 days on Growth, and 365 days on Enterprise; complete history is Enterprise only. Comments and tasks require Growth or Enterprise; full history, audit trails, and Content Releases require Enterprise.

Sanity Workflows use TypeScript definitions so people, agents, and apps trigger the same actions, though Workflows is in early access rather than stable.

Aronia's [entry editor](aronia:$admin-editor) includes [live preview with click-to-edit](aronia:$preview) (via stega marks) and [editing on the page](aronia:$admin-preview). It shows live presence, claims each edited field, and pushes updates to open screens over server-sent events ([Editing together](aronia:$admin-together)). It uses a shared draft and isolated [changesets](aronia:$changesets) with field-level patches, so publishing applies only the fields a writer changed. Changesets preview together and publish atomically, and [approval](aronia:$admin-review) can be required (on by default for agent publishing in production). See [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Sanity ships a first-party CLI and a hosted MCP server (`https://mcp.sanity.io`). Agents can run GROQ queries and patch documents. Patches normally target drafts or release versions, though outside a release a patch can update published content directly if `liveEdit` is enabled on the document type.

Sanity also ships Content Agent, AI Assist, Agent Actions, semantic search, and Sanity Context, alongside the Sanity Exchange plugin marketplace. Aronia includes [semantic search](aronia:$semantic-search) and an [admin assistant](aronia:$admin-assistant), with a smaller ecosystem and no marketplace.

The [Authoring API](aronia:$authoring-api) and its OpenAPI projection, plus the `[McpTool]` subset of [MCP tools](aronia:$mcp-tools), come from one [operation catalog](aronia:$apis) ([Agents](aronia:$agents)). The admin calls the Authoring API. [CLI](aronia:$cli) verbs are curated wrappers plus generic `aronia op`, and both MCP servers also add hand-written composites (`whoami`, `describe_schema`, `preview_link`; stdio adds `upload_asset`, `schema_status`, `schema_plan`, `codegen`). Rule and permission changes apply through the shared executor. Agent writes land in an isolated changeset by default rather than in the shared draft or live content.

## What they have in common

Both are code-first, keep version history, and support scheduled publishing, localization, webhooks, and media handling.

## If you use Sanity today

Neither system has a built-in importer for the other.

Moving from Sanity to Aronia means exporting JSON documents and remapping Portable Text, document types, plugins, GROQ queries, and Content Lake history to C# records and Aronia operations. See [Import content](aronia:$import-content).

Moving from Aronia to Sanity means rewriting C# records as TypeScript schemas and rebuilding Razor or headless front ends against GROQ or GraphQL. Changeset merge and approval rules need rebuilding with Sanity drafts, Content Releases, or early-access Workflows.

## Checked

Facts checked against primary sources on 26 December 2026. Where a feature is noted as not documented or not found, it did not appear in the documentation checked.

Primary sources:

- [Sanity Studio license](https://github.com/sanity-io/sanity/blob/main/LICENSE)
- [Self hosting the Content Lake](https://www.sanity.io/answers/is-it-possible-to-self-host-the-content-lake)
- [Sanity pricing](https://www.sanity.io/pricing)
- [Schema types](https://www.sanity.io/docs/studio/schema-types)
- [GROQ introduction](https://www.sanity.io/docs/content-lake/groq-introduction)
- [GraphQL](https://www.sanity.io/docs/content-lake/graphql)
- [Drafts and versions](https://www.sanity.io/docs/content-lake/drafts-and-versions)
- [Content Releases](https://www.sanity.io/docs/user-guides/content-releases)
- [Localization](https://www.sanity.io/docs/studio/localization)
- [Assets](https://www.sanity.io/docs/content-lake/assets)
- [CLI](https://www.sanity.io/docs/apis-and-sdks/cli)
- [MCP server](https://www.sanity.io/docs/ai/mcp-server)
- [Workflows](https://www.sanity.io/docs/workflows)
- [Changelog](https://www.sanity.io/docs/changelog?product=c91b88aa-f3eb-481f-879a-8a1cebc1297c)
