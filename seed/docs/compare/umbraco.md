Umbraco is a .NET CMS from the Umbraco team. This page checks Umbraco 17.9.0 LTS and Umbraco 19.0.0. The checks ran on 26 December 2026, against Aronia 0.1.0-preview.23.

## How Umbraco works

Umbraco uses the MIT licence, and the self-hosted CMS costs nothing. Umbraco Cloud is managed hosting on Microsoft Azure. Heartcore is a headless SaaS on Azure. Both are paid. Aronia is MPL-2.0, with no managed hosting and no marketplace. Umbraco has a marketplace with commercial and open source packages.

Umbraco runs on .NET. Umbraco 17 installs with SQLite or SQL Server. A Postgres provider was not found in the documentation checked for the Umbraco 17 requirements page.

Modelling is visual. Document Types define fields on content nodes, created in the backoffice Settings section. Developers write C# for templates and custom property editors. Aronia defines content types as C# records in its [content model](aronia:$content-model).

Umbraco has a built-in Content Delivery API v2, opt-in and read-only REST. The Management API is REST for managing content and configuration. Heartcore adds GraphQL on hosted infrastructure. Aronia offers read-only GraphQL.

## Editing, drafts and review

Block List and Block Grid compose content from predefined types. Saving and publishing are separate actions, and Schedule sets a publish date and time.

Core has content version history. Editors can compare versions side by side and roll back to an earlier version.

Multi-stage approval is not core. Umbraco Workflow is a licensed product, and Alternate Versions for extra draft versions also requires a licence.

Aronia has a shared draft and [changesets](aronia:$changesets). Drafts use field-level patches, and a publish applies only the fields that changed. Two editors can publish changes to different fields on the same page. A change to the same field pauses for a conflict decision.

Aronia records an immutable version on every publish. Approval can be required, by default only for agent publishing in production.

Media sits in a media tree with Media Types. Umbraco Cloud uses Azure Blob Storage. In Aronia, assets are entries, and blobs can sit on S3 or Azure Blob Storage.

Umbraco localizes content with language variants by culture. In Aronia, locales sit on variants, and fields can be localized or invariant.

## Agents, CLI and MCP

Umbraco ships site scaffolding through dotnet new.

Umbraco lists first-party MCP servers in its AI docs, including Developer and Editor MCP servers. The Developer server exposes the Management API as MCP tools. Developer and Editor servers run as standalone Node.js applications, not as plugins in the site.

Inference from the docs checked on 26 December 2026. An isolated agent changeset with field-level merge and a mandatory human approval gate before publish was not found in the documentation checked, and the Editor tools can publish directly. Aronia puts agent writes in an isolated [changeset](aronia:$changesets) by default. See [agents](aronia:$agents) for the CLI and MCP paths. Aronia runs agent edits through the same [operation catalog](aronia:$apis) as the admin and Authoring API.

## What they have in common

Both systems run on .NET in their current lines, support SQLite, Razor or headless front ends, scheduled publishing, localization, Azure Blob media, and first-party MCP.

Aronia has neither managed hosting nor a marketplace. Umbraco has both.

## If you use Umbraco today

No official importer or exporter between Aronia and Umbraco surfaced in the primary-source searches for the fact pack. The points below are inference from the two models, not measured migration results.

Inference. The move from Umbraco to Aronia has a short technical distance, since both systems use .NET. Document Types and property editors do not map one to one to Aronia C# records, so each type needs a record and field design in Aronia.

Inference. The database moves from SQL Server to Postgres 18 or to SQLite. Content nodes and properties need remapping to entries, and culture variants map in concept to Aronia locales, but per-property shared-across-cultures settings need review. Paid Workflow approval processes and Media Types need remapping. Cloud media on Azure Blob can stay on Azure Blob or move to S3. See [import content](aronia:$import-content).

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

Absence findings, not proof that a feature does not exist. First-party self-hosted GraphQL for Umbraco CMS was not found in the documentation checked on 26 December 2026, and no Postgres provider was listed in the checked Umbraco 17 requirements page. The scope of Umbraco 19 search in core was not verified, so this page makes no claim about that search feature.
