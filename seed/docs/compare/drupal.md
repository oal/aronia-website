Drupal is an open source PHP CMS built on entities and bundles. This page compares Drupal with Aronia. Aronia is in preview. Drupal is a stable release.

## How Drupal works

### Licence and hosting

Drupal is GPL-2.0 or later. You can self host it or use Acquia Cloud Platform on annual tiers. Public prices for those tiers were not found in the documentation checked.

### Runtime and database

Drupal runs on PHP. It supports MySQL, MariaDB, PostgreSQL, or SQLite. Aronia supports fewer database types, so Drupal fits a shop that already runs MySQL or MariaDB.

### Content model and delivery

Content types are bundles on entity types. Fields are added in the admin through Field UI. Configuration is stored as YAML. Schema work spans code, YAML, and Field UI.

JSON:API is in core. GraphQL comes from a contributed module, not from core.

### Aronia

Aronia runs on ASP.NET Core on .NET and uses PostgreSQL or a SQLite file. Content types are C# records with generated TypeScript, per [Content model](aronia:$content-model). Aronia renders with Razor or serves a headless front end, per [Headless front ends](aronia:$headless).

One operation catalog backs the admin, the Authoring API, the CLI, and MCP, per [APIs](aronia:$apis). Aronia has no managed hosting and no marketplace. GraphQL in Aronia is read-only.

Aronia is in preview, so its API, admin, or content model can change before a stable release. The site lists no customers or testimonials. Drupal has a longer public history and a larger contributed module set.

## Editing, drafts and review

Drupal has revisions and Content Moderation in core. Content Moderation attaches a workflow to a bundle and enforces a new revision on save. Drupal is stronger than Aronia here, because the moderation workflow ships in core.

Scheduled publishing comes from contributed modules, such as Scheduler. Scheduled publishing in core was not found in the documentation checked.

Aronia has a shared draft and isolated changesets that publish atomically with field-level merge, per [Changesets](aronia:$changesets). Aronia supports scheduling and human review, and approval can be required, by default only for agent publishing in production, per [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Drupal includes a `dr` command line tool in core. Drush builds on the `dr` command line tool in core. MCP support comes from the contributed MCP Server module, in beta. No stable release was found in the documentation checked. A first-party MCP server was not found in the documentation checked.

Aronia generates CLI verbs and MCP tools from the operation catalog, per [Agents](aronia:$agents) and [MCP tools](aronia:$mcp-tools). Agent writes land in an isolated changeset by default, and approval can be required, by default only for agent publishing in production. Agent writes do not touch live content.

A rule or permission change in that catalog lands on the admin, the Authoring API, the CLI, and MCP at the same time.

## What they have in common

Both systems are open source and self-hostable on a database you control. Both separate unpublished work from live content, in revisions and moderation in Drupal and in changesets in Aronia.

Localization differs in where it lives. Drupal defines locales in code or config. Aronia uses locales on variants, per [Localization](aronia:$localization). Both approaches keep one entry addressable in more than one language.

## If you use Drupal today

Moving from Drupal to Aronia means exporting through JSON:API, mapping bundles and fields to C# records, rebuilding YAML configuration as code, and rebuilding Revisions and Content Moderation as changesets. The contributed GraphQL module becomes read-only GraphQL. Drupal and Aronia have no importer or exporter.

Moving from Aronia to Drupal means turning C# records into entities and bundles and rebuilding Razor templates separately. Changesets have no direct equivalent in revisions and Content Moderation.

## Checked

Checked 26 December 2026 against primary sources.
Absence findings mean the feature was not in the documentation checked.
