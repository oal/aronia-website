Optimizely CMS is two product lines, not one product. CMS 13 is a .NET application you run yourself. CMS (SaaS) is a separate vendor-hosted, headless product.

Both are proprietary and priced on quote. Aronia is in preview at 0.1.0-preview.23. The first version of Episerver CMS dates to 1997.

## How Optimizely works

CMS 13 runs on ASP.NET Core on .NET 10. It uses SQL Server only, with Azure SQL as an option. You can run it yourself or on Optimizely DXP.

CMS (SaaS) is vendor-hosted and versionless. Optimizely manages its updates. Aronia also runs on ASP.NET Core on .NET 10. Aronia uses PostgreSQL or a SQLite file, and it has no managed hosting.

Content types follow the product line. On the self-hosted line, content types are usually C# classes. The CMS 11 and CMS 12 docs describe the same code model as CMS 13, with classes decorated with ContentTypeAttribute. CMS (SaaS) types are defined in the UI or through the REST API.

Aronia defines content types as C# records. Codegen emits TypeScript from the same model. A self-hosted Optimizely team already writing C# types has the closest match to Aronia.

Delivery also splits by line. Optimizely Graph serves GraphQL for delivery. CMS 13 can also render in process with MVC.

Aronia serves a headless front end through the Query API and read-only GraphQL. Aronia can also render in process with Razor.

Optimizely is stronger on maturity and enterprise products. Visual Builder and DAM cover both product lines. Commerce Connect is an add-on to CMS 13.

Aronia has no commerce product and no multi-tenant isolation. Aronia is weaker on the size of its admin and documentation surface.

## Editing, drafts and review

Editing creates a draft automatically. Approval sequences can have several steps, with reviewers at each step. Scheduling and expiration are supported. A field level merge was not found in the documentation checked.

Aronia has a shared draft and isolated changesets. Changesets preview together and publish atomically, with a field level merge.

Approval can be required, by default only for agent publishing in production. Aronia supports scheduling and human review.

The review models differ in shape. Optimizely sequences approval across reviewers before publish. Aronia isolates a change in a changeset and merges at field level, so two writers can change different fields on the same entry.

Optimizely is stronger on multi-reviewer sequences. Aronia is stronger on field level merge.

## Agents, CLI and MCP

Both product lines have first-party MCP. CMS (SaaS) MCP needs a Mark instance. CMS 13 MCP needs package registration and auth setup. The self-hosted line has a first-party CLI for creating and updating CMS databases.

Aronia generates CLI verbs and MCP tools from one operation catalog. That catalog also backs the admin and the Authoring API.

Agent writes in Aronia land in an isolated changeset by default. Agent writes do not touch live content. Approval can be required, by default only for agent publishing in production. Aronia shares the same operation catalog across admin, API, CLI, and MCP.

## What they have in common

Both systems save work as a draft and publish it later. Both support scheduling and preview of unpublished work. Both ship first-party MCP. The self-hosted Optimizely line and Aronia both have a CLI.

CMS 13 and Aronia share ASP.NET Core on .NET 10 and C# types. Delivery is headless in both cases, through GraphQL. CMS 13 can also render in process, as Aronia can with Razor.

The shared stack is real. The licence, database, and hosting choices are not shared.

## If you use Optimizely today

There is no importer between Aronia and Optimizely.

Moving from the self-hosted line to Aronia keeps C# content types in shape. SQL Server data, approval sequences, Visual Builder, DAM, and Commerce need a rebuild.

CMS (SaaS) types defined in the UI or through the REST API become C# records in Aronia. Hosted delivery becomes a self-hosted install.

Moving from Aronia to Optimizely, C# records become C# classes on the self-hosted line, or types in the UI or through the REST API on CMS (SaaS). Changesets become approval sequences.

The self-hosted line requires SQL Server only. CMS (SaaS) is vendor-hosted.

## Checked

Version checked: two product lines, CMS 13 and CMS (SaaS), with no single version number covering both. Date checked: 26 December 2026. Aronia baseline: 0.1.0-preview.23.

Absence findings, not proof that a feature does not exist:

- A field level merge was not found in the documentation checked.
