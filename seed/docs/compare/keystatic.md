Keystatic is a content editor that lives inside a Next.js, Astro, or Remix app. Aronia is a separate CMS with its own admin and database. Both define content in code and keep content in open source software. The choice turns on simplicity, delivery, and agent support.

## How Keystatic works

### Licence and hosting

Keystatic is MIT. You self host it inside your application. Keystatic Cloud is optional. There is no separate CMS server to run.

### Runtime and database

Keystatic runs with TypeScript and Node.js. It has no database. Content is Markdown, Markdoc, MDX, JSON, or YAML files in the application repository.

### Content model and delivery

Collections and singletons are code first. Keystatic has no REST or GraphQL delivery API. The Reader API is a Node.js library. It reads local files or a GitHub repository. Your front end reads content through that library.

### Aronia

Aronia is MPL-2.0 for the whole system, and it is in preview at 0.1.0-preview.23. Aronia runs on ASP.NET Core on .NET 10 and uses PostgreSQL 18 or a SQLite file. Content types are C# records. Code generation emits TypeScript from the same model.

Aronia renders with Razor or serves a headless front end through the Query API. GraphQL is read only. Aronia has no managed hosting and no marketplace. The site lists no customers or testimonials. You run the host, the database, backups, and upgrades yourself. Keystatic is lighter to run.

## Editing, drafts and review

Git is the versioning system in Keystatic. Commits and branches record changes. Review happens through Git history and pull requests. Drafts, scheduling, and an approval workflow were not found in the documentation checked.

Aronia has a shared draft and isolated changesets. Changesets publish atomically and merge at field level. Aronia supports scheduling and human review. Approval can be required, by default only for agent publishing in production.

Keystatic is stronger on simplicity. A team that already reviews code in pull requests gains no second review system. Aronia is stronger when content needs scheduling, approval, or a field level merge between editors.

## Agents, CLI and MCP

Keystatic has a scaffold CLI only. MCP was not found in the documentation checked. An agent that changes content in Keystatic changes files in a repository and relies on Git for review.

Aronia generates CLI verbs and MCP tools from one operation catalog. The same catalog backs the admin, the Authoring API, the CLI, and MCP. Agent writes land in an isolated changeset by default. Agent writes do not touch live content. Approval can be required, by default only for agent publishing in production.

## What they have in common

Both systems are open source and self hostable. Both define content in code. Both show unpublished work before publish: Keystatic in the app in the browser, Aronia through a draft or a changeset.

Both keep work in a place the team controls. Keystatic keeps files in a Git repository. Aronia keeps entries in PostgreSQL or a SQLite file, with your own backups and data location.

## If you use Keystatic today

Migration pain below is inference. No vendor importer or exporter between Keystatic and Aronia was verified in the checks for this section.

Moving from Keystatic to Aronia is medium pain by inference. You would map code first collections and singletons to C# records, move Markdown, Markdoc, MDX, JSON, and YAML files into database entries, and replace Git commits and pull requests with drafts and changesets. The Reader API path becomes the Query API, read only GraphQL, or Razor rendering.

Moving from Aronia to Keystatic is high pain by inference. C# records become code first collections in TypeScript, database entries become files in a repository, and changesets, scheduling, and approval have no direct equivalent in Git history and pull requests. A headless front end that uses the Query API loses that delivery path.

## Checked

- Version checked: no current core version was verified from a primary release page.
- Date checked: 26 December 2026.
- Aronia baseline: 0.1.0-preview.23.

Absence findings, not proof that a feature does not exist:

- Drafts, scheduling, and an approval workflow were not found in the documentation checked.
- A native multi locale model was not found in the documentation checked.
- MCP was not found in the documentation checked.
