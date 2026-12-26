WordPress is a PHP CMS from the WordPress project. This page checks WordPress 7.2. The checks ran on 26 December 2026, against Aronia 0.1.0-preview.23.

## How WordPress works

WordPress is free software under GPL version 2 or later. Automattic owns and operates WordPress.com, a managed hosting platform with free and paid plans. Hosting is included in WordPress.com plans. For a self-hosted site, the software is free and hosting is a separate cost.

The recommended stack is PHP 8.3 or greater with MariaDB 10.11 or greater or MySQL 8.4 or greater. Aronia runs on ASP.NET Core .NET 10 with PostgreSQL or a SQLite file. Aronia is MPL-2.0, with no managed hosting and no marketplace.

Content is posts, pages, custom post types, taxonomies, and blocks. Custom post types are registered in code, and Gutenberg is the core block editor, with blocks from core and from plugins.

Custom fields are not a typed core schema. Advanced Custom Fields, ACF, is a plugin for custom fields.

The REST API is in core, with JSON endpoints for content and media. WPGraphQL is a WordPress plugin, not core, and it provides a GraphQL schema and API. Aronia offers read-only GraphQL.

## Editing, drafts and review

Gutenberg is the core editor, with blocks for writing and design and a Site Editor.

Revisions and scheduling are core. You can compare revisions and restore an earlier revision.

Core has a pending review status. A Contributor submits a post for review, and an Editor or Administrator publishes it. Multi-stage approval is plugin based.

Aronia has a shared draft and [changesets](aronia:$changesets). Drafts use field-level patches, and a publish applies only the fields that changed.

Two editors can publish changes to different fields on the same page. A change to the same field pauses for a conflict decision.

Aronia records an immutable version on every publish. Approval can be required, by default only for agent publishing in production.

Media in WordPress is attachments in the Media Library in core. Offloading uploads to external storage uses plugins.

In Aronia, assets are entries, and blobs can sit on S3 or Azure Blob Storage.

WordPress core loads UI language packs. In Aronia, locales sit on variants, and fields can be localized or invariant.

## Agents, CLI and MCP

WP-CLI is the command line interface for WordPress. It installs and updates plugins and themes, and imports and exports content.

The Abilities API registers typed, discoverable, executable abilities with permission callbacks.

The WordPress MCP Adapter is an official package. It installs as a plugin, registers a default MCP server, and exposes abilities marked public for MCP as MCP tools. WordPress.com has a built-in MCP server, and WordPress Studio has an MCP server.

The self-hosted path uses a plugin and explicit public marking. A changeset with mandatory human approval before publish was not found in the documentation checked.

Aronia puts agent writes in an isolated [changeset](aronia:$changesets) by default, through the same [operation catalog](aronia:$apis) as the admin and Authoring API. See [agents](aronia:$agents) for the CLI and MCP paths.

## What they have in common

Both systems are open source and self-hostable for free. Both support revisions, scheduled publication, and first-party MCP. WordPress content translation runs through plugins, while Aronia uses locales on variants.

## If you use WordPress today

There is no importer or exporter between WordPress and Aronia.

Moving from WordPress to Aronia means exporting through the REST API or WPGraphQL, then mapping posts, pages, taxonomies, media attachments, and revisions to typed records. Block HTML does not map cleanly. Block content is often presentation, not structured data.

Custom fields need manual schema design in C#. Export loses field types, block markup, and plugin logic. Themes and page builders have no Aronia equivalent, and WooCommerce has none in the current scope. See [import content](aronia:$import-content).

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
- [Automattic press](https://automattic.com/press/)
- [WordPress pending review status](https://make.wordpress.org/support/user-manual/posts/post-editing-screen/post-editing-screen-metaboxes/)
- [WordPress post revisions](https://make.wordpress.org/support/user-manual/posts/post-revisions/)
- [Schedule a post](https://make.wordpress.org/support/user-manual/posts/schedule-a-post/)
- [MCP Adapter plugin](https://wordpress.org/plugins/mcp-adapter/)
- [Advanced Custom Fields plugin](https://wordpress.org/plugins/advanced-custom-fields/)
- [Offload Media plugin](https://wordpress.org/plugins/offload-media-cloud-storage/)
- [Microsoft Azure Storage for WordPress plugin](https://wordpress.org/plugins/windows-azure-storage/)

Absence findings, not proof that a feature does not exist. Multi-stage approval in WordPress core was not found in the documentation checked. Media offloading to S3 or Azure was not found in the core documentation checked, so the page states offloading as plugin practice.
