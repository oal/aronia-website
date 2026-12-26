Directus is a database-first CMS that builds REST and GraphQL from a SQL database. This page compares released Directus v12.8.0 with Aronia, which is in preview at 0.1.0-preview.23.

## How Directus works

### Licence and hosting

Directus is source available under MSCL-1.0-GPL. Each version becomes GPL-3.0 on its fourth anniversary. You can self-host it or use Directus Cloud.

Tiers cap seats and collections. Core allows 3 seats and 25 collections, and Team allows 10 seats and 50 collections. Aronia is MPL-2.0 for the whole system. The terms checked show no seat or collection caps for Aronia.

### Runtime and database

Directus runs on Node.js. An npm install needs Node.js 26 or newer. It supports PostgreSQL, MySQL, MariaDB, SQLite, MS SQL Server, OracleDB, and CockroachDB.

Aronia supports PostgreSQL or a SQLite file only. A shop that already runs SQL Server or OracleDB will not fit Aronia without a database change.

### Content model and delivery

In the Data Studio, the Data Model manages collections, fields, and relationships over an existing SQL database. Directus introspects existing tables and adds its own metadata for collections, fields, and relationships. Schema snapshots can be taken as JSON or YAML. Environment Sync writes schema and configuration to JSON files for use across instances.

REST and GraphQL are generated from the connected database. Directus offers realtime WebSockets. Aronia GraphQL is read-only. Aronia generates TypeScript from C# records, not from a database schema.

### Aronia

Aronia runs on ASP.NET Core on .NET 10 and uses PostgreSQL or a SQLite file. Content types are C# records with generated TypeScript, per [Content model](aronia:$content-model). Aronia renders with Razor or serves a headless front end, per [Headless front ends](aronia:$headless).

One operation catalog backs the admin, the Authoring API, the CLI, and MCP, per [APIs](aronia:$apis). Aronia has no managed hosting and no marketplace. Aronia is in preview, so its API, admin, or content model can change before a stable release.

## Editing, drafts and review

Versions are enabled per collection in Directus. Revisions allow side-by-side comparison and revert. Directus is stronger than Aronia when the database schema and its history are the record to work from.

A built-in multi-stage approval feature was not found in the documentation checked. The docs show how to build stages with a status field and role permissions instead. Field-level merge was not found in the documentation checked.

Aronia has a shared draft and isolated changesets that publish atomically with field-level merge, per [Changesets](aronia:$changesets). Aronia supports scheduling and human review, and approval can be required, by default only for agent publishing in production, per [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Directus has a native MCP server, disabled by default. It runs as the connecting user and uses that user's permissions. The docs recommend a dedicated user. Directus has a CLI for Environment Sync.

The AI Assistant works on the live instance under the current user's permissions. Its tools require approval by default.

Aronia generates CLI verbs and MCP tools from the operation catalog, per [Agents](aronia:$agents) and [MCP tools](aronia:$mcp-tools). Agent writes land in an isolated changeset by default, and approval can be required, by default only for agent publishing in production. Agent writes do not touch live content.

A rule or permission change in that catalog lands on the admin, the Authoring API, the CLI, and MCP at the same time.

## What they have in common

Both systems ship first-party MCP and a CLI, and both can be self-hosted. Both generate an API from a model, in Directus from a database schema and in Aronia from C# records.

Both keep unpublished work separate from live content. Directus uses versions and revisions per collection. Aronia uses a shared draft and isolated changesets.

## If you use Directus today

There is no importer between Directus and Aronia.

Moving from Directus to Aronia means exporting collections, fields, and relationships, then mapping them to C# records. Schema snapshots and sync files become code. Versions and revisions become changesets. REST and GraphQL become the Query API and read-only GraphQL.

Moving from Aronia to Directus means turning C# records into collections in the Data Model. Razor templates become a separate front end. Changesets have no equivalent in versions per collection.

## Checked

Version checked: Directus v12.8.0. Date checked: 26 December 2026. Aronia baseline: 0.1.0-preview.23.

Absence findings, not proof that a feature does not exist:

- A built-in multi-stage approval feature was not found in the documentation checked.
- Field-level merge was not found in the documentation checked.
- An equivalent to isolated changesets with field-level merge was not found in the documentation checked.
