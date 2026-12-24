A **plan** is Aronia's portable YAML or JSON format for declaring intended content changes: seeding new environments, running imports, exporting content, and writing test fixtures. Plans apply as a single [changeset](aronia:$changesets), so nothing goes live until every step validates and publishes together. For a walk-through of an import, see [Import content](aronia:$import-content).

```yaml
version: 1
namespace: 6f1c2a8e-0b7d-4e7a-9a3e-2c1f0d9b8a7c
changeset: { title: Seed the blog }
publish: true
steps:
  - create: person
    key: team
    fields: { name: The Aronia team }
  - create: post
    key: hello
    site: main
    locale: en
    fields:
      slug: hello
      heading: Hello
      publishedOn: 2026-12-03
      authors: [ { $key: team } ]
      body: { $markdown: "@texts/hello.md" }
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

A `parent` can be given as `{ $key: home }`, `{ id: "…" }`, or `{ path: "/docs" }` (pointing to an existing published page).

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

Each step's entry ID is a deterministic UUIDv5 computed from the plan's `namespace` and the step's `key` (or an explicit `id` when provided). Re-applying a plan locates every existing entry and updates only the fields that drifted. Running an unchanged plan again is a no-op.

A `$key` reference can point forward to an entry declared later in the file. Pages preserve the order in which the plan creates them unless you specify `after` or `before`.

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

- `publishedAt` can't be later than now. To publish something in the future, [schedule its changeset](aronia:$changesets) instead.
- It needs the `content.backdate` permission, which the `admin` role's `*` does not include. Add it to a role for the users or tokens that run imports (see [Security](aronia:$security)). The local developer has it.
- Re-applying the plan is still a no-op. For an entry that was already published, `publishedAt` must match the time it was first published, or the step is refused. An unpublished entry takes a new date only when the plan's own changeset created it. If it sits in the shared draft, the step is refused so it does not change outside the changeset's review. Times are kept to the microsecond.
- `publishedAt` belongs to the entry, not to one locale. Two `create` steps in one plan that give the same entry different times are refused before any write, naming both steps. Give the entry the same time on every `create` step, or leave it off the others.
- Only the first publish takes the date. Before it, a preview lists the imported entry as new, and the publish puts it in place.
- Only the dates readers see change. The event log, change feed, and webhooks still record when the entry actually published here, so front ends and caches pick up imported content as usual.

`entries.create` in the Authoring API takes the same `publishedAt` field, a content migration's steps need the same permission, and [environment sync](aronia:$sync) preserves each entry's first publish date the same way.

## Markdown, directives, and assets

Rich text fields accept inline Markdown or a relative path to an adjacent Markdown file (`@texts/hello.md`). For content imported from another system, they also accept inline HTML or a relative path to an adjacent HTML file (`@texts/page.html` or `@texts/page.htm`). HTML file references are like Markdown's: to send the literal text `@texts/page.html`, write `&#64;texts/page.html` (HTML decodes it to `@texts/page.html`); a leading backslash is stored as a backslash. The host converts HTML on write and never stores it: links stay external, `target="_blank"` does not set `newTab`, images are skipped, scripts, styles and comments give no text, unsupported elements unwrap with warnings, and what a field's allow-list doesn't allow is unwrapped or dropped with warnings. Embedded rich-text components use Markdown directives. Internal links can target another plan entry with `aronia:$<key>` or `aronia:$<key>#<anchor>`. Links with a query string, or links to an existing entry without a plan key, use `aronia:<id>?<query>#<anchor>` because plan keys may contain `?` and key links split only on `#`. A query or anchor cannot contain `#`, whitespace, control characters, `(`, `)`, `<`, or `>`; a link that breaks that rule is not converted and stays text, reported as unsupported (`unsafeLink`, or `keyLink` for a key link).

```text
:::callout{tone=tip title="Good to know"}
Read [Pages and routes](aronia:$routes) for route patterns.
:::
```

Plans can reference local files relative to the plan folder and upload only blobs the host does not already hold. An asset step's blob field names its file with `{ $blob: "@files/hero.jpg" }`, which is the format `export` writes for files in `files/`. A field that takes an asset can instead create one inline with `{ $asset: "@files/hero.jpg", alt: "…" }`.

Pass `--files <dir>` to `apply` or `seed` to look up `$asset` and `$blob` paths in that folder instead of the plan's folder. The same path rules apply: paths must be relative and stay inside the folder (no drive letters, `..`, or symlinks pointing outside). `$markdown` and `$html` files still resolve relative to the plan's folder. The plan file cannot set this folder; pass it on the command line.

