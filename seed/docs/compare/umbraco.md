Umbraco is a .NET CMS from the Umbraco team. This page checks Umbraco 17.9.0 LTS and Umbraco 19.0.0, both released on 10 December 2026.
The checks ran on 26 December 2026. Aronia is in preview at version 0.1.0-preview.23.

## How Umbraco works

Umbraco uses the MIT license. The self-hosted CMS costs nothing. Umbraco Cloud is managed hosting on Microsoft Azure.
Heartcore is a separate headless SaaS hosted on Umbraco Cloud on Azure.

Umbraco 17 LTS runs on .NET 10.0 or higher. Umbraco 19 targets .NET 11. Umbraco 17 installs with SQLite or SQL Server.
The checked requirements page gives SQL Server 2016 as the minimum. No Postgres provider appears in the checked Umbraco 17 requirements page.

All content uses a type. Document Types define fields on content nodes. Media Types define media properties. Member Types define user profiles.
The backoffice Settings section creates Document Types. Properties use Data Types. Compositions share property groups across Document Types.
Element Types are Document Types without templates. They hold reusable and repeatable content.

Developers write C# for templates, composers, custom property editors, and NuGet packages. The checked docs do not define the schema itself as C# records.
Aronia defines content types as C# records in its [content model](aronia:$content-model).

Umbraco has a built-in Content Delivery API v2. The API is opt-in and read-only REST. It serves JSON at `/umbraco/delivery/api/v2/content/...`.
It supports expand, fields, fetch, filter, sort, preview with an API key, and culture through `Accept-Language`.
The Management API is REST. It creates, updates, and manages content and configuration. Heartcore adds REST Content Delivery, Content Management,
and GraphQL APIs on hosted infrastructure.

## Editing, drafts and review

The backoffice uses a tree. The main sections are Content, Media, and Settings. Built-in Block List and Block Grid editors compose content from
predefined Element or Document Types. Saving and publishing are separate actions. Schedule sets a publish date and time.

Core has content version history. Editors can compare versions side by side. Editors can roll back to an earlier version. Core also has scheduled publishing.
The checked Umbraco 18 docs set version cleanup to keep all versions for 4 days, prune to the latest version per day, and delete versions older than 90 days
unless the version is marked prevent cleanup.

Multi-stage approval is not core. Umbraco Workflow is a licensed product. Its published price is 2,800 euro per year, per installation. Trial licenses exist
with restrictions. Alternate Versions for additional draft versions also requires a license.

Aronia has a shared draft and [changesets](aronia:$changesets). Drafts use field-level patches. A publish applies only the fields that changed.
Two editors can publish changes to different fields on the same page. A change to the same field pauses for a conflict decision.
Aronia also records an immutable version on every publish.

## Agents, CLI and MCP

Umbraco ships scaffolding through `dotnet new`. Install the templates with `dotnet new install Umbraco.Templates`. Create a site with `dotnet new umbraco`.

Umbraco lists first-party MCP servers in its AI docs. The list includes CMS Developer MCP, CMS Editor MCP, Automate MCP, Engage MCP, and Forms-related servers.
The Developer server exposes the Management API as MCP tools. The tools cover content, schema, media, and workflow operations.
Developer and Editor servers run as standalone Node.js applications. They do not install as plugins into the site. They use an API user.
Editor tools include publish, save and publish, rollback, schedule publish, and bulk schedule publish.

The first-party `@umbraco-cms/create-umbraco-mcp-server` package is a CLI toolkit and Claude Code plugin for custom MCP servers.
The first-party SDK is `@umbraco-cms/mcp-server-sdk`.

Inference from the docs checked on 26 December 2026: the docs do not show an isolated agent changeset with field-level merge and a mandatory human approval
gate before publish. The Editor tools named above can publish directly.
Aronia puts agent writes in an isolated [changeset](aronia:$changesets) by default. The [agents](aronia:$agents) page describes the CLI and MCP paths.
Aronia runs agent edits through the same [operation catalog](aronia:$apis) as the admin and Authoring API.

