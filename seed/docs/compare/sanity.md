Sanity is a headless content management system built around Sanity Studio and a hosted Content Lake. This page was checked against Studio v7.1.0, listed in the Sanity changelog on 15 December 2026. The checks ran on 26 December 2026. Aronia is in preview at version 0.1.0-preview.23.

## How Sanity works

Sanity Studio is MIT licensed. The Content Lake backend is closed. Sanity hosts the Content Lake. You can self-host Studio, but you cannot point Studio at a different database.

Sanity stores data as a service. Studio is a React single-page app. You can build and deploy Studio to Sanity hosting or to another host for single-page apps. Content, APIs, real-time updates, and the asset CDN stay on Sanity infrastructure.

Studio, the schema, plugins, and the CLI use TypeScript and JavaScript. The primary sources checked do not disclose the Content Lake server language.

Content Lake is a hosted, real-time JSON document store. It groups content into datasets. Schemas live in Studio configuration. They do not act as database constraints. Sanity offers no Postgres or SQLite option.

Sanity uses a code-first content model. You define document types and fields with defineType and defineField in TypeScript. Plugins can supply schema types. Aronia defines content types as C# records. Code generation turns those records into typed TypeScript. See [Content model](aronia:$content-model).

Sanity uses GROQ as its main query language. The HTTP Query API and @sanity/client expose GROQ. Mutations and patches change documents. You can generate a GraphQL API from the schema with sanity graphql deploy. The Listen API supports real-time subscriptions. Webhooks can use GROQ. Aronia offers a Query API and read-only GraphQL. Its GraphQL API does not accept mutations. See [Query API](aronia:$query-api) and [GraphQL](aronia:$graphql).

## Editing, drafts and review

Sanity Studio has a form editor. It also has Portable Text, custom React field components, real-time multiplayer editing, Presence, comments, tasks, Presentation, and Visual Editing. Free plans include live preview and visual editing.

A document has at most one draft. Content Releases create version documents for grouped changes. You can preview, validate, schedule, and publish a release as a unit. Perspectives return published, draft, raw, or release-stack views.

History and review retention varies by plan. The pricing table lists 3 days on Free, 90 days on Growth, and 365 days on Enterprise. Scheduled drafts are included on Growth. Comments, tasks, complete history, full audit trail, and Content Releases sit behind paid plans in the sources checked.

Workflows are a TypeScript-defined stage and activity system. The system supports human and agent approval. The Studio user guide marks workflows as early access. Treat workflows as early access. Do not treat them as stable.

