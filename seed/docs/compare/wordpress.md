WordPress is a PHP CMS from the WordPress project. This page checks WordPress 7.2, released on 8 December 2026. The checks ran on 26 December 2026.
Aronia is in preview at version 0.1.0-preview.23.

## How WordPress works

WordPress is free software under GPL version 2 or later. WordPress.org is the free software download. WordPress.com is a managed hosted platform run by Automattic. WordPress.com has a free plan and paid plans. The software is free. Hosting is paid separately. Self-hosted sites run on shared hosting, dedicated servers, and enterprise hosts. WordPress.com adds CDN, SSL, and plugin access on paid plans.

Recommended requirements are PHP 8.3 or greater, MariaDB 10.11 or greater, or MySQL 8.4 or greater. HTTPS is recommended. Apache or Nginx is recommended. Legacy PHP 7.4 and MySQL 5.5.5 also work. Those versions are end of life and may expose security vulnerabilities.

Content is posts, pages, custom post types, taxonomies, and blocks. Custom post types are registered in code with `register_post_type()`. The block editor, Gutenberg, is the core editor. Blocks come from core and from plugins. Custom fields are not a typed core schema. Advanced Custom Fields, ACF, is a plugin that stores field values in `wp_postmeta`.

The REST API is in core. It provides JSON endpoints for posts, pages, taxonomies, media, users, and more. It is the foundation of the block editor. WPGraphQL is a WordPress plugin, not core. It provides a GraphQL schema and API. It was announced as a canonical plugin in October 2024. It remains a plugin. Headless use is therefore REST in core, or REST plus the WPGraphQL plugin.

## Editing, drafts and review

Gutenberg has been the core editor since WordPress 5.0. It has blocks for writing and design and a Site Editor. WordPress 7.2 added Entity Fields and Entity Actions APIs. Those APIs make editing interfaces easier to extend in a consistent way.

Revisions exist in core. Editors can compare revisions and restore an earlier revision. WP-CLI 3.0.0 added `wp post revision diff`, `restore`, and `prune` commands. Scheduling uses the Future status. Secondary sources describe publication through a future-post cron hook. The fact pack did not extract a primary core scheduling doc.

Secondary sources describe core approval as role based. Contributors can submit work for review and receive pending status. Editors or Administrators publish. Authors can publish their own posts. Multi-stage approval is plugin based. Examples include PublishPress Revisions and Editorial Workflow plugins.

Aronia has a shared draft and [changesets](aronia:$changesets). Drafts use field-level patches. A publish applies only the fields that changed. Two editors can publish changes to different fields on the same page. A change to the same field pauses for a conflict decision. Aronia also records an immutable version on every publish. Approval can be required, by default only for agent publishing in production.

Aronia has an admin entry editor with autosave, live preview, and a content tree. Media in WordPress sits in the Media Library as attachments in core. Offloading uploads to external storage uses plugins in practice. In Aronia, assets are entries. Blobs can sit on S3 or Azure Blob Storage.

WordPress gives UI language packs in core. Content translation uses plugins such as Polylang or WPML. In Aronia, locales sit on variants. Fields can be localized or invariant.

## Agents, CLI and MCP

WP-CLI is the command line interface for WordPress. The latest version found in the fact pack is 3.0.1. WP-CLI has shipped continuously since 2011. It installs and updates plugins and themes, imports content, creates users, exports databases, and manages multisite.

The Abilities API was introduced in WordPress 6.9 and expanded in 7.2. It registers typed, discoverable, executable abilities with permission callbacks.

The WordPress MCP Adapter is an official package in the AI Building Blocks for WordPress initiative, published on 4 February 2026. It installs as a plugin. It registers a default MCP server. It exposes abilities marked public for MCP as MCP tools. The adapter uses STDIO through WP-CLI or HTTP through the Automattic remote proxy. WordPress.com has a built-in MCP server with OAuth 2.1 for sites on WordPress.com. WordPress Studio has an MCP server for local sites.

Inference from the docs checked on 26 December 2026: the self-hosted path is a plugin plus explicit public marking, and abilities execute under permission checks. A changeset with mandatory human approval before publish was not found in the documentation checked. Aronia puts agent writes in an isolated [changeset](aronia:$changesets) by default. The [agents](aronia:$agents) page describes the CLI and MCP paths. Aronia runs agent edits through the same [operation catalog](aronia:$apis) as the admin and Authoring API.

## What they have in common

Both systems are open source and self-hostable for free. Both support headless delivery through a REST API. Both have revisions for earlier versions. Both schedule future publication. Both have first-party MCP support. Both localize content, though WordPress content translation runs through plugins and Aronia uses locales on variants.

## If you use WordPress today

No official importer or exporter between Aronia and WordPress surfaced in the primary-source searches for the fact pack. The points below are inference from the two models, not measured migration results.

Inference: the move from WordPress to Aronia has high content-model pain. Posts, pages, and block HTML do not map cleanly to typed records. Block content is often presentation, not structured data. Custom fields in `wp_postmeta`, especially ACF field groups, need manual schema design in C#. Themes and page builders are presentation layers with no Aronia equivalent. A headless rebuild is likely.

Inference: taxonomies, media attachments, and revisions need explicit mapping. WooCommerce or other plugin-dependent functionality has no Aronia equivalent in the current scope. Export through the REST API or WPGraphQL is possible. Field types, block markup, and plugin logic are lossy in export. See [import content](aronia:$import-content).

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

Absence findings, not proof that a feature does not exist: core scheduling was not extracted from a primary doc in the fact pack. Multi-stage approval in WordPress core was not found, and plugin examples are used instead. Exact per-term WordPress.com prices were omitted. The fact pack extraction dropped most numeric prices, so this page states only that the software is free and hosting is paid separately. No primary core doc for S3 or Azure media offload was extracted in the fact pack, so media offloading is stated as plugin practice.