## Side by side

| Dimension | Aronia | Umbraco |
|---|---|---|
| Licence | MPL-2.0. Preview at 0.1.0-preview.23. | MIT. Self-hosted CMS is free. |
| Hosting | Self-hosted only. No managed hosting is listed on the site. | Self-hosted, Umbraco Cloud on Azure, and Heartcore headless SaaS. |
| Runtime | ASP.NET Core on .NET 10. | .NET 10 for 17 LTS. .NET 11 for 19. |
| Database | Postgres 18 or a SQLite file. | SQLite or SQL Server, in the checked requirements. SQL Server 2016 minimum. |
| Content model | C# records. Codegen emits TypeScript. | Document Types, Media Types, Member Types, and Data Types in the backoffice. |
| Delivery | In-process Razor or headless through the Query API. GraphQL is read-only. | Content Delivery API v2 REST, opt-in and read-only. Management API for writes. Heartcore adds GraphQL on hosted infrastructure. |
| Editor | Admin entry editor with autosave, live preview, and a content tree. | Tree-based backoffice with Block List and Block Grid editors. |
| Drafts and review | Shared draft and changesets. Field-level patches. Approval can be required. | Drafts, version history, rollback, and scheduled publishing in core. Multi-stage approval is paid Workflow. |
| Agents | Agent writes land in an isolated changeset by default. | First-party MCP servers use an API user. Editor tools can publish directly, in the docs checked. |
| CLI and MCP | One catalog generates CLI verbs and MCP tools. | `dotnet new` templates. First-party MCP servers, SDK, and a CLI toolkit for custom servers. |
| Localization | Locales on variants. Fields can be localized or invariant. | Language variants by culture. Dictionary items hold shared strings. |
| Media | Assets are entries. Blobs can sit on S3 or Azure Blob Storage. | Media tree with Media Types. Physical file system by default. Azure Blob provider exists. Cloud uses Azure Blob. |

## What Umbraco does better

Umbraco has a longer public history than Aronia. If you need a .NET CMS with years of operational history, Umbraco provides it.

Umbraco has published prices for managed hosting. Umbraco Cloud lists Starter at 45 euro per month, Standard at 280 euro, and Professional at 730 euro.
Heartcore lists Starter at 60 euro per month, Standard at 300 euro, and Professional at 1,100 euro. Aronia lists no hosting price and no managed hosting.

The Umbraco marketplace lists commercial and open source packages. A secondary source, a Umbraco Community post in October 2026, reported over 750 packages supporting Umbraco 17.
Aronia has no marketplace. Teams that need a third-party package for a task can search the Umbraco marketplace first.

The Umbraco backoffice is a mature tree editor. Block List and Block Grid give editors predefined blocks without code.
Umbraco also ships a large documentation set for the backoffice, property editors, and headless setup. Aronia is at preview stage, so its documentation and
admin cover a smaller surface.

Umbraco Cloud and Heartcore remove server work. Cloud stores media in Azure Blob Storage containers, one per environment.
A team that wants hosted content delivery with GraphQL can use Heartcore. Aronia requires a host you run.

## What Aronia does better

Aronia types the content model end to end. Content types are C# records. Codegen emits TypeScript from the same model.
A front end that uses a missing template gets a TypeScript error. The [content model](aronia:$content-model) page shows records, variants, components, and references.

Aronia runs on Postgres 18 or a SQLite file. Umbraco 17 installs with SQLite or SQL Server. If you need Postgres with a .NET CMS, Aronia provides it.
The SQLite option matches Umbraco for small sites. See [SQLite](aronia:$sqlite).

Aronia uses one operation catalog. The admin, Authoring API, CLI, and MCP run through that catalog. The [APIs](aronia:$apis) page lists the surfaces.
A change to a rule applies in every surface at the same time. Umbraco separates the Content Delivery API, the Management API, and standalone MCP servers.

