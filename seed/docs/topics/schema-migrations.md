In Aronia, your C# [content model](aronia:$content-model) is the single source of truth for your schema. The database stores content and a history of applied manifests (`schema_revisions`), never a mutable copy of your content types. Changing the model works like database migrations, with built-in expand/contract safety so separately deployed front ends and rolling replicas do not break.

## From C# build to schema plan

Building your model project runs Aronia's source generator and writes `aronia.schema.json` (and `aronia.graphql`) next to your model project. Commit both files to git so schema changes are reviewed in pull requests alongside the C# types.

When the host starts, it diffs the compiled manifest against the latest revision in `schema_revisions` to produce a **schema plan**. Every step in the plan is classified along two axes:

- **Data safety:** non-destructive (safe to apply automatically) vs destructive (`prune` steps that delete stored field values or types, plus `alterType`/`alterField` steps that widen visibility; pruning a group isn't destructive).
- **Consumer compatibility:** `consumerSafe` vs `consumerBreaking` (whether front ends built against the previous manifest keep working).

Inspect the current status and pending plan at any time:

```sh
dotnet aronia schema status
dotnet aronia schema plan
```

## Safe schema evolution (expand/contract)

Front ends often deploy independently from the CMS host. Aronia models schema changes with explicit expand and contract attributes so you can evolve types without downtime:

| Model change | Plan step | Behavior |
|---|---|---|
| Add a type or optional field | `addType`, `addField` | Non-destructive, consumer-safe. Adds expression indexes for `[Filterable]` / `[Sortable]` fields. |
| Add a required field | `addField` | Applies, but entries published before the change need a value before they can be published again: the plan step says so. Give the field a default, or backfill it with a `ContentMigration<T>`. |
| Rename a field, type, or enum member | `rename` | Add `[RenamedFrom("oldKey")]`. For fields, the old key remains served as a `@deprecated` alias in REST, GraphQL, and TypeScript while the attribute stays. An enum member has no alias: responses have the new member and filters take only that, so the step is consumer-breaking, and an older replica can't start beside it. Removing `[RenamedFrom]` contracts the alias and rewrites drafts/documents. |
| Retire a field or type | `retire` | Add `[Retired]`. Data stays intact and readable (marked deprecated), while writes become read-only. Types cannot be retired while live entries exist. |
| Remove a field or type from code | `prune` | **Destructive** when stored values exist. Drops stored values from drafts and published documents (immutable versions keep history). Renaming a property without `[RenamedFrom]` looks like this too: an `addField` for the new key and a `prune` for the old one. The plan holds it as destructive, and the step's description points to `[RenamedFrom]`. |
| Convert `invariant` → `localized` | `localize` | Non-destructive. Automatically creates per-locale variants (`createVariants`) initialized from the invariant values. |
| Change field kind or `localized` → `invariant` | Expand + migrate + contract | Add the new field, backfill with a `ContentMigration<T>`, retire the old field, then prune once consumers migrate. |
| Change a route pattern | `route` | Recomputes live routes through the publishing pipeline and records automatic redirects from old URLs. The plan is refused when a page would collide with another (`routeTaken`) or land at a reserved address (`addressReserved`), and with `breaksScheduled` when a scheduled changeset's page would: collide, land at a reserved address, or lack a value the new pattern needs. |
| Change a site's URL strategy or default locale | `alterSite` | Recomputes every route of the site, drafts' routes included, and records automatic redirects from the old URLs, in one transaction over the whole site. Breaking for front ends that build URLs themselves. |
| Add a site | `addSite` | Non-destructive, consumer-safe. Records the site; its routes come as its pages are published. When it brings a locale no other site had, shared entries of types without variants get their documents there at once. See [Add a second site](aronia:$add-a-site). |
| Remove a site | `removeSite` | Refused while any of its entries is live, a scheduled changeset holds one, or an entry outside the site refers to one. Otherwise **destructive**: deletes the site's entries with their drafts and history, routes, and redirects, revokes its read and preview tokens, removes grants limited to it, and stops webhooks filtering on it. See [Remove a site](aronia:$remove-a-site). |
| Add a locale to a site | `alterSite` | Non-destructive. Recomputes the site's routes, and entries of types without variants (such as settings) are live in the new locale at once. Removing a locale can't be applied (see [Localization](aronia:$localization)). |

Immutable published versions are never rewritten in place. Each version stores the schema hash it was written under, and Aronia applies the cumulative **key history** (renames, prunes, and re-added keys) when reading historical versions.

## Applying plans and rolling deploys

In development, a non-destructive plan applies automatically on startup and hot reload. A plan with a destructive step is held as a whole (including its non-destructive steps) in `schemaPending` until you run `dotnet aronia schema apply --allow-destructive`.

In staging and production, a non-destructive plan applies automatically on startup under a lock so only one replica applies it. A plan with a destructive step is never applied automatically, and none of its steps apply until it is approved:

1. The host starts in `schemaPending` (`GET /api/query/v1/health` reports `schemaPending`). The Query API continues serving the previous applied schema, while authoring writes pause (`503 schemaPending`).
2. Inspect the plan with `dotnet aronia schema plan` to see every step and affected entry count.
3. Approve the plan hash in the browser after stepping up (`dotnet aronia schema approve`).
4. Apply the approved plan: `dotnet aronia schema apply --plan <planHash>`.

In any environment, a plan with a step Aronia cannot apply stops the host from starting. Revert the model change or follow expand/contract.

During **rolling deploys**, running hosts check the database's applied manifest every 10 seconds and follow compatible changes. While a host's manifest trails an incompatible change in the database, it refuses writes as `schemaAhead` and reports not-ready; a replica whose manifest has diverged refuses to start with a diagnostic naming the conflicting steps.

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

Content migrations never mutate published history directly or bypass validation. Instead, they generate deterministic [plan](aronia:$plans) steps into a named migration [changeset](aronia:$changesets), running in resumable chunks when touching more entries than `Aronia:Plans:DryRunStepLimit`. You can diff, preview, approve, and publish that changeset like any other.

Migrations read entries leniently so newly required fields read as `null` or default while being backfilled. Once published, the migration ID is recorded in `content_migrations` so it cannot run twice.

## Compile-time analyzers

Aronia's Roslyn source generator catches model mistakes at build time, before they reach any database:

| Check | Codes | What it catches |
|---|---|---|
| Model rules | `ARN0001`, `ARN0002`, `ARN0005`, `ARN0009`, `ARN0010`, `ARN0013`, `ARN0014`, `ARN0015`, `ARN0027`, `ARN0029` | Unsupported field types (`ARN0001`), duplicate keys (`ARN0002`), invalid tree rules or route patterns (`ARN0005`, `ARN0009`, `ARN0010`), constraints that don't fit a field (`ARN0013`), `[Title]` on anything other than a stored text field including `[Computed]` or get-only ones (`ARN0014`), reserved field keys such as `slug` on a page or `id` on any entry type (`ARN0015`), GraphQL naming collisions (`ARN0027`), and invalid `[PersonalData]` scrub placeholders (`ARN0029`), among others. |
| Razor view checks | `ARN0034`, `ARN0035` | In `Aronia.Razor` projects, warns when a page or component type has no matching `PageTemplate<T>` or `ComponentView<T>` (silence intentionally unrendered types with `[assembly: WithoutView(typeof(T))]`), and errors on invalid `[Include]` paths. |
| Query checks | `ARN0038` | A typed read (`Site.Query<T>()`) that filters without `[Filterable]`, sorts without `[Sortable]` (or on a decimal), counts by a field that cannot be counted, or uses an operator the field's kind does not take (`Is.GreaterThan` on a boolean, `WhereContains` on text). Also checks system fields named by a constant string, such as `OrderByDescending("publishedAt")`. |
| Title suggestion | `ARN0037` (info) | Suggests adding `[Title]` to a page or entry type that isn't a singleton, or to a standalone component type. |

The analyzers check the model in isolation. Changes that only make sense against stored data, such as a rename without `[RenamedFrom]` or a new required field, are caught by the schema plan when it compares the model with the schema applied in the database.
