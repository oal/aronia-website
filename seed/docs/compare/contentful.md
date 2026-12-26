Contentful is a proprietary, hosted headless content management system. Checked against the pricing page, developer docs, CLI docs, and MCP docs current on 26 December 2026. The primary sources checked give no single platform version number. Aronia is in preview at version 0.1.0-preview.23.

## How Contentful works

Contentful runs a proprietary platform. No self-hosted Contentful server was found in the documentation checked. The local MCP server is a separate open-source repository. GitHub lists that repository under the MIT license.

Contentful is SaaS only. Spaces and environments separate content. Global and EU MCP endpoints are documented. EU data residency is listed for Enterprise.

The backend language and the database were not found in the documentation checked. Client libraries exist in multiple languages. The local MCP server runs on Node.js. Contentful stores data in a hosted, proprietary system with no database choice.

Contentful uses a UI-first content model. Teams build content types and fields in the web app. The app has validation and a visual modeler. The CLI can manage content and run migration scripts. A declarative schema file model was not found in the documentation checked.

Contentful has a Content Management API at https://api.contentful.com for read and write operations. It also has a Content Delivery API for published content, a Content Preview API for unpublished content, a Sync API, a generated GraphQL Content API, an Image API, and webhooks. Updates use optimistic locking with X-Contentful-Version. The Content Management API does not merge partial updates. Clients fetch a resource, change it, and submit the full resource.

Aronia defines content types as C# records. Code generation turns those records into typed TypeScript. Aronia runs on Postgres 18 or a SQLite file. You control backup, retention, and data location. It offers a Query API and read-only GraphQL. Razor rendering and headless front ends are also available. See [Content model](aronia:$content-model), [Query API](aronia:$query-api), [GraphQL](aronia:$graphql), and [SQLite](aronia:$sqlite).

Locales are space settings. Every field can localize. Free has 2 locales, Lite has 3, and Enterprise is custom. Aronia has locales and variants per entry part. Fallback chains apply on read.

Assets go through create, process, and publish steps. Images use the images.ctfassets.net CDN with query transforms. Free uploads go up to 50 MB, Lite and Enterprise up to 1000 MB. Aronia assets are entries. Blobs can live in S3 or Azure storage.

## Editing, drafts and review

The editor is a structured form editor in the web app. It has rich text and Markdown editors, live preview, presence, comments, and tasks. Contentful Studio adds visual page assembly on Enterprise-compatible plans.

Entries have drafts, published snapshots, version history, diffing, and restore. Scheduled publishing is included on Lite.

Workflows are limited by space type. Starter Spaces have no workflows. Lite Spaces support up to 5 workflows. Localized workflows and locale-based publishing are Enterprise only.

Enterprise governance sits on higher tiers. Roles, environments, workflows, scheduled publishing, and audit tools sit on higher tiers.

Aronia has a shared draft and changesets. Drafts store field-level patches. A publish applies only the fields a writer changed. Changesets bundle edits across entries, preview together, and publish atomically. Reviewers approve a changeset before it publishes when approval rules require it. See [Changesets](aronia:$changesets) and [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Contentful ships a first-party contentful-cli. It also ships a remote MCP server at https://mcp.contentful.com/mcp and an EU equivalent. The remote server uses OAuth. Tool gating works per space and per environment through a Marketplace app.

Contentful also ships a local MCP server. You run it with npx @contentful/mcp-server. It uses a Management API personal access token. MCP tools cover entries, content types, assets, releases, locales, taxonomy, and AI Actions. AI Actions are configurable LLM instructions. The pricing table lists quotas for AI Actions on Enterprise plans.

A separate approval step for agent writes was not found in the documentation checked. A draft-only rule for the local server was not found in the documentation checked.

Aronia puts one operation catalog behind the admin, the Authoring API, the CLI, and MCP. The same domain rules apply on every surface. Agent edits land in an isolated changeset by default. They do not touch the shared draft or live content. See [Agents](aronia:$agents), [CLI](aronia:$cli), and [MCP tools](aronia:$mcp-tools).

## What they have in common

Both systems keep drafts and version history. Both support locales, scheduling, webhooks, and media handling. Both deliver content headless and ship a first-party CLI and a first-party MCP server.

The modelling and review models differ. Contentful builds types in the UI and limits workflows by space type. Aronia defines types as C# records and reviews work in changesets. Aronia has no commerce support and no multi-tenant isolation in the sources checked. It also has no customers or testimonials in the sources checked.

## If you use Contentful today

The points in this section are inference. They rest on storage format, schema format, and API shape. They are not vendor claims.

Moving from Contentful to Aronia looks plausible for the JSON content itself. Entries, links, locales, rich text, assets, environments, and workflow states need a mapping to Aronia records and changesets. The UI-defined model has no direct code artifact to import. No Contentful to Aronia importer was found in the documentation checked.

Moving from Aronia to Contentful means recreating C# records as UI content types. Changeset approval rules need a rebuild as Contentful workflows. Those workflows are limited by space type.

## Checked

Checked on 26 December 2026. No single platform version number appeared in the primary sources checked for Contentful. Aronia version checked: 0.1.0-preview.23.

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

Absence findings: the backend language and database were not found in the documentation checked. No self-hosted Contentful server was found in the documentation checked. A declarative schema file model was not found in the documentation checked. GitHub lists the local MCP server repository under the MIT license. A vendor claim about a Gartner Magic Quadrant leadership position was not independently verified, so this page does not repeat it. Those findings do not prove that a capability does not exist.
