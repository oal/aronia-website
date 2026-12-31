In Aronia, your C# [content model](aronia:$content-model) defines the schema. The database stores content and a history of applied manifests (`schema_revisions`), not a separate mutable copy of your content types. Model changes work like database migrations with expand/contract steps so separately deployed front ends and rolling replicas keep running during updates.

## From C# build to schema plan

Building your model project runs Aronia's source generator and writes `aronia.schema.json` and `aronia.graphql` next to the project file. Commit both files to git so pull requests show schema changes alongside the C# types.

When the host starts, it diffs the compiled manifest against the latest revision in `schema_revisions` to produce a **schema plan**. Each step in the plan is classified in two ways:

- **Data safety:** A step is either non-destructive (safe to apply automatically) or destructive. Destructive steps are `prune` steps that delete stored field values or types, `removeSite` steps, and `alterType`/`alterField` steps that widen visibility. A `prune` or `removeSite` with nothing stored is not destructive. Pruning a group is non-destructive.
- **Consumer compatibility:** A step carries `consumerSafe`: `true` when front ends built against the previous manifest keep working, `false` (consumer-breaking) when they do not.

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
| Add or remove `[Filterable]` or `[Sortable]` | `index` | Adds or drops the field's expression index; adding or removing `[Sortable]` on a text field also refreshes that type's stored sort keys. See [Indexing and sorting](#indexing-and-sorting). |
| Add a required field | `addField` | Applies. Without a default, entries published before the change need a value before they can be published again, and the plan step warns about this; give the field a default, or backfill it with a `ContentMigration<T>`. |
| Make an optional field required | `require` | Consumer-breaking. Applies and lists published entries missing a value or pointing to unavailable targets; they must be fixed before republishing. See [Making fields required](#making-fields-required). |
| Rename a field, type, or enum member | `rename` | Add `[RenamedFrom("oldKey")]`. Fields keep a `@deprecated` alias while the attribute stays; enum members have no alias and are consumer-breaking. See [Renaming fields, types, and enum members](#renaming-fields-types-and-enum-members). |
| Add or remove an enum member | `alterField` | Consumer-breaking, because a front end may handle each member, and an older replica cannot start beside it. Published values with a removed member stay until they are published again. The step lists the affected entries, including those that hold the value in a plain object. |
| Retire a field or type | `retire` | Add `[Retired]`. Existing data stays readable (marked deprecated) and read-only, and retired fields do not block publishing. See [Retiring and pruning](#retiring-and-pruning). |
| Remove a field or type from code | `prune` | **Destructive** when stored values exist. Drops stored values from drafts and published documents (immutable versions keep history). See [Retiring and pruning](#retiring-and-pruning). |
| Convert `invariant` → `localized` | `localize` | Non-destructive. When the type gains its first localized field, automatically creates per-locale variants (`createVariants`) initialized from the invariant values; on a type that already has variants, the field reads the invariant value until a variant sets its own. |
| Turn on `[Matched]`, or an item's `[Invariant]`, on a field in use | `alterField` | Refused while the languages of any entry differ in items, order, or invariant values. The plan names the entries to align. See [Matching a list in use](#matching-a-list-in-use). Turning either off is a safe `alterField` step. |
| Tighten a constraint or narrow allowed values | `alterField` | Non-destructive. Lists published entries breaking the new rules (`affected`, `affectedCount`); they stay live but cannot be republished until fixed. See [Tightening constraints](#tightening-constraints). |
| Change field kind or `localized` → `invariant` | Expand + migrate + contract | Add the new field, backfill with a `ContentMigration<T>`, retire the old field, then prune once consumers migrate. Changing the field in place produces an `unsupported` step, including for fields inside a component or plain object. |
| Change a route pattern | `route` | Recomputes live routes through the publishing pipeline and records automatic redirects from old URLs. Refused if a live page would collide (`routeTaken`) or land at a reserved address (`addressReserved`). Also refused with `breaksScheduled` if a scheduled changeset's page would collide, land at a reserved address, or lack a value the new pattern needs. |
| Change a site's URL strategy or default locale | `alterSite` | Recomputes every route of the site (including drafts' routes) and records automatic redirects from the old URLs in one transaction. Breaking for front ends that build URLs themselves. |
| Add a site | `addSite` | Non-destructive, consumer-safe. Records the site; routes are created as pages are published. If the new site brings a locale no other site had, every non-variant entry type allowed in that site gets a document there immediately. See [Add a second site](aronia:$add-a-site). |
| Remove a site | `removeSite` | Refused while entries are live, scheduled, referenced from another site, or a shared entry has a variant in a locale only that site had. Otherwise **destructive** when data is stored for the site. The destructiveness test does not count shared entries' documents in orphan locales, which removal deletes regardless. See [Removing a site](#removing-a-site). |
| Add a locale to a site | `alterSite` | Non-destructive. Recomputes the site's routes. Every non-variant entry type allowed in that site (such as settings) becomes live in the new locale immediately. Removing a locale cannot be applied (see [Localization](aronia:$localization)). |

Immutable published versions are not rewritten in place. Each version stores the schema hash it was written under, and Aronia applies the cumulative **key history** (renames, prunes, and reused keys) when reading historical versions.

### Indexing and sorting

A `[Sortable]` text field is indexed by its stored language key (`aronia_s_{type}_{field}`), and adding, removing, or renaming `[Sortable]` on a text field also refreshes that type's stored keys in batches.

- **2,048-byte limit:** a step that adds a value index is refused while published entries hold longer text (see [Sorting text](aronia:$field-types#sorting-text)). The step lists up to 20 of those entries (`affected`, with the full total in `affectedCount`; its description names the first 5); shorten and publish them on the running host before deploying, or leave the attribute off.
- **Retired and former computed keys:** do not add `[Filterable]` to a retired text or slug field, or `[Sortable]` to a retired slug field. If the key previously belonged to a computed value with longer text, add the attributes in the next deploy.
- **PostgreSQL locks:** creating the index waits for reads and backups of the same database, and for writing transactions in any database on the server, that began before the text was shortened.

### Making fields required

Making an optional field required lists published entries missing a value (including inside embedded components and plain objects); they need a value before they can be published again.

For a reference, asset, or link field, the step also lists entries whose target is not live (`requiredRefNotLive`) or whose live target is not readable by everyone who can read the entry (`referenceRestricted`), using the visibilities after the plan applies. Publishing those entries fails with that error until you publish the target, change the reference, make the target at least as visible as the entry, or narrow the entry's visibility to match. Once the plan is applied, entries referenced by published content can no longer be unpublished or deleted.

### Renaming fields, types, and enum members

- **Fields:** `[RenamedFrom("oldKey")]` keeps the old key available as a `@deprecated` alias in REST, GraphQL, and TypeScript while the attribute stays. The old key names an entry's own top-level field in `entries.update` and `entries.addLocale`, and the value is saved under the new key. Sync stores a value that arrives under the old key for a top-level field under the new key. Input for fields inside objects and components still uses their current key. Removing `[RenamedFrom]` drops the alias and rewrites drafts and documents.
- **Enum members:** have no alias. Responses return the new member and filters accept only that member, so renaming an enum member is consumer-breaking and an older replica cannot start beside it. If you replaced an enum member without the attribute, you can add `[RenamedFrom]` in a later deploy: values stored under the old key then read as the new member, and the plan updates published documents so filters and counts find them.
- **Components and plain objects:** the plan re-projects published documents holding the renamed key or member, while drafts and versions read through key history. Renaming a plain object's field is safe for front ends, but an older replica cannot start beside it. Renaming a plain object's class needs no attribute because Aronia recognizes it by the fields that hold it, so you can rename its fields in the same deploy. Two classes can become one unless their keys have different histories (see [Merging plain object classes](#merging-plain-object-classes)).

### Retiring and pruning

- **Retiring (`[Retired]`):** a value in a retired field never stops its entry from being published, even if it breaks a constraint or a required value inside it is missing. The one exception is a top-level retired field with a value index (`[Filterable]`, or `[Sortable]` on a slug) holding text over 2,048 bytes that differs from the published value (such as in an old draft; discard that draft). Entries it references can be unpublished, except shared components. Types cannot be retired while live entries exist. The plan step warns when [new content still needs the field or type](#retired-fields-that-are-still-needed).
- **Un-retiring:** removing `[Retired]` re-enables all rules and lists entries that break them, including entries with a required reference whose target is not live or not readable by everyone who can read the entry.
- **Pruning:** renaming a property without `[RenamedFrom]` produces an `addField` for the new key and a `prune` for the old one. The plan holds it as destructive when stored values exist, and names the `[RenamedFrom]` hint only when exactly one added field matches the removed field's definition and no other removed field shares it. Embedded components of a removed component type stay in their entries (see [Renaming a removed component type](#renaming-a-removed-component-type)).

### Tightening constraints

Tightening `[Range]`, `[MaxLength]`, or `[Unique]`, or allowing fewer enum members, component types, reference targets, or rich-text nodes and marks, is non-destructive. Published entries breaking the new rules stay live and unchanged, but publishing the part of the entry holding that value is refused (`fieldInvalid`) until you change or remove it. Values in or inside a retired field are neither listed nor refused. Moving, unpublishing, and deleting still work. Removing an enum member, component type, or target is consumer-breaking.

### Matching a list in use

A [matched list](aronia:$content-model#matched-lists) has the same items in every language. Before you turn `[Matched]` on for a list that already has content, align the languages of the entries where they differ. The host refuses to start with the new model until they agree, so align them while the old model runs.

1. Add `[Matched]` in a branch and run [`dotnet MySite.Cms.dll schema check`](aronia:$check-before-deploy) with that build against the database. The refusal gives the number of entries that differ and names the first ones. For each it says where the languages differ: published, in the shared drafts, or in a changeset.
2. On the running site, align each entry from the language whose items and order you want to keep:

   ```http
   POST /entries/{entry}/align-list
   { "field": "inputs", "from": "en", "target": "shared" }
   ```

   Items that only other languages have are put after them. Each language keeps its own texts, and an item that is new in a language has empty texts there.
3. Write the texts that are missing, and publish the entry. If a language can't publish because a new item lacks a required text, write the text or remove the item from every language.
4. If the check named a changeset, align the entry there too, with `changeset` in place of `target`. Do this after you publish the shared drafts.
5. Run the check again. When it passes, deploy the model with `[Matched]`.

`entries.alignList` writes drafts only. It saves a version of each language it changes, and `checkpoints` in the result names them. To bring back what a language had, send its version to `entries.restoreVersion`. The operation has no `undo`.

### Removing a site

Removing a site is refused while any of its entries is live, a scheduled changeset holds one, an entry outside the site refers to one, or a shared entry has a variant in a locale only that site had. Otherwise it is **destructive** when anything is stored for the site (non-destructive when nothing is stored, though the test does not count shared entries' documents in orphan locales).

It deletes the site's entries, drafts, history, routes, and redirects, revokes its read and preview tokens, removes grants limited to it, stops webhooks filtering on it, and deletes shared entries' documents (and the locale row) in locales no remaining site has. See [Remove a site](aronia:$remove-a-site).

### Reusing a renamed field's key

You can give a renamed field's old key to a new field, but do it in a later deploy than the rename. Suppose `by` was renamed to `writer`, and you now add a new `by`.

#### In a later deploy

Values stored under `by` before that deploy still belong to `writer` in published content, drafts, and restored versions. The new `by` starts empty. This holds whether you keep `[RenamedFrom("by")]` on `writer` or remove it. The old key stops working as an alias, because it is now a field of its own.

#### In the same deploy as the rename

Stored data cannot tell the two fields apart, so the plan refuses this change with an `unsupported` step even when no values are stored. Deploy the rename first, then add the new `by` field in a later deploy. Every environment must apply both deploys in order; skipping straight to the second model is also refused.

The same refusal applies when a new field's `[RenamedFrom]` points to a field that still exists. If `by` is still the same field, remove `[RenamedFrom]` from `writer`.

Fields inside components and plain objects follow the same rule. Component type keys behave differently: the plan applies, but stored components stay with the renamed type and the new type that takes the old key starts empty, as with renamed fields. Deploy the rename first.

#### Enum members

A renamed enum member's old key can also go to a new member in a later deploy: values stored before that deploy still read as the renamed member. In the same deploy as the rename, stored values stay with the old key, and the renamed member starts with none. The plan step says so and tells you to deploy the rename first.

If you later remove the new member, remove `[RenamedFrom]` from the renamed one first, or in the same deploy. While the attribute still names the key, the new member's values become the renamed member's. The plan shows this as a `rename` step.

A field can also move to another enum. Its older values keep the meaning they had in the enum the field used when they were stored.

### Merging plain object classes

Two plain object classes merge when you replace both with a single class, or when a field switches to a class that another field already uses. Because stored versions do not record which class wrote them, every shared key must have the same history in both classes:

- Each shared key must refer to the same field (or a removed field) in both classes.
- If a key was reused, both classes must have reused it in the same deploy.
- Enum member keys in any shared field must follow the same rules.

Suppose `Button` renamed `label` to `text`, while `LinkItem` still has its own `label`. Moving a field from `Button` to `LinkItem` would read old button texts as link labels. The plan refuses this merge with an `unsupported` step that names the classes and the key, even when no values are stored.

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
| Every page type the mount can point to | Publishing the collection's pages in a site without such a page. Only when every type it can point to is retired, so there is no warning otherwise |
| Every type a route segment's reference can point to | Publishing pages without a published entry to refer to. If one of the types is not retired, pages can still use it, so there is no warning |

The build warns about both cases with `ARN0040`, and the plan step's description reports the same warning. Remove the field, mount, or segment from the route pattern first (old URLs redirect automatically), then retire it.

This is a warning because entries that already have a value can still publish. If retiring it is intentional (for example, to close a collection to new pages), add `ARN0040` to `NoWarn` in the model project. Because the starter project treats warnings as errors, the build fails until you change the route or suppress the warning.

## Applying plans and rolling deploys

In development, a non-destructive plan applies automatically on startup and hot reload.

:::callout{tone=warning title="A destructive step holds the whole plan in schemaPending"}
A plan with a destructive step is held as a whole, including its non-destructive steps, in `schemaPending` until you run `dotnet aronia schema apply --allow-destructive`.
:::

In staging and production, a non-destructive plan applies automatically on startup under a lock so only one replica applies it. A plan with a destructive step is held until approved:

1. The host starts in `schemaPending` (`GET /api/query/v1/health` reports `schemaPending`). The Query API continues serving the previous applied schema, while authoring writes pause (`503 schemaPending`).
2. Inspect the plan with `dotnet aronia schema plan` to see every step and affected entry count.
3. Approve the plan hash in the browser after stepping up (`dotnet aronia schema approve`).
4. Apply the approved plan: `dotnet aronia schema apply --plan <planHash>`.

A host that starts while another operation holds what its plan needs, such as a long publish on the older host, waits for it. It doesn't give up after `Aronia:Storage:EntriesWait`, and it logs a warning that names what is held after about 5 seconds and then about every 25. A startup probe or a deploy's health timeout still applies, so allow for your longest publish.

In any environment, a plan with a step Aronia cannot apply stops the host from starting. Revert the model change or follow expand/contract.

A plan that builds published documents again is one of these when a `[Computed]` getter throws for an entry. The refusal covers every type that fails. For each it names the fields and counts the entries, and it lists the first of them. Correct and publish those entries on a host with the model that is applied now, or make the getter handle the value.

To catch a refused plan or a throwing getter before deploying, run `dotnet MySite.Cms.dll schema check` against the database. It evaluates the schema plan and every published entry with `[Computed]` properties without starting the host or writing to the database. See [Check the schema before a deploy](aronia:$check-before-deploy).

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

Content migrations do not mutate published history directly or bypass validation. They generate deterministic [plan](aronia:$plans) steps inside a named migration [changeset](aronia:$changesets), which you can diff, preview, approve, and publish like any other changeset. When a migration produces more steps than `Aronia:Plans:DryRunStepLimit`, it runs in resumable chunks.

Migrations read entries leniently so newly required fields read as `null` or default while being backfilled. The migration ID is recorded in `content_migrations` when the migration changeset is written, and a re-run is a no-op only once that changeset has published.

## Compile-time analyzers

Aronia's Roslyn source generator catches model mistakes at build time, before they reach any database:

| Check | Codes | What it catches |
|---|---|---|
| Field and type rules | `ARN0001`, `ARN0002`, `ARN0013`, `ARN0014`, `ARN0015`, `ARN0027`, `ARN0029` | Unsupported field types (`ARN0001`), duplicate keys (`ARN0002`), mismatched constraints (`ARN0013`), `[Title]` on a non-text field, on more than one field of a type, or on a computed or other non-field property (`ARN0014`), reserved keys like `slug` or `id` (`ARN0015`), GraphQL name collisions (`ARN0027`), and invalid `[PersonalData]` scrub placeholders (`ARN0029`). |
| Tree and route rules | `ARN0005`, `ARN0009`, `ARN0010` | Invalid page tree rules and broken route patterns. |
| Razor view checks | `ARN0034`, `ARN0035` | In `Aronia.Razor` projects that have their own site (their own template or a site page), warns when a page or component type has no matching `PageTemplate<T>` or `ComponentView<T>` (suppress with `[assembly: WithoutView(typeof(T))]`), and errors on invalid `[Include]` paths. |
| Query checks | `ARN0038` | Invalid typed reads (`Site.Query<T>()`): filtering without `[Filterable]`, sorting without `[Sortable]` or on a decimal, counting by an uncountable field, or using an operator the field's kind does not accept (`Is.GreaterThan` on a boolean, `WhereContains` on text). Also checks system fields named by constant strings, such as `OrderByDescending("publishedAt")`. |
| Retired fields | `ARN0040` (warning) | A `[Retired]` field that a route pattern, a collection's mount, or a singleton's key still needs, or a `[Retired]` type that a mount or a route segment's reference depends on, so new content cannot be published or created. |
| Title suggestion | `ARN0037` (info) | Suggests adding `[Title]` to non-singleton page or entry types, and to standalone component types. |

The analyzers check the model in isolation. Changes that depend on stored data, such as a rename without `[RenamedFrom]` or a new required field, are caught by the schema plan when it compares the model with the schema applied in the database.
