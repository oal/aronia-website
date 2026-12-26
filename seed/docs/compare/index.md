This section compares Aronia with twelve other CMSs. Six CMSs have full pages in this section.
The full pages cover [Umbraco](aronia:$compare-umbraco-page), [WordPress](aronia:$compare-wordpress-page),
[Strapi](aronia:$compare-strapi-page), [Payload](aronia:$compare-payload-page), [Sanity](aronia:$compare-sanity-page),
and [Contentful](aronia:$compare-contentful-page). Six more CMSs appear only in short overview sections below.
They are Drupal, Directus, Optimizely, Prismic, TinaCMS, and Keystatic.

The checks ran on 26 December 2026 against primary sources. Primary sources include vendor
documentation, release pages, licence files, and pricing pages. A statement that a thing was
not found means it was not found in the documentation checked for this section. It does not
prove that the thing does not exist. Aronia is in preview at version 0.1.0-preview.23. Other
CMSs have longer public histories and larger support bases.

## How to read these pages

Full pages go deeper than overview sections. A full page covers how the CMS works, its content
model and delivery APIs, editing and review, agents and MCP, a side by side table, and the
points where each system is stronger than the other. A full page also has a migration section.

Overview sections give the licence, hosting, runtime, database, content model, drafts and
review, and agent support for one CMS. They do not try to match a full page in depth. Use a
full page when the CMS is a real candidate for your work.

Migration sections are inference. They rest on storage format, schema format, and API shape.
No vendor importer or exporter between Aronia and another CMS was verified in the checks for
this section. Treat migration pain as a starting point for your own export test. Do not treat
it as a measured result.

Prices and versions move. A price on a vendor page on 26 December 2026 may change before you
decide. Re-check the vendor page for the version and price that matter to you. The same rule
applies to licence terms, seat limits, and database limits. A table in this section is a
snapshot, not a contract.

## At a glance

The first table covers licence, hosting, runtime, and database. The second table covers
content model, delivery, drafts and review, and agents and MCP. Aronia comes first.

| CMS | Licence | Hosting | Runtime | Database |
|---|---|---|---|---|
| Aronia | MPL-2.0 for the whole system | Self hosted only. No managed hosting | ASP.NET Core on .NET 10 | Postgres 18 or a SQLite file |
| [Umbraco](aronia:$compare-umbraco-page) | MIT | Self hosted, Umbraco Cloud on Azure, Heartcore SaaS | .NET 10 for 17 LTS. .NET 11 for 19 | SQLite or SQL Server |
| [WordPress](aronia:$compare-wordpress-page) | GPL-2.0 or later | Self hosted. WordPress.com managed hosting | PHP 8.3 or greater | MariaDB 10.11 or greater, or MySQL 8.4 or greater |
| [Strapi](aronia:$compare-strapi-page) | MIT outside `ee/`. `ee/` code is Enterprise Edition under a separate agreement | Self hosted or Strapi Cloud | Node.js 22, 24, or 26 | PostgreSQL 14 or later, MySQL 8.0 or later, MariaDB 10.3 or later, SQLite 3 |
| [Payload](aronia:$compare-payload-page) | MIT | Self hosted in a Next.js app. Payload Cloud paused for new projects | TypeScript in Next.js 15.2.9 to 15.4.x | One adapter at a time. MongoDB, PostgreSQL, or SQLite |
| [Sanity](aronia:$compare-sanity-page) | Studio MIT. Content Lake closed | Studio self hostable. Data hosted only by Sanity | TypeScript and JavaScript. Content Lake server language not disclosed | Hosted JSON document store. No Postgres or SQLite option |
| [Contentful](aronia:$compare-contentful-page) | Proprietary platform. Local MCP server MIT | SaaS only | Backend language not disclosed. Local MCP runs on Node.js | Hosted and proprietary. No database choice |
| Drupal | GPL-2.0 or later | Self hosted or Acquia Cloud Platform. Annual tiers with no public prices found | PHP 8.3 or greater | MySQL 8.0 or greater, MariaDB 10.6 or greater, Postgres 16 or greater, SQLite 3.45 or greater |
| Directus | MSCL-1.0-GPL source available. Each version becomes GPL-3.0 on its fourth anniversary | Self hosted or Directus Cloud | Node.js | PostgreSQL, MySQL, MariaDB, SQLite, SQL Server, OracleDB, CockroachDB |
| Optimizely | Proprietary. Quote only | CMS 13 PaaS self hosted or on DXP. CMS (SaaS) vendor hosted | ASP.NET Core on .NET 10 for CMS 13. CMS (SaaS) is versionless | SQL Server only. Azure SQL or SQL Server 2022 for CMS 13 |
| Prismic | Proprietary hosted platform | SaaS only, priced per repository | Backend language not disclosed. JavaScript and TypeScript front ends | Hosted and proprietary. No database choice |
| TinaCMS | Apache-2.0 | Self hostable backend or TinaCloud. Content in Git | TypeScript and Node.js | Git files indexed by a data layer. Named adapters include MongoDB and Upstash Redis |
| Keystatic | MIT | Self hosted in the app. Optional Keystatic Cloud | TypeScript and Node.js. Next.js, Astro, or Remix | No database. Markdown, Markdoc, MDX, JSON, or YAML files |

