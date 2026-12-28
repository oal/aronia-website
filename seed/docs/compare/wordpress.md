WordPress is an open-source PHP CMS from the WordPress project, backed by the largest plugin and theme ecosystem on the web.

## How WordPress works

WordPress is free software under GPL-2.0 or later. Self-hosted sites pay only for their own hosting, while Automattic operates WordPress.com as a managed hosting platform with free and paid plans.

WordPress runs on PHP with MariaDB or MySQL. Aronia runs on ASP.NET Core with PostgreSQL or a single [SQLite](aronia:$sqlite) file, is licensed under MPL-2.0, and has no managed hosting or marketplace.

WordPress models content as posts, pages, custom post types, taxonomies, and blocks. Custom post types are registered in PHP, and Gutenberg is the core block editor with blocks from both core and plugins. Custom fields are not a typed core schema; teams usually add them with plugins such as Advanced Custom Fields (ACF). Aronia defines content types as C# records ([Content model](aronia:$content-model)).

A REST API is built into core with JSON endpoints for content and media. GraphQL comes from the WPGraphQL plugin rather than core. Aronia includes a [Query API](aronia:$query-api) and read-only [GraphQL](aronia:$graphql) in core, along with in-process [Razor rendering](aronia:$razor-sites).

## Editing, drafts and review

Gutenberg is the core editor, covering both post writing and full-site layout through the Site Editor. Revisions and scheduled publishing are built in, with revision comparison and restore.

Core includes a pending-review status: a Contributor submits a post for review, and an Editor or Administrator publishes it. Multi-stage approval workflows come from plugins.

Aronia's [entry editor](aronia:$admin-editor) includes [live preview with click-to-edit](aronia:$preview) (stega marks), [full-screen preview](aronia:$admin-preview), a shared draft, and isolated [changesets](aronia:$changesets). Drafts record field-level patches, so publishing applies only the fields that changed.

Two editors can publish edits to different top-level fields on the same page without overwriting each other, while conflicting edits to the same field pause for a decision. A component list counts as one field, so two edits inside the same list conflict even if they touch different components. Every publish records an immutable version, and [approval](aronia:$admin-review) can be required (on by default for agent publishing in production). See [Work a changeset](aronia:$work-a-changeset).

WordPress stores uploads as attachments in the Media Library, using plugins to offload files to external object storage. In Aronia, assets are entries whose blobs can live on [S3 or Azure Blob Storage](aronia:$blob-storage) ([Media](aronia:$media)). WordPress core handles UI language packs and relies on plugins for content translation; Aronia stores locales on variants with localized or invariant fields ([Localization](aronia:$localization)).

## Agents, CLI and MCP

WP-CLI is the command-line tool for WordPress, handling plugin and theme updates, imports, exports, and site administration.

The Abilities API registers typed, discoverable, executable abilities with permission callbacks. The official WordPress MCP Adapter installs as a plugin, registers a default MCP server, and exposes abilities marked public for MCP as tools. WordPress.com and WordPress Studio also include built-in MCP servers.

For self-hosted sites, MCP requires the plugin and explicit public marking on each ability, and the documentation checked does not describe a changeset with a mandatory human approval gate before publish. Aronia routes agent writes into an isolated [changeset](aronia:$changesets) by default through the same [operation catalog](aronia:$apis) that backs the admin and [Authoring API](aronia:$authoring-api). See [Agents](aronia:$agents), [CLI](aronia:$cli), and [MCP tools](aronia:$mcp-tools).

## What they have in common

Both are open-source, self-hostable, include scheduled publishing and revision history in core, and can render pages on the server or serve headless front ends.

## If you use WordPress today

Neither system has a built-in importer or exporter for the other.

Moving from WordPress to Aronia means exporting content through the REST API or WPGraphQL and mapping posts, pages, taxonomies, media attachments, and revisions to typed C# records. Gutenberg block HTML rarely maps cleanly, because block markup often mixes presentation with data.

Custom fields need manual schema design in C#, and exports lose field types, block markup, and plugin logic. WordPress themes, page builders, and WooCommerce have no Aronia equivalents. See [Import content](aronia:$import-content).

## Checked

Facts checked against primary sources on 26 December 2026. Where a feature is noted as not documented or not found, it did not appear in the documentation checked.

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
