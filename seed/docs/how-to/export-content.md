Use `dotnet aronia export` to write entries from a running site into a plan folder that you can apply in another environment, or to update an existing plan in place with `--into` so edits made in the CMS flow back into your seed and its Markdown files. For the plan format, see [Plan format](aronia:$plan-format); to apply the plan, see [Import content](aronia:$import-content).

## What you need

- The Aronia CLI (`dotnet aronia`), signed in to the environment you export from.
- `content.visibility` wherever you apply a plan that sets visibility, because the export writes each entry's own [visibility](aronia:$visibility).

## Export entries to a plan

[`dotnet aronia export`](aronia:$cli) serializes existing content into a plan folder (`plan.yaml` plus published asset files in `files/`, restricted ones included), ready to apply in another environment. A file replaced in the shared draft of a published asset is exported too, read from the Authoring API, and the command prints no signed URL. A failed export leaves the folder as it was: it adds no file and changes none that was there. The exported plan sets `publish: false`, so applying it opens a changeset for review:

```sh
dotnet aronia export --type post --with-refs --out export/
```

Name entries by ID, path, or URL, using the same formats `dotnet aronia get` accepts. A page named more than once, or in more than one form, is exported once.

`--with-refs` adds referenced entries and their parents, but not route mounts. For a mounted collection, also include its mount page and settings by exporting the whole site or naming them explicitly. `--published-at` writes each published entry's earliest locale publish time into its `create` step as `publishedAt`, so the copy [keeps its dates](aronia:$plan-format#keeping-original-publish-dates). With `--into`, existing `publishedAt` values are preserved unless `--published-at` is passed.

Each `create` step includes the entry's [visibility](aronia:$visibility) when it is not public, and pages appear in tree order regardless of publish status. If an entry lacks a variant in the site's default locale, its `create` step uses the first locale it has (in site order).

With `--into`, a `create` step keeps its locale while the entry still has a variant in it; otherwise it moves to the entry's first available locale, preserving unchanged field formatting and existing `set` steps. Visibility and field values come from shared drafts (changes held only in a changeset are excluded). Applying a plan with `visibility` requires `content.visibility`, and omitting `visibility` leaves current visibility unchanged.

A plan applies into a changeset that does not see the shared drafts. Applying an export back to its source environment therefore proposes the shared drafts and changes nothing else.