The twelve other CMSs follow. Aronia comes first in both tables.

| CMS | Content model | Delivery | Drafts and review | Agents and MCP |
|---|---|---|---|---|
| Aronia | C# records. Codegen emits TypeScript | Query API and read only GraphQL. In process Razor also available | Shared draft and changesets. Field level patches. Approval can be required. Scheduling | One operation catalog generates CLI verbs and MCP tools. Agent writes land in an isolated changeset by default |
| [Umbraco](aronia:$compare-umbraco-page) | Document Types, Media Types, Member Types, and Data Types in the backoffice | Content Delivery API v2 read only REST. Management API for writes. Heartcore adds hosted GraphQL | Drafts, version history, rollback, and scheduling in core. Multi stage approval is paid Workflow | First party MCP servers and `dotnet new` templates. Editor tools can publish directly |
| [WordPress](aronia:$compare-wordpress-page) | Posts, pages, custom post types, taxonomies, and blocks. Custom fields often come from plugins | REST API in core. GraphQL only through the WPGraphQL plugin | Revisions and Future scheduling in core. Role based pending status. Multi stage approval is plugin based | WP-CLI. First party MCP Adapter plugin. WordPress.com and Studio have MCP servers |
| [Strapi](aronia:$compare-strapi-page) | Visual builder or CLI writes `schema.json` | REST by default. GraphQL through the built in GraphQL plugin | Draft and Publish in core. History and releases are paid. Review Workflows are Enterprise only | Built in MCP from v5.47.0. Full CLI. No approval step before MCP publish was verified |
| [Payload](aronia:$compare-payload-page) | Code first TypeScript in `payload.config.ts` | Local API, REST, and GraphQL with the same query language | `versions.drafts` with autosave and `schedulePublish`. Publishing Workflows are Enterprise with price unverified | First party MCP plugin with per collection permissions. No approval step was verified |
| [Sanity](aronia:$compare-sanity-page) | Code first TypeScript with defineType and defineField | GROQ Query API, generated GraphQL, and Listen API | One draft per document. Content Releases group versions. Workflows are early access | First party CLI and hosted MCP. Patches go to drafts, or to published content with liveEdit |
| [Contentful](aronia:$compare-contentful-page) | UI first content types in the web app, with a visual modeler | Content Delivery, Preview, and Sync APIs, generated GraphQL, Image API | Drafts, published snapshots, history, diff, and restore. Workflows limited by space type | First party CLI, remote MCP, and local MCP. No separate approval step was stated |
| Drupal | Entities and bundles. Field UI plus YAML configuration | JSON:API in core. GraphQL through a contrib module | Revisions and Content Moderation in core. Scheduled publishing was found only in secondary sources | Drush. Contrib `mcp_server` module in beta with no stable release found |
| Directus | Database first. Collections, fields, and relationships in Studio. Schema snapshots sync as JSON | REST and GraphQL generated from the database. Realtime WebSockets | Versions per collection with revisions. No multi stage approval or field level merge was verified | Native MCP since v11.12. CLI and schema sync. AI Assistant acts on live data |
| Optimizely | CMS 13 content types as C# classes. CMS (SaaS) types in the UI or through the REST API | Optimizely Graph GraphQL for delivery. In process MVC for CMS 13 | Drafts with multi step approval sequences. Scheduling and expiration. No field level merge was found | First party MCP on both product lines. First party CLI covers databases. OptiCli is third party |
| Prismic | Page types, custom types, and reusable slices. Type Builder plus CLI sync | REST Content API and read only GraphQL | Revision history on all tiers. Releases bundle up to 200 page changes. No formal multi stage approval was verified | First party CLI and hosted MCP. Agent writes go to a release. Publishing needs a Publisher or Manager role |
| TinaCMS | Code first collections in `tina/config.ts` | GraphQL only | Git branches and pull requests. Editorial Workflow is paid on TinaCloud | First party `tinacms` CLI. MCP is coming soon on the roadmap, not shipped |
| Keystatic | Code first collections and singletons in `keystatic.config.ts` | No delivery API. Node Reader API only | Git commits and branches. Pull request review. No drafts, scheduling, or approval was found | Scaffold CLI only. No MCP was found |

