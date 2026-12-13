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

## Idempotent re-application

Each step's entry ID is a deterministic UUIDv5 computed from the plan's `namespace` and the step's `key`. Re-applying a plan locates every existing entry and updates only the fields that drifted. A `$key` reference can point forward to an entry declared later in the file, and pages preserve the order in which the plan creates them (or use `after` and `before` to position a page among its siblings).

Rich text fields accept inline Markdown or a relative path to an adjacent Markdown file (`@texts/hello.md`). Embedded rich-text components use Markdown directives:

```text
:::callout{tone=tip title="Good to know"}
The text of the callout.
:::
```

## Exporting back to plans

[`aronia export`](aronia:$cli) serializes existing content into a plan alongside any referenced media files, ready to apply in another environment.

:::callout{tone=tip title="Syncing CMS edits back into your seed"}
Run `aronia export --into seed/plan.yaml` to write edits made in the CMS back into a key-based seed file. Rich text updates flow back into their Markdown files, new entries receive keys, and steps for deleted entries are removed. Re-applying the seed afterward is a clean no-op.
:::
