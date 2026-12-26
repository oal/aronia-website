Directus is a database-first CMS that builds REST and GraphQL from a SQL database. This page compares Directus v12.8.0 with Aronia. Aronia is in preview at 0.1.0-preview.23, and Directus v12.8.0 is a released version.

## How Directus works

### Licence and hosting

Directus is source available under MSCL-1.0-GPL. Each version becomes GPL-3.0 on its fourth anniversary. You can self host it or use Directus Cloud.

Paid tiers cap seats and collections. Aronia is MPL-2.0 for the whole system, and the terms checked show no seat or collection caps.

### Runtime and database

Directus runs on Node.js. It supports PostgreSQL, MySQL, MariaDB, SQLite, SQL Server, OracleDB, and CockroachDB. Directus supports more database types than Aronia.

Aronia supports PostgreSQL 18 or a SQLite file only. A shop that already runs SQL Server or OracleDB will not fit Aronia without a database change.

### Content model and delivery

The Studio Data Model manages collections, fields, and relationships over an existing SQL database. Schema snapshots sync as JSON. The database schema is the source of truth.

REST and GraphQL are generated from that schema. Directus also offers realtime WebSockets. GraphQL in Aronia is read-only, and Aronia generates TypeScript from C# records instead of from a database schema.

### Aronia

Aronia runs on ASP.NET Core on .NET 10 and uses PostgreSQL 18 or a SQLite file. Content types are C# records with generated TypeScript, per [Content model](aronia:$content-model). Aronia renders with Razor or serves a headless front end, per [Headless front ends](aronia:$headless).

One operation catalog backs the admin, the Authoring API, the CLI, and MCP, per [APIs](aronia:$apis). Aronia has no managed hosting and no marketplace. Aronia is in preview, so its API, admin, or content model can change before a stable release.

## Editing, drafts and review

Versions are enabled per collection in Directus. Revisions allow side-by-side comparison and revert. Directus is stronger than Aronia when the database schema and its history are the record to work from.

Multi-stage approval was not found in the documentation checked. Field-level merge was not found in the documentation checked.

Aronia has a shared draft and isolated changesets that publish atomically with field-level merge, per [Changesets](aronia:$changesets). Aronia supports scheduling and human review, and approval can be required, by default only for agent publishing in production, per [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Directus has a native MCP server, gated by a dedicated user and existing permissions. It also has a CLI and schema sync. The AI Assistant acts directly on live data.

Aronia generates CLI verbs and MCP tools from the operation catalog, per [Agents](aronia:$agents) and [MCP tools](aronia:$mcp-tools). Agent writes land in an isolated changeset by default, and approval can be required, by default only for agent publishing in production. Agent writes do not touch live content.

A rule or permission change in that catalog lands on the admin, the Authoring API, the CLI, and MCP at the same time.

## What they have in common

Both systems ship first-party MCP and a CLI, and both can be self-hosted. Both generate an API from a model, in Directus from a database schema and in Aronia from C# records.

Both keep unpublished work separate from live content. Directus uses versions and revisions per collection. Aronia uses a shared draft and isolated changesets. The storage behind that separation differs.

## If you use Directus today

The migration pain below is inference. No vendor importer or exporter between Directus and Aronia was verified for this page.

Moving from Directus to Aronia is medium to high pain by inference. You would map collections, fields, and relationships from Studio to C# records, and rebuild schema snapshots in JSON as code. Versions and revisions would need a rebuild as changesets, and generated REST and GraphQL would become the Query API and read-only GraphQL.

Moving from Aronia to Directus is medium pain by inference. C# records become collections in Studio, Razor templates become a separate front end, and changesets have no direct equivalent in versions per collection.

## Checked

Version checked: Directus v12.8.0. Date checked: 26 December 2026. Aronia baseline: 0.1.0-preview.23.

Absence findings, not proof that a feature does not exist:

- Multi-stage approval was not found in the documentation checked.
- Field-level merge was not found in the documentation checked.
- An equivalent to isolated changesets with field-level merge was not found in the documentation checked.