## Drupal

Drupal is an open source CMS built on entities and bundles. The version checked is 11.4.15, released on 16 December 2026. A secondary report of Drupal 12.0 was not verified from a primary
release page, so this page uses 11.4.15. Drupal uses GPL-2.0 or later.

You can self host Drupal, or use Acquia Cloud Platform on annual tiers. The pricing page checked listed no public prices. Drupal runs on PHP 8.3 or greater. It supports MySQL 8.0 or greater,
MariaDB 10.6 or greater, Postgres 16 or greater, and SQLite 3.45 or greater.

Content types are bundles on entity types. Field UI adds fields in the admin, and configuration is stored as YAML. JSON:API is in core. GraphQL comes from a contrib module. Drafts use
revisions. Content Moderation in core attaches a workflow to a bundle and enforces a new revision on save.

Scheduled publishing was found only in secondary sources in the checks. Drush is the CLI. MCP comes from the contrib `mcp_server` module, which was in beta with no stable release found.
No first party core MCP was found.

Drupal and Aronia both run open source software on a database you control. Aronia uses Postgres 18 or SQLite, while Drupal sets a Postgres 16 minimum. Drupal is stronger on core moderation,
JSON:API history, and its contributed module set. Aronia is stronger on first party MCP and on a typed C# record model. Drupal schema work spans code, YAML, and Field UI.

## Directus

Directus is a database first CMS. The version checked is v12.8.0, released on 21 December 2026. Version 12 relicensed the project under MSCL-1.0-GPL, a source available licence. Each version
becomes GPL-3.0 on its fourth anniversary.

Paid tiers set seat and collection limits. The Core tier checked lists 3 seats, 25 collections, and 5 flows. Extra seats cost $50 per seat per month. Extra collections cost $100 per 25 pack.
Directus runs on Node.js. You can self host it with Docker, or use Directus Cloud.

It supports PostgreSQL, MySQL, MariaDB, SQLite, SQL Server, OracleDB, and CockroachDB. The Studio Data Model manages collections, fields, and relationships over an existing SQL database.
REST and GraphQL are generated from that schema. Realtime updates use WebSockets.

Versions are enabled per collection. Revisions support side by side comparison and revert. No multi stage approval workflow was verified. No field level merge was verified. Directus has a native
MCP server since v11.12. MCP access uses a dedicated user and existing permissions. Deletes are off by default. The AI Assistant acts directly on live data.

