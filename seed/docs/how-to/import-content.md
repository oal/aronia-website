Use a plan to bring existing content into Aronia from files or from another Aronia site. One plan can hold any number of entries and asset files, and it applies as a single [changeset](aronia:$changesets), so with `publish: false` nothing goes live until you review and publish it. This guide shows how to write or export the plan, apply it without publishing, handle refused files, and keep original publish dates.

## What you need

- The Aronia CLI (`dotnet aronia`).
- A token with `content:write`, plus `content:publish` whenever you publish: in the same apply or with a later `cs publish`.
- `content.backdate` if your plan sets `publishedAt`. The `admin` role's `*` does not include it; the local developer has it.

For the content types and field names of your site, see [The content model](aronia:$content-model). For the value syntax of each field kind, see [Plans](aronia:$plans).

## Write one plan for the whole import

Put every entry in one plan file. A plan can have any number of steps. Large plans apply as a run in chunks of 100 steps and publish atomically at the end when the plan publishes. Only dry runs are limited to 500 steps (`Aronia:Plans:DryRunStepLimit`).

Give the plan a `namespace` (a UUID) and keep it. Each `create` step with a `key` (and no explicit `id`) gets a deterministic entry ID from the namespace and key, so applying the plan again finds the same entry and updates only fields that changed. The `changeset.title` names the changeset.

```yaml
version: 1
namespace: 6f1c2a8e-0b7d-4e7a-9a3e-2c1f0d9b8a7c
changeset: { title: Import the blog }
publish: false
steps:
  - create: person
    key: team
    fields: { name: The Aronia team }
  - create: post
    key: launch-notes
    site: main
    locale: en
    publishedAt: 2019-05-14T08:00:00Z
    fields:
      slug: launch-notes
      heading: Launch notes
      publishedOn: 2019-05-14
      authors: [ { $key: team } ]
      hero: { $asset: "@files/hero.jpg", alt: A lead image }
      body: { $markdown: "@texts/launch-notes.md" }
```

A `$key` reference points to an entry the same plan creates, forward or backward. `@texts/launch-notes.md` reads Markdown relative to the plan's folder; use `{ $html: "@texts/launch-notes.html" }` instead when your source exports HTML (links stay external, images are skipped, and unsupported markup unwraps with warnings). `@files/hero.jpg` reads an asset file relative to the plan's folder, or to the folder you give with `--files`. The `publish: false` line keeps the changeset open for review.

### Start from an export

To see the exact shapes for your model, export content from a source environment and read the plan Aronia writes:

```sh
dotnet aronia export --type post --with-refs --published-at --out export/
```

`--with-refs` adds referenced entries and their parents, but not route mounts. For a mounted collection, also include its mount page and settings by exporting the whole site or naming them explicitly. `--published-at` writes each published entry's first publish time as `publishedAt` on its `create` step. The export sets `publish: false` and writes published asset files under `files/`. It writes each entry's own [visibility](aronia:$visibility), so whoever applies the plan needs `content.visibility` if a step has one. Copy the folder, adjust the plan, and apply it in the target environment. See [Plans](aronia:$plans) and the [CLI reference](aronia:$cli) for all export and plan options.

### Plans in JSON

Name a JSON plan with a `.json` extension. Aronia reads files ending in `.json` as JSON and all other files as YAML. YAML flow collections must stay on one line, so a JSON object written over several lines needs the `.json` extension. JSON plans may include comments and trailing commas.

## Keep original publish dates

When imported posts were already published elsewhere, put `publishedAt` on each `create` step with the time they first went live. The entry's first publish records that time as `firstPublishedAt` and `publishedAt`, so listings keep their original order instead of sorting every imported post at the import date. Later publishes record their own time and keep `firstPublishedAt`. A variant first published later records its own `firstPublishedAt`.

- `publishedAt` belongs to the entry, not to one locale. If two `create` steps for the same entry give different times, the plan is refused before any write and names both steps. Give the entry the same time on every `create` step, or leave it off the others.
- A time later than now is refused. To publish something in the future, schedule its changeset instead.
- `publishedAt` needs `content.backdate`. Add it to your import role, or have someone whose role names it apply the plan.

:::callout{tone=warning title="publishedAt must match the first publish on re-apply"}
When you apply the plan again, `publishedAt` must match the entry's first publish time, or the step is refused. An unpublished entry accepts `publishedAt` only if the plan's own changeset created it.
:::

[Plans](aronia:$plans) covers the remaining rules.

## Put asset files in another folder

