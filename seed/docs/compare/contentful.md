Contentful is a proprietary, vendor-hosted headless CMS built around spaces, environments, and a visual content modeler.

## How Contentful works

Contentful is SaaS only, with no self-hosted server. Spaces and environments separate content, and EU data residency is an add-on for Premium plans. The backend language and database are proprietary and not disclosed, with no database choice; the local MCP server runs on Node.js.

Contentful uses a UI-first content model. Teams define content types, fields, and validations in the web app, without declarative schema files. Locales are environment-level entities, localization is enabled per field, and locale limits vary by plan.

For delivery and management, Contentful provides a Content Management API, a Delivery API for published content, a Preview API for drafts, a Sync API, a generated GraphQL Content API, an Images API, and webhooks. Standard updates use optimistic locking (`X-Contentful-Version`) and replace the full resource rather than merging partial changes; entries also expose a JSON Patch endpoint for partial updates.

Aronia runs on ASP.NET Core with PostgreSQL or a [SQLite](aronia:$sqlite) file, defines content types as C# records with generated TypeScript ([Content model](aronia:$content-model)), and provides a [Query API](aronia:$query-api), read-only [GraphQL](aronia:$graphql), and in-process [Razor rendering](aronia:$razor-sites). Aronia has no managed hosting, marketplace, commerce support, or multi-tenant isolation.

## Editing, drafts and review

Contentful's web editor includes rich text and Markdown editors, live preview, presence, comments, and tasks. Contentful Studio adds visual page assembly on Enterprise-compatible plans.

Entries have drafts, published snapshots, and version history (on the `master` environment only), with snapshot comparison and restore. Scheduled publishing is included in Lite. Workflows depend on the space type. Starter Spaces have none, while localized workflows and locale-based publishing are Premium features and are also available on Enterprise Spaces. Free includes two roles and a Starter Space with two environments; audit logs are a Premium feature.

Aronia's [entry editor](aronia:$admin-editor) includes [live preview with click-to-edit](aronia:$preview) (via stega marks), [editing on the page](aronia:$admin-preview), typed section lists (`Components<T>`), and live presence with field claims ([Editing together](aronia:$admin-together)). It uses a shared draft and isolated [changesets](aronia:$changesets) with field-level patches, so publishing applies only the fields a writer changed. Changesets preview together and publish atomically, and [approval](aronia:$admin-review) can be required (on by default for agent publishing in production). See [Work a changeset](aronia:$work-a-changeset).

## Agents, CLI and MCP

Contentful ships a first-party CLI along with both remote and local MCP servers. The remote server uses OAuth and gates tools per space and per environment through a Marketplace app.

The local MCP server covers entries, content types, assets, releases, and AI Actions. It includes an opt-in `PROTECTED_ENVIRONMENTS` setting that blocks write and delete calls on listed environments. The documentation checked does not describe a separate human approval gate for agent writes or a draft-only rule for the local server.

Aronia backs the admin, [Authoring API](aronia:$authoring-api), [CLI](aronia:$cli), and [MCP tools](aronia:$mcp-tools) with one [operation catalog](aronia:$apis) ([Agents](aronia:$agents)). Agent writes land in an isolated changeset by default rather than in the shared draft or live content.

## What they have in common

Both keep version history and support localization, scheduled publishing, and webhooks.

## If you use Contentful today

Neither system has a built-in importer for the other.

Moving from Contentful to Aronia means exporting entries, links, locales, and workflow states, then mapping them to C# records and changesets. See [Import content](aronia:$import-content).

Moving from Aronia to Contentful means recreating C# records as UI content types and rebuilding changeset approval rules as workflows, keeping Contentful's space-type limits in mind.

## Checked

Facts checked against primary sources on 26 December 2026. Where a feature is noted as not documented or not found, it did not appear in the documentation checked.

Primary sources:

- [Contentful pricing](https://www.contentful.com/pricing/)
- [Usage limits](https://www.contentful.com/help/usage-limits-august-2026/)
- [Content Management API](https://www.contentful.com/developers/docs/references/content-management-api/overview/)
- [Entries](https://www.contentful.com/developers/docs/references/content-management-api/entries/)
- [API basics](https://www.contentful.com/developers/docs/references/api-basics/)
- [EU data residency](https://www.contentful.com/developers/docs/platform/eu-data-residency/)
- [Developer docs](https://www.contentful.com/developers/docs/)
- [CLI](https://www.contentful.com/developers/docs/tools/cli/)
- [MCP server](https://www.contentful.com/developers/docs/tools/mcp-server/)
- [Local MCP server](https://github.com/contentful/contentful-mcp-server)
- [Versions](https://www.contentful.com/help/content-and-entries/versions/)
- [Locales](https://www.contentful.com/developers/docs/tutorials/general/setting-locales/)
- [Service order feature descriptions](https://www.contentful.com/help/service-order-descriptions-slas-and-usage-limits/)
- [Assets](https://www.contentful.com/developers/docs/references/content-management-api/assets/)
- [AI Actions](https://www.contentful.com/developers/docs/references/content-management-api/ai-actions/)