Directus and Aronia both ship first party MCP and a CLI for schema work. Aronia uses MPL-2.0 with no seat or collection caps in the terms checked. Aronia defines content types as C# records
and isolates agent writes in changesets. Directus is stronger when the database schema is the source of truth. It also supports more database types than Aronia.

## Optimizely

Optimizely CMS is two product lines, not one product. CMS 13 is a PaaS .NET application. CMS (SaaS) is a separate vendor hosted, versionless, headless product. CMS 13 reached general
availability on 31 March 2026. Documentation checked mentions package versions 13.2.0 and 13.4.0.

Both lines are proprietary and quote only. No free tier or community tier was found. CMS 13 runs on ASP.NET Core on .NET 10. It supports SQL Server only, through Azure SQL or SQL Server
2022. CMS 13 content types are usually C# classes. CMS (SaaS) content types are defined in the UI or through the REST API.

Delivery runs through Optimizely Graph GraphQL. CMS 13 also renders in process with MVC. Full CMS 13 operation can depend on cloud Graph and, for Mark and Embedded DAM, on Opti ID. Editing
creates a draft automatically. An unpublished item has one draft. Approval sequences are multi step and multi reviewer. Scheduled publishing and expiration exist. No field level merge was found.

Both lines have first party MCP. CMS (SaaS) MCP needs a Mark instance and Opti ID. CMS 13 MCP needs package registration and auth setup. The first party CLI covers databases. OptiCli is a
third party content CLI and MCP.

Optimizely and Aronia both use ASP.NET Core on .NET 10 and C# types. Aronia is stronger on licence, database choice, and one operation catalog. Aronia supports Postgres 18 or SQLite.
Optimizely is stronger on maturity, the Visual Builder editor, and enterprise products such as DAM and Commerce. Optimizely has a long lineage from the Episerver CMS of 1997. Aronia is in
preview at 0.1.0-preview.23.

## Prismic

Prismic is a hosted headless CMS for marketing pages. No single platform version number appeared in the primary sources checked. The checks ran on 26 December 2026. Prismic is a
proprietary SaaS platform. Pricing is per repository.

The backend language and database were not disclosed in the sources checked. Front ends use JavaScript and TypeScript SDKs. Content is hosted in a proprietary store. Page types and custom
types hold reusable slices. New projects use the cloud Type Builder plus the Prismic CLI. The CLI syncs models and generates TypeScript types. Slice Machine is deprecated and will no longer
be maintained.

Delivery uses a REST Content API and read only GraphQL. Webhooks are documented. The editor is a visual Page Builder built from slices. Revision history is listed on all pricing tiers.
Releases bundle up to 200 page changes. A release can be previewed as a whole and published on demand or scheduled.

No formal multi stage approval workflow was verified. Publishing scheduled releases needs a Publisher, Administrator, or Repository Owner role. The first party CLI handles setup, modelling,
sync, and local work. The hosted MCP server is listed on all plans. Agent writes go to a release. Publishing through MCP needs a Publisher or Manager role.

Prismic and Aronia both group work before publish, in releases or in changesets. Prismic is stronger on visual slice based page building and on media optimization at low tiers. Aronia is
stronger on self hosting, open source terms, and typed C# records. Aronia has no per repository price. Prismic agent writes land in a release for review. That control is closer to an
Aronia changeset than a direct publish.

## TinaCMS

TinaCMS is an open source CMS that stores content in Git. No current core version was verified from a primary release page in the fact pack. The checks ran on 26 December 2026. TinaCMS uses
Apache-2.0. You can self host the backend, or use TinaCloud.

The admin runs on TypeScript and Node.js and integrates with Next.js and Astro. The data layer indexes Git files. Named adapters include MongoDB and Upstash Redis. The exact adapter list,
including Postgres, was not fully verified. Collections and fields are code first in `tina/config.ts`. Delivery is GraphQL only. No REST API was found.