`$asset` and `$blob` values resolve paths against the plan's folder by default. If the asset files live somewhere else, pass `--files <dir>` to `dotnet aronia apply` (or `dotnet aronia seed` for the project's seed plan):

```sh
dotnet aronia apply import/plan.yaml --files original-site/images --no-publish
```

With `--files`, `$asset` and `$blob` paths are looked up in that folder instead of the plan's folder:

- `$markdown` and `$html` files (`@texts/...`) stay relative to the plan's folder.
- The plan file cannot set the files folder; pass `--files` on the command line.

:::callout{tone=warning title="Paths must stay inside the files folder"}
Paths must be relative and stay inside the folder: no leading `/`, no drive letter, no `..`, and no symbolic link that resolves outside the folder.
:::

A missing or non-directory `--files` folder fails with `fileNotFound` before anything is applied.

## Apply, validate, and publish

Check the plan before applying or uploading anything. `--check` validates types, fields, values, components, rich text, Markdown, keys, and references without writing, taking locks, or starting a transaction:

```sh
dotnet aronia apply import/plan.yaml --check
```

It exits `0` when the plan is valid and `5` when it finds problems, and lists what it did not check. Publishing-only findings (such as a missing required field) are warnings when `publish: false`, so the plan stays valid and exits `0` while still listing them. `apply` warns `assetValueConflict` when two `$asset` values for one file disagree on a field; `--check` warns only when the repeated file's asset type is already resolvable (existing entry, named type, or uploaded blob), otherwise the conflict first surfaces on apply. The last value wins.

A missing local file fails before any request. `--check` conflicts with `--dry-run`, `--confirm`, `--idempotency-key`, `--no-wait`, and `--skip-refused-files`. To check a plan from another tool or script, call the `plans.check` operation with the same input.

When an `$asset` value updates an existing asset entry, Aronia uses the entry's existing type, omits fields that a later `$asset` value for the same file also sets, and uses the last value's file name. A value that creates the entry writes all its own fields. Because the last value wins, re-applying the plan leaves no draft or changeset for the asset. Once the asset exists, an invalid value overridden by a later one is no longer refused on apply, though `--check` still reports it.

Apply the plan with `--no-publish`, or put `publish: false` in the plan. Either keeps the plan's changeset open instead of publishing it. `--no-publish` overrides `publish: true` in the plan file.

```sh
dotnet aronia apply import/plan.yaml --no-publish
dotnet aronia cs validate <changeset>
dotnet aronia cs diff <changeset>
dotnet aronia cs preview <changeset>
dotnet aronia cs publish <changeset>
```

Replace `<changeset>` with the ID the apply printed. Validation checks the state publishing would create, and the preview shows the site with the changeset applied. Preview includes the shared drafts by default; use `--no-shared` for the changeset over published content only. When you are satisfied, publish it, or request a review and let an approver publish it. See [Work a changeset](aronia:$work-a-changeset).

:::callout{tone=warning title="A large publishing plan keeps written chunks"}
If publishing requires human approval, a plan with `publish: true` within the dry-run limit fails with `approvalRequired` and saves nothing. A larger publishing plan keeps the chunks it already wrote in an open changeset when its final publish is refused.
:::

Apply it with `--no-publish` (or `publish: false`), then request a review of its changeset and have an approver publish it.

`dotnet aronia seed` applies the project's seed plan and accepts the same `--no-publish`, `--files <dir>`, and `--skip-refused-files` options, plus `--if-empty` to skip when the database has any entries.

### Large imports

A plan with more steps than `Aronia:Plans:DryRunStepLimit` (500 by default) cannot be dry-run: a dry run fails with `usage`/`notSupported`, except an agent's dry run of a publishing plan (see below). Applying it starts a resumable run in chunks of 100 steps (`Aronia:Plans:ChunkSize`) and publishes atomically at the end. Pass `--no-wait` to return the run immediately instead of following it. If the run fails or is canceled, apply the same plan again to resume from its last checkpoint, as long as its changeset is still open; a published or abandoned changeset starts a new one.

If you fix the plan instead, Aronia abandons the failed run's untouched changeset and applies the corrected plan from step 0 in a new changeset. If someone edited that changeset, the apply fails with `entryInAnotherChangeset`; abandon it or target it explicitly with `changeset.id`.

To check a large import before publishing, run `dotnet aronia apply import/plan.yaml --check` first. It has no transaction or dry-run limit, up to `Aronia:Plans:CheckStepLimit` (50,000 steps by default), and a work budget of 1,000,000 JSON nodes plus 20 times the plan's own nodes for walked and copied values. Over the step limit or budget it stops with `usage`/`tooComplex`, so split the plan (or raise the host limit). `--dry-run` helps only when the step count is within `Aronia:Plans:DryRunStepLimit` (e.g. a budget-only refusal); over `CheckStepLimit`, `--dry-run` cannot rescue it.

