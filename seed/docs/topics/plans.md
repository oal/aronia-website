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

Each `create` step includes the entry's [visibility](aronia:$visibility) when it is not public, and pages appear in tree order whether published or not. An entry without a variant in the site's default locale writes its `create` step in the first locale it does have, in the site's locale order. With `--into`, a `create` step keeps its locale while the entry has a variant in it; otherwise it moves to the first locale the entry has, taking the site's values for that locale and keeping the plan's form for fields that still say the same, and existing `set` steps stay. Visibility and fields come from the shared drafts; changes held only in a changeset are not exported. Applying a plan with `visibility` requires `content.visibility`, and an entry whose step omits `visibility` keeps its current visibility.

A plan applies into a changeset that does not see the shared drafts. Applying an export back to its source environment therefore proposes the shared drafts and changes nothing else.

Add `--published-at` to write each published entry's earliest locale publish time into its `create` step as `publishedAt`, so the copy [keeps its dates](#keeping-original-publish-dates). With `--into`, steps that already have `publishedAt` keep it unless `--published-at` is given, in which case it is rewritten to the earliest locale publish time.

With `--into`, rich-text internal links export as `aronia:$key` (or `aronia:$key#anchor`) when the target has a key in the plan and the key is linkable (no `#`, whitespace, control characters, or `<`, `>`, `\`, `(`, `)`, `[`, `]`, a backtick, or `|`); otherwise they export in the `aronia:<id>` form. Links with a query string, or targeting an entry without a plan key, export as `aronia:<id>?<query>#<anchor>`. With `--out`, rich text is written as documents with link references by ID instead, because the plan has no keys or `namespace`.

### Updating an existing plan with `--into`

`dotnet aronia export --into seed/plan.yaml` updates an existing key-based plan in place without rewriting unchanged parts.

- **Invalid plan shape:** If a value has the wrong type (such as `steps` not being a list), the command returns `badPlan` with the location in the file without fetching or writing anything.
- **Deleted and unexported steps:** For an unselected export (no refs, `--type`, or `--site`), steps whose entries are in the deleted list are removed. Any other unexported step (including entries outside your grants or entries that exist only in an open changeset) stays in place, with one warning naming its locations and reason. A partial `--into` export leaves unexported steps alone without checking the deleted list or warning.
- **Step order:** Every step keeps its place, including `set` steps, with one exception: a `set` step about an image that only `$asset` values make, standing before the first step that makes it, moves right after that step, and moved steps keep their order. A `set` step before its entry's own `create` step stays there, because the host makes every plan entry before its first step. A new `set` step goes right after its `create` step; new entries go at the end, and siblings' create steps swap places so a fresh database gets the tree's order. A `set` step with only `visibility` stays without `fields`.
- **Placement:** A rewritten step keeps `after` and `before` while the page is still right after or before that sibling, and gets the entry's visibility. A `parent` written as a path stays while that path still resolves to the page's parent; otherwise it is written by key or ID.
- **`move` steps:** A `move` step for an exported entry stays while its `parent` (by `$key`, ID, or path) and its `after` and `before` (by `$key` or ID only) all hold. Otherwise it is removed with a warning naming its step, and the `create` step records the page's position. A `move` step for an entry the export does not cover stays.
- **Unknown properties:** Properties the command does not recognize are preserved. If a step or value carrying one is not rewritten, a warning names its location in the file.

### How `--into` compares and rewrites fields

`--into` applies one writer rule across an entry's steps in that final order, and across an image's `$asset` values and `set` steps in that order. The command writes the writers of each value in that final order: an entry's or image's visibility, every field, and an image's `blob` with its name and focal point, also written by `$asset` values. A key's first segment names its field (matching earlier keys declared with `RenamedFrom`), and a dotted or keyed key addresses a path inside that field. Localized fields belong to the step's locale, or the site's default locale when omitted; all other fields belong to the invariant part. Writers combine in that order: a later whole value replaces an earlier one, and a path updates its part.

Values are compared in Aronia's stored form:

- Matching values stay as written, preserving text, formatting, comments, and directives (`$key`, `$asset`, `$markdown`, `$blob`, `@files`). Rich text matches by the document a write stores, including constructs the conversion warned about; text the host refuses never matches.
- Missing values and `null` compare equal, and a `null` list compares as `[]`.
- Numbers compare by value, times and instants in canonical form, decimals without trailing zeros, links without a leading `#` or `?` and with empty parts omitted, earlier enum names as their current key, references as canonical GUIDs, blob hashes in lowercase, and text without preview marks (neither trimmed nor case-changed).
- JSON fields compare exact values and are rewritten in full at every depth.

#### Rewriting changed fields

When a field's combined writers match the site, every writer stays as written. When they differ, `--into` rewrites only what changed, in that final order:

- If the last writer writes the whole field, that writer receives the site's value and earlier writers stay.
- If path writes follow the last whole value, or no writer writes the whole field, the last writer's step receives the whole field under its name and path keys for that field are removed from steps in that locale. A step never carries both a path and the whole field for the same field.
- A field with no writer is added on the `create` step for its locale and invariant part, otherwise on the last writer of that locale or a new `set` step after `create`. For an image, it goes into the file's last `$asset` value or a new `create` step.
- A field at its default value is omitted unless the plan already wrote it. For image fields, a field the host withholds keeps the plan's value and warns by name when that step is written. For other entries, the plan's value is simply left as written, with no warning.
- Two sites, duplicate `set` steps, and a `set` step in a different locale from the `create` step follow the same rule.

Renamed fields (`RenamedFrom`) keep the plan's earlier key for top-level fields on an entry, an `$asset` value, or an image's `set` step, whether unchanged or changed. Fields inside objects, lists of objects, components, component lists, and dotted paths with an earlier nested key are written under their current keys even when unchanged so the plan applies. A computed value's whole key names no field, while a path further in through an earlier key still names the renamed field. A path through a component with an earlier key is rewritten as the whole field. A field never carries both keys.

### Assets, rich text, and lists with `--into`

An asset's blob keeps the plan's `$blob` path while its hash matches; a different file writes the exported `$blob` reference. A file is downloaded only when the merge writes a new blob: an unchanged export with an explicit `{ sha256, name }` blob, or one whose later `set` step replaces the blob, leaves the plan and its files as they are. A reused file does not warn about an unpublished or restricted asset. An explicit `{ sha256 }` without a name compares against the upload's name, and a withheld blob keeps the plan's value.

Each unchanged `$asset` value stays as written (including its reference form and extra fields such as `alt`), as does any `set` step on the image whose fields match. A value moved to another field, or a new reference to the asset, receives the first `$asset` value the plan wrote for that asset, without the asset's localized fields when the step's locale differs from that value's locale, so the new step does not set texts the site does not have.

Only the last step that gave the entry its visibility in the final order is updated, or the `create` step gets it when no step did and the visibility is not public. A `set` step with only `visibility` stays without `fields`. A plan whose own steps set one value twice, such as two visibility steps with different values, is kept as written, so applying it writes both. A `set` step before its entry's create step stays before it; the create step, which writes last, gets a changed value.

An image that the plan creates only with `$asset` values follows the same writer rule: its `$asset` values and the `set` steps about it are counted together in the final order; a `set` step carrying `blob` writes the bytes, name and focal point, otherwise a renamed blob goes into a `$asset` value where the form has a name. A file is downloaded only when a new blob is written; a blob the plan already names by a file with the stored hash is reused, published or unpublished alike. A change no writer can say gives the image a `create` step of its own, with its locale `set` steps; its `set` steps go with it. Its uses become `$key` references. When nothing makes or names such an image any more and the export reads it, the export adds its create step in the same run. It also gets its own create step when a step before its first `$asset` maker names it by id or by a reference that resolves to it, such as `{ id: … }` or `{ $key: "asset:<hash>" }`, nested too, because the host makes only create steps before the plan's first step. A Markdown internal link to the image in a rich-text `$markdown` value names it too, inline or from a text file, including one nested in a component or in a localized value. A `$asset` value without a `type`, and a `set` step about an asset only `$asset` values make without one, looks for internal links with the fields of every asset type; a field every type makes JSON or computes is skipped. When an export takes away the last writer of one of the image's fields while a remaining step makes or names it, the export reads the image and the site's value goes into the last remaining writer, or the image gets a create step of its own. An image that an exported entry refers to, or that you select, is read too: its last writer gets the site's value, even in a step of an entry you didn't export. Any other image stays untouched while the export leaves its last writers alone. An image without a variant in the default locale is read in the first locale it has. For each locale the host has a variant in, the plan makes it when the create step is in that locale (its own, else the site's default), when the first `$asset` that makes an image is in it, or when a step or `$asset` in it writes a localized field a value that differs from its default; otherwise the export warns once, naming the entry and the locale. A renamed top-level field in a create step or a `set` step keeps the plan's earlier key when unchanged and is written under that key when changed, unless the whole key is a computed value's (then under its current key), never both keys; renamed fields inside components and objects are written under their current keys.

#### Rich text and list matching

Changed top-level rich text keeps its form (`$markdown`, inline or in a text file) when it still represents the same document, or becomes JSON otherwise. A changed JSON document without a `$asset` directive becomes Markdown when Markdown can represent it, and stays JSON only when it cannot (or when it contains `$asset`). A JSON document with a `$asset` directive stays JSON, and changed nested rich text becomes JSON.

Text files are written after the plan, and only when their content changed. If two values name the same text file with different content, the command warns, keeps the file for the first value, and writes the other inline. If a value names a file already used by a nested value or an unmapped step, the command warns, leaves the file untouched, and writes the differing value inline. A text file the plan's rules refuse on a step the export doesn't cover is left alone, with a warning per file that its links weren't counted.

List items match by key first, then by equal content, then by type with the most matching fields, and finally by position; no plan item is used twice. Items matched only by position lend their `$asset` values only to references to the same asset, and lend no text file.

:::callout{tone=tip title="Syncing CMS edits back into your seed"}
Run `dotnet aronia export --into seed/plan.yaml` to write CMS edits back into a key-based seed file. Rich text updates flow back into their Markdown files, new entries receive keys, deleted entries are removed, and re-applying the seed afterward is a no-op.
:::
