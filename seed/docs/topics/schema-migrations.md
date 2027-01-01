In Aronia, your C# [content model](aronia:$content-model) defines the schema. The database stores content and a history of applied manifests, not a separate mutable copy of your content types. Model changes work like database migrations with expand/contract steps so separately deployed front ends and rolling replicas keep running during updates.

## From C# build to schema plan

Building your model project runs Aronia's source generator and writes `aronia.schema.json` and `aronia.graphql` next to the project file. Commit both files to git so pull requests show schema changes alongside the C# types.

When the host starts, it diffs the compiled manifest against the last applied manifest to produce a schema plan.

Each step is classified for data safety as either non-destructive or destructive. Non-destructive steps are safe to apply automatically. Destructive steps are `prune` steps that delete stored field values or types, `removeSite` steps, and `alterType` or `alterField` steps that widen visibility. A `prune` or `removeSite` with nothing stored is not destructive, and pruning a group is non-destructive.

Each step also carries `consumerSafe` for consumer compatibility. It is `true` when front ends built against the previous manifest keep working, and `false` when the change is consumer-breaking.

Inspect the current status and pending plan at any time:

```sh
dotnet aronia schema status
dotnet aronia schema plan
```

The analyzers check the model in isolation. See [Diagnostics](aronia:$field-types#diagnostics) for the build diagnostics. Changes that depend on stored data, such as a rename without `[RenamedFrom]` or a new required field, are caught by the schema plan when it compares the model with the schema applied in the database.

## Safe schema evolution (expand/contract)

Front ends often deploy independently from the CMS host. Aronia models schema changes with explicit expand and contract attributes so you can evolve types without downtime:

| Model change | Plan step | Behavior |
|---|---|---|
| Add a type or optional field | `addType`, `addField` | Non-destructive and consumer-safe. Adds expression indexes for `[Filterable]` and `[Sortable]` fields. |
| Add or remove `[Filterable]` or `[Sortable]` | `index` | Adds or drops the field's expression index. Adding or removing `[Sortable]` on a text field also refreshes that type's stored sort keys. See [Indexing and sorting](#indexing-and-sorting). |
| Add a required field | `addField` | Applies. Without a default, previously published entries need a value before republishing, and the plan step warns about this. Give the field a default, or backfill it with a `ContentMigration<T>`. |
| Make an optional field required | `require` | Consumer-breaking. Applies and lists published entries missing a value or pointing to unavailable targets. Fix them before republishing. See [Making fields required](#making-fields-required). |
| Rename a field, type, or enum member | `rename` | Add `[RenamedFrom("oldKey")]`. Fields keep a `@deprecated` alias while the attribute stays. Enum members have no alias and are consumer-breaking. See [Renaming fields, types, and enum members](#renaming-fields-types-and-enum-members). |
| Add or remove an enum member | `alterField` | Consumer-breaking, because a front end may handle each member and an older replica cannot start beside it. Published values with a removed member stay until republished. The step lists affected entries, including values in plain objects. |
| Retire a field or type | `retire` | Add `[Retired]`. Existing data stays readable, deprecated, and read-only, and retired fields do not block publishing. See [Retiring and pruning](#retiring-and-pruning). |
| Remove a field or type from code | `prune` | **Destructive** when stored values exist. Drops stored values from drafts and published documents, while immutable versions keep history. See [Retiring and pruning](#retiring-and-pruning). |
| Convert `invariant` to `localized` | `localize` | Non-destructive. When the type gains its first localized field, Aronia creates per-locale variants (`createVariants`) from the invariant values. On a type that already has variants, the field reads the invariant value until a variant sets its own. |
| Turn on `[Matched]`, or an item's `[Invariant]`, on a field in use | `alterField` | Refused while the languages of any entry differ in items, order, or invariant values. The plan names the entries to align. See [Matching a list in use](#matching-a-list-in-use). Making a field localized and `[Matched]` in the same deploy is `unsupported`. Turning either off is a safe `alterField` step. |
| Tighten a constraint or narrow allowed values | `alterField` | Non-destructive. Lists published entries breaking the new rules in `affected` and `affectedCount`. They stay live but cannot republish until fixed. See [Tightening constraints](#tightening-constraints). |
| Change field kind or `localized` to `invariant` | Expand, migrate, and contract | Add the new field, backfill with a `ContentMigration<T>`, retire the old field, then prune once consumers migrate. Changing the field in place produces an `unsupported` step, including inside a component or plain object. |
| Change a route pattern | `route` | Recomputes live routes through the publishing pipeline and records automatic redirects from old URLs. Refused on collision (`routeTaken`), reserved address (`addressReserved`), or `breaksScheduled` if a scheduled changeset's page would collide, land at a reserved address, or lack a needed value. |
| Change a site's URL strategy or default locale | `alterSite` | Recomputes every route of the site, including draft routes, and records automatic redirects from the old URLs in one transaction. Breaking for front ends that build URLs themselves. |
| Add a site | `addSite` | Non-destructive and consumer-safe. Records the site, and routes are created as pages publish. If the new site brings a locale no other site had, every non-variant entry type allowed in that site gets a document there immediately. See [Add a second site](aronia:$add-a-site). |
| Remove a site | `removeSite` | **Destructive** when data is stored for the site. See [Remove a site](aronia:$remove-a-site). |
| Add or change a site's locales | `alterSite` | Non-destructive. Recomputes the site's routes. See [Changing a site's locales](#changing-a-site-s-locales). |

### Changing a site's locales

| Change | Effect on the schema plan |
|---|---|
| Adding a locale | Applied as an `alterSite` schema plan step. Recomputes the site's routes. Existing entries do not get a variant in the new locale until one is written. Types without localized fields, such as site settings, are live in it right away. |
| Changing the default locale | With `LocalePrefixExceptDefault`, changing which locale comes first changes the URLs of both locales. The plan moves every page to its new URL and redirects the old one, so `/news/hello` becomes `/en/news/hello` when `nb` becomes the default. |

:::callout{tone=warning title="Removing a locale is not a schema-plan step"}
Removing a locale cannot be applied by the schema plan because its variants and routes would have no locale. Unpublish and delete them first with a content migration.
:::

Immutable published versions are not rewritten in place. Each version stores the schema hash it was written under, and Aronia applies the cumulative key history of renames, prunes, and reused keys when reading historical versions.

### Indexing and sorting

A `[Sortable]` text field is indexed by its stored language key. Adding, removing, or renaming `[Sortable]` on a text field also refreshes that type's stored keys in batches.

A step that adds a value index is refused while published entries hold text over 2,048 bytes. See [Sorting text](aronia:$field-types#sorting-text). The step lists up to 20 of those entries in `affected`, reports the full total in `affectedCount`, and names the first 5 in its description. Shorten and publish them on the running host before deploying, or leave the attribute off.

Do not add `[Filterable]` to a retired text or slug field, or `[Sortable]` to a retired slug field. If the key previously belonged to a computed value with longer text, add the attributes in the next deploy.

On PostgreSQL, creating the index waits for reads and backups of the same database, and for writing transactions in any database on the server, that began before the text was shortened. Shorten and publish first.

### Making fields required

Making an optional field required lists published entries missing a value, including values inside embedded components and plain objects. Those entries need a value before they can be published again.

For a reference, asset, or link field, the step also lists entries whose target is not live (`requiredRefNotLive`) or whose live target is not readable by everyone who can read the entry (`referenceRestricted`), evaluated under the visibilities after the plan applies. Publishing those entries fails with that error until you publish the target, change the reference, make the target at least as visible as the entry, or narrow the entry's visibility to match. Once the plan applies, entries referenced by published content can no longer be unpublished or deleted.

### Renaming fields, types, and enum members

Add `[RenamedFrom("oldKey")]` on a field to keep the old key available as a `@deprecated` alias in REST, GraphQL, and TypeScript while the attribute stays. The old key names an entry's own top-level field in `entries.update` and `entries.addLocale`, and saves the value under the new key. Sync stores any value arriving under the old key for a top-level field under the new key. Input for fields inside objects and components still uses their current key. Removing `[RenamedFrom]` drops the alias and rewrites drafts and documents.

Enum members have no alias. Responses return the new member and filters accept only that member, so renaming an enum member is consumer-breaking and an older replica cannot start beside it. If you replaced an enum member without the attribute, you can add `[RenamedFrom]` in a later deploy. Values stored under the old key then read as the new member, and the plan updates published documents so filters and counts find them.

For components and plain objects, the plan re-projects published documents holding the renamed key or member, while drafts and versions read through key history. Renaming a plain object's field is safe for front ends, but an older replica cannot start beside it. Renaming a plain object's class needs no attribute because Aronia recognizes it by the fields that hold it, so you can rename its fields in the same deploy. Two classes can become one unless their keys have different histories. See [Merging plain object classes](aronia:$schema-edge-cases#merging-plain-object-classes).

### Retiring and pruning

When you retire a field with `[Retired]`, a value in that field never stops its entry from being published, even if it breaks a constraint or misses a required value inside it. The one exception is a top-level retired field with a value index (`[Filterable]`, or `[Sortable]` on a slug) holding text over 2,048 bytes that differs from the published value, such as in an old draft. Discard that draft to publish.

Entries a retired field references can be unpublished, except shared components. Types cannot be retired while live entries exist. The plan step warns when [new content still needs the field or type](aronia:$schema-edge-cases#retired-fields-that-are-still-needed).

Removing `[Retired]` re-enables all rules and lists entries that break them, including entries with a required reference whose target is not live or not readable by everyone who can read the entry.

Renaming a property without `[RenamedFrom]` produces an `addField` for the new key and a `prune` for the old one. The plan holds it as destructive when stored values exist. It names the `[RenamedFrom]` hint only when one added field matches the removed field's definition and no other removed field shares it. Embedded components of a removed component type stay in their entries. See [Renaming a removed component type](aronia:$schema-edge-cases#renaming-a-removed-component-type).

### Tightening constraints

Tightening `[Range]`, `[MaxLength]`, or `[Unique]`, or allowing fewer enum members, component types, reference targets, or rich-text nodes and marks, is non-destructive. Published entries breaking the new rules stay live and unchanged, but publishing the part of the entry holding that value fails with `fieldInvalid` until you change or remove it. Values in or inside a retired field are neither listed nor refused. Moving, unpublishing, and deleting still work. Removing an enum member, component type, or target is consumer-breaking.

### Matching a list in use

A [matched list](aronia:$content-model#matched-lists) has the same items in every language. Before you turn `[Matched]` on for a list that already has content, align the languages of the entries where they differ. The host refuses to start with the new model until they agree, so align them while the old model runs.

1. Add `[Matched]` in a branch and run [`dotnet MySite.Cms.dll schema check`](aronia:$check-before-deploy) with that build against the database. The refusal gives the number of entries that differ and names the first ones. For each it says where the languages differ: published, in the shared drafts, or in a changeset. It also names deleted entries. Restore such an entry, align it, and delete it again.
2. On the running site, align each entry from the language whose items and order you want to keep:

   ```http
   POST /entries/{entry}/align-list
   { "field": "inputs", "from": "en", "target": "shared" }
   ```

   Items that only other languages have are put after them. Each language keeps its own texts, and an item that is new in a language has empty texts there.

   If you also mark an item field `[Invariant]`, the running model doesn't know it yet, and aligning leaves its values as they are. Write the same value in every language yourself.
3. Write the texts that are missing, and publish the entry. If a language can't publish because a new item lacks a required text, write the text or remove the item from every language.
4. If the check named a changeset, align the entry there too, with `changeset` in place of `target`. Do this after you publish the shared drafts.
5. Run the check again. When it passes, deploy the model with `[Matched]`.

`entries.alignList` writes drafts only. It saves a version of each language it changes, and `checkpoints` in the result names them. To bring back what a language had, send its version to `entries.restoreVersion`. The operation has no `undo`.

### Retired fields that are still needed

See [Retired fields that are still needed](aronia:$schema-edge-cases#retired-fields-that-are-still-needed) for which retired fields and types block publishing new content, and how to avoid the `ARN0040` warning.

For rare changes that need more than one deploy or an extra attribute, see [Less common schema changes](aronia:$schema-edge-cases).

## Applying a plan

A plan with a destructive step is held as a whole, including its non-destructive steps, until you apply it. See [Apply a schema change](aronia:$apply-a-schema-change) for applying plans in development, staging, and production, approving destructive steps, rolling deploys, and checking a plan before deploying.

## Content migrations

When a change alters data shape, such as splitting a field, normalizing values, or backfilling a newly required field, declare a typed `ContentMigration<T>`. Content migrations do not mutate published history directly or bypass validation. They generate deterministic [plan](aronia:$plans) steps inside a named migration [changeset](aronia:$changesets), which you can diff, preview, approve, and publish like any other changeset. Migrations read entries leniently so newly required fields read as `null` or default while being backfilled. A re-run is a no-op only once the migration changeset has published.

See [Backfill or reshape content](aronia:$content-migrations) for writing, registering, running, reviewing, and testing a migration.
