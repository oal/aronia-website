Contentful is a proprietary, hosted headless content management system. This page was checked against the Contentful pricing page, developer docs,
CLI docs, and MCP docs current on 26 December 2026. The primary sources checked give no single platform version number. Aronia is in preview at version 0.1.0-preview.23.

## How Contentful works

Contentful runs a proprietary platform. The primary sources checked show no self-hosted Contentful server. The local MCP server is a separate
open-source repository. GitHub lists that repository under the MIT license.

Contentful is SaaS only. Spaces and environments separate content. Global and EU MCP endpoints are documented. EU data residency is listed for Enterprise.

The primary sources checked do not disclose the backend language or the database. Client libraries exist in multiple languages. The local MCP server runs on
Node.js. Contentful stores data in a hosted, proprietary system. It offers no database choice.

Contentful uses a UI-first content model. Teams build content types and fields in the web app. The app also has validation and a visual modeler. The CLI can
manage content and run migration scripts. The primary docs checked do not verify a declarative schema file model.

Contentful has a Content Management API at https://api.contentful.com for read and write operations. It also has a Content Delivery API for published content,
a Content Preview API for unpublished content, a Sync API, a generated GraphQL Content API, an Image API, and webhooks. Updates use optimistic locking with
X-Contentful-Version. The Content Management API does not merge partial updates. Clients fetch a resource, change it, and submit the full resource.

Aronia defines content types as C# records. Code generation turns those records into typed TypeScript. Aronia runs on Postgres 18 or a SQLite file. It offers a
Query API and read-only GraphQL. See [Content model](aronia:$content-model), [Query API](aronia:$query-api), and [GraphQL](aronia:$graphql).

## Editing, drafts and review

The editor is a structured form editor in the web app. It has rich text and Markdown editors, live preview, presence, comments, and tasks. Contentful Studio
adds visual page assembly on Enterprise-compatible plans.

Entries have drafts, published snapshots, version history, diffing, and restore. Scheduled publishing is included on Lite.

Workflows are limited by space type. Starter Spaces have no workflows. Lite Spaces support up to 5 workflows. Localized workflows and locale-based publishing
are Enterprise only.

