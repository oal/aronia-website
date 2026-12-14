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
| `set: <target>` | Updates fields on an existing entry (by `{ $key }`, `{ id }`, or `{ path }`) in the given `locale`. |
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

## Markdown, directives, and assets

Rich text fields accept inline Markdown or a relative path to an adjacent Markdown file (`@texts/hello.md`). Embedded rich-text components use Markdown directives, and internal links can point to another plan entry with `aronia:$<key>`:

```text
:::callout{tone=tip title="Good to know"}
Read [Pages and routes](aronia:$routes) for route patterns.
:::
```

Asset steps can reference local files relative to the plan folder (such as files in `files/` produced by `export`) using `$asset`, uploading only blobs the host does not already hold.

## Applying plans and large runs

Apply any plan file with [`dotnet aronia apply`](aronia:$cli) (or `dotnet aronia seed` for the project's default seed plan configured in `aronia.json`):

```sh
dotnet aronia apply seed/plan.yaml --dry-run      # preview every step in a rolled-back transaction
dotnet aronia apply seed/plan.yaml --no-publish   # stage as an open changeset for review/approval
```

When a plan has more steps than `Aronia:Plans:DryRunStepLimit` (default 500), Aronia applies it asynchronously in transactional chunks of 100 steps (`Aronia:Plans:ChunkSize`) and publishes atomically at the end. Pass `--no-wait` to detach immediately; if a run fails or is cancelled mid-way, re-applying the same plan resumes from its last checkpoint.

## Exporting back to plans

[`dotnet aronia export`](aronia:$cli) serializes existing content into a plan folder (`plan.yaml` plus published asset files in `files/`), ready to apply in another environment:

```sh
dotnet aronia export --type post --with-refs --out export/
```

:::callout{tone=tip title="Syncing CMS edits back into your seed"}
Run `dotnet aronia export --into seed/plan.yaml` to write edits made in the CMS back into a key-based seed file. Rich text updates flow back into their Markdown files, new entries receive keys, and steps for deleted entries are removed. Re-applying the seed afterward is a clean no-op.
:::
