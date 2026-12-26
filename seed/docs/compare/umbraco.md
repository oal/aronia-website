Umbraco is a .NET CMS from the Umbraco team. This page checks Umbraco against Aronia. Aronia is in preview.

## How Umbraco works

Umbraco uses the MIT licence, and the self-hosted CMS costs nothing.

Umbraco Cloud is managed hosting on Microsoft Azure. Heartcore is a headless SaaS on Azure. Both are paid.

Aronia is MPL-2.0, with no managed hosting and no marketplace. Umbraco has a marketplace with commercial and open source packages.

Umbraco requires .NET and installs with SQLite or SQL Server. A Postgres provider was not found in the documentation checked.

Content modelling happens in the backoffice. Document Types define fields on content nodes, created in the backoffice Settings section. Media Types and Member Types follow the same pattern. Properties use Data Types. Compositions share groups of properties across Document Types. Developers write C# for templates and custom property editors. Aronia defines content types as C# records in its [content model](aronia:$content-model).

Umbraco has a built-in Content Delivery API, opt-in and read-only REST. The Management API is REST for managing content and configuration. Heartcore adds GraphQL on hosted infrastructure. Aronia offers read-only GraphQL.

## Editing, drafts and review

Block List and Block Grid compose content from Element Types. Save keeps changes as a draft. Save and publish puts them live. Schedule sets a publish date and time.

Core has content version history. Editors can compare versions side by side and roll back to an earlier version.

Multi-stage approval is not core. Umbraco Workflow is a separate add-on. A free version has limits, including a maximum of five approval groups. The licensed version costs 2,800 euro per year, per installation. Alternate Versions for extra draft versions also requires a licence.

Aronia has a shared draft and [changesets](aronia:$changesets). Drafts use field-level patches, and a publish applies only the fields that changed. Two editors can publish changes to different fields on the same page. A change to the same field pauses for a conflict decision.

Aronia records an immutable version on every publish. Approval can be required, by default only for agent publishing in production.

Media sits in a media tree with Media Types. Umbraco Cloud uses Azure Blob Storage. In Aronia, assets are entries, and blobs can sit on S3 or Azure Blob Storage.

Umbraco localizes content with language variants by culture. In Aronia, locales sit on variants, and fields can be localized or invariant.

## Agents, CLI and MCP

Umbraco ships site scaffolding through dotnet new.

Umbraco lists first-party MCP servers in its AI docs, including Developer and Editor MCP servers. The Developer server exposes the Management API as MCP tools. It runs locally as a standalone Node.js application, not as a plugin in the site. The Editor server runs hosted or locally via stdio. Hosted Editor access uses the backoffice user's OAuth login. Local Editor access uses an API user.

An isolated agent changeset with field-level merge and a mandatory human approval gate before publish was not found in the documentation checked, and the Editor tools can publish directly. Aronia puts agent writes in an isolated [changeset](aronia:$changesets) by default. See [agents](aronia:$agents) for the CLI and MCP paths. Aronia runs agent edits through the same [operation catalog](aronia:$apis) as the admin and Authoring API.

## What they have in common

Both systems run on .NET, support SQLite, and use Razor or headless front ends. Both have scheduled publishing, localization, Azure Blob media, and first-party MCP.

Aronia has neither managed hosting nor a marketplace. Umbraco has both.

## If you use Umbraco today

No importer or exporter between Umbraco and Aronia was found in the documentation checked.

Both systems run on .NET. Document Types and property editors do not map one to one to Aronia C# records. Each type needs a new record and field design. The database moves from SQL Server to PostgreSQL or SQLite. Content nodes and properties remap to entries. Culture variants map to Aronia locales. Per-property shared-across-cultures settings need review. Workflow approval processes and Media Types need rebuilding. Cloud media on Azure Blob can stay on Azure Blob or move to S3. See [import content](aronia:$import-content).

## Checked

Checked 26 December 2026 against primary sources.
Absence findings mean the feature was not in the documentation checked.
