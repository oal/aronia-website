WordPress is a PHP CMS from the WordPress project. This page checks WordPress 7.2, released on 8 December 2026. The checks ran on 26 December 2026.
Aronia is in preview at version 0.1.0-preview.23.

## How WordPress works

WordPress is free software under GPL version 2 or later. WordPress.org is the free software download. WordPress.com is a managed hosted platform run by Automattic.
WordPress.com has a free plan and paid plans. The software is free. Hosting is paid separately.

Recommended requirements are PHP 8.3 or greater, MariaDB 10.11 or greater, or MySQL 8.4 or greater. HTTPS is recommended. Apache or Nginx is recommended.
Legacy PHP 7.4 and MySQL 5.5.5 also work. Those versions are end of life and may expose security vulnerabilities.

Content is posts, pages, custom post types, taxonomies, and blocks. Custom post types are registered in code with `register_post_type()`.
The block editor, Gutenberg, is the core editor. Blocks come from core and from plugins.
Custom fields are not a typed core schema. Advanced Custom Fields, ACF, is a plugin that stores field values in `wp_postmeta`.

The REST API is in core. It provides JSON endpoints for posts, pages, taxonomies, media, users, and more. It is the foundation of the block editor.
WPGraphQL is a WordPress plugin, not core. It provides a GraphQL schema and API. It was announced as a canonical plugin in October 2024. It remains a plugin.
Headless use is therefore REST in core, or REST plus the WPGraphQL plugin.

## Editing, drafts and review

Gutenberg has been the core editor since WordPress 5.0. It has blocks for writing and design and a Site Editor.
WordPress 7.2 added Entity Fields and Entity Actions APIs. Those APIs make editing interfaces easier to extend in a consistent way.

Revisions exist in core. Editors can compare revisions and restore an earlier revision. WP-CLI 3.0.0 added `wp post revision diff`, `restore`, and `prune` commands.
Scheduling uses the Future status. Secondary sources describe publication through a future-post cron hook; the fact pack did not extract a primary core scheduling doc.

Secondary sources describe core approval as role based. Contributors can submit work for review and receive pending status. Editors or Administrators publish. Authors can publish their own posts.
Multi-stage approval is plugin based. Examples include PublishPress Revisions and Editorial Workflow plugins.

Aronia has a shared draft and [changesets](aronia:$changesets). Drafts use field-level patches. A publish applies only the fields that changed.
Two editors can publish changes to different fields on the same page. A change to the same field pauses for a conflict decision.
Aronia also records an immutable version on every publish.

## Agents, CLI and MCP

WP-CLI is the command line interface for WordPress. The latest version found in the fact pack is 3.0.1. WP-CLI has shipped continuously since 2011.
It installs and updates plugins and themes, imports content, creates users, exports databases, and manages multisite.

The Abilities API was introduced in WordPress 6.9 and expanded in 7.2. It registers typed, discoverable, executable abilities with permission callbacks.

The WordPress MCP Adapter is an official package in the AI Building Blocks for WordPress initiative, published on 4 February 2026.
It installs as a plugin. It registers a default MCP server. It exposes abilities marked public for MCP as MCP tools.
The adapter uses STDIO through WP-CLI or HTTP through the Automattic remote proxy.
WordPress.com has a built-in MCP server with OAuth 2.1 for sites on WordPress.com. WordPress Studio has an MCP server for local sites.

Inference from the docs checked on 26 December 2026: the self-hosted path is a plugin plus explicit public marking, and abilities execute under permission checks.
No changeset with mandatory human approval before publish was found in the MCP Adapter docs.
Aronia puts agent writes in an isolated [changeset](aronia:$changesets) by default. The [agents](aronia:$agents) page describes the CLI and MCP paths.
Aronia runs agent edits through the same [operation catalog](aronia:$apis) as the admin and Authoring API.

## Side by side

| Dimension | Aronia | WordPress |
|---|---|---|
| Licence | MPL-2.0. Preview at 0.1.0-preview.23. | GPL version 2 or later. Software is free. |
| Hosting | Self-hosted only. No managed hosting is listed on the site. | Self-hosted free software. WordPress.com is managed hosting, paid separately. |
| Runtime | ASP.NET Core on .NET 10. | PHP 8.3 or greater recommended. Apache or Nginx recommended. |
| Database | Postgres 18 or a SQLite file. | MariaDB 10.11 or greater, or MySQL 8.4 or greater recommended. |
| Content model | C# records. Codegen emits TypeScript. | Posts, pages, custom post types, taxonomies, and blocks. Custom fields often come from plugins. |
| Delivery | In-process Razor or headless through the Query API. GraphQL is read-only. | REST API in core. GraphQL only through the WPGraphQL plugin. |
| Editor | Admin entry editor with autosave, live preview, and a content tree. | Gutenberg block editor and Site Editor in core since WordPress 5.0. |
| Drafts and review | Shared draft and changesets. Field-level patches. Approval can be required. | Revisions in core and Future status scheduling. Role-based pending status, in secondary sources. Multi-stage approval is plugin based. |
| Agents | Agent writes land in an isolated changeset by default. | MCP Adapter plugin exposes public abilities as MCP tools. WordPress.com and Studio have built-in MCP servers. |
| CLI and MCP | One catalog generates CLI verbs and MCP tools. | WP-CLI since 2011. First-party MCP Adapter plugin plus WordPress.com and Studio MCP servers. |
| Localization | Locales on variants. Fields can be localized or invariant. | UI language packs in core. Content translation through plugins such as Polylang or WPML. |
| Media | Assets are entries. Blobs can sit on S3 or Azure Blob Storage. | Media Library attachments in core. Offloading uploads to external storage uses plugins in practice. |

