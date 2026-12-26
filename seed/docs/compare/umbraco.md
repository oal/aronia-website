Umbraco is a .NET CMS from the Umbraco team. This page checks Umbraco 17.9.0 LTS and Umbraco 19.0.0, both released on 10 December 2026.
The checks ran on 26 December 2026. Aronia is in preview at version 0.1.0-preview.23.

## How Umbraco works

Umbraco uses the MIT licence. The self-hosted CMS costs nothing. Umbraco Cloud is managed hosting on Microsoft Azure. Heartcore is a separate headless SaaS hosted on Umbraco Cloud on Azure. Umbraco Cloud lists Starter at 45 euro per month, Standard at 280 euro, and Professional at 730 euro. Heartcore lists Starter at 60 euro per month, Standard at 300 euro, and Professional at 1,100 euro.

The marketplace lists commercial and open source packages. A secondary source, a Umbraco Community post in October 2026, reported over 750 packages supporting Umbraco 17. Umbraco has a longer public history than Aronia. The checked docs cover the backoffice, property editors, and headless setup in depth.

Umbraco 17 LTS runs on .NET 10.0 or higher. Umbraco 19 targets .NET 11. Umbraco 17 installs with SQLite or SQL Server. The checked requirements page gives SQL Server 2016 as the minimum. A Postgres provider was not found in the documentation checked for the Umbraco 17 requirements page.

All content uses a type. Document Types define fields on content nodes. Media Types define media properties. Member Types define user profiles. The backoffice Settings section creates Document Types. Properties use Data Types. Compositions share property groups across Document Types. Element Types are Document Types without templates. They hold reusable and repeatable content. Developers write C# for templates, composers, custom property editors, and NuGet packages. The checked docs do not define the schema itself as C# records. Aronia defines content types as C# records in its [content model](aronia:$content-model).

Umbraco has a built-in Content Delivery API v2. The API is opt-in and read-only REST. It serves JSON at `/umbraco/delivery/api/v2/content/...`. It supports expand, fields, fetch, filter, sort, preview with an API key, and culture through `Accept-Language`. The Management API is REST. It creates, updates, and manages content and configuration. Heartcore adds REST Content Delivery, Content Management, and GraphQL APIs on hosted infrastructure.

## Editing, drafts and review

The backoffice uses a tree. The main sections are Content, Media, and Settings. Built-in Block List and Block Grid editors compose content from predefined Element or Document Types. Saving and publishing are separate actions. Schedule sets a publish date and time.

Core has content version history. Editors can compare versions side by side. Editors can roll back to an earlier version. Core also has scheduled publishing. The checked Umbraco 18 docs set version cleanup to keep all versions for 4 days, prune to the latest version per day, and delete versions older than 90 days unless the version is marked prevent cleanup.

Aronia has an admin entry editor with autosave, live preview, and a content tree.

Multi-stage approval is not core. Umbraco Workflow is a licensed product. Its published price is 2,800 euro per year, per installation. Trial licenses exist with restrictions. Alternate Versions for additional draft versions also requires a licence.

Aronia has a shared draft and [changesets](aronia:$changesets). Drafts use field-level patches. A publish applies only the fields that changed. Two editors can publish changes to different fields on the same page. A change to the same field pauses for a conflict decision. Aronia also records an immutable version on every publish. Approval can be required, by default only for agent publishing in production.

Media sits in a media tree with Media Types. The physical file system is the default. An Azure Blob provider exists. Umbraco Cloud uses Azure Blob Storage, with one container per environment. In Aronia, assets are entries. Blobs can sit on S3 or Azure Blob Storage.

Umbraco localizes content with language variants by culture. Dictionary items hold shared strings. In Aronia, locales sit on variants. Fields can be localized or invariant.

## Agents, CLI and MCP

Umbraco ships scaffolding through `dotnet new`. Install the templates with `dotnet new install Umbraco.Templates`. Create a site with `dotnet new umbraco`.

Umbraco lists first-party MCP servers in its AI docs. The list includes CMS Developer MCP, CMS Editor MCP, Automate MCP, Engage MCP, and Forms-related servers. The Developer server exposes the Management API as MCP tools. The tools cover content, schema, media, and workflow operations. Developer and Editor servers run as standalone Node.js applications. They do not install as plugins into the site. They use an API user. Editor tools include publish, save and publish, rollback, schedule publish, and bulk schedule publish.

The first-party `@umbraco-cms/create-umbraco-mcp-server` package is a CLI toolkit and Claude Code plugin for custom MCP servers. The first-party SDK is `@umbraco-cms/mcp-server-sdk`.

Inference from the docs checked on 26 December 2026: an isolated agent changeset with field-level merge and a mandatory human approval gate before publish was not found in the documentation checked. The Editor tools named above can publish directly. Aronia puts agent writes in an isolated [changeset](aronia:$changesets) by default. The [agents](aronia:$agents) page describes the CLI and MCP paths. Aronia runs agent edits through the same [operation catalog](aronia:$apis) as the admin and Authoring API.

## What they have in common

Both systems run on .NET in their current lines. Both support SQLite for small installs. Both render with Razor or through headless front ends. Both schedule publishing. Both localize content by culture or locale. Both can store media on Azure Blob Storage. Both have first-party MCP support.

## If you use Umbraco today

No official importer or exporter between Aronia and Umbraco surfaced in the primary-source searches for the fact pack. The points below are inference from the two models, not measured migration results.

Inference: the move from Umbraco to Aronia has a short technical distance. Both systems use .NET. Razor templates may carry over in part. Document Types and property editors do not map one to one to Aronia C# records. Each type needs a record and field design in Aronia.

Inference: the database moves from SQL Server to Postgres 18 or to SQLite. Umbraco content nodes and properties need remapping to entries. Culture variants map in concept to Aronia locales. Per-property shared-across-cultures settings need review. Paid Workflow approval processes need remapping to Aronia changesets. Media Types need remapping. Cloud media on Azure Blob can stay on Azure Blob or move to S3. See [import content](aronia:$import-content).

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

Absence findings, not proof that a feature does not exist: first-party self-hosted GraphQL for Umbraco CMS was not found in the documentation checked on 26 December 2026. No Postgres provider was listed in the checked Umbraco 17 requirements page. The scope of Umbraco 19 search in core was not verified, so this page makes no claim about that search feature.
