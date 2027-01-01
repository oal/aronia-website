Directus is a database-first CMS and data platform on Node.js that generates REST and GraphQL APIs from an existing SQL database.

## How Directus works

Directus is source-available under MSCL-1.0-GPL, with each version converting to GPL-3.0 on its fourth anniversary. You can self-host it or use Directus Cloud. Commercial tiers cap seats and collections: Core allows 3 seats and 25 collections, and Team allows 10 seats and 50 collections. Aronia is licensed under MPL-2.0 across the whole system with no seat or collection caps, and has no managed hosting or marketplace.

Directus runs on Node.js and supports PostgreSQL, MySQL, MariaDB, SQLite, SQL Server, OracleDB, and CockroachDB. Aronia runs on ASP.NET Core and supports PostgreSQL or a [SQLite](aronia:$sqlite) file only, so teams standardized on SQL Server or OracleDB would need a database change to adopt Aronia.

In Directus Data Studio, the Data Model introspects existing SQL tables and layers metadata for collections, fields, and relationships on top. You can take schema snapshots as JSON or YAML, and Environment Sync writes schema and configuration to JSON files for promotion across instances. REST, read/write GraphQL, and realtime WebSockets are generated directly from the database.

Aronia defines content types as C# records with generated TypeScript ([Content model](aronia:$content-model)), rather than introspecting a database schema. It renders in process with [Razor](aronia:$razor-sites) or serves [headless front ends](aronia:$headless) through the [Query API](aronia:$query-api) and read-only [GraphQL](aronia:$graphql), which run on one query engine. The admin, [Authoring API](aronia:$authoring-api), [CLI](aronia:$cli), and [MCP tools](aronia:$mcp-tools) are mapped onto one [operation catalog](aronia:$apis).

## Editing, drafts and review

Directus enables Content Versioning per collection, with revisions for side-by-side comparison and revert.

The documentation checked does not include built-in multi-stage approval or field-level merge; instead, the docs show how to model approval stages with a status field and role permissions.

Aronia's [entry editor](aronia:$admin-editor) includes [live preview with click-to-edit](aronia:$preview), a shared draft, and isolated [changesets](aronia:$changesets) that publish atomically with field-level merge, scheduling, and [human review](aronia:$admin-review). Approval can be required (on by default for agent publishing in production). See [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Directus includes a native MCP server (disabled by default) and a CLI for Environment Sync. The MCP server runs as the connecting user under that user's permissions, and the docs recommend a dedicated service user. The built-in AI Assistant also operates on the live instance under the current user's permissions, with tool approval required by default.

Operations are defined once in Aronia's operation catalog ([Agents](aronia:$agents)). Curated [CLI](aronia:$cli) verbs and the `[McpTool]`-marked [MCP tools](aronia:$mcp-tools) are mapped onto that catalog, with hand-written MCP composites and CLI-only stdio tools alongside them. All of them run through the same executor, so rule and permission changes apply across the admin, [Authoring API](aronia:$authoring-api), CLI, and MCP. Agent writes land in an isolated changeset by default and do not touch live content until published.

## What they have in common

Both are self-hostable, support PostgreSQL and SQLite, keep revision history, and ship first-party MCP servers. Their [environment sync](aronia:$sync) covers different things: Directus syncs schema and configuration files, while Aronia syncs published content between environments as a changeset.

## If you use Directus today

Neither system has a built-in importer for the other.

Moving from Directus to Aronia means exporting collections, fields, and relationships and rewriting them as C# records. Schema snapshots and Environment Sync files become code, per-collection versions become changesets, and Directus's generated REST and GraphQL become Aronia's Query API and read-only GraphQL. See [Import content](aronia:$import-content).

Moving from Aronia to Directus means recreating C# records as collections in Data Studio, replacing Razor templates with a separate front end, and adapting changeset workflows to per-collection versions.

## Checked

Facts checked against primary sources on 26 December 2026. Where a feature is noted as not documented or not found, it did not appear in the documentation checked.

Primary sources:

- [Directus GitHub repository](https://github.com/directus/directus)
- [Directus licence](https://github.com/directus/directus/blob/main/license)
- [Directus documentation](https://docs.directus.io/)
- [Directus pricing](https://directus.io/pricing)
