A **plan** is Aronia's portable YAML format for declaring intended content changes: seeding new environments, running imports, exporting content, and writing test fixtures. Plans apply as a single [changeset](aronia:$changesets), so nothing goes live until every step validates and publishes together.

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

## Values in plans

A field's value in a plan depends on its kind, as listed in [Field types and attributes](aronia:$field-types). Plan apply resolves `$key`, `$asset`, `$blob`, and `@file` values before it calls `entries.create` or `entries.update`, so those operations receive the resolved value.

| Kind | Value in a plan |
|---|---|
| `text`, `slug`, `enum` | `"…"` (an enum's camelCase key) |
| `number`, `boolean` | `42`, `true` |
| `decimal` | `"19.99"` |
| `date`, `time`, `instant` | `"2027-03-01"`, `"09:30:00"`, `"2027-03-01T09:30:00Z"` |
| `geo` | `{ "lat": 59.9, "lng": 10.7 }` |
| `list` | `[ … ]` of the item's value; items can't be `null` |
| `richText` | `{ "$markdown": "…" }`, `{ "$markdown": "@texts/a.md" }`, or the document itself |
| `link` | `{ "kind": "internal", "ref": { "$key": "about" }, "anchor": "team", "query": "a=1" }` or `{ "kind": "external", "href": "https://…" }` |
| `ref` | `{ "$key": "kari" }`, `{ "id": "…" }`, or the ID as a string. Not `{ "$id": … }` |
| `refs` | `[ … ]` of those |
| `asset` | as `ref`, or `{ "$asset": "@files/hero.jpg", "alt": "…" }`, which creates the asset too |
| `blob` (only in an asset entry) | `{ "$blob": "@files/hero.jpg" }`, or `{ "sha256": "…", "name": "hero.jpg" }`. Not `$asset` |
| `object` | `{ … }`, with its fields by key |
| `objects` | `[ { "key"?, "fields": { … } } ]` |
| `component` | `{ "type": "quote", "key"?, "fields": { … } }`; a shared one `{ "type": "quote", "key"?, "ref": { "$key": "q1" } }` |
| `components` | `[ … ]` of those |
| `json` | Any JSON, such as `{ "key": "value" }` or `[ 1, 2 ]` |

- Component and plain-object item keys are 1 to 16 letters, digits, `-`, and `_`, start with a letter or digit, and are unique across every list and component of the entry's part, not only within one list. Leave a key out to have Aronia generate one.
- `$key` works forward and backward within one plan.
- `@file` paths are relative to the plan's folder.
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
- Only the first publish takes the date. Before it, a preview lists the imported entry as new, and the publish puts it in place.
- Only the dates readers see change. The event log, change feed, and webhooks still record when the entry actually published here, so front ends and caches pick up imported content as usual.

`entries.create` in the Authoring API takes the same `publishedAt` field, a content migration's steps need the same permission, and [environment sync](aronia:$sync) preserves each entry's first publish date the same way.

## Markdown, directives, and assets

Rich text fields accept inline Markdown or a relative path to an adjacent Markdown file (`@texts/hello.md`). Embedded rich-text components use Markdown directives, and internal links can point to another plan entry with `aronia:$<key>` or to an anchor on it with `aronia:$<key>#<anchor>`. A link with a query, or to an existing entry without a plan key, uses `aronia:<id>?<query>#<anchor>`; a query always uses the ID form because a plan key may contain `?`, and a key link is split only at `#`.

```text
:::callout{tone=tip title="Good to know"}
Read [Pages and routes](aronia:$routes) for route patterns.
:::
```

Plans can reference local files relative to the plan folder and upload only blobs the host does not already hold. An asset step's blob field names its file with `{ $blob: "@files/hero.jpg" }`, which is the format `export` writes for files in `files/`. A field that takes an asset can instead create one inline with `{ $asset: "@files/hero.jpg", alt: "…" }`.

The CLI uploads a plan's referenced files before applying the plan. If the host refuses any uploads (`badUpload`, `uploadTooLarge`, or `imageTooLarge`), the CLI tries the remaining files before stopping prior to `plans.apply` with a single `usage` error. That error uses the first refusal's `reason` and names up to ten refused files relative to the plan folder, while `details.files` lists every refused file with its `path`, `reason`, and `message`.

Files that uploaded stay on the host, so fixing the refused files and applying again uploads only what is missing. Other errors still fail immediately.

## Applying plans and large runs

Apply any plan file with [`dotnet aronia apply`](aronia:$cli) (or `dotnet aronia seed` for the project's default seed plan configured in `aronia.json`):

```sh
dotnet aronia apply seed/plan.yaml --dry-run      # preview every step in a rolled-back transaction
dotnet aronia apply seed/plan.yaml --no-publish   # stage as an open changeset for review/approval
```

When a plan has more steps than `Aronia:Plans:DryRunStepLimit` (default 500), Aronia applies it asynchronously in transactional chunks of 100 steps (`Aronia:Plans:ChunkSize`) and publishes atomically at the end. Pass `--no-wait` to detach immediately. If a run fails or is canceled midway, re-applying the same plan resumes from its last checkpoint.

Applying a plan that doesn't publish also reports fields left incomplete. After all steps run, Aronia reads the final state of every entry and locale the plan wrote and returns `requiredMissing` and enforced-when-publishing field problems once for each, at the path `/steps/{index}{pointer}` of the last step that wrote that entry and locale. A later step that fills a field leaves no warning. A plan that publishes skips these warnings, because publishing refuses incomplete content. A result lists at most 100 warnings and closes with a `moreWarnings` warning whose `count` is the rest; when a large plan runs in chunks, each chunk reports its own warnings. The CLI prints warnings on stderr, and JSON puts them in `meta.warnings`.

Editing a plan to fix a failed step creates a different plan, so applying it starts a new run in a new changeset while the failed run's changeset still holds the entries it created. Either abandon that changeset first (`dotnet aronia cs abandon`, which removes every entry created in it), or target it at the top of the fixed plan with `changeset: { id: <changeset> }`. Otherwise a `create` step for one of those entries fails with `entryInAnotherChangeset`, which names the changeset in its `changeset` field.

A plan larger than `DryRunStepLimit` cannot be dry-run because its steps are not applied until the run starts, so a dry run fails with `usage`/`notSupported`.

The exception is an agent's dry run of a plan that publishes, which it needs for the confirm token. In that case, nothing is applied, no steps are listed, and the result includes a `notDryRun` warning with the step `count` (printed on stderr by the CLI, or in `meta.warnings` in JSON). To check a large plan before publishing, apply it with `--no-publish`, run `dotnet aronia cs validate` on its changeset, and then publish it.

## Exporting back to plans

[`dotnet aronia export`](aronia:$cli) serializes existing content into a plan folder (`plan.yaml` plus published asset files in `files/`), ready to apply in another environment:

```sh
dotnet aronia export --type post --with-refs --out export/
```

Add `--published-at` to write each published entry's first publish time (the earliest of its locales') into its `create` step as `publishedAt`, so the copy [keeps its dates](#keeping-original-publish-dates). With `--into`, steps that already have a `publishedAt` keep it.

Rich text internal links export as key links when the plan has a key for the target: `aronia:$key`, with `#anchor` when the link has an anchor. A link with a query, or to an entry the plan has no key for, exports as `aronia:<id>?<query>#<anchor>`.

:::callout{tone=tip title="Syncing CMS edits back into your seed"}
Run `dotnet aronia export --into seed/plan.yaml` to write edits made in the CMS back into a key-based seed file. Rich text updates flow back into their Markdown files, new entries receive keys, and steps for deleted entries are removed. Re-applying the seed afterward is a clean no-op.
:::