Then apply with `--no-publish`, validate its changeset, review the preview, and publish. An agent's dry run of a publishing plan over the limit applies nothing and returns a `notDryRun` warning with the step count; use `--no-publish` to stage the plan instead.

## Handle refused files

Before applying the steps, the CLI uploads every `$asset` and `$blob` file whose blob the host does not already hold. If the host refuses some uploads (`badUpload`, `uploadTooLarge`, or `imageTooLarge`), the CLI still tries the remaining files, then stops before `plans.apply` with a single `usage` error using the first refusal's reason.

The error names up to ten refused files relative to the lookup folder (the plan's folder or the `--files` folder), and `details.files` lists every refused file with its `path`, `reason`, and `message`. Nothing in the plan is applied.

Pass `--skip-refused-files` to skip refused files that are the sole value of an optional field (including inside components and plain objects) or an item in a reference list:

- The field or list item is omitted, and a `set` step keeps the entry's existing value. The result includes a `skippedFile` warning for each skipped file with its JSON Pointer (`/steps/<index>/fields/...`), step, place, and file path. The CLI prints warnings to stderr in text output and includes them in `meta.warnings` in JSON output.
- The plan is still refused (and nothing is applied) if a refused file is in a required field, is in a required list when skipping it would leave the list empty, is the file of a new asset entry, sits inside rich text, is in a field the model doesn't name, or sits in a value holding more than the file. `details.notSkippable` lists those locations.
- Only refusals of the file itself are skipped. A host that cannot be reached or cannot store files, a missing permission, a rate limit, or a host without a blob store stops the command immediately.

## Fix a file and apply again

After you fix or replace refused files, run the same command again. Already-uploaded files stay on the host, so only missing files are sent. Applying a plan again is idempotent: within the dry-run limit, matching entries report `unchanged`, drifted fields update, and a plan that changes nothing creates no changeset. Within the dry-run limit, a repeats-shared-drafts apply into a fresh, unpublished, unnamed changeset deletes that changeset (and rewrites `updated` outcomes as `unchanged`).

A large plan's run result carries done/total progress rather than per-step outcomes. If a run leaves no drafts or changes in a changeset it created itself, Aronia deletes that changeset and emits `changeset.abandoned`, provided it is still open, at version 1, has no live edit lease, has no saved version (such as a discarded draft), and is not named by another unfinished run. Any other changeset stays.

If an earlier apply left an open changeset and you want the fixed plan to write into it, give that changeset's ID at the top of the fixed plan:

```yaml
changeset: { id: 6f1d2c3b-4a5e-4f70-8a9b-0c1d2e3f4a5b }
```

Otherwise, running the command again starts a new changeset, unless the open changeset is untouched plan output of a failed or cancelled run by the same actor: then the fixed plan abandons it first and applies from step 0 in a new changeset. Any `create` step for an entry that exists only in an open changeset that cannot be replaced is refused with `entryInAnotherChangeset` and names that changeset.

### Change a key

:::callout{tone=warning title="Changing a key creates a different entry"}
An entry's ID is derived from the plan's `namespace` and the step's `key`. Changing a key in a plan creates a different entry, leaving the old entry behind.
:::

While an import is still an open changeset, remove the old entry with `changesets.removeEntry` (**Remove** on the request's page in the admin, with **Discard edits**). [Work a changeset](aronia:$work-a-changeset) explains how removal behaves and when it is refused. Then apply the fixed plan into the same changeset, or publish or abandon the changeset and apply again.

## Check that it worked

- `dotnet aronia cs validate <changeset>` reports `valid`, and `dotnet aronia cs diff <changeset>` lists the imported entries and fields.
- `dotnet aronia cs preview <changeset>` shows the imported pages with the changeset applied, and by default the shared drafts too; use `--no-shared` for the changeset over published content only. After `dotnet aronia cs publish <changeset>`, they are live with their original publish dates when `publishedAt` was set.
- Within the dry-run limit, re-applying the same plan reports `unchanged` for every step and creates no changeset; a repeats-shared-drafts apply into a fresh, unpublished, unnamed changeset deletes that changeset. A large (over-limit) run keeps a changeset that holds drafts even if they repeat the shared drafts. A large plan's run result carries done/total progress rather than per-step outcomes.
- With `--skip-refused-files`, check the `skippedFile` warnings, fix those files, and apply again to fill the fields.
