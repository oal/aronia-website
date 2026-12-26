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

Full pages go deeper than overview sections. A full page starts with the two systems side by side, then the
differences that decide, and then goes into how the CMS works, editing and review, and agents. It ends with a
migration section.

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
| [Strapi](aronia:$compare-strapi-page) | MIT, with enterprise code under a separate agreement | Self hosted or Strapi Cloud | Node.js | PostgreSQL, MySQL, MariaDB, or SQLite |
| [Payload](aronia:$compare-payload-page) | MIT | Self hosted in a Next.js app. Payload Cloud paused for new projects | TypeScript in Next.js | MongoDB, PostgreSQL, or SQLite |
| [Sanity](aronia:$compare-sanity-page) | Studio MIT. Content Lake closed | Studio self hostable. Data hosted only by Sanity | TypeScript and JavaScript. Content Lake server language not disclosed | Hosted JSON document store. No Postgres or SQLite option |
| [Contentful](aronia:$compare-contentful-page) | Proprietary platform. Local MCP server MIT | SaaS only | Backend language not disclosed. Local MCP runs on Node.js | Hosted and proprietary. No database choice |
| Drupal | GPL-2.0 or later | Self hosted or Acquia Cloud Platform. Annual tiers with no public prices found | PHP | MySQL, MariaDB, Postgres, or SQLite |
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
| [Strapi](aronia:$compare-strapi-page) | Visual builder or CLI | REST by default. GraphQL through a plugin | Draft and Publish in core. History and releases are paid. Review Workflows are Enterprise only | Built in MCP. Full CLI. No approval step before MCP publish was verified |
| [Payload](aronia:$compare-payload-page) | Code first TypeScript | Local API, REST, and GraphQL | Drafts with autosave and scheduled publishing. Publishing Workflows are Enterprise | First party MCP plugin. No approval step was verified |
| [Sanity](aronia:$compare-sanity-page) | Code first TypeScript | GROQ Query API, generated GraphQL, and Listen API | One draft per document. Content Releases group versions. Workflows are early access | First party CLI and hosted MCP. Patches go to drafts, or to published content with liveEdit |
| [Contentful](aronia:$compare-contentful-page) | UI first content types in the web app, with a visual modeler | Content Delivery, Preview, and Sync APIs, generated GraphQL, Image API | Drafts, published snapshots, history, diff, and restore. Workflows limited by space type | First party CLI, remote MCP, and local MCP. No separate approval step was stated |
| Drupal | Entities and bundles. Field UI plus YAML configuration | JSON:API in core. GraphQL through a contrib module | Revisions and Content Moderation in core. Scheduled publishing was found only in secondary sources | Drush. Contrib MCP module in beta with no stable release found |
| Directus | Database first. Collections, fields, and relationships in Studio. Schema snapshots sync as JSON | REST and GraphQL generated from the database. Realtime WebSockets | Versions per collection with revisions. No multi stage approval or field level merge was verified | Native MCP since v11.12. CLI and schema sync. AI Assistant acts on live data |
| Optimizely | CMS 13 content types as C# classes. CMS (SaaS) types in the UI or through the REST API | Optimizely Graph GraphQL for delivery. In process MVC for CMS 13 | Drafts with multi step approval sequences. Scheduling and expiration. No field level merge was found | First party MCP on both product lines. First party CLI covers databases. OptiCli is third party |
| Prismic | Page types, custom types, and reusable slices. Type Builder plus CLI sync | REST Content API and read only GraphQL | Revision history on all tiers. Releases bundle up to 200 page changes. No formal multi stage approval was verified | First party CLI and hosted MCP. Agent writes go to a release. Publishing needs a Publisher or Manager role |
| TinaCMS | Code first collections | GraphQL only | Git branches and pull requests. Editorial Workflow is paid on TinaCloud | First party CLI. MCP is on the roadmap, not shipped |
| Keystatic | Code first collections and singletons | No delivery API. Node Reader API only | Git commits and branches. Pull request review. No drafts, scheduling, or approval was found | Scaffold CLI only. No MCP was found |

## Drupal

Drupal is an open source PHP CMS built on entities and bundles. The version checked is 11.4.15. A secondary report of Drupal 12.0 was not verified from a primary release page, so this page uses 11.4.15. Drupal is GPL-2.0 or later, and you can self host it or use Acquia Cloud on annual tiers with no public prices listed.

Content types are bundles on entity types, with fields added in the admin and configuration stored as YAML. JSON:API is in core, and GraphQL comes from a contributed module. Revisions and Content Moderation are in core, which attaches a workflow to a bundle and enforces a new revision on save.