The editor overlays visual editing on the rendered page. Markdown, MDX, JSON, and YAML content can be edited in place. Git branches and pull requests provide versioning. Editorial Workflow
on TinaCloud protects branches and opens a pull request when an editor edits a protected branch. That workflow is a paid TinaCloud feature. Localization uses manual directory or field based
methods.

The first party `tinacms` CLI runs local development, builds, and type generation. No MCP server is shipped. The roadmap lists an MCP server as Coming Soon. AI Assist is also listed as
Coming Soon on paid TinaCloud plans. Content stays in a Git repository, and coding agents can edit files directly. That file editing is not a CMS MCP interface.

TinaCMS and Aronia both define content in code and both preview headless content. Aronia is stronger on database delivery, first party MCP, and changeset approval. Aronia also supports
Postgres 18 or SQLite without a Git host. TinaCMS is stronger on visual editing of Markdown and MDX sites. Git branches and pull requests give editors a review path that needs no CMS approval
system.

## Keystatic

Keystatic is an open source content editor that lives inside the application. No current core version was verified from a primary release page in the fact pack. The checks ran on 26
December 2026. Keystatic uses MIT. You self host it inside a Next.js, Astro, or Remix app.

Keystatic Cloud is an optional layer for auth and image hosting. There is no separate CMS server and no database. Content is Markdown, Markdoc, MDX, JSON, or YAML files. Collections and
singletons are defined in `keystatic.config.ts`. Collections hold repeatable entries. Singletons hold one off structures such as settings or navigation.

Keystatic has no REST or GraphQL delivery API. The Reader API is a Node.js server side library. It reads local files or a GitHub repository. The admin UI mounts inside the app, commonly at
`/keystatic`. GitHub mode creates commits and branches. Git is the versioning system. Review happens through Git history and pull requests.

No drafts, scheduling, or approval workflow was found in the primary docs checked. No native multi locale content model was found. The config holds a single project locale. The CLI found
is a scaffold CLI. It creates a Next.js, Astro, or Remix project. No MCP was found in the docs, homepage, or cloud docs searched.

Keystatic and Aronia both use open source terms and a code first schema in TypeScript or C#. Aronia is stronger on database querying, delivery APIs, MCP, CLI, localization, scheduling, and
approval. Keystatic is stronger on simplicity. It needs no database and no separate server. It fits small Astro, Next.js, or Remix sites where content in Git is the right store.

## Where Aronia is weaker across the set

Aronia is in preview at 0.1.0-preview.23. A preview version can change its API, admin, or
content model before a stable release. The other CMSs in this section have years of releases,
published support terms, or hosted operations behind their current versions.

The site lists no customers and no testimonials. A buyer cannot check a named deployment or a
public case from the site. Other CMSs can point to a larger public history, a partner network,
or a managed service with named customers. Aronia has no such evidence on hand.

Aronia has no managed hosting. You run the host and the database. You own backups, upgrades,
monitoring, and incident response. Several other CMSs run the service for you. Umbraco Cloud,
Strapi Cloud, Directus Cloud, TinaCloud, and the hosted data layers of Sanity and Contentful
remove that work.

Aronia has no marketplace. A task that another CMS covers with a package or app needs code in
Aronia or a separate service. WordPress, Umbraco, Sanity, and Contentful have public
package or app directories. Aronia teams search the code, not a marketplace.

GraphQL in Aronia is read only. Writes use the Authoring API and the other operation surfaces.
Several other CMSs accept writes through GraphQL or through a GraphQL schema that covers reads
and writes. A front end that expects GraphQL mutations will need a second path.

Aronia has no commerce and no multi tenant isolation. A store, checkout, or payment flow
needs a separate system. A single install does not isolate tenants from each other. WordPress,
Optimizely, and Drupal have plugin or product paths for commerce and multi site work.

Aronia has a smaller ecosystem than the established CMSs in this
section. Fewer packages exist. Fewer developers hold current Aronia experience. Editor and
documentation surface is also smaller than the established CMSs. The admin does not match the
breadth of a mature backoffice, a visual page builder, or a large plugin set.

