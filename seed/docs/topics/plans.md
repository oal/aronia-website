A **plan** is the portable format for intended changes: seeding, imports, exports and test fixtures. It is YAML, and it applies as one changeset, so nothing goes live until the whole plan is validated and published.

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

## Applying a plan again changes only what drifted

Ids are UUIDv5 of the namespace and the key, so applying a plan again finds every entry and changes only what drifted. A `$key` may name an entry a later step creates, and pages keep the order the plan creates them in (`after` and `before` place one among its siblings).

Rich text can be Markdown inline, or a Markdown file next to the plan (`@texts/hello.md`). Components in rich text are directives:

```text
:::callout{tone=tip title="Good to know"}
The text of the callout.
:::
```

## Exports

`aronia export` writes a plan from existing content, with uploaded files beside it, ready to apply in any environment.

:::callout{tone=tip title="Edits flow back into the seed"}
`aronia export --into seed/plan.yaml` writes what changed in the CMS back into a seed written with keys: rich text goes back into its Markdown files, new entries get keys, and steps for deleted entries go away. Applying the seed again then changes nothing.
:::