Aronia has a shared draft and changesets. Drafts store field-level patches. A publish applies only the fields a writer changed. Changesets bundle edits across
entries, preview together, and publish atomically. Reviewers approve a changeset before it publishes when approval rules require it. See
[Changesets](aronia:$changesets) and [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Contentful ships a first-party contentful-cli. It also ships a remote MCP server at https://mcp.contentful.com/mcp and an EU equivalent. The remote server uses
OAuth. Tool gating works per space and per environment through a Marketplace app.

Contentful also ships a local MCP server. You run it with npx @contentful/mcp-server. It uses a Management API personal access token. MCP tools cover entries,
content types, assets, releases, locales, taxonomy, and AI Actions. AI Actions are configurable LLM instructions. The pricing table lists quotas for AI Actions
on Enterprise plans.

The sources checked describe OAuth and per-space and per-environment gating for the remote server. They do not state a separate approval step for agent writes.
The local server uses a personal access token. The sources checked do not state a draft-only rule for its writes.

Aronia puts one operation catalog behind the admin, the Authoring API, the CLI, and MCP. The same domain rules apply on every surface. Agent edits land in an
isolated changeset by default. They do not touch the shared draft or live content. See [Agents](aronia:$agents), [CLI](aronia:$cli), and
[MCP tools](aronia:$mcp-tools).

## Side by side

| Dimension | Aronia | Contentful |
|---|---|---|
| Licence | MPL-2.0 for the whole system. Preview at 0.1.0-preview.23. | Proprietary platform. Local MCP server is MIT. No self-hosted server found. |
| Hosting | Self-hosted. You run the host and Postgres 18 or a SQLite file. No managed hosting. | SaaS only. Spaces and environments separate content. |
| Runtime | ASP.NET Core on .NET 10. | Backend language not disclosed. Client libraries in multiple languages. Local MCP runs on Node.js. |
| Database | Postgres 18 or a SQLite file. You own the data. | Hosted and proprietary. No database choice. |
| Content model | C# records, typed end to end to generated TypeScript. | UI-first in the web app, with validation and a visual modeler. Declarative schema file model not verified. |
| Delivery | Query API and read-only GraphQL. Razor in process or headless front ends. | Content Delivery, Preview, and Sync APIs, generated GraphQL, and an Image API. |
| Editor | Admin entry editor with live preview, rich text, and a media library. | Web app form editor with rich text, Markdown, presence, comments, and tasks. Studio adds visual assembly on Enterprise-compatible plans. |
| Drafts and review | Shared draft and changesets. Field-level patches, review, approval, and scheduling. | Drafts, published snapshots, version history, diffing, and restore. Workflows are limited by space type. |
| Agents | Agents work in isolated changesets. Approval can be required; by default, only for agent publishing in production. | Remote MCP with OAuth and per-space and per-environment gating. Local MCP uses a personal access token. |
| CLI and MCP | First-party CLI and MCP from one operation catalog. | First-party contentful-cli, plus remote and local MCP servers. |
| Localization | Locales and variants per entry part. Fallback chains apply on read. | Locales are space settings. Every field can localize. Free has 2 locales, Lite has 3, Enterprise is custom. |
| Media | Assets are entries. Blobs can live in S3 or Azure storage. | Assets go through create, process, and publish steps. Images use the images.ctfassets.net CDN with query transforms. Free uploads up to 50 MB, Lite and Enterprise up to 1000 MB. |

## What Contentful does better

Contentful has enterprise governance that Aronia does not match. Roles, environments, workflows, scheduled publishing, and audit tools sit on higher tiers.
Aronia is at 0.1.0-preview.23 and has no customers or testimonials in the sources checked.

Contentful builds the content model in the UI. A visual modeler lowers developer work for non-technical teams. Aronia requires C# records and a build.

Contentful has a large App Framework and Marketplace. Aronia has no marketplace. Aronia also has a smaller ecosystem.

Contentful lists prices on its pricing page. Free costs $0 forever. Lite costs $300 per month. A Lite Space add-on costs $850 per month. Enterprise pricing is
custom. This page lists no price for Aronia.

Contentful runs the platform for you. You do not run a host or a database. Enterprise adds EU data residency. Aronia has no managed hosting.

The remote MCP server gates tools per space and per environment through a Marketplace app. That gating is more access controlled than a bare token model.
Aronia gates agent work with isolated changesets and approval rules.

## What Aronia does better

Aronia self-hosts the whole system, including the database. Contentful locks content in a proprietary SaaS layer. Aronia uses MPL-2.0 across the whole system.
See [Security](aronia:$security) for identity and access rules.

Aronia uses Postgres 18 or a SQLite file. You control backup, retention, and data location. See [SQLite](aronia:$sqlite) for the file option.

Aronia runs one operation catalog across the admin, the Authoring API, the CLI, and MCP. The same rules and permissions apply on every surface. See
[APIs](aronia:$apis).

Changesets merge at field level. A publish applies only the fields a writer changed. Contentful updates use optimistic locking and full resource submission.
Agent edits in Aronia land in an isolated changeset. A human reviews and approves the changeset before publish when approval rules require it. See
[Changesets](aronia:$changesets).

Aronia can render pages in process with Razor. Headless front ends can also read the Query API. See [Headless](aronia:$headless) and
[Front ends](aronia:$front-ends).

Aronia has limits that matter. It is in preview at 0.1.0-preview.23. It has no customers or testimonials in the sources checked. It has no managed hosting and
no marketplace. Its GraphQL API is read-only. It has no commerce support and no multi-tenant isolation. Its ecosystem is smaller than Contentful's.

## What they have in common

Both systems keep drafts and version history. Both support locales, scheduling, webhooks, and media handling. Both deliver content headless and ship a
first-party CLI and a first-party MCP server.

The modelling and review models differ. Contentful builds types in the UI and limits workflows by space type. Aronia defines types as C# records and reviews
work in changesets.

## If you use Contentful today

The points in this section are inference. They rest on storage format, schema format, and API shape. They are not vendor claims.

Moving from Contentful to Aronia looks plausible for the JSON content itself. Entries, links, locales, rich text, assets, environments, and workflow states need
a mapping to Aronia records and changesets. The UI-defined model has no direct code artifact to import. No Contentful to Aronia importer was verified in the
sources checked.

Moving from Aronia to Contentful means recreating C# records as UI content types. Changeset approval rules need a rebuild as Contentful workflows. Those
workflows are limited by space type.

## Checked

Checked on 26 December 2026. No single platform version number appeared in the primary sources checked for Contentful. Aronia version checked:
0.1.0-preview.23.

Primary sources:

- [Contentful pricing](https://www.contentful.com/pricing/)
- [Usage limits](https://www.contentful.com/help/usage-limits-august-2026/)
- [Content Management API](https://www.contentful.com/developers/docs/references/content-management-api/overview/)
- [Developer docs](https://www.contentful.com/developers/docs/)
- [CLI](https://www.contentful.com/developers/docs/tools/cli/)
- [MCP server](https://www.contentful.com/developers/docs/tools/mcp-server/)
- [Local MCP server](https://github.com/contentful/contentful-mcp-server)
- [Assets](https://www.contentful.com/developers/docs/references/content-management-api/assets/)
- [AI Actions](https://www.contentful.com/developers/docs/references/content-management-api/ai-actions/)

Absence findings: the backend language and database were not disclosed in the primary sources checked. No self-hosted Contentful server was found. A declarative
schema file model was not verified from the primary docs checked. GitHub lists the local MCP server repository under the MIT license. A vendor claim about a Gartner Magic Quadrant leadership position was not independently verified, so this page does not repeat it. Those
findings do not prove that a capability does not exist.
