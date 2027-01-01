Optimizely CMS comes as two separate proprietary products, both priced by quote: a self-hosted .NET CMS and a vendor-hosted headless CMS (SaaS).

## How Optimizely works

The self-hosted line runs on ASP.NET Core on .NET with SQL Server only, deployed on your own infrastructure or on Optimizely DXP. CMS (SaaS) is vendor-hosted and versionless, with updates managed by Optimizely. Aronia also runs on ASP.NET Core, uses PostgreSQL or a [SQLite](aronia:$sqlite) file, is licensed under MPL-2.0, and has no managed hosting.

Content modelling depends on the product line. On the self-hosted line, content types are C# classes decorated with `ContentTypeAttribute`. On CMS (SaaS), content types are defined in the UI or through the REST API. Aronia defines content types as C# records and generates TypeScript from the same model ([Content model](aronia:$content-model)).

Delivery also splits by product line. Optimizely Graph is a cloud service and is not available for self-hosted or on-premises deployments, so it does not serve GraphQL for the self-hosted line. The self-hosted line can render in process with MVC. Aronia serves [headless front ends](aronia:$headless) through its [Query API](aronia:$query-api) and read-only [GraphQL](aronia:$graphql), or renders in process with [Razor](aronia:$razor-sites).

Optimizely provides Visual Builder in both product lines. Its DAM is a cloud service and is not available for on-premises self-hosted installs. Commerce Connect is an add-on for the self-hosted line. Aronia includes [live preview with click-to-edit](aronia:$preview) (via stega marks), [editing on the page](aronia:$admin-preview), and typed section lists (`Components<T>`), without a standalone DAM, commerce product, or multi-tenant isolation.

## Editing, drafts and review

In Optimizely, editing creates a draft automatically. Multi-step approval sequences route drafts through designated reviewers at each stage, alongside scheduled publishing and expiration. Field-level merge is not documented.

Aronia's [entry editor](aronia:$admin-editor) uses a shared draft and isolated [changesets](aronia:$changesets) that preview together and publish atomically with field-level merge, so two writers can edit different fields on the same entry without overwriting each other. Aronia supports scheduling and [human review](aronia:$admin-review), and approval can be required (on by default for agent publishing in production). See [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Both Optimizely product lines have first-party MCP support: CMS (SaaS) requires a Mark instance, while the self-hosted line requires package registration and auth setup. The self-hosted line also ships a first-party CLI for creating and updating CMS databases.

The [Authoring API](aronia:$authoring-api) and its OpenAPI projection come from Aronia's [operation catalog](aronia:$apis) ([Agents](aronia:$agents)). The [CLI](aronia:$cli) has curated verbs plus generic `aronia op` / `aronia ops` over that catalog, and [MCP tools](aronia:$mcp-tools) expose the `[McpTool]`-marked operations plus hand-written composites (`whoami`, `describe_schema`, `preview_link`; stdio adds `upload_asset`, `schema_status`, `schema_plan`, `codegen`). Agent writes land in an isolated changeset by default and do not touch live content until published.

## What they have in common

Aronia and self-hosted Optimizely both run on ASP.NET Core on .NET, model content types in C#, support in-process server rendering or headless delivery, and support scheduled publishing.

## If you use Optimizely today

Neither system has a built-in importer for the other.

Moving from self-hosted Optimizely to Aronia keeps content modelling in C#, while SQL Server data, approval sequences, Visual Builder layouts, DAM, and Commerce integrations need rebuilding. Moving from CMS (SaaS) turns UI- or API-defined types into C# records and moves hosted delivery to a self-hosted install. See [Import content](aronia:$import-content).

Moving from Aronia to Optimizely means rewriting C# records as `ContentTypeAttribute` classes (self-hosted) or UI/API types (CMS SaaS), and rebuilding changesets around Optimizely's approval sequences.

## Checked

Facts checked against primary sources on 26 December 2026. Where a feature is noted as not documented or not found, it did not appear in the documentation checked.

Primary sources:

- [Optimizely CMS documentation](https://docs.developers.optimizely.com/content-management-system/docs)
- [Optimizely CMS (SaaS) documentation](https://docs.developers.optimizely.com/content-management-system/v1.0.0-CMS-SaaS/docs)
- [Optimizely Graph](https://docs.developers.optimizely.com/platform-optimizely/docs/optimizely-graph)
- [Optimizely Visual Builder](https://docs.developers.optimizely.com/content-management-system/v1.0.0-CMS-SaaS/docs/visual-builder)
- [Optimizely Commerce Connect](https://docs.developers.optimizely.com/customized-commerce/docs)