Drupal and Aronia both run open source software on a database you control. Drupal is stronger on core moderation and its contributed module set. Aronia is stronger on first-party MCP and on a typed C# record model. Schema work in Drupal spans code, YAML, and Field UI.

## Directus

Directus is a database-first CMS: the Studio Data Model manages collections, fields, and relationships over an existing SQL database, and REST and GraphQL are generated from that schema. The version checked is v12.8.0, and version 12 relicensed the project as source available. Paid tiers cap seats and collections, and Directus Cloud is the hosted option.

Versions are enabled per collection, with revisions for side-by-side comparison and revert. No multi-stage approval or field-level merge was verified. Directus has a native MCP server, gated by a dedicated user and existing permissions, and its AI Assistant acts directly on live data.

Directus and Aronia both ship first-party MCP and a CLI for schema work. Aronia is MPL-2.0 with no seat or collection caps in the terms checked, defines content types as C# records, and isolates agent writes in changesets. Directus is stronger when the database schema is the source of truth, and it supports more database types than Aronia.

## Optimizely

Optimizely CMS is two product lines, not one product. CMS 13 is a .NET application you run yourself, and CMS (SaaS) is a separate vendor-hosted, headless product. Both are proprietary and quote only. CMS 13 runs on ASP.NET Core on .NET 10 and supports SQL Server only; CMS 13 content types are usually C# classes, and CMS (SaaS) types are defined in the UI or through the REST API.

Editing creates a draft automatically, and approval sequences are multi-step and multi-reviewer. Delivery runs through Optimizely Graph GraphQL, and CMS 13 can also render in process with MVC. Both lines have first-party MCP, though CMS (SaaS) needs a Mark instance and CMS 13 needs package registration and auth setup.

Optimizely and Aronia both use ASP.NET Core on .NET 10 and C# types. Aronia is stronger on licence, database choice, and one operation catalog. Optimizely is stronger on maturity, the Visual Builder editor, and enterprise products such as DAM and Commerce. It has a long lineage from the Episerver CMS of 1997. Aronia is in preview.

## Prismic

Prismic is a hosted headless CMS for marketing pages, priced per repository. No single platform version number appeared in the primary sources checked. The backend language and database were not disclosed. Content is hosted in a proprietary store, and page types hold reusable slices, which the editor assembles in a visual Page Builder. The CLI syncs models and generates TypeScript types.

Delivery uses a REST Content API and read-only GraphQL. Releases bundle page changes, can be previewed as a whole, and publish on demand or scheduled. No formal multi-stage approval was verified, and publishing a scheduled release needs a Publisher or higher role.

Prismic and Aronia both group work before publish, in releases or in changesets. Prismic is stronger on visual slice-based page building and on media optimization at low tiers. Aronia is stronger on self hosting, open source terms, and typed C# records. Prismic agent writes land in a release for review, which is closer to an Aronia changeset than a direct publish.

## TinaCMS

TinaCMS is an open source CMS that stores content in Git. No current core version was verified from a primary release page. It is Apache-2.0, and you can self host the backend or use TinaCloud. The editor overlays visual editing on the rendered page, so Markdown, MDX, JSON, and YAML content can be edited in place. Collections and fields are code-first, and delivery is GraphQL only.

Git branches and pull requests provide versioning. Editorial Workflow on TinaCloud protects branches and opens a pull request when an editor edits one, but that workflow is paid. No MCP server is shipped; the roadmap lists one as coming soon.

TinaCMS and Aronia both define content in code and preview headless content. Aronia is stronger on database delivery, first-party MCP, and changeset approval. TinaCMS is stronger on visual editing of Markdown and MDX sites, and Git branches and pull requests give editors a review path that needs no CMS approval system.

## Keystatic

Keystatic is an open source content editor that lives inside the application. No current core version was verified from a primary release page. It is MIT, and you self host it inside a Next.js, Astro, or Remix app. There is no separate CMS server and no database: content is Markdown, Markdoc, MDX, JSON, or YAML files, with collections and singletons defined in code.

Keystatic has no REST or GraphQL delivery API; the Reader API is a Node.js library that reads local files or a GitHub repository. Git is the versioning system, and review happens through Git history and pull requests. No drafts, scheduling, approval workflow, or native multi-locale model was found in the docs checked, and no MCP was found.

Keystatic and Aronia both use open source terms and a code-first schema. Aronia is stronger on database querying, delivery APIs, MCP, CLI, localization, scheduling, and approval. Keystatic is stronger on simplicity: no database and no separate server, which fits small Astro, Next.js, or Remix sites where content in Git is the right store.