Aronia has a shared draft and changesets. Drafts store field-level patches. A publish applies only the fields a writer changed. Changesets bundle edits across entries, preview together, and publish atomically. Reviewers approve a changeset before it publishes when approval rules require it. See [Changesets](aronia:$changesets) and [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Sanity ships a first-party CLI. The CLI covers init, build, deploy, dataset and webhook commands, GraphQL deployment, and sanity mcp configure. Sanity also ships a hosted MCP server at https://mcp.sanity.io. The docs checked listed that page as last updated on 23 December 2026. Agents can run GROQ queries, manage releases, and patch documents.

Patches normally go to drafts or release versions. A patch can change published content directly when a document type has liveEdit enabled. If you use liveEdit, an agent patch can reach published content without a draft step.

Sanity also ships Content Agent, AI Assist on Growth, Agent Actions, semantic search, and Sanity Context knowledge bases.

Aronia puts one operation catalog behind the admin, the Authoring API, the CLI, and MCP. The same domain rules apply on every surface. Agent edits land in an isolated changeset by default. They do not touch the shared draft or live content. See [Agents](aronia:$agents), [CLI](aronia:$cli), and [MCP tools](aronia:$mcp-tools).

## Side by side

| Dimension | Aronia | Sanity |
|---|---|---|
| Licence | MPL-2.0 for the whole system. Preview at 0.1.0-preview.23. | Studio is MIT. Content Lake is closed and hosted only by Sanity. |
| Hosting | Self-hosted. You run the host and Postgres 18 or a SQLite file. No managed hosting. | Data is SaaS only. Studio can run on any single-page app host. |
| Runtime | ASP.NET Core on .NET 10. | TypeScript and JavaScript for Studio, schema, plugins, and CLI. Content Lake server language not disclosed. |
| Database | Postgres 18 or a SQLite file. You own the data. | Hosted real-time JSON document store in datasets. No Postgres or SQLite option. |
| Content model | C# records, typed end to end to generated TypeScript. | Code-first TypeScript with defineType and defineField. Plugins add schema types. |
| Delivery | Query API and read-only GraphQL. Razor in process or headless front ends. | GROQ through the HTTP Query API, generated GraphQL, and a Listen API. |
| Editor | Admin entry editor with live preview, rich text, and a media library. | Form editor, Portable Text, custom React fields, Presentation, and Visual Editing. |
| Drafts and review | Shared draft and changesets. Field-level patches, review, approval, and scheduling. | One draft per document. Content Releases group versions. Workflows are early access. |
| Agents | Agents work in isolated changesets. Approval can be required; by default, only for agent publishing in production. | Hosted MCP server. Patches go to drafts, or to published content when liveEdit is enabled. |
| CLI and MCP | First-party CLI and MCP from one operation catalog. | First-party CLI and hosted MCP server at mcp.sanity.io. |
| Localization | Locales and variants per entry part. Fallback chains apply on read. | Unlimited locales on all tiers. Implementation uses plugins such as document internationalization. |
| Media | Assets are entries. Blobs can live in S3 or Azure storage. | Assets are documents in a dataset. Sanity asset CDN serves images with on-the-fly transforms. |

## What Sanity does better

Sanity Studio reached v7.1.0 on 15 December 2026. The changelog shows frequent releases. Aronia is at 0.1.0-preview.23. Aronia has no customers or testimonials in the sources checked.

Sanity supports real-time multiplayer editing. Presence shows who edits a document. Comments and tasks sit in the editor. Aronia uses edit leases for the shared draft. Leases are advisory by default. Aronia does not match that multiplayer model.

Sanity has a plugin marketplace called Sanity Exchange. React field components extend the editor. Aronia has no marketplace.

Sanity runs the data layer for you. Content, APIs, real-time updates, and the asset CDN stay on Sanity infrastructure. Aronia has no managed hosting. You run the host and the database.

Sanity lists prices on its pricing page. Free costs $0 forever. Growth costs $15 per seat per month. Enterprise pricing is custom. This page lists no price for Aronia.

Sanity ships a hosted MCP server with first-party agent docs. Content Agent, AI Assist on Growth, Agent Actions, semantic search, and Sanity Context add hosted AI tooling. Aronia has a smaller JavaScript and React plugin ecosystem.

## What Aronia does better

Aronia self-hosts the whole system, including the database. Sanity locks content in the hosted Content Lake even when Studio runs elsewhere. Aronia uses MPL-2.0 across the whole system.

Aronia uses Postgres 18 or a SQLite file. You control backup, retention, and data location. See [SQLite](aronia:$sqlite) for the file option.

Aronia runs one operation catalog across the admin, the Authoring API, the CLI, and MCP. The same rules and permissions apply on every surface. See [APIs](aronia:$apis).

Changesets merge at field level. A publish applies only the fields a writer changed. Agent edits land in an isolated changeset. A human reviews and approves the changeset before publish when approval rules require it. See [Changesets](aronia:$changesets).

Aronia can render pages in process with Razor. Headless front ends can also read the Query API. See [Headless](aronia:$headless) and [Front ends](aronia:$front-ends).

Aronia has limits that matter. It is in preview at 0.1.0-preview.23. It has no customers or testimonials in the sources checked. It has no managed hosting and no marketplace. Its GraphQL API is read-only. It has no commerce support and no multi-tenant isolation. Its ecosystem is smaller than Sanity's.

## What they have in common

Both systems define the content model in code. Both support headless delivery and preview. Both support scheduling, localization, webhooks, and media handling. Both ship a first-party CLI and a first-party MCP server. Both keep drafts and version history for review.

The storage and review models differ. Sanity uses datasets and Content Releases. Aronia uses Postgres or SQLite and changesets with field-level patches.

## If you use Sanity today

The points in this section are inference. They rest on storage format, schema format, and API shape. They are not vendor claims.

Moving from Sanity to Aronia looks plausible for the JSON content itself. Portable Text, Sanity document types, plugins, GROQ queries, perspectives, and Content Lake history need a remap to C# records and Aronia operations. No Sanity to Aronia importer was found in the sources checked on 26 December 2026.

Moving from Aronia to Sanity means re-expressing C# records as TypeScript schemas. Razor or headless front ends need a rebuild against GROQ or GraphQL. Changeset merge and approval rules need a rebuild in Sanity drafts, releases, or early access workflows.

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

Absence findings: the Content Lake server language was not disclosed in the primary sources checked. No Sanity to Aronia importer was found in the sources checked on 26 December 2026. Those findings do not prove that a capability does not exist.
