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
| `set: <target>` | Updates fields on an existing entry (by `{ $key }`, `{ id }`, or a bare id) in the given `locale`. |
| `move: <target>` | Moves a tree page under a new `parent` and/or positions it with `after` or `before`. |
| `unpublish: <target>` | Unpublishes an entry (or one `locale` variant when `locale` is set). |
| `delete: <target>` | Soft-deletes an entry in the changeset. |

A `parent` can be given as `{ $key: home }`, `{ id: "…" }`, or `{ path: "/docs" }` (pointing to an existing published page).

## Lists of plain objects

An item of a list of plain objects (such as `IReadOnlyList<LinkItem>`) is written as `{ key, fields }`, like a component without a type: its fields go under `fields`, never on the item itself. `key` is optional on new items (one is generated). Like a component's key, it must be unique within the entry's part, across every list and component in it, not only within one list.

```yaml
- set: { $key: home }
  fields:
    links:
      - key: docs
        fields: { label: Documentation }
      - fields: { label: Contact }      # a key is generated
```

## Idempotent re-application

Each step's entry ID is a deterministic UUIDv5 computed from the plan's `namespace` and the step's `key` (or an explicit `id` when provided). Re-applying a plan locates every existing entry and updates only the fields that drifted; running an unchanged plan again is a no-op. A `$key` reference can point forward to an entry declared later in the file, and pages preserve the order in which the plan creates them unless you specify `after` or `before`.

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

The entry's first publish records that time as its `firstPublishedAt` and `publishedAt` instead of the moment the plan publishes, so listings sorted by `publishedAt` show the imported posts in their original order rather than all at the time of the import. Later publishes record their own time; `firstPublishedAt` keeps the original.

- `publishedAt` can't be later than now. To publish something in the future, [schedule its changeset](aronia:$changesets) instead.
- It needs the `content.backdate` permission, which the `admin` role's `*` doesn't include: add it to a role for the people or tokens that run imports (see [Security](aronia:$security)). The local developer has it.
- Re-applying the plan is still a no-op. For an entry that was already published, `publishedAt` must match the time it was first published, or the step is refused. An existing entry that was never published takes a new date only when the plan's own changeset created it; for one in the shared draft the step is refused, as it would change outside the changeset's review. Times are kept to the microsecond.
- Only the first publish takes the date. Before it, a preview lists the imported entry as new; the publish puts it in place.
- Only the dates readers see change. The event log, change feed, and webhooks still record when the entry actually published here, so front ends and caches pick up imported content as usual.

`entries.create` in the Authoring API takes the same `publishedAt` field, a content migration's steps need the same permission, and [environment sync](aronia:$sync) carries each entry's first publish date the same way.

## Markdown, directives, and assets

Rich text fields accept inline Markdown or a relative path to an adjacent Markdown file (`@texts/hello.md`). Embedded rich-text components use Markdown directives, and internal links can point to another plan entry with `aronia:$<key>`:

```text
:::callout{tone=tip title="Good to know"}
Read [Pages and routes](aronia:$routes) for route patterns.
:::
```

Plans can reference local files relative to the plan folder, uploading only blobs the host does not already hold. An asset step's blob field names its file with `{ $blob: "@files/hero.jpg" }`, as `export` writes it for the files it puts in `files/`; a field that takes an asset can instead make one inline with `{ $asset: "@files/hero.jpg", alt: "…" }`.

## Applying plans and large runs

Apply any plan file with [`dotnet aronia apply`](aronia:$cli) (or `dotnet aronia seed` for the project's default seed plan configured in `aronia.json`):

```sh
dotnet aronia apply seed/plan.yaml --dry-run      # preview every step in a rolled-back transaction
dotnet aronia apply seed/plan.yaml --no-publish   # stage as an open changeset for review/approval
```

When a plan has more steps than `Aronia:Plans:DryRunStepLimit` (default 500), Aronia applies it asynchronously in transactional chunks of 100 steps (`Aronia:Plans:ChunkSize`) and publishes atomically at the end. Pass `--no-wait` to detach immediately; if a run fails or is cancelled mid-way, re-applying the same plan resumes from its last checkpoint.

A plan you change to fix the step that failed is a different plan, so applying it starts a new run in a new changeset, while the failed run's changeset still holds the entries it created. Abandon that changeset first (`dotnet aronia cs abandon`, which removes every entry created in it), or apply the fixed plan into it by naming it at the top of the plan (`changeset: { id: <changeset> }`). Otherwise a `create` step for one of those entries is refused with `entryInAnotherChangeset`, which names the changeset in its `changeset` field.

A plan this large can't be dry-run, because the steps aren't applied until the run starts: a dry run of one is refused (`usage`/`notSupported`). The exception is an agent's dry run of one that publishes, which it needs for the confirm token: nothing is applied, no steps are listed, and the result carries a `notDryRun` warning with the step `count`. The CLI prints the warning on stderr (`meta.warnings` in JSON). To check such a plan before it goes live, apply it with `--no-publish`, check its changeset with `dotnet aronia cs validate`, and then publish the changeset.

## Exporting back to plans

[`dotnet aronia export`](aronia:$cli) serializes existing content into a plan folder (`plan.yaml` plus published asset files in `files/`), ready to apply in another environment:

```sh
dotnet aronia export --type post --with-refs --out export/
```

Add `--published-at` to write each published entry's first publish time (the earliest of its locales') into its `create` step as `publishedAt`, so the copy [keeps its dates](#keeping-original-publish-dates). With `--into`, steps that already have a `publishedAt` keep it.

:::callout{tone=tip title="Syncing CMS edits back into your seed"}
Run `dotnet aronia export --into seed/plan.yaml` to write edits made in the CMS back into a key-based seed file. Rich text updates flow back into their Markdown files, new entries receive keys, and steps for deleted entries are removed. Re-applying the seed afterward is a clean no-op.
:::