## Where Aronia is weaker across the set

Aronia is in preview, and the other CMSs in this section have years of releases behind them. A preview can change its API, admin, or content model before a stable release, so the risk sits with whoever builds on it first.

There is no evidence to point at. The site lists no customers or testimonials, so a buyer cannot check a named deployment. Several of these CMSs can point to a partner network or a managed service with named customers.

You run Aronia yourself: the host, the database, backups, upgrades, monitoring. Umbraco Cloud, Strapi Cloud, Directus Cloud, TinaCloud, and the hosted layers behind Sanity and Contentful take that work off your hands.

And there is no marketplace. If another CMS covers a task with a package, you write it in Aronia or use a separate service. WordPress, Umbraco, Sanity, and Contentful have public package or app directories. Aronia teams search the code, not a marketplace.

GraphQL is read only in Aronia. Writes go through the Authoring API and the other operation surfaces, so a front end that expects GraphQL mutations needs a second path.

Commerce and multi tenant isolation are absent. A store, checkout, or payment flow needs a separate system, and one install does not isolate tenants from each other. WordPress, Optimizely, and Drupal have plugin or product paths for that work.

The ecosystem is smaller, full stop. Fewer packages, fewer developers with Aronia experience, a smaller admin and documentation surface than a mature backoffice or a visual page builder.

## Where Aronia is stronger across the set

The licence is the simplest point of comparison. Aronia is MPL-2.0 for the whole system. Strapi is MIT except for its enterprise code, Sanity pairs an MIT Studio with a closed hosted layer, Directus is source available with caps on seats and collections, and Contentful and Optimizely are proprietary.

You own the data when you self host Aronia: Postgres or a SQLite file, your backups, your retention, your data location. Sanity, Contentful, and Prismic keep content in a hosted store, and Umbraco and Optimizely want SQL Server. The trade runs the other way on choice: Drupal, Directus, Strapi, and Payload support more database types, and Aronia does not support MySQL, MariaDB, or MongoDB.

One operation catalog backs the admin, the Authoring API, the CLI, and MCP, so a rule or permission change lands on every surface at once. Other CMSs usually split those surfaces across separate code paths. First-party MCP and CLI support is now common across the set, though. Aronia's difference is that they share one catalog.

Agent writes land in an isolated changeset and merge at field level, so two editors can publish changes to different fields of the same entry. A publish applies only the fields a writer changed. Other CMSs gate work with drafts, releases, versions, or approval sequences instead.

Content types are C# records, and code generation emits TypeScript from the same model. An unknown or incompatible field type fails the C# build. Payload, Sanity, and TinaCMS also generate types from code, but C# records require a .NET build, and visual builders in Strapi, Contentful, and Prismic need less code for non technical teams.

Aronia can also render in process with Razor, so a Razor site needs no separate front end build. That is .NET specific, and teams that want a separate JavaScript front end use the headless Query API.

## What they have in common

Draft and publish is the shared idea across the set: save work that is not live, then publish it. Sanity, Contentful, and Prismic keep version history; Drupal, WordPress, and Umbraco keep revisions; TinaCMS and Keystatic use Git branches instead of a CMS draft. The storage behind the draft differs.

Localization is common, with different models. Aronia uses locales on variants, Drupal and Strapi and Payload define them in code or config, Sanity and Contentful set them in the product, WordPress translates through plugins. Keystatic has no native multi locale model in the docs checked.

Most CMSs send webhooks on content events and store media through a library or adapter. Aronia stores assets as entries with S3 or Azure Blob storage; Sanity and Contentful run hosted asset services. Payload webhooks were not verified from a primary spec.

Every entry previews unpublished work in some form: a changeset or draft in Aronia, a release as a whole in Prismic, draft previews through APIs in Umbraco and Strapi, the app in the browser in Keystatic.

First-party CLI and MCP support is now common, not unique to Aronia. Most of the set ships first-party MCP in some form. Drupal's is a contrib beta module, TinaCMS lists it as coming soon, and Keystatic has none found. The difference is how deeply the CLI and MCP share rules with the admin.

## Checked

Checked on 26 December 2026. Aronia is 0.1.0-preview.23. Each full page carries its own
versions and primary sources. Overview sections above draw on the fact packs checked for
Drupal, Directus, Optimizely, Prismic, TinaCMS, and Keystatic.

Re-check a vendor page before you decide on a version, price, or licence term. Prices and
versions move. A snapshot in this section does not replace the vendor page at decision time.