With `--into`, rich-text internal links export as `aronia:$key` (or `aronia:$key#anchor`) when the target has a linkable key in the plan (no `#`, whitespace, control characters, or `<`, `>`, `\`, `(`, `)`, `[`, `]`, backtick, or `|`); otherwise they export as `aronia:<id>`. Links with a query string or targeting an unkeyed entry export as `aronia:<id>?<query>#<anchor>`. With `--out`, rich text exports as JSON documents referencing IDs because `--out` plans have no keys or `namespace`.

## Updating an existing plan with `--into`

`dotnet aronia export --into seed/plan.yaml` updates an existing key-based plan in place without rewriting unchanged parts.

- **Invalid plan shape:** If a value has the wrong type (such as `steps` not being a list), the command returns `badPlan` with the file location without fetching or writing anything.
- **Deleted and unexported steps:** On a full export (no refs, `--type`, or `--site`), steps for deleted entries are removed. Other unexported steps (entries outside your grants or only in open changesets) remain in place with a warning naming their locations and reason. Partial `--into` exports leave unexported steps untouched without warning.
- **Step order:** Existing steps keep their positions, including `set` steps placed before their `create` step (the host creates plan entries before running steps). The one exception is a `set` step for an image created only via `$asset` that appears before its first `$asset` step; it moves right after that step. New `set` steps go right after their `create` step, new entries append at the end, and sibling `create` steps reorder to match the page tree. Visibility-only `set` steps stay without `fields`.
- **Placement:** Rewritten steps keep `after` and `before` while sibling adjacency still holds, and update visibility. A path-based `parent` stays while it still resolves to the same parent; otherwise it switches to key or ID.
- **`move` steps:** Retained while `parent` (key, ID, or path) and `after`/`before` (key or ID) still match. Otherwise removed with a warning and recorded on `create`. Unexported `move` steps stay untouched.
- **Unknown properties:** Preserved automatically; if an unrecognized property sits on an unrewritten step, a warning notes its location.

## How `--into` compares and rewrites fields

`--into` evaluates writers in final step order across an entry's steps, and across an image's `$asset` values and `set` steps. Each value's writers include visibility, fields, and (for images) `blob` with name and focal point.

A key's first segment identifies its field (matching `RenamedFrom` aliases), and dotted or keyed paths update nested parts. Localized fields target the step's locale (or the site's default locale when omitted); invariant fields target the invariant part. Later whole-field writes replace earlier ones, and path writes update only their nested part.

Values are compared in Aronia's stored form:

- Matching values stay as written, preserving formatting, comments, and directives (`$key`, `$asset`, `$markdown`, `$blob`, `@files`). Rich text compares against the stored document (including constructs that produced warnings); rejected text never matches.
- Missing values and `null` compare equal, and a `null` list compares as `[]`.
- Numbers compare by value, timestamps in canonical form, decimals without trailing zeros, links without leading `#` or `?` and with empty parts omitted, old enum names as current keys, references as canonical GUIDs, blob hashes in lowercase, and text without preview marks.
- JSON fields compare exact values and rewrite in full at every depth.

### Rewriting changed fields

When a field's combined writers match the site, every writer stays as written. When they differ, `--into` rewrites only what changed:

- If the last writer writes the whole field, that writer gets the new value and earlier writers stay.
- If path writes follow the last whole value (or no writer writes the whole field), the last writer receives the whole field and path keys for that field are removed in that locale. A step never holds both a path and the whole field for the same field.
- Fields with no existing writer are added to the `create` step (for its locale and invariant part), to the last writer of that locale, or to a new `set` step after `create`. For images, they go into the last `$asset` value or a new `create` step.
- Default-valued fields are omitted unless already written in the plan. Withheld image fields keep the plan's value with a warning; withheld fields on other entries keep the plan's value silently.
- Multi-site plans, duplicate `set` steps, and `set` steps in a different locale from `create` follow the same rule.

Top-level renamed fields (`RenamedFrom`) keep their earlier key on entries, `$asset` values, and image `set` steps whether changed or not (unless the whole key matches a computed value). Nested renamed fields inside objects, components, lists, and dotted paths rewrite to their current keys even when unchanged so the plan applies cleanly.

## Assets, rich text, and lists with `--into`

An asset's blob keeps its `$blob` path while its hash matches; a new file writes a new `$blob` reference. Files download only when a new blob is written (unchanged `{ sha256, name }` blobs or blobs replaced by a later `set` step leave files untouched, and reused files never warn about unpublished or restricted assets). An explicit `{ sha256 }` without a name compares against the upload's name, and withheld blobs keep the plan's value.

Unchanged `$asset` values and matching image `set` steps stay as written. Moving or duplicating an asset reference copies its first `$asset` form without localized fields if the target step uses a different locale.

Only the final visibility writer is updated (or `create` receives it if non-public and unwritten). Plans with conflicting visibility steps keep them as written. A `set` step before `create` stays before it, and `create` receives any changed value.

### Images created only with `$asset`

Images created solely via `$asset` directives follow the same writer rule across their `$asset` values and `set` steps:

- **Blobs and renames:** A `set` step carrying `blob` writes bytes, name, and focal point; otherwise a renamed blob updates a named `$asset` value. Existing local files matching the stored hash are reused without re-downloading.
- **Promoting to a `create` step:** The export adds a dedicated `create` step (turning uses into `$key` references) when a change cannot be expressed by existing writers, when no remaining step creates the image, or when an earlier step references the image by ID (`{ id: … }`), `$key` (`{ $key: "asset:<hash>" }`), or a rich-text Markdown link (including nested links). Untyped `$asset` values and `set` steps on `$asset`-only assets scan internal links across the fields of every asset type, skipping fields that every type makes JSON or computes.
- **Removed writers and referenced images:** Removing the last writer of an image field while another step still uses the image moves the site's value to the last remaining writer (or promotes it to `create`). Images referenced by exported entries or selected directly are also updated in their last writer, even on unexported steps; untouched images stay as written.
- **Locales and renamed fields:** Images without a default-locale variant read from their first available locale. If a host variant has no matching `create` step, `$asset`, or non-default localized field in the plan, the export warns once with the entry and locale. Top-level renamed fields keep their earlier key unless shadowed by a computed value; nested renamed fields use their current keys.

### Rich text and list matching

Changed top-level rich text keeps its form (`$markdown`, inline or in a text file) when it still represents the same document, or becomes JSON otherwise. A changed JSON document without a `$asset` directive becomes Markdown when Markdown can represent it, and stays JSON only when it cannot (or when it contains `$asset`). A JSON document with a `$asset` directive stays JSON, and changed nested rich text becomes JSON.

Text files are written after the plan, and only when their content changed. If two values name the same text file with different content, the command warns, keeps the file for the first value, and writes the other inline. If a value names a file already used by a nested value or an unmapped step, the command warns, leaves the file untouched, and writes the differing value inline. A text file the plan's rules refuse on a step the export doesn't cover is left alone, with a warning per file that its links weren't counted.

List items match by key first, then by equal content, then by type with the most matching fields, and finally by position; no plan item is used twice. Items matched only by position lend their `$asset` values only to references to the same asset, and lend no text file.

:::callout{tone=tip title="Syncing CMS edits back into your seed"}
Run `dotnet aronia export --into seed/plan.yaml` to write CMS edits back into a key-based seed file. Rich text updates flow back into their Markdown files, new entries receive keys, deleted entries are removed, and re-applying the seed afterward is a no-op.
:::

## Check that it worked

- The folder holds `plan.yaml` and the exported files under `files/`; a failed export leaves the folder unchanged.
- The exported plan has `publish: false`, so applying it opens a changeset for review instead of publishing.
- After `--into`, unchanged parts of your plan keep their formatting and comments, and re-applying the seed plan is a no-op.
