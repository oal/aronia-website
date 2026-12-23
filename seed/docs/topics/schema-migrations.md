In Aronia, your C# [content model](aronia:$content-model) defines the schema. The database stores content and a history of applied manifests (`schema_revisions`), not a separate mutable copy of your content types. Model changes work like database migrations with expand/contract steps so separately deployed front ends and rolling replicas keep running during updates.

## From C# build to schema plan

Building your model project runs Aronia's source generator and writes `aronia.schema.json` and `aronia.graphql` next to the project file. Commit both files to git so pull requests show schema changes alongside the C# types.

When the host starts, it diffs the compiled manifest against the latest revision in `schema_revisions` to produce a **schema plan**. Each step in the plan is classified in two ways:

- **Data safety:** A step is either non-destructive (safe to apply automatically) or destructive. Destructive steps include `prune` steps that delete stored field values or types, `alterType` or `alterField` steps that widen visibility, and steps that copy values into a field more people can read. Pruning a group is non-destructive.
- **Consumer compatibility:** A step is either `consumerSafe` or `consumerBreaking`, depending on whether front ends built against the previous manifest keep working.

Inspect the current status and pending plan at any time:

```sh
dotnet aronia schema status
dotnet aronia schema plan
```

## Safe schema evolution (expand/contract)

Front ends often deploy independently from the CMS host. Aronia models schema changes with explicit expand and contract attributes so you can evolve types without downtime:

