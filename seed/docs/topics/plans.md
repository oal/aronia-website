A **plan** is Aronia's portable YAML or JSON format for declaring intended content changes: seeding new environments, running imports, exporting content, and writing test fixtures. Plans apply as a single [changeset](aronia:$changesets), so nothing goes live until every step validates and publishes together. For a walk-through of an import, see [Import content](aronia:$import-content).

```yaml
version: 1
namespace: 5d0f7a3e-2c81-4b6a-9e47-8b1f6c3d2a95
changeset: { title: Seed the blog }
publish: true
steps:
  - create: frontPage
    key: home
    site: main
    locale: en
    fields:
      slug: home
      name: Loose Ends
      heading: Weekend projects, finished or not
      intro: Mostly bread, garden beds, old chairs and long walks.
  - create: category
    key: outdoors
    site: main
    locale: en
    parent: { $key: home }
    fields:
      slug: outdoors
      heading: Outdoors
      intro: Walks, weather and nights under canvas.
  - create: author
    key: marcus
    fields: { name: Marcus Bell, bio: "Marcus Bell repairs things, then goes for a walk." }
  - create: post
    key: lake
    site: main
    locale: en
    fields:
      slug: the-long-way-round-the-lake
      heading: The long way round the lake
      summary: "Eleven kilometres, one thermos and nobody else on the path."
      publishedOn: "2025-12-28"
      category: { $key: outdoors }
      author: { $key: marcus }
      body: { $markdown: "@texts/lake.md" }
```

## Plan step actions

Each entry under `steps` declares one action:

| Action | Behavior |
|---|---|
| `create: <type>` | Creates or updates an entry of `<type>`. Defaults to `mode: upsert` (use `mode: create` to fail if it exists, or `mode: update` to require it to exist). |
| `set: <target>` | Updates fields on an existing entry (by `{ $key }`, `{ id }`, or a bare ID) in the given `locale`. |
| `move: <target>` | Moves a tree page under a new `parent` and/or positions it with `after` or `before`. |
| `unpublish: <target>` | Unpublishes an entry (or one `locale` variant when `locale` is set). |
| `delete: <target>` | Soft-deletes an entry in the changeset. |

A `parent` can be given as `{ $key: home }`, `{ id: "…" }`, or `{ path: "/docs" }` (pointing to an existing published page), with `{ path: "/docs", locale: "nb" }` as the per-locale form of the path parent.

A `create` step looks a parent path up in its `site`, or, without one, in the first served site you can read. A `move` step looks it up in the moved page's own site, so it needs no `site`. A `move` step that names a site other than the page's is refused.

A target is an ID or a mapping with a `$key` or an `id`. A `parent` can also take `path` and `locale`, and `after` and `before` take a `$key` or an `id` only, not a path. A value of another type is refused with a JSON Pointer to it. A `locale` of `null` counts as left out.

An unknown key on a plan, step, or target is refused before anything is written, and the error lists the valid keys. For example, `unpublish: { $key: home, locale: nb }` is refused because `locale` belongs beside `unpublish`.

## Values in plans

Each field's value in a plan matches its kind in [Field types and attributes](aronia:$field-types). Applying a plan resolves `$key`, `$asset`, `$blob`, and `@file` references before calling `entries.create` or `entries.update`.

