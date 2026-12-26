Sanity is a headless content management system built around Sanity Studio and a hosted Content Lake. Checked against Studio v7.1.0 on 26 December 2026. Aronia is in preview at version 0.1.0-preview.23.

## How Sanity works

Sanity Studio is MIT licensed. The Content Lake backend is closed and hosted by Sanity. Studio can be self-hosted. Studio cannot point at a different database.

Studio, the schema, plugins, and the CLI use TypeScript and JavaScript. Content Lake is a hosted, real-time JSON document store in datasets. Schemas do not act as database constraints. Sanity offers no Postgres or SQLite option.

Sanity uses a code-first model in TypeScript. Helpers include `defineType` and `defineField`. Plugins can supply schema types. Aronia defines content types as C# records and generates typed TypeScript from them. See [Content model](aronia:$content-model).

Sanity queries content with GROQ through the HTTP Query API. Mutations and patches change documents. A GraphQL API can be generated from the schema. The Listen API streams events when matching documents change. Aronia offers a Query API and read-only GraphQL with no mutations, plus Razor rendering or headless front ends. See [Query API](aronia:$query-api), [GraphQL](aronia:$graphql), [Headless](aronia:$headless), and [Front ends](aronia:$front-ends).

Aronia runs on ASP.NET Core .NET 10 with PostgreSQL or a SQLite file. You control backup, retention, and data location. See [SQLite](aronia:$sqlite). Aronia has no commerce support and no multi-tenant isolation. No customers or testimonials were found in the sources checked.

## Editing, drafts and review

Studio has a form editor, Portable Text, custom field components, multiplayer editing, comments, tasks, and Visual Editing. Free plans include live preview and visual editing.

A document has at most one draft. Content Releases group changes in version documents. A release can be previewed, validated, scheduled, and published as a unit.

Review Changes for drafts keeps 3 days on Free, 90 days on Growth, and 365 days on Enterprise. Comments and tasks require Growth or Enterprise. Complete history, a full audit trail, and Content Releases require Enterprise.

Workflows use TypeScript definitions. People, agents, and applications fire the same actions. Workflows is in early access, not stable.

Aronia has a shared draft and changesets with field-level patches. A publish applies only the fields a writer changed. Changesets preview together and publish atomically. Approval can be required, by default only for agent publishing in production. See [Changesets](aronia:$changesets) and [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Sanity ships a first-party CLI and a hosted MCP server. Agents can run GROQ queries and patch documents. Patches normally go to drafts or release versions. Outside a release, a patch can change published content directly if the document type has `liveEdit` enabled.

Sanity also ships Content Agent, AI Assist, Agent Actions, semantic search, and Sanity Context. Aronia has a smaller plugin ecosystem in the sources checked.

Aronia puts one operation catalog behind the admin, the Authoring API, the CLI, and MCP. Agent edits land in an isolated changeset by default, not in the shared draft or live content. See [Agents](aronia:$agents), [CLI](aronia:$cli), and [MCP tools](aronia:$mcp-tools).

## What they have in common

Both systems define the content model in code and deliver headless. Both support preview, scheduling, localization, webhooks, and media handling. Both ship a first-party CLI and an MCP server. Both keep drafts and version history.

Sanity uses datasets and Content Releases, while Aronia uses Postgres or SQLite and changesets with field-level patches.

## If you use Sanity today

Moving from Sanity to Aronia means exporting JSON content and remapping Portable Text, document types, plugins, GROQ queries, and Content Lake history to C# records and Aronia operations. No importer was found in the documentation checked.

Moving from Aronia to Sanity means re-expressing C# records as TypeScript schemas and rebuilding Razor or headless front ends against GROQ or GraphQL. Changeset merge and approval rules need rebuilding in Sanity drafts, releases, or early access workflows.

## Checked

Checked on 26 December 2026. Sanity version checked: Studio v7.1.0, listed in the changelog on 15 December 2026. Aronia version checked: 0.1.0-preview.23.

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

Absence findings: the Content Lake server language was not found in the documentation checked. No Sanity to Aronia importer was found in the documentation checked on 26 December 2026. Those findings do not prove that a capability does not exist.
