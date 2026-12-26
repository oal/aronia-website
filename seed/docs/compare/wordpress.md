WordPress is a PHP CMS from the WordPress project. This page checks WordPress 7.2. The checks ran on 26 December 2026, against Aronia 0.1.0-preview.23.

## How WordPress works

WordPress is free software under GPL version 2 or later. WordPress.com is a managed hosted platform run by Automattic, with a free plan and paid plans. The software is free and hosting is paid separately.

WordPress runs on PHP with MySQL or MariaDB. Aronia runs on ASP.NET Core .NET 10 with PostgreSQL 18 or a SQLite file. Aronia is MPL-2.0, with no managed hosting and no marketplace.

Content is posts, pages, custom post types, taxonomies, and blocks. Custom post types are registered in code, and Gutenberg is the core block editor, with blocks from core and from plugins. Custom fields are not a typed core schema. Advanced Custom Fields, ACF, is a plugin for custom fields.

The REST API is in core, with JSON endpoints for content and media. WPGraphQL is a WordPress plugin, not core, and it provides a GraphQL schema and API. Aronia offers read-only GraphQL.

## Editing, drafts and review

Gutenberg is the core editor, with blocks for writing and design and a Site Editor.

Revisions and scheduling are core. Editors can compare revisions and restore an earlier revision.

Core approval is role based. Contributors can submit work for review and receive pending status, while Editors or Administrators publish. Multi-stage approval is plugin based.

Aronia has a shared draft and [changesets](aronia:$changesets). Drafts use field-level patches, and a publish applies only the fields that changed. Two editors can publish changes to different fields on the same page. A change to the same field pauses for a conflict decision.

Aronia records an immutable version on every publish. Approval can be required, by default only for agent publishing in production.

Media in WordPress is attachments in the Media Library in core. Offloading uploads to external storage uses plugins. In Aronia, assets are entries, and blobs can sit on S3 or Azure Blob Storage.

WordPress gives UI language packs in core. In Aronia, locales sit on variants, and fields can be localized or invariant.

## Agents, CLI and MCP

WP-CLI is the command line interface for WordPress. It installs and updates plugins and themes, and imports and exports content.

The Abilities API registers typed, discoverable, executable abilities with permission callbacks.

The WordPress MCP Adapter is an official package. It installs as a plugin, registers a default MCP server, and exposes abilities marked public for MCP as MCP tools. WordPress.com has a built-in MCP server, and WordPress Studio has an MCP server.

Inference from the docs checked on 26 December 2026. The self-hosted path uses a plugin and explicit public marking. A changeset with mandatory human approval before publish was not found in the documentation checked. Aronia puts agent writes in an isolated [changeset](aronia:$changesets) by default, through the same [operation catalog](aronia:$apis) as the admin and Authoring API. See [agents](aronia:$agents) for the CLI and MCP paths.

## What they have in common

Both systems are open source and self-hostable for free. Both support revisions, scheduled publication, and first-party MCP. WordPress content translation runs through plugins, while Aronia uses locales on variants.

## If you use WordPress today

No official importer or exporter between Aronia and WordPress surfaced in the primary-source searches for the fact pack. The points below are inference from the two models, not measured migration results.

Inference. The move from WordPress to Aronia has high content-model pain. Posts, pages, and block HTML do not map cleanly to typed records, and block content is often presentation, not structured data. Custom fields need manual schema design in C#. Themes and page builders are presentation layers with no Aronia equivalent.

Inference. Taxonomies, media attachments, and revisions need explicit mapping. WooCommerce has no Aronia equivalent in the current scope. Export through the REST API or WPGraphQL is possible, but field types, block markup, and plugin logic are lossy in export. See [import content](aronia:$import-content).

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

Absence findings, not proof that a feature does not exist. Multi-stage approval in WordPress core was not found in the documentation checked. No primary core doc for S3 or Azure media offload was extracted, so media offloading is stated as plugin practice.
