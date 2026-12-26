Contentful is a proprietary, hosted headless CMS. Checked against pricing, developer, CLI, and MCP docs current on 26 December 2026. Aronia is in preview at version 0.1.0-preview.23.

## How Contentful works

Contentful runs a proprietary platform, and no self-hosted server was found in the documentation checked.

Contentful is SaaS only, with spaces and environments separating content. EU data residency is listed for Enterprise.

The backend language and database were not found in the documentation checked. The local MCP server runs on Node.js. Contentful has no database choice.

Contentful uses a UI-first model, and teams build content types and fields in the web app, which has validation and a visual modeler.

Contentful has a Content Management API, a Delivery API for published content, a Preview API for unpublished content, a Sync API, a generated GraphQL Content API, an Image API, and webhooks. Updates use optimistic locking. The Management API does not merge partial updates, so clients fetch, change, and resubmit the full resource.

Aronia defines content types as C# records and generates typed TypeScript from them, runs on ASP.NET Core .NET 10 with Postgres 18 or a SQLite file, and offers a Query API and read-only GraphQL. See [Content model](aronia:$content-model), [Query API](aronia:$query-api), [GraphQL](aronia:$graphql), and [SQLite](aronia:$sqlite).

Locales are space settings, and every field can localize. Locale counts vary by plan.

## Editing, drafts and review

The editor has rich text and Markdown editors, live preview, comments, and tasks. Contentful Studio adds visual page assembly on Enterprise-compatible plans.

Entries have drafts, published snapshots, and version history. Scheduled publishing starts on Lite.

Workflows are limited by space type. Localized workflows and locale-based publishing are Enterprise only.

Roles, environments, workflows, scheduled publishing, and audit tools sit on higher tiers.

Aronia has a shared draft and changesets with field-level patches, and a publish applies only the fields a writer changed. Changesets preview together and publish atomically. Approval can be required, by default only for agent publishing in production. See [Changesets](aronia:$changesets) and [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Contentful ships a first-party CLI and a remote MCP server. The remote server uses OAuth, and tool gating works per space and per environment.

Contentful also ships a local MCP server. Its tools cover entries, content types, assets, and releases, plus AI Actions, which are configurable LLM instructions.

A separate approval step for agent writes and a draft-only rule for the local server were not found in the documentation checked.

Aronia puts one operation catalog behind the admin, the Authoring API, the CLI, and MCP. Agent edits land in an isolated changeset by default, not in the shared draft or live content. See [Agents](aronia:$agents), [CLI](aronia:$cli), and [MCP tools](aronia:$mcp-tools).

## What they have in common

Both systems keep drafts and version history and ship a first-party CLI and MCP server. Both support locales, scheduling, and webhooks.

Contentful builds types in the UI and limits workflows by space type, while Aronia defines types as C# records. Aronia has no commerce support, no multi-tenant isolation, and no customers or testimonials in the sources checked.

## If you use Contentful today

The points in this section are inference from storage format, schema format, and API shape, not vendor claims.

Moving from Contentful to Aronia looks plausible. Entries, links, locales, and workflow states need a mapping to Aronia records and changesets. No Contentful to Aronia importer was found in the documentation checked.

Moving from Aronia to Contentful means recreating C# records as UI content types and rebuilding changeset approval rules as workflows limited by space type.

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

Absence findings: the backend language, database, a self-hosted server, and a declarative schema file model were not found in the documentation checked. GitHub lists the local MCP server under the MIT license. A vendor claim about a Gartner Magic Quadrant leadership position was not independently verified, so this page does not repeat it. Those findings do not prove that a capability does not exist.
