Prismic is a hosted headless CMS for marketing pages. It is priced per repository, and it runs as a proprietary hosted platform. No single platform version number appeared in the primary sources checked. Aronia is in preview at 0.1.0-preview.23.

## How Prismic works

Prismic runs as SaaS only. Content sits in a hosted, proprietary store. The backend language and database were not disclosed in the sources checked. JavaScript and TypeScript front ends consume content through the APIs.

Aronia runs on ASP.NET Core on .NET 10 with PostgreSQL or a SQLite file. You self-host Aronia and control the database.

Page types use reusable slices. The editor assembles slices in a visual Page Builder. The Type Builder defines page types, custom types, and slices. The CLI syncs models and generates TypeScript types.

Aronia defines content types as C# records and generates TypeScript from the same model. Prismic is stronger on visual slice-based page building. Aronia is stronger on a typed C# model that fails the build on an unknown field type.

Delivery uses a REST Content API. GraphQL is read-only, but Prismic marks it deprecated and does not recommend it for new projects. Aronia also offers read-only GraphQL. Aronia adds a Query API for headless front ends and Razor rendering in process.

Prismic includes image processing and optimization on every plan, including Free. Aronia has no managed hosting, and Prismic takes that work off your hands.

## Editing, drafts and review

Revision history is available on all tiers. Releases bundle page changes, up to 200 pages in one release. A release can be previewed as a whole when your website is configured for previews, then published on demand or on a schedule.

Only Publishers, Administrators, and Repository Owners can publish a release. The same three roles can add pages to a release that already has a scheduled date. Writers can add pages only to releases without a scheduled date.

A formal multi-stage approval was not found in the documentation checked. Aronia has a shared draft and isolated changesets. Changesets preview together and publish atomically, with a field level merge.

Approval can be required, by default only for agent publishing in production. Aronia also supports scheduling and human review.

Releases and changesets group work before publish in both systems. Prismic is stronger on revision history on all tiers and on bundling up to 200 pages. Aronia is stronger on field level merge and on approval that can be required.

## Agents, CLI and MCP

Prismic ships a first-party CLI and a hosted MCP server. Document edits go to a release, not straight to live content. Other MCP writes, such as asset uploads, apply right away. Publishing still needs a Publisher, Administrator, or Repository Owner role. An agent change sits in a release for review before it goes live.

Aronia generates CLI verbs and MCP tools from one operation catalog. That catalog also backs the admin and the Authoring API. Agent writes land in an isolated changeset by default, and approval can be required, by default only for agent publishing in production. Prismic document edits in a release are closer to an Aronia changeset than to a direct publish.

## What they have in common

Both systems group work before publish, in releases or in changesets. Both preview unpublished work and publish on demand or on a schedule. Both ship a first-party CLI and MCP, and both deliver headless content through an API.

The store behind the work differs. Prismic keeps content in a hosted proprietary store. Aronia keeps content in PostgreSQL or a SQLite file on your host. Prismic is stronger on visual page assembly. Aronia is stronger on self hosting and open source terms.

## If you use Prismic today

There is no importer between Aronia and Prismic.

Moving from Prismic to Aronia, page types and slices become C# records and templates. Hosted content moves to PostgreSQL or a SQLite file. Releases become changesets. Publisher, Administrator, and Repository Owner roles become Aronia roles and approval rules.

Moving from Aronia to Prismic, C# records become page types and slices in the Type Builder. Razor rendering becomes a JavaScript or TypeScript front end. Changesets become releases. A self-hosted database becomes a hosted store.

## Checked

Version checked: no single platform version number in the primary sources checked. Date checked: 26 December 2026. Aronia baseline: 0.1.0-preview.23.

Absence findings, not proof that a feature does not exist:

- The backend language was not found in the documentation checked.
- The database was not found in the documentation checked.
- A formal multi-stage approval was not found in the documentation checked.
