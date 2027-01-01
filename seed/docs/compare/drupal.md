Drupal is a stable, open-source PHP CMS built on entities, bundles, and a large ecosystem of contributed modules.

## How Drupal works

Drupal is licensed under GPL-2.0 or later. You can self-host it or run it on Acquia Cloud Platform on annual tiers (prices are not published). Drupal runs on PHP and supports MySQL, MariaDB, PostgreSQL, and SQLite. Because Aronia supports only PostgreSQL and [SQLite](aronia:$sqlite), Drupal fits teams already standardized on MySQL or MariaDB.

Content types in Drupal are bundles on entity types. Fields are added in the admin through Field UI, and configuration is stored as YAML, so schema work spans PHP code, YAML config, and the admin UI. JSON:API is built into core, while GraphQL comes from a contributed module.

Aronia runs on ASP.NET Core with PostgreSQL or a SQLite file, defines content types as C# records with generated TypeScript ([Content model](aronia:$content-model)), and renders with [Razor](aronia:$razor-sites) or serves [headless front ends](aronia:$headless) through the [Query API](aronia:$query-api) and read-only [GraphQL](aronia:$graphql). One [operation catalog](aronia:$apis) backs the admin, [Authoring API](aronia:$authoring-api), CLI, and MCP. Aronia is a younger project with no managed hosting or module marketplace, while Drupal has decades of production history and a large contributed module catalog.

## Editing, drafts and review

Drupal includes revisions and Content Moderation in core. Content Moderation attaches a workflow to a bundle and enforces a new revision on every save. Scheduled publishing is not in core and comes from contributed modules such as Scheduler.

Aronia's [entry editor](aronia:$admin-editor) includes [live preview with click-to-edit](aronia:$preview), a shared draft, and isolated [changesets](aronia:$changesets) that publish atomically with field-level merge, built-in scheduling, and [human review](aronia:$admin-review). Approval can be required (on by default for agent publishing in production). See [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

`dr` is core's new experimental CLI (11.4.0); Drush is the older tool it will gradually replace. MCP support comes from a contributed MCP Server module that is in beta, with no stable release or first-party MCP server listed.

The [Authoring API](aronia:$authoring-api) and its OpenAPI projection come from Aronia's operation catalog ([Agents](aronia:$agents)). [CLI](aronia:$cli) verbs are curated wrappers plus generic `aronia op`, and both [MCP tools](aronia:$mcp-tools) servers add hand-written composite tools alongside the catalog's `[McpTool]` subset. Rule and permission changes apply through the shared executor. Agent writes land in an isolated changeset by default and do not touch live content until published.

## What they have in common

Both are open-source and self-hostable on a database you control, and both keep one entry addressable across multiple languages (Drupal via code or config locales; Aronia via locales on variants, see [Localization](aronia:$localization)).

## If you use Drupal today

Neither system has a built-in importer or exporter for the other.

Moving from Drupal to Aronia means exporting content through JSON:API, mapping bundles and fields to C# records, replacing YAML configuration with code, and rebuilding Revisions and Content Moderation as changesets. Drupal's contributed GraphQL module becomes Aronia's read-only GraphQL. See [Import content](aronia:$import-content).

Moving from Aronia to Drupal means turning C# records into entities and bundles and rebuilding Razor templates separately. Aronia's field-level changesets have no direct equivalent in Drupal revisions and Content Moderation.

## Checked

Facts checked against primary sources on 26 December 2026. Where a feature is noted as not documented or not found, it did not appear in the documentation checked.

Primary sources:

- [Drupal licensing](https://www.drupal.org/about/licensing)
- [Drupal system requirements](https://www.drupal.org/docs/getting-started/system-requirements/overview)
- [Drupal JSON:API](https://www.drupal.org/docs/core-modules-and-themes/core-modules/jsonapi-module)
- [Drupal Content Moderation](https://api.drupal.org/api/drupal/core!modules!content_moderation!help_topics!content_moderation.configuring_workflows.html.twig/11.x)
- [Drupal GraphQL module](https://www.drupal.org/project/graphql)
- [Drupal Scheduler module](https://www.drupal.org/project/scheduler)
- [Drupal MCP Server module](https://www.drupal.org/project/mcp_server)
- [Drush usage](https://www.drush.org/15.x/usage/)
- [Acquia Cloud Platform](https://www.acquia.com/products/drupal-cloud/cloud-platform)
