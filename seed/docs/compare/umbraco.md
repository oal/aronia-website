Umbraco is a .NET CMS from the Umbraco team with a mature backoffice and a large package ecosystem.

## How Umbraco works

Umbraco is licensed under MIT, so the self-hosted CMS is free to run. Managed hosting is available on Microsoft Azure through Umbraco Cloud, and Heartcore is a paid headless SaaS on Azure. Umbraco also has a package marketplace with both commercial and open-source extensions. Aronia is licensed under MPL-2.0 and has no managed hosting or marketplace.

Umbraco runs on .NET with SQLite or SQL Server; its documentation does not list a PostgreSQL provider. Aronia runs on ASP.NET Core with PostgreSQL or a single [SQLite](aronia:$sqlite) file.

In Umbraco, content modelling happens in the backoffice Settings section. Document Types, Media Types, and Member Types define fields using Data Types, and compositions share groups of properties across Document Types. Developers write C# for templates and custom property editors. Aronia defines content types directly as C# records ([Content model](aronia:$content-model)).

For delivery, Umbraco includes an opt-in, read-only REST Content Delivery API alongside its REST Management API for content and configuration. Heartcore adds GraphQL on hosted infrastructure. Aronia includes a [Query API](aronia:$query-api) and read-only [GraphQL](aronia:$graphql) in core, plus in-process [Razor rendering](aronia:$razor-sites).

## Editing, drafts and review

Umbraco editors compose pages with Block List and Block Grid from Element Types. Editors can save drafts, publish immediately, or schedule a publish date and time. Core includes version history with side-by-side comparison and rollback.

Multi-stage approval is not in core. It requires the separate Umbraco Workflow add-on, whose free tier is capped at five approval groups and whose licensed tier costs €2,900 per year per installation. Alternate Versions for extra draft variants also requires a licence.

Aronia's [entry editor](aronia:$admin-editor) includes [live preview with click-to-edit](aronia:$preview) (stega marks), [editing on the page](aronia:$admin-preview), a shared draft, and isolated [changesets](aronia:$changesets). Drafts record field-level patches, so publishing applies only the fields that changed. Two editors can publish edits to different fields on the same page without overwriting each other; edits to the same field pause for a conflict decision. A component list counts as one field, so edits inside the same list conflict. Every publish records an immutable version, and [approval](aronia:$admin-review) can be required (on by default for agent publishing in production). See [Work a changeset](aronia:$work-a-changeset).

Umbraco stores files in a media tree with Media Types, using Azure Blob Storage on Umbraco Cloud. In Aronia, assets are entries whose blobs can live on [S3 or Azure Blob Storage](aronia:$blob-storage) ([Media](aronia:$media)). Both systems support [localization](aronia:$localization): Umbraco uses language variants by culture, while Aronia stores locales on variants with localized or invariant fields.

## Agents, CLI and MCP

Umbraco ships site scaffolding through `dotnet new`.

Umbraco documents first-party Developer and Editor MCP servers. The Developer server exposes the Management API as MCP tools and runs locally as a standalone Node.js application rather than a site plugin. The Editor server runs hosted (using backoffice OAuth) or locally over stdio (using an API user).

The documentation checked does not describe an isolated agent changeset with field-level merge or a mandatory human approval gate before publish, and the Editor MCP tools can publish directly. Aronia routes agent writes into an isolated [changeset](aronia:$changesets) by default through the same [operation catalog](aronia:$apis) that backs the admin and [Authoring API](aronia:$authoring-api). See [Agents](aronia:$agents), [CLI](aronia:$cli), and [MCP tools](aronia:$mcp-tools).

## What they have in common

Both run on .NET, support SQLite, support scheduled publishing, and can render with Razor or serve headless front ends.

## If you use Umbraco today

Neither system has a built-in importer or exporter for the other.

Moving from Umbraco to Aronia means redesigning Document Types and property editors as C# records, because they do not map one to one. You will also migrate data from SQL Server to PostgreSQL or SQLite, remap content nodes and culture variants to entries and locales (reviewing per-property shared-across-cultures settings), and rebuild Workflow approval processes and Media Types. Media already on Azure Blob Storage can stay there or move to S3. See [Import content](aronia:$import-content).

## Checked

Facts checked against primary sources on 26 December 2026. Where a feature is noted as not documented or not found, it did not appear in the documentation checked.

Primary sources:

- [Umbraco GitHub repository and license](https://github.com/umbraco/Umbraco-CMS)
- [Umbraco 17 installation requirements](https://docs.umbraco.com/umbraco-cms/17.latest/get-started/installation/requirements)
- [Umbraco 19 .NET 11](https://docs.umbraco.com/umbraco-cms/get-started/upgrading-and-migrating/version-specific)
- [Umbraco content types and structure](https://docs.umbraco.com/umbraco-cms/17.latest/model-your-content/content-types-and-structure/backoffice)
- [Umbraco headless and APIs](https://docs.umbraco.com/umbraco-cms/develop-with-umbraco/headless-and-apis)
- [Umbraco Content Delivery API](https://docs.umbraco.com/umbraco-cms/develop-with-umbraco/headless-and-apis/content-delivery-api)
- [Umbraco publishing and workflow](https://docs.umbraco.com/umbraco-cms/18.latest/manage-and-publish-content/publishing-and-workflow)
- [Umbraco Workflow pricing](https://umbraco.com/products/add-ons/workflow/)
- [Umbraco Workflow licensing](https://docs.umbraco.com/umbraco-workflow/installation/licensing)
- [Umbraco Cloud pricing](https://umbraco.com/products/umbraco-cloud/pricing/)
- [Umbraco Cloud media](https://docs.umbraco.com/umbraco-cloud/build-and-customize-your-solution/handle-deployments-and-environments/media)
- [Umbraco Heartcore pricing](https://umbraco.com/products/umbraco-heartcore/pricing/)
- [Umbraco MCP servers](https://docs.umbraco.com/umbraco-in-ai/mcp/mcp-servers)
- [Umbraco CMS Developer MCP Server](https://docs.umbraco.com/umbraco-in-ai/17.latest/mcp/mcp-servers/cms-developer-mcp)
- [Umbraco CMS Editor MCP Server](https://docs.umbraco.com/umbraco-in-ai/17.latest/mcp/mcp-servers/cms-editor-mcp)
- [Umbraco CMS Editor MCP tools](https://docs.umbraco.com/umbraco-in-ai/17.latest/mcp/cms-editor-mcp/available-tools)
- [Umbraco filesystem providers](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/configuration/filesystemproviders)
- [Umbraco marketplace](https://docs.umbraco.com/umbraco-dxp/marketplace/introduction)