## Where Aronia is stronger across the set

Aronia uses MPL-2.0 for the whole system. Strapi keeps `ee/` code under a separate agreement. Sanity hosts a closed Content Lake behind an MIT Studio. Directus uses source available terms
with seat and collection caps. Contentful and Optimizely are proprietary.

Aronia self hosts on Postgres 18 or a SQLite file. You control backup, retention, and data
location. Sanity, Contentful, and Prismic lock content in a hosted store. Umbraco and
Optimizely require SQL Server. The counterpoint is database choice. Drupal, Directus, Strapi,
and Payload support more database types than Aronia. Aronia does not support MySQL, MariaDB,
or MongoDB.

One operation catalog backs the admin, Authoring API, CLI, and MCP. A rule or permission
change applies on every surface at once. Other CMSs split REST, GraphQL, a management API,
and standalone MCP servers across separate code paths. The counterpoint is that first party
MCP and CLI support is now common across these CMSs. Aronia differs in the shared catalog.

Changesets isolate agent writes and merge at field level. A publish applies only the fields a
writer changed. Two editors can publish changes to different fields on the same entry. A change
to the same field pauses for a conflict decision. Approval can gate a changeset before publish.
Other CMSs use drafts, releases, versions, or approval sequences that gate work in other ways.

Content types are C# records. Codegen emits TypeScript from the same model. An unknown or incompatible field type fails C# compilation. A front end that uses a missing template gets a TypeScript error.
Payload, Sanity, and TinaCMS also generate types from code. The counterpoint is that C#
records require a .NET build. Visual builders in Strapi, Contentful, and Prismic need less
code for non technical teams.

Aronia renders in process with Razor. The host renders the page in the same process as the
CMS. No separate front end build is required for a Razor site. Other CMSs are headless by
design and need a separate front end. The counterpoint is that Razor templates are .NET
specific. Teams that want a separate JavaScript front end use the headless Query API.

## What they have in common

Draft and publish is common to the set. Editors save work that is not live, then publish it.
Sanity, Contentful, and Prismic keep version history. Drupal, WordPress, and Umbraco keep
revisions. TinaCMS and Keystatic use Git branches instead of a CMS draft. The storage behind
the draft differs. The publish step is the shared idea.

Localization is common, with different models. Aronia uses locales on variants. Drupal,
Strapi, and Payload define locales in code or config. Sanity and Contentful set locales in the
product. WordPress translates content through plugins. TinaCMS uses manual directory or field
methods. Keystatic has no native multi locale model in the docs checked.

Webhooks and media handling appear across the set. Most CMSs send webhooks on content events
and store media through a library or adapter. Aronia stores assets as entries with S3 or Azure
Blob storage. Sanity and Contentful run hosted asset services. Drupal and Directus use media
entities or a file library. Payload webhooks were not verified from a primary spec.

Preview appears in every entry in some form. Aronia previews a changeset or a draft. Sanity
has Presentation and Visual Editing. Prismic previews a release as a whole. Umbraco and
Strapi preview drafts through their APIs. Keystatic previews the app in the browser. The
preview shows unpublished work before it goes live.

First party CLI and MCP support is now common, not unique to Aronia. Umbraco, WordPress,
Strapi, Payload, Sanity, Contentful, and Optimizely all ship first party MCP in some form.
Drupal ships a contrib beta MCP module. TinaCMS lists MCP as Coming Soon. Keystatic has no
MCP found. The difference is how deeply the CLI and MCP share rules with the admin.

## Checked

Checked on 26 December 2026. Aronia is 0.1.0-preview.23. Each full page carries its own
versions and primary sources. Overview sections above draw on the fact packs checked for
Drupal, Directus, Optimizely, Prismic, TinaCMS, and Keystatic.

Re-check a vendor page before you decide on a version, price, or licence term. Prices and
versions move. A snapshot in this section does not replace the vendor page at decision time.
