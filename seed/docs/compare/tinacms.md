TinaCMS stores content in Git and overlays visual editing on the rendered page. Aronia stores content in a database and edits it in a separate admin. Both define content in code. The choice turns on visual editing, delivery, and agent support.

## How TinaCMS works

### Licence and hosting

TinaCMS is Apache-2.0. You can self host the backend or use TinaCloud. Content stays in Git in both cases.

### Runtime and database

TinaCMS runs with TypeScript and Node.js. It has no database of its own in the model checked here. Content lives in Git files, and a data layer indexes those files. Named adapters include MongoDB and Upstash Redis. PostgreSQL support was not fully verified in the documentation checked.

### Content model and delivery

Collections and fields are code first. Content can be Markdown, MDX, JSON, or YAML. Delivery is GraphQL only.

The editor overlays the rendered page. You edit Markdown, MDX, JSON, and YAML content in place. That visual path is TinaCMS strength for sites built from files.

### Aronia

Aronia is MPL-2.0 for the whole system, and it is in preview at 0.1.0-preview.23. Aronia runs on ASP.NET Core on .NET 10 and uses PostgreSQL 18 or a SQLite file. Content types are C# records. Code generation emits TypeScript from the same model.

Aronia renders with Razor or serves a headless front end through the Query API. GraphQL is read only. Aronia has no managed hosting and no marketplace. The site lists no customers or testimonials. Aronia is weaker on those points than TinaCMS and TinaCloud.

## Editing, drafts and review

TinaCMS uses Git branches and pull requests for versioning. An editor who changes a branch creates a record in Git, and reviewers read the pull request.

Editorial Workflow on TinaCloud protects branches. It opens a pull request when an editor edits a protected branch. That workflow is paid on TinaCloud. Git review gives editors a path that needs no CMS approval system.

Aronia has a shared draft and isolated changesets. Changesets publish atomically and merge at field level. Aronia supports scheduling and human review. Approval can be required, by default only for agent publishing in production.

Aronia is stronger on field level merge and on approval inside the CMS. TinaCMS is stronger when Git review already fits the team and a CMS approval system would add a second process.

## Agents, CLI and MCP

TinaCMS has a first party CLI. A first party MCP server was not found in the documentation checked. The roadmap lists MCP as coming soon.

Aronia generates CLI verbs and MCP tools from one operation catalog. The same catalog backs the admin, the Authoring API, the CLI, and MCP. Agent writes land in an isolated changeset by default. Agent writes do not touch live content. Approval can be required, by default only for agent publishing in production.

## What they have in common

Both systems are open source and self hostable. Both define content in code. Both show unpublished work before publish: TinaCMS through Git and the rendered page, Aronia through a draft or a changeset.

Both preview headless content. The storage behind the preview differs. TinaCMS reads files from Git. Aronia reads entries from PostgreSQL or a SQLite file.

## If you use TinaCMS today

Migration pain below is inference. No vendor importer or exporter between TinaCMS and Aronia was verified in the checks for this section.

Moving from TinaCMS to Aronia is medium pain by inference. You would map code first collections to C# records, move Markdown, MDX, JSON, and YAML content into database entries, and replace Git branches and pull requests with drafts and changesets. GraphQL delivery becomes the Query API, read only GraphQL, or Razor rendering. Visual editing in place does not carry over.

Moving from Aronia to TinaCMS is medium to high pain by inference. C# records become code first collections in TypeScript, database entries become files in Git, and changesets have no direct equivalent in branches and pull requests. The approval rule inside Aronia would need a Git process to replace it.

## Checked

- Version checked: no current core version was verified from a primary release page.
- Date checked: 26 December 2026.
- Aronia baseline: 0.1.0-preview.23.

Absence findings, not proof that a feature does not exist:

- PostgreSQL support was not fully verified in the documentation checked.
- A shipped MCP server was not found in the documentation checked.
- An equivalent to isolated changesets with field level merge was not found in the documentation checked.
