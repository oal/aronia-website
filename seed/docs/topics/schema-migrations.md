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
| Rename a field, type, or enum member | `rename` | Add `[RenamedFrom("oldKey")]`. For fields, the old key stays available as a `@deprecated` alias in REST, GraphQL, and TypeScript while the attribute stays. Enum members have no alias: responses return the new member and filters accept only that member, so renaming an enum member is consumer-breaking and an older replica cannot start beside it. Removing `[RenamedFrom]` drops the alias and rewrites drafts and documents. |
| Retire a field or type | `retire` | Add `[Retired]`. Existing data stays readable (marked deprecated), while writes become read-only. Types cannot be retired while live entries exist. |
| Remove a field or type from code | `prune` | **Destructive** when stored values exist. Drops stored values from drafts and published documents (immutable versions keep history). Renaming a property without `[RenamedFrom]` produces an `addField` for the new key and a `prune` for the old one; the plan holds it as destructive and points to `[RenamedFrom]`. |
| Convert `invariant` → `localized` | `localize` | Non-destructive. Automatically creates per-locale variants (`createVariants`) initialized from the invariant values. |
| Change field kind or `localized` → `invariant` | Expand + migrate + contract | Add the new field, backfill with a `ContentMigration<T>`, retire the old field, then prune once consumers migrate. |
| Change a route pattern | `route` | Recomputes live routes through the publishing pipeline and records automatic redirects from old URLs. Refused if a live page would collide (`routeTaken`) or land at a reserved address (`addressReserved`). Also refused with `breaksScheduled` if a scheduled changeset's page would collide, land at a reserved address, or lack a value the new pattern needs. |
| Change a site's URL strategy or default locale | `alterSite` | Recomputes every route of the site (including drafts' routes) and records automatic redirects from the old URLs in one transaction. Breaking for front ends that build URLs themselves. |
| Add a site | `addSite` | Non-destructive, consumer-safe. Records the site; routes are created as pages are published. If the new site brings a locale no other site had, shared entries of types without variants get their documents there immediately. See [Add a second site](aronia:$add-a-site). |
| Remove a site | `removeSite` | Refused while any of its entries is live, a scheduled changeset holds one, or an entry outside the site refers to one. Otherwise **destructive**: deletes the site's entries, drafts, history, routes, and redirects, revokes its read and preview tokens, removes grants limited to it, and stops webhooks filtering on it. See [Remove a site](aronia:$remove-a-site). |
| Add a locale to a site | `alterSite` | Non-destructive. Recomputes the site's routes. Entries of types without variants (such as settings) become live in the new locale immediately. Removing a locale cannot be applied (see [Localization](aronia:$localization)). |

Immutable published versions are not rewritten in place. Each version stores the schema hash it was written under, and Aronia applies the cumulative **key history** (renames, prunes, and reused keys) when reading historical versions.

### Reusing a renamed field's key

You can give a renamed field's old key to a new field, but do it in a later deploy than the rename. Suppose `by` was renamed to `writer`, and you now add a new `by`:

- **In a later deploy:** values stored under `by` before that deploy still belong to `writer`, in published content, drafts, and old versions you restore. The new `by` starts empty. This holds whether you keep `[RenamedFrom("by")]` on `writer` or remove it. The old key stops working as an alias, because it is now a field of its own.
- **In the same deploy as the rename:** nothing stored tells the two fields apart, so both keep the values: `writer` starts as a copy of `by`. If the two fields have different kinds, `writer` starts empty, or the plan is refused if it is `by` that changed kind. The plan step says which, and tells you to deploy the rename first.

  If the copy would widen access, the step is destructive and needs confirming with `--allow-destructive` (outside development, an approved plan). That is the case when `by` has `[Visibility]`, `[PersonalData]`, or `[RequiresPermission]` and one of the two fields no longer does. The step names what is widened.

Fields in components and plain objects, and the keys of component types, work the same way. Enum members don't: do not reuse the key of a renamed enum member, because stored values with that key are read as the new member.

Earlier versions of Aronia read values stored under a reused key as the new field's. The first start after an upgrade corrects this once. Published content is corrected from its stored versions. Publishing waits while this runs, which can take from seconds to a minute on a large site, and a changeset whose drafts are rewritten must be approved again.

A draft is corrected only when it is certain which field a value belongs to. Otherwise it is left as it was: the value stays in the new field, and the renamed field is empty or repeats that value. If you reused a key before upgrading, look for such fields in open drafts and changesets of that type, and move the values by hand or restore them from the entry's history.

The correction runs only once, so don't go back to an earlier version of Aronia afterwards: what it writes on the same model is not corrected later. An environment that [synced](aronia:$sync) an empty value before the upgrade keeps it until you publish the entry again.

An earlier version could also publish a value from before the reuse as if it were the new field's. Nothing stored tells such a value from a real one, so the new field can show the older field's value after the upgrade. Set the field right and publish again.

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
| Title suggestion | `ARN0037` (info) | Suggests adding `[Title]` to non-singleton page or entry types, and to standalone component types. |

The analyzers check the model in isolation. Changes that depend on stored data, such as a rename without `[RenamedFrom]` or a new required field, are caught by the schema plan when it compares the model with the schema applied in the database.
