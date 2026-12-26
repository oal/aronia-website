Drupal is an open source PHP CMS built on entities and bundles. This page compares Drupal 11.4.15 with Aronia. Aronia is in preview at 0.1.0-preview.23, and Drupal 11.4.15 is a released version.

## How Drupal works

### Licence and hosting

Drupal is GPL-2.0 or later. You can self host it or use Acquia Cloud Platform on annual tiers. Public prices for those tiers were not found in the documentation checked.

### Runtime and database

Drupal runs on PHP. It supports MySQL, MariaDB, PostgreSQL, or SQLite. Aronia supports fewer database types, so Drupal fits a shop that already runs MySQL or MariaDB.

### Content model and delivery

Content types are bundles on entity types, with fields added in the admin. Configuration is stored as YAML. Schema work spans code, YAML, and Field UI.

JSON:API is in core. GraphQL comes from a contributed module, not from core.

### Aronia

Aronia runs on ASP.NET Core on .NET 10 and uses PostgreSQL 18 or a SQLite file. Content types are C# records with generated TypeScript, per [Content model](aronia:$content-model). Aronia renders with Razor or serves a headless front end, per [Headless front ends](aronia:$headless).

One operation catalog backs the admin, the Authoring API, the CLI, and MCP, per [APIs](aronia:$apis). Aronia has no managed hosting and no marketplace. GraphQL in Aronia is read-only.

Aronia is in preview, so its API, admin, or content model can change before a stable release. The site lists no customers or testimonials. Drupal has a longer public history and a larger contributed module set.

## Editing, drafts and review

Drupal has revisions and Content Moderation in core. Content Moderation attaches a workflow to a bundle and enforces a new revision on save. Drupal is stronger than Aronia here, because the moderation workflow ships in core.

Scheduled publishing was found only in secondary sources for the checks on this page. The checks did not verify scheduled publishing in core.

Aronia has a shared draft and isolated changesets that publish atomically with field-level merge, per [Changesets](aronia:$changesets). Aronia supports scheduling and human review, and approval can be required, by default only for agent publishing in production, per [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Drupal lists Drush. MCP support comes from a contributed module in beta, with no stable release found in the documentation checked. A first-party MCP server was not found in the documentation checked.

Aronia generates CLI verbs and MCP tools from the operation catalog, per [Agents](aronia:$agents) and [MCP tools](aronia:$mcp-tools). Agent writes land in an isolated changeset by default, and approval can be required, by default only for agent publishing in production. Agent writes do not touch live content.

A rule or permission change in that catalog lands on the admin, the Authoring API, the CLI, and MCP at the same time.

## What they have in common

Both systems are open source and self-hostable on a database you control. Both separate unpublished work from live content, in revisions and moderation in Drupal and in changesets in Aronia.

Localization differs in where it lives. Drupal defines locales in code or config. Aronia uses locales on variants, per [Localization](aronia:$localization). Both approaches keep one entry addressable in more than one language.

## If you use Drupal today

The migration pain below is inference. No vendor importer or exporter between Drupal and Aronia was verified for this page.

Moving from Drupal to Aronia is high pain by inference. You would export through JSON:API, map bundles and fields to C# records, and rebuild YAML configuration as code. Revisions and Content Moderation would need a rebuild as changesets, and the contributed GraphQL module would become read-only GraphQL in Aronia.

Moving from Aronia to Drupal is high pain by inference. C# records become entities and bundles, Razor templates become a separate front end, and changesets have no direct equivalent in revisions and Content Moderation.

## Checked

Version checked: Drupal 11.4.15. Date checked: 26 December 2026. Aronia baseline: 0.1.0-preview.23.

Absence findings, not proof that a feature does not exist:

- A first-party MCP server was not found in the documentation checked.
- A stable release of the contributed MCP module was not found in the documentation checked.
- Scheduled publishing in core was not found in the documentation checked.
- Public prices for Acquia Cloud Platform tiers were not found in the documentation checked.