## What WordPress does better

WordPress has the largest plugin and theme ecosystem found in the fact pack, by a wide margin.
If you need a plugin for a task, WordPress gives you the largest directory to search first. Aronia has no marketplace.

The Gutenberg editor has been in core since WordPress 5.0. The Site Editor covers site-wide layout in the same editor.
If you need a block editor with years of use, WordPress provides it. Aronia is at preview stage, so its admin covers a smaller surface.

WordPress has broad hosting choice. Self-hosted sites run on shared hosting, dedicated servers, and enterprise hosts.
WordPress.com adds managed hosting, CDN, SSL, and plugin access on paid plans. Aronia has no managed hosting and no hosting price list.

WP-CLI has shipped continuously since 2011. It manages plugins, themes, imports, users, database exports, and multisite from the command line.
The Abilities API and MCP Adapter add a first-party agent path for self-hosted sites and for WordPress.com.
Aronia has a smaller ecosystem than WordPress.

## What Aronia does better

Aronia types the content model end to end. Content types are C# records. Codegen emits TypeScript from the same model.
A front end that uses a missing template gets a TypeScript error. The [content model](aronia:$content-model) page shows records, variants, components, and references.

Aronia runs on Postgres 18 or a SQLite file. WordPress recommends MariaDB or MySQL. If you need Postgres with a CMS, Aronia provides it.
The SQLite option matches a small single-process install. See [SQLite](aronia:$sqlite).

Aronia uses one operation catalog. The admin, Authoring API, CLI, and MCP run through that catalog. The [APIs](aronia:$apis) page lists the surfaces.
A change to a rule applies in every surface at the same time. WordPress separates WP-CLI, plugin abilities, and the MCP Adapter.

Aronia isolates agent writes by default. Agent edits go to an isolated changeset. They do not touch the shared draft or live content.
A reviewer can see the diff and a live preview before publishing a changeset when approval is required. By default, that requirement applies only to agent publishing in production. The [changesets](aronia:$changesets) page lists the states.
The [admin review](aronia:$admin-review) page shows the review step. Aronia has vector and semantic search. See [semantic search](aronia:$semantic-search).

Aronia localizes content with locales on variants. Fields can be localized or invariant. WordPress gives UI language packs in core.
Content translation uses plugins such as Polylang or WPML. If you need content translation without a plugin, Aronia provides it in the core model.

Aronia has limits that WordPress does not have. Aronia is at 0.1.0-preview.23. The site lists no customers and no testimonials.
Aronia has no managed hosting and no marketplace. GraphQL is read-only. Aronia has no commerce and no multi-tenant isolation.
Its ecosystem is smaller than WordPress's.

## What they have in common

Both systems are open source and self-hostable for free. Both support headless delivery through a REST API.
Both have revisions for earlier versions. Both schedule future publication. Both have first-party MCP support.
Both localize content, though WordPress content translation runs through plugins and Aronia uses locales on variants.

## If you use WordPress today

No official importer or exporter between Aronia and WordPress surfaced in the primary-source searches for the fact pack.
The points below are inference from the two models, not measured migration results.

Inference: the move from WordPress to Aronia has high content-model pain.
Posts, pages, and block HTML do not map cleanly to typed records. Block content is often presentation, not structured data.
Custom fields in `wp_postmeta`, especially ACF field groups, need manual schema design in C#.

Inference: themes and page builders are presentation layers with no Aronia equivalent. A headless rebuild is likely.
Taxonomies, media attachments, and revisions need explicit mapping. WooCommerce or other plugin-dependent functionality has no Aronia equivalent in the current scope.
Export through the REST API or WPGraphQL is possible. Field types, block markup, and plugin logic are lossy in export.
See [import content](aronia:$import-content).

## Checked

Checked on 26 December 2026. WordPress 7.2, released 8 December 2026. Aronia 0.1.0-preview.23.

Primary sources:

- [WordPress license](https://github.com/WordPress/WordPress/blob/master/license.txt)
- [WordPress requirements](https://wordpress.org/about/requirements/)
- [WordPress REST API handbook](https://developer.wordpress.org/rest-api/)
- [WordPress block editor FAQ](https://developer.wordpress.org/block-editor/getting-started/faq/)
- [WordPress 7.2 release notes](https://wordpress.org/news/2026/12/vince/)
- [WordPress future post hook](https://developer.wordpress.org/reference/functions/_future_post_hook/)
- [WP-CLI](https://wordpress.org/cli/)
- [WordPress MCP Adapter announcement](https://developer.wordpress.org/news/2026/02/from-abilities-to-ai-agents-introducing-the-wordpress-mcp-adapter/)
- [WordPress.com pricing](https://wordpress.com/pricing/)
- [WordPress.com hosting](https://wordpress.com/hosting/)
- [WordPress.com MCP server](https://wordpress.com/support/mcp/mcp-server/)
- [WordPress Studio MCP](https://wordpress.studio/docs/mcp-on-studio/)
- [WPGraphQL plugin](https://wordpress.org/plugins/wp-graphql/)
- [Polylang plugin](https://wordpress.org/plugins/polylang/)

Absence findings, not proof that a feature does not exist: core scheduling was not extracted from a primary doc in the fact pack. Multi-stage approval in WordPress core was not found, and plugin examples are used instead.
Exact per-term WordPress.com prices were omitted. The fact pack extraction dropped most numeric prices, so this page states only that the software is free and hosting is paid separately.
No primary core doc for S3 or Azure media offload was extracted in the fact pack, so media offloading is stated as plugin practice.