| Model change | Plan step | Behavior |
|---|---|---|
| Add a type or optional field | `addType`, `addField` | Non-destructive, consumer-safe. Adds expression indexes for `[Filterable]` and `[Sortable]` fields. |
| Add a required field | `addField` | Applies, but entries published before the change need a value before they can be published again; the plan step warns about this. Give the field a default, or backfill it with a `ContentMigration<T>`. |
| Make an optional field required | `require` | Consumer-breaking. Applies and lists published entries missing a value (including inside embedded components and plain objects); they need a value before they can be published again. For a reference, asset, or link field, it also lists entries pointing to targets that are not live. Publishing those entries fails with `requiredRefNotLive` until you publish the target or change the reference. Once the plan is applied, entries referenced by published content can no longer be unpublished or deleted. |
| Rename a field, type, or enum member | `rename` | Add `[RenamedFrom("oldKey")]`. For fields, the old key stays available as a `@deprecated` alias in REST, GraphQL, and TypeScript while the attribute stays. Enum members have no alias: responses return the new member and filters accept only that member, so renaming an enum member is consumer-breaking and an older replica cannot start beside it. If you replaced an enum member without the attribute, you can add the attribute in a later deploy: values stored under the old key then read as the new member, and the plan updates the published documents so that filters and counts find them. The same applies inside components and plain objects: the plan updates every published and draft document that holds the renamed key or member. Renaming a plain object's field is safe for front ends, but an older replica cannot start beside it. Renaming a plain object's class needs no attribute: Aronia recognizes the class by the fields that hold it, so you can rename its fields in the same deploy. Two classes can become one, unless stored values hold a key the classes read differently ([Merging plain object classes](#merging-plain-object-classes)). Removing `[RenamedFrom]` drops the alias and rewrites drafts and documents. |
| Add or remove an enum member | `alterField` | Consumer-breaking, because a front end may handle each member, and an older replica cannot start beside it. Published values with a removed member stay until they are published again. The step lists the affected entries, including those that hold the value in a plain object. |
| Retire a field or type | `retire` | Add `[Retired]`. Existing data stays readable (marked deprecated), while writes become read-only. A value in a retired field never stops its entry from being published, even if it breaks a constraint or a required value inside it is missing. Entries it references can be unpublished, except shared components. If you remove `[Retired]` again, the rules apply again and the plan lists the entries that break them, including entries whose required reference inside the field points to a target that is not live. Types cannot be retired while live entries exist. The plan step warns when [new content still needs the field or type](#retired-fields-that-are-still-needed). |
| Remove a field or type from code | `prune` | **Destructive** when stored values exist. Drops stored values from drafts and published documents (immutable versions keep history). Renaming a property without `[RenamedFrom]` produces an `addField` for the new key and a `prune` for the old one; the plan holds it as destructive and points to `[RenamedFrom]`. Embedded components of a removed component type stay in their entries; see [Renaming a removed component type](#renaming-a-removed-component-type). |
| Convert `invariant` → `localized` | `localize` | Non-destructive. Automatically creates per-locale variants (`createVariants`) initialized from the invariant values. |
| Tighten a constraint such as `[Range]`, `[MaxLength]`, or `[Unique]`, or allow fewer enum members, component types, reference targets, or rich-text nodes and marks | `alterField` | Non-destructive. The step lists the published entries that break the new rules (`affected`, `affectedCount`), including values inside embedded components and plain objects. They stay live and unchanged, but publishing the part of the entry that holds such a value is refused (`fieldInvalid`) until you change or remove it. Values in or inside a retired field are neither listed nor refused. Moving, unpublishing, and deleting still work. Removing an enum member, component type, or target is consumer-breaking. |
| Change field kind or `localized` → `invariant` | Expand + migrate + contract | Add the new field, backfill with a `ContentMigration<T>`, retire the old field, then prune once consumers migrate. Changing the field in place produces an `unsupported` step, including for fields inside a component or plain object. |
| Change a route pattern | `route` | Recomputes live routes through the publishing pipeline and records automatic redirects from old URLs. Refused if a live page would collide (`routeTaken`) or land at a reserved address (`addressReserved`). Also refused with `breaksScheduled` if a scheduled changeset's page would collide, land at a reserved address, or lack a value the new pattern needs. |
| Change a site's URL strategy or default locale | `alterSite` | Recomputes every route of the site (including drafts' routes) and records automatic redirects from the old URLs in one transaction. Breaking for front ends that build URLs themselves. |
| Add a site | `addSite` | Non-destructive, consumer-safe. Records the site; routes are created as pages are published. If the new site brings a locale no other site had, shared entries of types without variants get their documents there immediately. See [Add a second site](aronia:$add-a-site). |
| Remove a site | `removeSite` | Refused while any of its entries is live, a scheduled changeset holds one, or an entry outside the site refers to one. Otherwise **destructive**: deletes the site's entries, drafts, history, routes, and redirects, revokes its read and preview tokens, removes grants limited to it, and stops webhooks filtering on it. See [Remove a site](aronia:$remove-a-site). |
| Add a locale to a site | `alterSite` | Non-destructive. Recomputes the site's routes. Entries of types without variants (such as settings) become live in the new locale immediately. Removing a locale cannot be applied (see [Localization](aronia:$localization)). |

Immutable published versions are not rewritten in place. Each version stores the schema hash it was written under, and Aronia applies the cumulative **key history** (renames, prunes, and reused keys) when reading historical versions.

### Reusing a renamed field's key

You can give a renamed field's old key to a new field, but do it in a later deploy than the rename. Suppose `by` was renamed to `writer`, and you now add a new `by`.

#### In a later deploy

Values stored under `by` before that deploy still belong to `writer` in published content, drafts, and restored versions. The new `by` starts empty. This holds whether you keep `[RenamedFrom("by")]` on `writer` or remove it. The old key stops working as an alias, because it is now a field of its own.

#### In the same deploy as the rename

Stored data cannot tell the two fields apart, so both keep the existing values: `writer` starts as a copy of `by`. If the two fields have different kinds, `writer` starts empty. If `by` changed kind, the plan is refused. The plan step reports which case applies and tells you to deploy the rename first.

If copying would widen access, the step is destructive. It requires `--allow-destructive` in development or an approved plan in other environments. Access widens when `by` had `[Visibility]`, `[PersonalData]`, or `[RequiresPermission]` and either field no longer does. The plan step names what is widened.

Fields in components and plain objects, and the keys of component types, work the same way.

#### Enum members

A renamed enum member's old key can also go to a new member in a later deploy: values stored before that deploy still read as the renamed member. In the same deploy as the rename, stored values stay with the old key, and the renamed member starts with none. The plan step says so and tells you to deploy the rename first.

If you later remove the new member, remove `[RenamedFrom]` from the renamed one first, or in the same deploy. While the attribute still names the key, the new member's values become the renamed member's. The plan shows this as a `rename` step.

A field can also move to another enum. Its older values keep the meaning they had in the enum the field used when they were stored.

#### Upgrading from an earlier version

Earlier versions of Aronia read values stored under a reused key as belonging to the new field. The first startup after an upgrade corrects this once, rebuilding published content from stored versions. Publishing waits while this runs (seconds to a minute on a large site). Any changeset whose drafts are rewritten must be approved again.

Drafts are corrected only when it is clear which field a value belongs to. Otherwise, the draft stays as it is: the value remains in the new field, and the renamed field is empty or repeats that value. If you reused a key before upgrading, check open drafts and changesets of that type and move those values manually or restore them from the entry's history.

If you reused an enum member's key before upgrading, check these after the upgrade:

- **Open drafts with the new member.** Enum values in drafts are never corrected, so some may belong to the renamed member.
- **Published entries with the new member.** If the earlier version published an entry again after the reuse, its value was stored as the new member and cannot be told from a real one. Set the right member and publish again.
- **Pages with the enum field in their URL.** The upgrade corrects the value but not the URL. Publish these pages again: they move back to the right URL, and the other one redirects.

The correction runs once, so do not roll back to an earlier version of Aronia afterward: anything an earlier version writes under the same model is not corrected later. If an environment [synced](aronia:$sync) an empty value before the upgrade, it keeps that value until you publish the entry again.

An earlier version could also publish a pre-reuse value as the new field's value. Stored data cannot tell it from a real value, so the new field may still show the older field's value after the upgrade. Update the field and publish the entry again.

### Merging plain object classes

Two plain object classes become one when you replace both with a single class, or when a field switches to a class that another field already uses. Stored versions do not record which class they were written with, so the merged class must read every stored key the way each earlier class did.

Suppose `Button` renamed `label` to `text`, while `LinkItem` still has a `label` of its own. Moving a field from `Button` to `LinkItem` would show old button texts as link labels. The plan refuses this with an `unsupported` step that names the classes and the key. If no version or draft holds a value the merged class would misread, the merge applies as usual.

Renaming a field first does not help, because versions keep the old key. Instead, keep the old class on its field, add a new field of the other class, move the values with a [content migration](#content-migrations), then retire the old field.

### Renaming a removed component type

Embedded components of a removed component type stay in their entries. If you add the component type back later, those components belong to it again.

If you replaced a component type without `[RenamedFrom]`, you can add `[RenamedFrom("oldKey")]` with the removed type's last key in a later deploy. Stored components then become the new type, and the plan updates drafts and published documents.

In either case, stored values for fields the type no longer has are pruned as a destructive step.

While stored components of the removed type exist, the plan refuses the rename with an `unsupported` step if:

- Either type has ever had a field renamed, removed, or its key reused.
- A field shared by both types has a different kind, plain object class, or enum.
- An enum member's key in one of their fields was given to another member while the model had the type.
- The type was removed by an older Aronia version that did not record its fields.

When the rename is refused, bring the removed type back without `[RenamedFrom]` and move its components with a [content migration](#content-migrations).

### Retired fields that are still needed

Nobody can set a retired field. That matters when new content needs its value for something else:

| Retired field | What it blocks |
|---|---|
| A field the page's route pattern uses | Publishing any page without a value, which includes every new page |
| A field the route pattern takes from a referenced entry | Publishing pages that refer to an entry without a value, which includes every new entry of that type |
| The reference a collection is mounted by (`.MountedAt`) | Publishing the collection's pages in a site where the reference is empty |
| A singleton's `Key` | Creating a new entry of the type |

Nobody can create an entry of a retired type either, so retiring a whole type can block pages of another type:

| Retired type | What it blocks |
|---|---|
| The settings type a collection is mounted by (`.MountedAt<T>`) | Publishing the collection's pages in a site without published settings |
| Every page type the mount can point to | Publishing the collection's pages in a site without such a page |
| Every type a route segment's reference can point to | Publishing pages without a published entry to refer to. If one of the types is not retired, pages can still use it, so there is no warning |

The build warns about both cases with `ARN0040`, and the plan step's description reports the same warning. Remove the field, mount, or segment from the route pattern first (old URLs redirect automatically), then retire it.

This is a warning because entries that already have a value can still publish. If retiring it is intentional (for example, to close a collection to new pages), add `ARN0040` to `NoWarn` in the model project. Because the starter project treats warnings as errors, the build fails until you change the route or suppress the warning.

## Applying plans and rolling deploys

In development, a non-destructive plan applies automatically on startup and hot reload. A plan with a destructive step is held as a whole (including its non-destructive steps) in `schemaPending` until you run `dotnet aronia schema apply --allow-destructive`.

In staging and production, a non-destructive plan applies automatically on startup under a lock so only one replica applies it. A plan with a destructive step is held until approved:

1. The host starts in `schemaPending` (`GET /api/query/v1/health` reports `schemaPending`). The Query API continues serving the previous applied schema, while authoring writes pause (`503 schemaPending`).
2. Inspect the plan with `dotnet aronia schema plan` to see every step and affected entry count.
3. Approve the plan hash in the browser after stepping up (`dotnet aronia schema approve`).
4. Apply the approved plan: `dotnet aronia schema apply --plan <planHash>`.

In any environment, a plan with a step Aronia cannot apply stops the host from starting. Revert the model change or follow expand/contract.

During **rolling deploys**, running hosts check the database's applied manifest every 10 seconds and follow compatible changes. If a host's manifest trails an incompatible change in the database, it refuses writes as `schemaAhead` and reports not-ready. A replica whose manifest has diverged refuses to start with a diagnostic naming the conflicting steps.

## Content migrations

When a change alters data shape, such as splitting a field, normalizing values, or backfilling a newly required field, declare a typed `ContentMigration<T>`:

```csharp
public sealed class TrimAuthorNames() : ContentMigration<Author>("2026-12-trim-author-names")
{
    public override void Migrate(Author current, EntryPlan<Author> plan) =>
        plan.Set(a => a.Name, current.Name.Trim());
}
```

Register it on your host:

```csharp
builder.AddAronia(cms => cms
    .AddContentModel<SiteModel>()
    .AddSite<MainSite>()
    .AddContentMigration<TrimAuthorNames>());
```

Run it through the operation catalog:

```sh
dotnet aronia op migrations.run migration=2026-12-trim-author-names publish=false
```

Content migrations do not mutate published history directly or bypass validation. They generate deterministic [plan](aronia:$plans) steps inside a named migration [changeset](aronia:$changesets), which you can diff, preview, approve, and publish like any other changeset. When a migration touches more entries than `Aronia:Plans:DryRunStepLimit`, it runs in resumable chunks.

Migrations read entries leniently so newly required fields read as `null` or default while being backfilled. Once published, the migration ID is recorded in `content_migrations` so it cannot run twice.

## Compile-time analyzers

Aronia's Roslyn source generator catches model mistakes at build time, before they reach any database:

| Check | Codes | What it catches |
|---|---|---|
| Model rules | `ARN0001`, `ARN0002`, `ARN0005`, `ARN0009`, `ARN0010`, `ARN0013`, `ARN0014`, `ARN0015`, `ARN0027`, `ARN0029` | Unsupported field types (`ARN0001`), duplicate keys (`ARN0002`), invalid tree rules or route patterns (`ARN0005`, `ARN0009`, `ARN0010`), mismatched field constraints (`ARN0013`), `[Title]` on anything other than a stored text field including `[Computed]` or get-only properties (`ARN0014`), reserved field keys such as `slug` on a page or `id` on any entry type (`ARN0015`), GraphQL naming collisions (`ARN0027`), and invalid `[PersonalData]` scrub placeholders (`ARN0029`), among others. |
| Razor view checks | `ARN0034`, `ARN0035` | In `Aronia.Razor` projects, warns when a page or component type has no matching `PageTemplate<T>` or `ComponentView<T>` (suppress with `[assembly: WithoutView(typeof(T))]`), and errors on invalid `[Include]` paths. |
| Query checks | `ARN0038` | Invalid typed reads (`Site.Query<T>()`): filtering without `[Filterable]`, sorting without `[Sortable]` or on a decimal, counting by an uncountable field, or using an operator the field's kind does not accept (`Is.GreaterThan` on a boolean, `WhereContains` on text). Also checks system fields named by constant strings, such as `OrderByDescending("publishedAt")`. |
| Retired fields | `ARN0040` (warning) | A `[Retired]` field that a route pattern, a collection's mount, or a singleton's key still needs, or a `[Retired]` type that a mount or a route segment's reference depends on, so new content cannot be published or created. |
| Title suggestion | `ARN0037` (info) | Suggests adding `[Title]` to non-singleton page or entry types, and to standalone component types. |

The analyzers check the model in isolation. Changes that depend on stored data, such as a rename without `[RenamedFrom]` or a new required field, are caught by the schema plan when it compares the model with the schema applied in the database.