| Kind | Value in a plan |
|---|---|
| `text`, `slug`, `enum` | `"…"` (an enum's camelCase key) |
| `number`, `boolean` | `42`, `true` |
| `decimal` | `"19.99"` |
| `date`, `time`, `instant` | `"2027-03-01"`, `"09:30:00"`, `"2027-03-01T09:30:00Z"` |
| `geo` | `{ "lat": 59.9, "lng": 10.7 }` |
| `list` | `[ … ]` of the item's value; items can't be `null` |
| `richText` | `{ "$markdown": "…" }`, `{ "$markdown": "@texts/a.md" }`, `{ "$html": "…" }`, `{ "$html": "@texts/page.html" }`, or the document itself |
| `link` | `{ "kind": "internal", "ref": { "$key": "about" }, "anchor": "team", "query": "a=1" }` or `{ "kind": "external", "href": "https://…" }` |
| `ref` | `{ "$key": "kari" }`, `{ "id": "…" }`, or the ID as a string (not `{ "$id": … }`) |
| `refs` | `[ … ]` of `ref` values |
| `asset` | Same as `ref`, or `{ "$asset": "@files/hero.jpg", "alt": "…" }` to create the asset inline |
| `blob` (asset entries only) | `{ "$blob": "@files/hero.jpg" }`, or `{ "sha256": "…", "name": "hero.jpg" }` (not `$asset`) |
| `object` | `{ … }`, with its fields by key |
| `objects` | `[ { "key"?, "fields": { … } } ]` |
| `component` | `{ "type": "quote", "key"?, "fields": { … } }`, or `{ "type": "quote", "key"?, "ref": { "$key": "q1" } }` for a shared component |
| `components` | `[ … ]` of `component` values |
| `json` | Any JSON, such as `{ "key": "value" }` or `[ 1, 2 ]` |

- A slug is lowercase letters and digits, with `-` and `_` inside, starting and ending with a letter or digit.
- Component and plain-object item keys must be 1 to 16 characters (`a-z`, `A-Z`, `0-9`, `-`, `_`), start with a letter or digit, and be unique across every list and component in the entry's part. Omit `key` to have Aronia generate one.
- `$key` references work forward and backward within a plan.
- A `$asset`'s other properties are the asset's fields. `$key` works there in a field that can hold a reference, such as a `photographer` field on your own asset type: `{ "$asset": "@files/hero.jpg", "type": "photo", "photographer": { "$key": "kari" } }`. A text field such as `alt` refuses it, both when checking and when applying. `$markdown` and `$html` work in a rich-text field, and a `$asset` inside another `$asset` is refused.
- One file has one asset entry, however many `$asset` values name it. See [Two values for one file](#two-values-for-one-file).
- `@file` paths are relative to the plan's folder. `--files <dir>` changes where `$asset` and `$blob` paths are found, not where `$markdown` and `$html` paths are found.
- For a real example of a type, run `dotnet aronia export --type <type> --out <dir>` and read the plan it writes.

## Lists of plain objects

An item in a list of plain objects (such as `IReadOnlyList<LinkItem>`) is written as `{ key, fields }`, like a component without a type. Put its fields under `fields`, never on the item itself. `key` is optional on new items. If omitted, Aronia generates one. Like a component's key, it must be unique within the entry's part across every list and component in that part.

```yaml
- set: { $key: home }
  fields:
    links:
      - key: docs
        fields: { label: Documentation }
      - fields: { label: Contact }      # a key is generated
```

## Idempotent re-application

Each keyed step's entry ID is a deterministic UUIDv5 computed from the plan's `namespace` and the step's `key` (or an explicit `id` when provided). Re-applying a plan locates every existing entry for a keyed or `id`-bearing step and updates only the fields that drifted. A `create` step with neither `key` nor `id` gets a fresh ID on every application, so it is not located on re-application and running an unchanged plan again is not a no-op for it.

A `$key` reference can point forward to an entry declared later in the file. Pages preserve the order in which the plan creates them unless you specify `after` or `before`.

Applying a plan again creates no draft or changeset for an asset referenced by multiple `$asset` values. When updating an existing asset, each earlier `$asset` value omits fields that a later value for the same file also sets, and uses the last value's file name.

## Keeping original publish dates

When you import content that was already published somewhere else, give its `create` step the time it was first published there:

```yaml
- create: post
  key: launch-notes
  site: main
  publishedAt: 2019-05-14T08:00:00Z
  fields:
    slug: launch-notes
    heading: Launch notes
```

The entry's first publish records that time as its `firstPublishedAt` and `publishedAt` instead of the moment the plan publishes, so listings sorted by `publishedAt` show the imported posts in their original order rather than all at the time of the import. Later publishes record their own time, while `firstPublishedAt` keeps the original.

:::callout{tone=warning title="Backdating needs content.backdate, not admin's *"}
It needs the `content.backdate` permission, which the `admin` role's `*` does not include. Add it to a role for the users or tokens that run imports (see [Security](aronia:$security)). The local developer has it.
:::

- `publishedAt` can't be later than now. To publish something in the future, [schedule its changeset](aronia:$changesets) instead.
- Re-applying the plan is still a no-op. For an entry that was already published, `publishedAt` must match the time it was first published, or the step is refused. An unpublished entry takes a new date only when the plan's own changeset created it. If it sits in the shared draft, the step is refused so it does not change outside the changeset's review. Times are kept to the microsecond.
- `publishedAt` belongs to the entry, not to one locale. Two `create` steps in one plan that give the same entry different times are refused before any write, naming both steps. Give the entry the same time on every `create` step, or leave it off the others.
- Only the first publish takes the date. Before it, a preview lists the imported entry as new, and the publish puts it in place.
- Only the dates readers see change. The event log, change feed, and webhooks still record when the entry actually published here, so front ends and caches pick up imported content as usual.

`entries.create` in the Authoring API takes the same `publishedAt` field, a content migration's steps need the same permission, and [environment sync](aronia:$sync) preserves an entry's first publish date the same way only for entries new to the target, and only when the syncing actor holds `content.backdate` everywhere (a source time in the future is clamped to now).

## Markdown, directives, and assets

Rich text fields accept inline Markdown or a relative path to an adjacent Markdown file (`@texts/hello.md`). Embedded rich-text components use Markdown directives.

For content imported from another system, rich text fields also accept inline HTML or a relative path to an adjacent HTML file (`@texts/page.html` or `@texts/page.htm`). To send the literal text `@texts/page.html`, write `&#64;texts/page.html` (HTML decodes it to `@texts/page.html`; a leading backslash is stored literally). The host converts HTML on write and never stores raw HTML: links stay external, `target="_blank"` does not set `newTab`, images are skipped, and scripts, styles, and comments produce no text. Unsupported elements and features outside a field's allow-list are unwrapped or dropped with warnings.

Internal links can target another plan entry with `aronia:$<key>` or `aronia:$<key>#<anchor>`. Links with a query string, or links to an existing entry without a plan key, use `aronia:<id>?<query>#<anchor>` because plan keys may contain `?` and key links split only on `#`. A query or anchor cannot contain `#`, whitespace, control characters, `(`, `)`, `<`, or `>`. A link that breaks that rule is left as plain text and reported as unsupported (`unsafeLink`, or `keyLink` for a key link).

```text
:::callout{tone=tip title="Good to know"}
Read [Pages and routes](aronia:$routes) for route patterns.
:::
```

Plans can reference local files relative to the plan folder and upload only blobs the host does not already hold. An asset step's blob field names its file with `{ $blob: "@files/hero.jpg" }`, which is the format `export` writes for files in `files/`. A field that takes an asset can instead create one inline with `{ $asset: "@files/hero.jpg", alt: "…" }`.

Pass `--files <dir>` to `apply` or `seed` to look up `$asset` and `$blob` paths in that folder instead of the plan's folder. The same path rules apply: paths must be relative and stay inside the folder (no drive letters, `..`, or symlinks pointing outside). `$markdown` and `$html` files still resolve relative to the plan's folder. The plan file cannot set this folder; pass it on the command line.

### Two values for one file

One file maps to one asset entry, so multiple `$asset` values naming the same file write to the same entry. The last value wins:

- The first value that names the file creates the entry, using the type it specifies or the default type for the file's kind, and writes all its own fields.
- A value that updates an existing entry omits each field that a later value for the same file also sets, and uses the last value's file name. Re-applying the plan therefore changes nothing.
- A renamed field counts as the same field under both its old and new names. A localized field matches only within the same locale (a step without a locale uses the default locale).

When two `$asset` values for the same file disagree on a field, `plans.check` and `plans.apply` emit one `assetValueConflict` warning per file naming the fields and the paths of the replaced value and the last value. A field set by only one value, or a differing file name, does not trigger the warning. An unuploaded file gives no warning if the first value omits a type.

Once the asset entry exists, an invalid field value that a later value overrides is no longer refused on apply (`plans.check` still reports it).

### Refused file uploads

The CLI uploads a plan's referenced files before applying the plan. If the host refuses any uploads (`badUpload`, `uploadTooLarge`, or `imageTooLarge`), the CLI tries the remaining files before stopping prior to `plans.apply` with a single `usage` error using the first refusal's `reason`. The message names up to ten refused files relative to the lookup folder (the plan's folder or the `--files` folder), while `details.files` lists every refused file with its `path`, `reason`, and `message`. Nothing in the plan is applied.

Pass `--skip-refused-files` to `apply` or `seed` to skip refused files that are the sole value of an optional field, an optional field nested inside a component or plain object, or an item in a reference list. Those fields or items are omitted, with a `skippedFile` warning naming the step, JSON Pointer (such as `/steps/0/fields/hero`), and file.

The plan is still refused (with nothing applied) for a required field, the last item of a required list, the file of a new asset entry, or a file inside rich text; `details.notSkippable` lists those locations. Only refusals of the file itself are skipped: an unreachable host, storage failure, missing permission, rate limit, or missing blob store always stops the command immediately.

Files that uploaded stay on the host, so fixing the refused files and applying again uploads only what is missing. Other errors still fail immediately.

## Applying plans and large runs

Apply any plan file with [`dotnet aronia apply`](aronia:$cli) (or `dotnet aronia seed` for the project's default seed plan configured in `aronia.json`):

```sh
dotnet aronia apply seed/plan.yaml --dry-run      # preview every step in a rolled-back transaction
dotnet aronia apply seed/plan.yaml --no-publish   # stage as an open changeset for review/approval
```

A plan is read as JSON when its file name ends in `.json`, and as YAML otherwise. A YAML flow collection must stay on one line, so a JSON object written over several lines goes in a `.json` file. JSON plans may include comments and trailing commas. Both `apply` and `seed` take `--files <dir>` and `--skip-refused-files` (see [Markdown, directives, and assets](#markdown-directives-and-assets)).

The changeset gets its name from `changeset.title` in the plan. When you apply the same plan again and again, as with a seed, pass `--title` (and `--description`) to `apply` or `seed` to say what changed this time. Otherwise every changeset in the admin has the same name:

```sh
dotnet aronia seed --title "Add the shipping guide"
```

A changeset the plan already writes into (`changeset.id`) keeps its own title.

When a plan has more steps than `Aronia:Plans:DryRunStepLimit` (default 500), Aronia applies it asynchronously in transactional chunks of 100 steps (`Aronia:Plans:ChunkSize`) and publishes atomically at the end. Pass `apply --no-wait` to detach immediately; `seed` has no `--no-wait` and always follows the run to completion. If a run fails or is canceled midway, re-applying the same plan resumes from its last checkpoint. The title and description count as part of the plan, so pass the same `--title` and `--description` as before. Each actor can have five unfinished runs at a time (`Aronia:Plans:MaxUnfinishedRuns`); starting another fails with `tooManyRuns`.

Steps can be in any order: a page's step can come before its parent's. If a page depends on a chain of more than 100 parents that all come later in the plan, Aronia refuses the plan with `tooComplex`, so put parents first in very deep trees.

Each step in a plan's answer names the entry it touched: `index`, `action`, `entry`, `outcome`, and, when known, `type`, `key` (when the plan gives one) and `title` (the title listings show, read after all steps and before publishing). `title` is `null` when the entry's type is unknown, its site is not readable, or the title is personal data the caller may not see. `dotnet aronia apply --dry-run` prints one line per changed step, for example:

```text
  3: delete article 'Old news' (old-news) 0b6f8a1c-5b26-4a0e-9d3a-1c2b3d4e5f60 deleted
```

A plan large enough to run in chunks lists no steps in its answer or result: it reports outcome counts and its changeset.

### Incomplete-field warnings

Applying a plan without publishing also warns about fields left incomplete. After all steps run, Aronia checks the final state of each entry and locale the plan touched and reports every `requiredMissing` and publish-time field validation problem in the final state, pointing to `/steps/{index}{pointer}` on the last step that wrote that entry and locale. If a later step fills the field, no warning is emitted. Publishing plans skip these warnings because publish validation already rejects incomplete content.

Both checking and applying a plan warn `assetValueConflict` when two `$asset` values for one file differ in a field. See [Two values for one file](#two-values-for-one-file).

Each result returns at most 100 warnings and ends with a `moreWarnings` entry holding the remaining `count`. For large plans that run in chunks, chunk warnings are accumulated and reported once in the completed run's result, capped the same way, and `assetValueConflict` is reported once at the end. The CLI prints warnings to stderr, and JSON output includes them in `meta.warnings`.

### Applying into an existing changeset

Applying a plan into an existing open changeset (using `changeset.id`) returns an `unnamedEntries` warning for entries created in that changeset that no step of the plan names or touches. For example, renaming a `$key` leaves the old entry's draft in the changeset, and removing a step leaves behind the entry it created. Edits to entries that already existed before the changeset do not warn. The plan still applies as normal and removes nothing.

The warning includes `count` (the total) and `entries` (the first 10 IDs), and its message lists each entry by type and ID only. Run `dotnet aronia cs show <id>` to inspect the changeset with titles you have access to, and `dotnet aronia op changesets.removeEntry changeset=<id> entry=<entry>` to remove an entry. A dry run returns the same warning, and a chunked run reports it once at the end.

### Replacing a failed run's changeset

Editing a plan to fix a failed step creates a different plan. When the failed or cancelled `plans.apply` run's changeset is untouched plan output of the same actor, applying the corrected plan abandons that changeset first and applies from step 0 in its own new changeset. A key or field you removed is therefore not published.

The changeset is untouched when all of these hold:

- It is still open at version 1.
- Its only author is that actor.
- It has no live lease and no saved version.
- No queued or running run names it.
- Nobody edited it after the run failed.

If the changeset was edited, or is otherwise not replaceable, the apply is refused with `entryInAnotherChangeset`, which names the changeset in its `changeset` field. Either abandon it first (`dotnet aronia cs abandon`, which removes every entry created in it), or target it at the top of the fixed plan with `changeset: { id: <changeset>, title: <title> }`.

A failed run that is refused with a problem and wrote nothing deletes the empty changeset it made, with a `changeset.abandoned` event. The changeset stays when recording the failure is refused (for example, the actor was disabled or its token was revoked), and for a cancelled run, a run given up as `runInterrupted`, or an unexpected internal error; applying the same plan again resumes it.

### Dry runs on large plans

A plan larger than `DryRunStepLimit` cannot be dry-run because its steps are not applied until the run starts, so a dry run fails with `usage`/`notSupported`.

The exception is an agent's dry run of a plan that publishes, which it needs for the confirm token. In that case, nothing is applied, no steps are listed, and the result includes a `notDryRun` warning with the step `count` (printed on stderr by the CLI, or in `meta.warnings` in JSON).

Both the warning and the refusal name `aronia apply --check` and `plans.check` as the way to check a large plan. To check a large plan before publishing, run `dotnet aronia apply plan.yaml --check` (no transaction and no dry-run limit; the check step cap applies), then apply it with `--no-publish`, validate its changeset, and publish it.

## Check a plan before applying it

Run `dotnet aronia apply plan.yaml --check` to validate a plan without applying it. The command calls the read-only `plans.check` operation: it writes nothing, takes no locks, emits no events, and has no transaction or dry-run limit.

Add `--empty` to check the plan as if there were no entries, as a seed is applied after a reset:

```sh
dotnet aronia apply seed/plan.yaml --check --empty
```

With `empty: true`, stored entries, changesets, changes and drafts are ignored, and every key and id must come from the plan itself. Use it for a seed plan that will run against an empty database. `aronia reset` does this check before deleting anything, and deletes nothing if the plan is invalid; `--empty` requires `--check`.

`plans.check` supports up to `Aronia:Plans:CheckStepLimit` steps (`50,000` by default) and a work budget of `1,000,000` JSON nodes plus 20 times the plan's own nodes for copied and walked values. Simple-field `set` steps (text, slug, enum, number, boolean, decimal, date, time, instant, geo, link, ref, refs, asset, blob) copy only that field and stay linear on large entries, while structural fields (component, components, object, objects, richText, list, json) walk the entry's components and copy the field. Repeated heavy updates on a large entry can exceed the budget and stop with `usage`/`tooComplex`; split the plan or run `dotnet aronia apply --dry-run` instead.

```sh
dotnet aronia apply seed/plan.yaml --check
```

The check catches what applying or publishing would refuse, returning the step index and a JSON Pointer to each field:

- **Schema and types:** Unknown content types, fields, or properties on a step's target. The top-level field of a nested path is checked even on stored entries (for example, `nope.deep` reports `unknownField` when `nope` is not a field).
- **Values and required fields:** Wrong value shapes, patterns, formats, limits, and missing required fields. Findings that only publishing refuses (such as a missing required field) are marked `publishOnly`: they are **warnings** when `publish: false` (the plan stays `valid` and the CLI exits `0`), and problems when `publish: true`. `warnings` also carries advisory warnings that never make the plan invalid, such as `assetValueConflict`, with `publishOnly: false`.
- **Rich text, components, and retired fields:** Disallowed component types or rich-text nodes, invalid Markdown, and writes to retired or renamed fields on `create`, `set`, and inside components.
- **Keys and step order:** `$key` references, duplicate keys, missing parent or neighbor keys, malformed target/`$key`/`$asset` shapes (typed `usage` problems), `mode: update` without a key or ID, and `after`/`before` on a non-tree entry. Writing a part after deleting or unpublishing it, or deleting or unpublishing a part after a `set` or `create` that writes fields to it, fails with `usage`/`badInput`. Unpublishing one locale leaves invariant fields and other locales writable. Deleting twice, or deleting then unpublishing, is accepted.
### Existing entries and named changesets

The check reads stored entry heads and changeset states in bulk. If an entry already exists in the target layer (or an earlier or later `create` step creates it, so `mode: update` before an `upsert` is accepted), create-only rules are skipped: its type and site come from the stored head, existing pages may omit `site` or a required `parent`, and retired types can be upserted.

Existence and state mismatches return typed errors:

- `conflict`/`entryExists`: wrong type or `mode: create` on an existing entry.
- `not_found`/`entry`: `mode: update` on a missing entry, or writing fields, `visibility`, `after`, `before`, or `publishedAt` to a deleted entry.
- `conflict`/`entryInAnotherChangeset`: the entry exists only in another open changeset (reported as `not_found`/`entry` on `set` or `delete`).

A `create` or `update` with no fields, `visibility`, `after`, `before`, or `publishedAt` writes nothing and skips deleted, taken-down, and locale checks. Entries left in an abandoned or published changeset are treated as new for `upsert`/`create` and missing for `update`.

For **named changesets** (`changeset.id`), the check reads the changeset's changes and draft part keys in two bulk queries (without loading draft field values), ignoring entries outside the caller's sites. Deleting or unpublishing an entry created or drafted in the changeset, or writing fields to a part it deletes or unpublishes, fails with `usage`/`badInput`. Taking one locale down leaves invariant fields and other locales writable.

With `empty: true`, nothing stored is read: existing entries, changesets, changes and drafts are ignored, and every target, neighbor, parent and reference must be made by the plan itself. A named changeset id is kept for the check's rules, but its stored state is ignored.

### What `plans.check` does not verify

The result includes a `notChecked` list of things `plans.check` does not verify:

- Routes and tree placement (including allowed child types and neighbor sibling positions)
- Uniqueness against stored entries
- Plan-wide permissions (`content.write`, `content.publish`, `content.visibility`, `content.backdate`) and entry- or field-level permissions
- Stored fields the plan leaves untouched and whether a write actually changes a stored value
- Published integrity (required references staying live and visible, live children, invariant locale)
- `publishedAt` on an existing entry, blob upload status or media types, references outside the caller's grants, and whether a named changeset is still open
- Unfinished runs: whether the actor already has as many unfinished runs as `Aronia:Plans:MaxUnfinishedRuns` allows, for a plan large enough to apply as one

Nested patch paths on stored entries whose values aren't read appear in `notChecked` only when a step uses one.

With `empty: true`, `notChecked` is shorter because nothing stored is read. It still lists:

- routes and tree placement
- uniqueness between the plan's own entries
- entry and field permissions, and plan-wide permissions
- approvals
- blob uploads and media types
- unfinished runs

Stored fields, published content, references to stored entries, whether a write changes anything, `publishedAt` on existing entries, and changesets are not checked in that mode.

References to stored entries are read in bulk to validate their type and site, using only entries the caller can read.

| Step kind | What the check covers |
|---|---|
| `create` (`upsert`, `create`, `update`) | New entries: type, site, keys, namespace, duplicate keys, placement rules, locale, `publishedAt`, `visibility`, keyed singleton keys, fields, components, rich text, Markdown, assets, and references. Existing entries: stored type and site, field updates (untouched required fields omitted), retired types, and `create`/`update` existence rules. |
| `set` | The target, its locale, its fields and references when its type is known from the plan or the stored head, the read-only rule on retired fields, required fields the step clears, and the top-level name of a nested path. A set after the same entry is deleted or unpublished is refused. |
| `move` | The target entry, that it is a tree page, that a `site` it names is the page's, and that its parent and neighbor targets exist. Tree cycles and routes are not checked. |
| `delete` | The target entry; whether the plan or named changeset created it or drafts it; whether the plan already deleted it (deleting twice is accepted); and an earlier write in the plan or changeset draft, which refuses the delete. |
| `unpublish` | The target entry, its locale and variants, whether the plan or named changeset created or drafts it, and an earlier write in the plan or changeset; a later set on it is refused. |
| `publish` | Not run. Publishing's own validation (routes, uniqueness, published content staying whole, stored fields, approvals, and publish permission) is in `notChecked`. |
| Content migrations (`migrations.run`) | There is no plan document to check before the migration runs; its generated steps pass the same rules as they apply. Apply a migration with `publish: false`, validate its changeset, and publish it. |

Local `$asset`, `$blob`, and `$markdown` files are resolved before the check. A missing file fails before anything is uploaded. `--check` does not upload files: it hashes local files and sends their SHA-256, so the host checks the plan without needing them uploaded.

`--check` conflicts with `--dry-run`, `--confirm`, `--idempotency-key`, `--no-wait`, and `--skip-refused-files`. It exits `0` when the plan is valid (even with publishing warnings) and `5` when it finds problems. With `--json`, the result is in the usual `data` envelope: `valid`, `problems` (at most 100, with `problemCount` the total), `warnings` and `warningCount` for publishing-only findings when `publish: false`, `notChecked`, and `unresolvedKeys` (at most 100, with `unresolvedKeyCount` the total) for keys no step defines (a key reported as missing is not also listed as unresolved). The CLI text prints each problem, publishing warning, unresolved key, and the `notChecked` list.

Path names longer than 200 characters and messages longer than 2,000 characters are truncated with `…`. An unknown field is reported once without inspecting its contents.

`plans.check` needs only the `content:read` scope because it reads the content model, entry heads, changeset states and the named changeset's changes and draft parts in bulk. It is rate-limited like the rest of the Authoring API. MCP hosts call it through the generic operation call because plans are not curated MCP tools.

## Exporting back to plans

[`dotnet aronia export`](aronia:$cli) serializes existing content into a plan folder (`plan.yaml` plus published asset files in `files/`, restricted ones included), ready to apply in another environment. A file replaced in the shared draft of a published asset is exported too, read from the Authoring API, and the command prints no signed URL. A failed export leaves the folder as it was: it adds no file and changes none that was there. The exported plan sets `publish: false`, so applying it opens a changeset for review:

```sh
dotnet aronia export --type post --with-refs --out export/
```

Name entries by ID, path, or URL, using the same formats `dotnet aronia get` accepts. A page named more than once, or in more than one form, is exported once.

Each `create` step includes the entry's [visibility](aronia:$visibility) when it is not public, and pages appear in tree order regardless of publish status. If an entry lacks a variant in the site's default locale, its `create` step uses the first locale it has (in site order).

With `--into`, a `create` step keeps its locale while the entry still has a variant in it; otherwise it moves to the entry's first available locale, preserving unchanged field formatting and existing `set` steps. Visibility and field values come from shared drafts (changes held only in a changeset are excluded). Applying a plan with `visibility` requires `content.visibility`, and omitting `visibility` leaves current visibility unchanged.

A plan applies into a changeset that does not see the shared drafts. Applying an export back to its source environment therefore proposes the shared drafts and changes nothing else.

Add `--published-at` to write each published entry's earliest locale publish time into its `create` step as `publishedAt`, so the copy [keeps its dates](#keeping-original-publish-dates). With `--into`, existing `publishedAt` values are preserved unless `--published-at` is passed.

With `--into`, rich-text internal links export as `aronia:$key` (or `aronia:$key#anchor`) when the target has a linkable key in the plan (no `#`, whitespace, control characters, or `<`, `>`, `\`, `(`, `)`, `[`, `]`, backtick, or `|`); otherwise they export as `aronia:<id>`. Links with a query string or targeting an unkeyed entry export as `aronia:<id>?<query>#<anchor>`. With `--out`, rich text exports as JSON documents referencing IDs because `--out` plans have no keys or `namespace`.

### Updating an existing plan with `--into`

`dotnet aronia export --into seed/plan.yaml` updates an existing key-based plan in place without rewriting unchanged parts.

- **Invalid plan shape:** If a value has the wrong type (such as `steps` not being a list), the command returns `badPlan` with the file location without fetching or writing anything.
- **Deleted and unexported steps:** On a full export (no refs, `--type`, or `--site`), steps for deleted entries are removed. Other unexported steps (entries outside your grants or only in open changesets) remain in place with a warning naming their locations and reason. Partial `--into` exports leave unexported steps untouched without warning.
- **Step order:** Existing steps keep their positions, including `set` steps placed before their `create` step (the host creates plan entries before running steps). The one exception is a `set` step for an image created only via `$asset` that appears before its first `$asset` step; it moves right after that step. New `set` steps go right after their `create` step, new entries append at the end, and sibling `create` steps reorder to match the page tree. Visibility-only `set` steps stay without `fields`.
- **Placement:** Rewritten steps keep `after` and `before` while sibling adjacency still holds, and update visibility. A path-based `parent` stays while it still resolves to the same parent; otherwise it switches to key or ID.
- **`move` steps:** Retained while `parent` (key, ID, or path) and `after`/`before` (key or ID) still match. Otherwise removed with a warning and recorded on `create`. Unexported `move` steps stay untouched.
- **Unknown properties:** Preserved automatically; if an unrecognized property sits on an unrewritten step, a warning notes its location.

### How `--into` compares and rewrites fields

`--into` evaluates writers in final step order across an entry's steps, and across an image's `$asset` values and `set` steps. Each value's writers include visibility, fields, and (for images) `blob` with name and focal point.

A key's first segment identifies its field (matching `RenamedFrom` aliases), and dotted or keyed paths update nested parts. Localized fields target the step's locale (or the site's default locale when omitted); invariant fields target the invariant part. Later whole-field writes replace earlier ones, and path writes update only their nested part.

Values are compared in Aronia's stored form:

- Matching values stay as written, preserving formatting, comments, and directives (`$key`, `$asset`, `$markdown`, `$blob`, `@files`). Rich text compares against the stored document (including constructs that produced warnings); rejected text never matches.
- Missing values and `null` compare equal, and a `null` list compares as `[]`.
- Numbers compare by value, timestamps in canonical form, decimals without trailing zeros, links without leading `#` or `?` and with empty parts omitted, old enum names as current keys, references as canonical GUIDs, blob hashes in lowercase, and text without preview marks.
- JSON fields compare exact values and rewrite in full at every depth.

#### Rewriting changed fields

When a field's combined writers match the site, every writer stays as written. When they differ, `--into` rewrites only what changed:

- If the last writer writes the whole field, that writer gets the new value and earlier writers stay.
- If path writes follow the last whole value (or no writer writes the whole field), the last writer receives the whole field and path keys for that field are removed in that locale. A step never holds both a path and the whole field for the same field.
- Fields with no existing writer are added to the `create` step (for its locale and invariant part), to the last writer of that locale, or to a new `set` step after `create`. For images, they go into the last `$asset` value or a new `create` step.
- Default-valued fields are omitted unless already written in the plan. Withheld image fields keep the plan's value with a warning; withheld fields on other entries keep the plan's value silently.
- Multi-site plans, duplicate `set` steps, and `set` steps in a different locale from `create` follow the same rule.

Top-level renamed fields (`RenamedFrom`) keep their earlier key on entries, `$asset` values, and image `set` steps whether changed or not (unless the whole key matches a computed value). Nested renamed fields inside objects, components, lists, and dotted paths rewrite to their current keys even when unchanged so the plan applies cleanly.

### Assets, rich text, and lists with `--into`

An asset's blob keeps its `$blob` path while its hash matches; a new file writes a new `$blob` reference. Files download only when a new blob is written (unchanged `{ sha256, name }` blobs or blobs replaced by a later `set` step leave files untouched, and reused files never warn about unpublished or restricted assets). An explicit `{ sha256 }` without a name compares against the upload's name, and withheld blobs keep the plan's value.

Unchanged `$asset` values and matching image `set` steps stay as written. Moving or duplicating an asset reference copies its first `$asset` form without localized fields if the target step uses a different locale.

Only the final visibility writer is updated (or `create` receives it if non-public and unwritten). Plans with conflicting visibility steps keep them as written. A `set` step before `create` stays before it, and `create` receives any changed value.

#### Images created only with `$asset`

Images created solely via `$asset` directives follow the same writer rule across their `$asset` values and `set` steps:

- **Blobs and renames:** A `set` step carrying `blob` writes bytes, name, and focal point; otherwise a renamed blob updates a named `$asset` value. Existing local files matching the stored hash are reused without re-downloading.
- **Promoting to a `create` step:** The export adds a dedicated `create` step (turning uses into `$key` references) when a change cannot be expressed by existing writers, when no remaining step creates the image, or when an earlier step references the image by ID (`{ id: … }`), `$key` (`{ $key: "asset:<hash>" }`), or a rich-text Markdown link (including nested links). Untyped `$asset` values and `set` steps on `$asset`-only assets scan internal links across the fields of every asset type, skipping fields that every type makes JSON or computes.
- **Removed writers and referenced images:** Removing the last writer of an image field while another step still uses the image moves the site's value to the last remaining writer (or promotes it to `create`). Images referenced by exported entries or selected directly are also updated in their last writer, even on unexported steps; untouched images stay as written.
- **Locales and renamed fields:** Images without a default-locale variant read from their first available locale. If a host variant has no matching `create` step, `$asset`, or non-default localized field in the plan, the export warns once with the entry and locale. Top-level renamed fields keep their earlier key unless shadowed by a computed value; nested renamed fields use their current keys.

#### Rich text and list matching

Changed top-level rich text keeps its form (`$markdown`, inline or in a text file) when it still represents the same document, or becomes JSON otherwise. A changed JSON document without a `$asset` directive becomes Markdown when Markdown can represent it, and stays JSON only when it cannot (or when it contains `$asset`). A JSON document with a `$asset` directive stays JSON, and changed nested rich text becomes JSON.

Text files are written after the plan, and only when their content changed. If two values name the same text file with different content, the command warns, keeps the file for the first value, and writes the other inline. If a value names a file already used by a nested value or an unmapped step, the command warns, leaves the file untouched, and writes the differing value inline. A text file the plan's rules refuse on a step the export doesn't cover is left alone, with a warning per file that its links weren't counted.

List items match by key first, then by equal content, then by type with the most matching fields, and finally by position; no plan item is used twice. Items matched only by position lend their `$asset` values only to references to the same asset, and lend no text file.

:::callout{tone=tip title="Syncing CMS edits back into your seed"}
Run `dotnet aronia export --into seed/plan.yaml` to write CMS edits back into a key-based seed file. Rich text updates flow back into their Markdown files, new entries receive keys, deleted entries are removed, and re-applying the seed afterward is a no-op.
:::