Aronia isolates agent writes by default. Agent edits go to an isolated changeset. They do not touch the shared draft or live content.
A reviewer can see the diff and a live preview before publishing a changeset when approval is required. By default, that requirement applies only to agent publishing in production. The [changesets](aronia:$changesets) page lists the states.
The [admin review](aronia:$admin-review) page shows the review step. Aronia has vector and semantic search. See [semantic search](aronia:$semantic-search).

Aronia has limits that Umbraco does not have. Aronia is at 0.1.0-preview.23. The site lists no customers and no testimonials.
Aronia has no managed hosting and no marketplace. GraphQL is read-only. Aronia has no commerce and no multi-tenant isolation.
Its ecosystem is smaller than Umbraco's.

## What they have in common

Both systems run on .NET in their current lines. Both support SQLite for small installs. Both render with Razor or through headless front ends.
Both schedule publishing. Both localize content by culture or locale. Both can store media on Azure Blob Storage. Both have first-party MCP support.

## If you use Umbraco today

No official importer or exporter between Aronia and Umbraco surfaced in the primary-source searches for the fact pack.
The points below are inference from the two models, not measured migration results.

Inference: the move from Umbraco to Aronia has a short technical distance. Both systems use .NET.
Razor templates may carry over in part. Document Types and property editors do not map one to one to Aronia C# records. Each type needs a record and field design in Aronia.

Inference: the database moves from SQL Server to Postgres 18 or to SQLite. Umbraco content nodes and properties need remapping to entries.
Culture variants map in concept to Aronia locales. Per-property shared-across-cultures settings need review. Paid Workflow approval processes need remapping to
Aronia changesets. Media Types need remapping. Cloud media on Azure Blob can stay on Azure Blob or move to S3. See [import content](aronia:$import-content).

## Checked

Checked on 26 December 2026. Umbraco 17.9.0 LTS and 19.0.0, both released 10 December 2026. Aronia 0.1.0-preview.23.

Primary sources:

- [Umbraco GitHub repository and license](https://github.com/umbraco/Umbraco-CMS)
- [Umbraco 17 installation requirements](https://docs.umbraco.com/umbraco-cms/17.latest/get-started/installation/requirements)
- [Umbraco content types and structure](https://docs.umbraco.com/umbraco-cms/17.latest/model-your-content/content-types-and-structure/backoffice)
- [Umbraco headless and APIs](https://docs.umbraco.com/umbraco-cms/develop-with-umbraco/headless-and-apis)
- [Umbraco Content Delivery API](https://docs.umbraco.com/umbraco-cms/develop-with-umbraco/headless-and-apis/content-delivery-api)
- [Umbraco publishing and workflow](https://docs.umbraco.com/umbraco-cms/18.latest/manage-and-publish-content/publishing-and-workflow)
- [Umbraco Workflow pricing](https://umbraco.com/products/add-ons/workflow/)
- [Umbraco Cloud pricing](https://umbraco.com/products/umbraco-cloud/pricing/)
- [Umbraco Heartcore pricing](https://umbraco.com/products/umbraco-heartcore/pricing/)
- [Umbraco MCP servers](https://docs.umbraco.com/umbraco-in-ai/mcp/mcp-servers)
- [Umbraco CMS Editor MCP tools](https://docs.umbraco.com/umbraco-in-ai/17.latest/mcp/cms-editor-mcp/available-tools)
- [Umbraco filesystem providers](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/configuration/filesystemproviders)
- [Umbraco marketplace](https://docs.umbraco.com/umbraco-dxp/marketplace/introduction)

Absence findings, not proof that a feature does not exist: first-party self-hosted GraphQL for Umbraco CMS was not found in the official docs checked on
26 December 2026. No Postgres provider was listed in the checked Umbraco 17 requirements page. The scope of Umbraco 19 search in core was not verified,
so this page makes no claim about that search feature.