The CLI uploads a plan's referenced files before applying the plan. If the host refuses any uploads (`badUpload`, `uploadTooLarge`, or `imageTooLarge`), the CLI tries the remaining files before stopping prior to `plans.apply` with a single `usage` error using the first refusal's `reason`. The message names up to ten refused files relative to the lookup folder (the plan's folder or the `--files` folder), while `details.files` lists every refused file with its `path`, `reason`, and `message`. Nothing in the plan is applied.

Pass `--skip-refused-files` to `apply` or `seed` to skip refused files that are the sole value of an optional field or an item in a reference list. Those fields or items are omitted, with a `skippedFile` warning naming the step, JSON Pointer (such as `/steps/0/fields/hero`), and file.

The plan is still refused (with nothing applied) for a required field, the last item of a required list, the file of a new asset entry, or a file inside rich text; `details.notSkippable` lists those locations. Only refusals of the file itself are skipped: an unreachable host, storage failure, missing permission, rate limit, or missing blob store always stops the command immediately.

Files that uploaded stay on the host, so fixing the refused files and applying again uploads only what is missing. Other errors still fail immediately.

## Applying plans and large runs

Apply any plan file with [`dotnet aronia apply`](aronia:$cli) (or `dotnet aronia seed` for the project's default seed plan configured in `aronia.json`):

```sh
dotnet aronia apply seed/plan.yaml --dry-run      # preview every step in a rolled-back transaction
dotnet aronia apply seed/plan.yaml --no-publish   # stage as an open changeset for review/approval
```

A plan is read as JSON when its file name ends in `.json`, and as YAML otherwise. A YAML flow collection must stay on one line, so a JSON object written over several lines goes in a `.json` file. JSON plans may include comments and trailing commas. Both `apply` and `seed` take `--files <dir>` and `--skip-refused-files` (see [Markdown, directives, and assets](#markdown-directives-and-assets)).

When a plan has more steps than `Aronia:Plans:DryRunStepLimit` (default 500), Aronia applies it asynchronously in transactional chunks of 100 steps (`Aronia:Plans:ChunkSize`) and publishes atomically at the end. Pass `--no-wait` to detach immediately. If a run fails or is canceled midway, re-applying the same plan resumes from its last checkpoint. Each actor can have five unfinished runs at a time (`Aronia:Plans:MaxUnfinishedRuns`); starting another fails with `tooManyRuns`.

Steps can be in any order: a page's step can come before its parent's. If a page depends on a chain of more than 100 parents that all come later in the plan, Aronia refuses the plan with `tooComplex`, so put parents first in very deep trees.

Applying a plan without publishing also warns about fields left incomplete. After all steps run, Aronia checks the final state of each entry and locale the plan touched and reports `requiredMissing` and publish-time field validation problems once per field, pointing to `/steps/{index}{pointer}` on the last step that wrote that entry and locale. If a later step fills the field, no warning is emitted. Publishing plans skip these warnings because publish validation already rejects incomplete content.

Each result returns at most 100 warnings and ends with a `moreWarnings` entry holding the remaining `count`. For large plans that run in chunks, each chunk reports its own warnings. The CLI prints warnings to stderr, and JSON output includes them in `meta.warnings`.

Applying a plan into an existing open changeset (using `changeset.id`) returns an `unnamedEntries` warning for entries created in that changeset that no step of the plan names or touches. For example, renaming a `$key` leaves the old entry's draft in the changeset, and removing a step leaves behind the entry it created. Edits to entries that already existed before the changeset do not warn. The plan still applies as normal and removes nothing.

The warning includes `count` (the total) and `entries` (the first 10 IDs), and its message lists each entry by type and ID only. Run `dotnet aronia cs show <id>` to inspect the changeset with titles you have access to, and `dotnet aronia op changesets.removeEntry changeset=<id> entry=<entry>` to remove an entry. A dry run returns the same warning, and a chunked run reports it once at the end.

Editing a plan to fix a failed step creates a different plan, so applying it starts a new run in a new changeset while the failed run's changeset still holds the entries it created. Either abandon that changeset first (`dotnet aronia cs abandon`, which removes every entry created in it), or target it at the top of the fixed plan with `changeset: { id: <changeset> }`. Otherwise a `create` step for one of those entries fails with `entryInAnotherChangeset`, which names the changeset in its `changeset` field.

A plan larger than `DryRunStepLimit` cannot be dry-run because its steps are not applied until the run starts, so a dry run fails with `usage`/`notSupported`.

The exception is an agent's dry run of a plan that publishes, which it needs for the confirm token. In that case, nothing is applied, no steps are listed, and the result includes a `notDryRun` warning with the step `count` (printed on stderr by the CLI, or in `meta.warnings` in JSON). The warning and the refusal name `aronia apply --check` and `plans.check` as the way to check a large plan. To check a large plan before publishing, run `dotnet aronia apply plan.yaml --check` (no transaction and no dry-run limit; the check step cap applies), then apply it with `--no-publish`, validate its changeset, and publish it.

## Check a plan before applying it

Run `dotnet aronia apply plan.yaml --check` to validate a plan without applying it. The command calls the read-only operation `plans.check`. It writes nothing, takes no locks, emits no events, and has no transaction or low dry-run limit. It checks plans up to `Aronia:Plans:CheckStepLimit` (50,000 steps by default). Its work budget is fixed relative to the plan: 1,000,000 JSON nodes plus 20 times the plan's own nodes, covering both copied and walked values. Sets of a simple scalar copy only that field and stay linear on a large entry; a component, rich-text, object, list or JSON set walks the entry's components and copies the field, all charged to that budget, so changes that repeat over a large entry stop there with `usage`/`tooComplex`. Split the plan into smaller plans, or run `dotnet aronia apply --dry-run`, if it stops.

```sh
dotnet aronia apply seed/plan.yaml --check
```

The check catches what applying or publishing would refuse, all at once, with the step index and a JSON Pointer to the field:

- Unknown content types, fields, or properties on a step's target. A nested path's top-level field is checked even on a stored entry (so `nope.deep` is an `unknownField` when `nope` isn't a field).
- Wrong value shapes, patterns, formats, limits, and required fields. Findings that only publishing refuses (such as a missing required field) are marked `publishOnly`. With `publish: false` they are **warnings**: the answer is `valid` and the CLI exits 0, while still listing them. With `publish: true` they are problems.
- Component types and rich-text nodes a field doesn't allow, invalid Markdown input, and writes to retired fields (or fields renamed by a newer model) on create, on set, and inside components.
- `$key` references, duplicate keys, parent and neighbour keys that don't exist, malformed target/`$key`/`$asset` shapes (typed `usage` problems), and impossible orders. A `set` after a `delete` or `unpublish` of the same entry is `usage`/`badInput`; so is a `set` or `create` that writes a part followed by a `delete` or an `unpublish` of that part (the whole entry or that locale), unless it writes no fields. Unpublishing one locale leaves invariant fields (and other locales) writable, as applying's part check does. Deleting twice and deleting then unpublishing are accepted, as applying answers unchanged; a `create` with `mode: update` needs a key or id; `after`/`before` on an existing entry that isn't a tree page is refused.
- Existing entries: the check reads stored entry heads and, in bulk, the states of changesets that entries were created in. When an entry already exists in the layer the plan applies to, or any create step of the plan makes it before the steps run (so a `mode: update` before the upsert creating it is accepted), create-only rules don't run: its type and site come from the stored head, so an existing page may omit `site` or a required `parent`, and an existing entry of a retired type can be upserted. A different type is `conflict`/`entryExists`; `mode: create` on an existing entry is `entryExists`; `mode: update` on a missing one is `not_found`/`entry`; an upsert of a deleted entry with fields is `not_found`/`entry`. Only a create or update step with neither fields nor `visibility`, `after`, `before` or `publishedAt` writes nothing: it skips the deleted, taken-down and wrong-locale rules. Any of those acts on the entry, so a deleted entry is `not_found`/`entry` (or its `publishedAt` is refused), and an existing entry without fields doesn't check its locale. An entry that exists only in another open changeset is `conflict`/`entryInAnotherChangeset` on create and `not_found`/`entry` on set or delete. An entry left in an abandoned or published changeset is recreated by apply, so `upsert`/`create` are checked as a new entry; `update` is missing.
- A named `changeset.id`: its changes and the entry and locale of its drafts for the plan's readable entries are read in two bulk reads (drafts without their fields). Entries outside the caller's sites are not used, so a hidden entry answers exactly as an id that doesn't exist does. Deleting or unpublishing an entry the changeset created, or a part it already drafts, is `usage`/`badInput`; setting or upserting a part the changeset deletes or unpublishes (with fields) is `usage`/`badInput` too. The check compares parts as applying does: taking one locale down leaves invariant fields and other locales writable.

The result includes a `notChecked` list. The check does not verify routes and tree placement (including a parent's allowed child type and a neighbour's sibling position), uniqueness against stored entries, the actor's plan-wide permissions (`content.write`, and when needed `content.publish`, `content.visibility` or `content.backdate`), permissions on entries or fields, stored fields the plan leaves alone, published content staying whole (required references stay live and visible, live children, invariant locale), nested patch paths on stored entries whose values aren't read, whether a write changes anything (a value already stored or the defaults a changeset shows for an unpublished part drafts nothing), `publishedAt` on an existing entry, whether a blob is uploaded (or its media type), references to stored entries outside the caller's grants, or whether a named changeset is open. References to stored entries are read in bulk so the check can validate their type and site, but only entries the caller may read are used.

| Step kind | What the check covers |
|---|---|
| `create` (`upsert`, `create`, `update`) | For a new entry: the type and site, keys, namespace, duplicate keys, placement rules and locale, `publishedAt`, `visibility`, a keyed singleton's key, and fields, components, rich text, Markdown, assets, and references. For an existing entry: its stored type and site, field updates (untouched required fields are left out), and the conflict/missing rules above; a retired type is accepted when the entry already exists. `mode: create` on an existing entry and `mode: update` on a missing one fail as they do when applying. |
| `set` | The target, its locale, its fields and references when its type is known from the plan or the stored head, the read-only rule on retired fields, required fields the step clears, and the top-level name of a nested path. A set after the same entry is deleted or unpublished is refused. |
| `move` | The target entry, that it is a tree page, and that its parent and neighbour targets exist. Tree cycles and routes are not checked. |
| `delete` | The target entry; whether the plan or named changeset created it or drafts it; whether the plan already deleted it (deleting twice is accepted); and an earlier write in the plan or changeset draft, which refuses the delete. |
| `unpublish` | The target entry, its locale and variants, whether the plan or named changeset created or drafts it, and an earlier write in the plan or changeset; a later set on it is refused. |
| `publish` | Not run. Publishing's own validation (routes, uniqueness, published content staying whole, stored fields, approvals, and publish permission) is in `notChecked`. |
| Content migrations (`migrations.run`) | There is no plan document to check before the migration runs; its generated steps pass the same rules as they apply. Apply a migration with `publish: false`, validate its changeset, and publish it. |

Local `$asset`, `$blob`, and `$markdown` files are resolved before the check. A missing file fails before anything is uploaded. `--check` does not upload files: it hashes local files and sends their SHA-256, so the host checks the plan without needing them uploaded.

`--check` conflicts with `--dry-run`, `--confirm`, `--idempotency-key`, `--no-wait`, and `--skip-refused-files`. It exits `0` when the plan is valid (even with publishing warnings) and `5` when it finds problems. With `--json`, the result is in the usual `data` envelope: `valid`, `problems` (at most 100, with `problemCount` the total), `warnings` and `warningCount` for publishing-only findings when `publish: false`, `notChecked`, and `unresolvedKeys` for keys no step defines (a key reported as missing is not also listed as unresolved). The CLI text prints each problem, publishing warning, unresolved key, and the `notChecked` list.

Names longer than 200 characters in a listed path, and messages longer than 2,000, are shortened and end in `…`. A field the type doesn't have is reported once, without what is inside it.

`plans.check` needs only the `content:read` scope because it reads the content model, entry heads, changeset states and the named changeset's changes and draft parts in bulk. It is rate-limited like the rest of the Authoring API. MCP hosts call it through the generic operation call because plans are not curated MCP tools.

## Exporting back to plans

[`dotnet aronia export`](aronia:$cli) serializes existing content into a plan folder (`plan.yaml` plus published asset files in `files/`), ready to apply in another environment. The exported plan sets `publish: false`, so applying it opens a changeset for review:

```sh
dotnet aronia export --type post --with-refs --out export/
```

Add `--published-at` to write each published entry's first publish time (the earliest of its locales') into its `create` step as `publishedAt`, so the copy [keeps its dates](#keeping-original-publish-dates). With `--into`, steps that already have a `publishedAt` keep it.

Rich-text internal links export as `aronia:$key` (or `aronia:$key#anchor`) when the target has a key in the plan. Links with a query string, or targeting an entry without a plan key, export as `aronia:<id>?<query>#<anchor>`.

:::callout{tone=tip title="Syncing CMS edits back into your seed"}
Run `dotnet aronia export --into seed/plan.yaml` to write edits made in the CMS back into a key-based seed file. Rich text updates flow back into their Markdown files, new entries receive keys, and steps for deleted entries are removed. Re-applying the seed afterward is a clean no-op.
:::
