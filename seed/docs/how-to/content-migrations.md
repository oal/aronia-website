Some model changes need the content to change with them: a new required field needs a value in every entry published before it, a field that splits in two needs both halves filled, a text field that becomes a list needs its values converted. A content migration is a C# class that describes that change for one entry. Aronia runs it over every published entry of the type and writes the result into a changeset of its own, which you review and publish like any other.

A migration never edits published versions in place, and every change it makes is validated as an editor's would be. This guide writes one, runs it, and shows where it fits in an [expand/contract](aronia:$schema-migrations) change. If you are only renaming a field, you don't need one: see [Rename instead](#rename-instead).

## Write a migration

Say the `Page` type gains a required `SeoTitle`. Pages published before the change have none, and can't be published again until they do: the schema plan's `addField` step says so. This migration gives each of them one, from its heading:

```csharp
[Page("page"), Localized]
public sealed partial record Page : IPage<Page>
{
    [Title, MaxLength(120)]
    public required string Heading { get; init; }

    [MaxLength(60)]
    public required string SeoTitle { get; init; }

    // …
}
```

```csharp
using Aronia.Plans;

public sealed class BackfillSeoTitles() : ContentMigration<Page>("2027-03-backfill-seo-titles")
{
    public override void Migrate(Page current, EntryPlan<Page> plan)
    {
        if (string.IsNullOrEmpty(current.SeoTitle))
        {
            plan.Set(p => p.SeoTitle, current.Heading.Length <= 60 ? current.Heading : current.Heading[..60]);
        }
    }
}
```

- **The id** is the constructor's argument, and it is permanent: Aronia records which migrations have been applied by it. A date prefix keeps them in order and unique.
- **`Migrate`** is called with an entry's current values and an `EntryPlan<T>` to record changes in. Record nothing and the entry is left alone. Check first, as here, so the migration changes only the entries that need it, and its dry run lists only those.
- **No I/O.** `Migrate` is synchronous and gets only the entry. Compute the new values from its fields.

### What `Migrate` sees

- **Published entries only.** It is called for every live entry of the type, in every site, with its published values. Drafts aren't read, so an entry an editor is working on is migrated from what is published: check the changeset's diff for those.
- **Values the C# type can't promise.** Entries are read leniently, so a required field that has no value (because the entry was published before the field existed or became required) reads as `null`, or as the default of a value type (`0`, `false`). That is why `current.SeoTitle` is tested for `null` even though it is declared `required string`.
- **One call per locale.** For a type with localized fields, `Migrate` is called once for each locale the entry is published in, with that locale's values. A change to a localized field applies to that locale. A change to an invariant field is taken from the first call only, in locale order, so compute invariant values the same way in every locale.

An entry whose published values can't be read as `T` at all (a value of the wrong kind, say) isn't passed to `Migrate`. It is listed in the result's `skipped`, with its locale and the reason, and nothing in it changes.

### Record changes

`EntryPlan<T>` has two methods:

| Method | What it does |
|---|---|
| `Set(x => x.Field, value)` | Sets one field. Name the field as a property of `T`, written inline. The value is written in its stored form: text, numbers, booleans, dates and times, enums, slugs, rich text, references, links, components, and lists of them. |
| `Replace(value)` | Sets every field from a whole instance of `T`, such as `current with { … }`. Use it for values `Set` can't write on their own, which throw a `NotSupportedException` that says so. |

Both return the plan, so calls chain: `plan.Set(p => p.SeoTitle, …).Set(p => p.Summary, …)`.

## Register it

Add the migration to the host in `Program.cs`. It needs a parameterless constructor, which the primary constructor above gives it:

```csharp
builder.AddAronia(cms => cms
    .UsePostgres(connectionString)
    .AddContentModel<SiteModel>()
    .AddSite<MainSite>()
    .AddContentMigration<BackfillSeoTitles>());
```

Registering it runs nothing. A migration runs only when someone asks, never at startup. Two migrations with the same id stop the host from starting.

## Run it

Migrations run through the `migrations.run` operation. From the CLI, see what it would do first:

```sh
dotnet aronia op migrations.run migration=2027-03-backfill-seo-titles --dry-run
```

The dry run runs the migration in a transaction it then rolls back, so nothing is kept. Its result lists a `set` step for each entry and locale it would change, and the entries it `skipped`. Then run it for real:

```sh
dotnet aronia op migrations.run migration=2027-03-backfill-seo-titles
```

Over HTTP it is `POST /api/authoring/v1/migrations/{migration}/run`, with `{ "publish": true }` as the body to publish in the same call, and `?dryRun=true` for a dry run. It needs a token that may write content, and to publish, the `content.publish` permission.

The result is the same as applying a [plan](aronia:$plans):

```json
{
  "changeset": "6f1d…",
  "steps": [
    { "index": 0, "action": "set", "entry": "0b6f…", "outcome": "updated" },
    { "index": 1, "action": "set", "entry": "0b6f…", "outcome": "updated" }
  ],
  "published": false,
  "dryRun": false,
  "run": null,
  "warnings": [],
  "skipped": [],
  "migration": "2027-03-backfill-seo-titles",
  "alreadyApplied": false
}
```

A migration that changes nothing leaves no changeset behind: `changeset` is `null`.

### Review and publish the changeset

Without `publish`, the changes wait in a changeset of kind `migration`, titled `Content migration 2027-03-backfill-seo-titles`. Its id is derived from the migration's id, so it is the same changeset every time. Review it as any other [changeset](aronia:$changesets):

```sh
dotnet aronia cs diff <changeset>       # every changed field, before → after
dotnet aronia cs validate <changeset>   # validate it as publishing would
dotnet aronia cs preview <changeset>    # open the site with it applied
dotnet aronia cs publish <changeset>
```

Publishing it publishes every change at once. Where your approval policy requires a review, the changeset needs one like any other.

### Running it again

- **Before its changeset is published**, running the migration again writes into the same open changeset, so you can fix the migration, restart the host, and run it again. An entry the fixed migration no longer changes keeps what the earlier run wrote; abandon the changeset to start over.
- **Once its changeset is published**, the migration counts as applied. Each run records the changeset it wrote, and a run that finds that changeset published writes nothing and returns `"alreadyApplied": true`.
- **If its changeset was abandoned**, the migration's own changeset id is spent: every later run writes into a new changeset, including a run while an earlier new one is still open. Abandon or publish one before you run it again.

### Large migrations

A migration with more steps than `Aronia:Plans:DryRunStepLimit` (`500` by default; one step per entry and locale it changes) runs as a resumable run in the worker, in chunks of `Aronia:Plans:ChunkSize` (`100`), and the call answers `202 Accepted` with the run. `aronia op` follows the run to its end unless you pass `--no-wait`. A run that fails or is cancelled resumes from its last chunk when the same user runs the migration again with the same result, while the run's changeset is still open. Otherwise the run starts afresh.

A migration that large can't be dry-run. Run it without `publish`, review the changeset it wrote, and publish that.

## Change a field's shape: expand, migrate, contract

A content migration is the middle step of a change that front ends and running replicas must survive. Here an article's `Tags`, a comma-separated text, becomes `Keywords`, a list.

**1. Expand.** Add the new field beside the old one and deploy. The schema plan adds a field, a change every running front end and replica tolerates.

```csharp
[Page("article"), Localized]
public sealed partial record Article : IPage<Article>
{
    [Title, MaxLength(120)]
    public required string Heading { get; init; }

    [Invariant]
    public string? Tags { get; init; }   // "cycling, commuting"

    [Invariant]
    public IReadOnlyList<string> Keywords { get; init; } = [];
}
```

**2. Migrate.** Fill the new field from the old one, run the migration, and publish its changeset:

```csharp
public sealed class SplitArticleTags() : ContentMigration<Article>("2027-04-split-article-tags")
{
    public override void Migrate(Article current, EntryPlan<Article> plan)
    {
        if (current.Keywords is { Count: > 0 } || string.IsNullOrWhiteSpace(current.Tags))
        {
            return;
        }
        plan.Set(a => a.Keywords, current.Tags.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
    }
}
```

Both fields are invariant, so the change is made once per article, from its first locale. Then move the front ends and anything else that reads `tags` to `keywords`.

**3. Retire.** Mark the old field `[Retired]` and deploy. Its values stay and are still served, marked deprecated in GraphQL and the generated TypeScript, but no one can write to it any more, so nothing new lands in it after the migration:

```csharp
[Invariant, Retired]
public string? Tags { get; init; }
```

**4. Contract.** Once nothing reads the old field, remove the property, together with the migration that reads it. The schema plan now has a destructive `prune` step, which deletes the stored values. It applies only when you allow it: `dotnet aronia schema apply --allow-destructive` in development, and a plan someone approved everywhere else. See [Schema migrations](aronia:$schema-migrations) for applying plans.

Removing an applied migration from the code is safe: the record that it was applied stays in the database.

### Rename instead

A field that only changes its name keeps its values without a migration. Name the old key with `[RenamedFrom]`:

```csharp
[Invariant, RenamedFrom("tags")]
public string? Labels { get; init; }
```

The plan renames the field, and the old name is served as a deprecated alias while the attribute stays. A migration is for changes to the values themselves.

## Test it

A migration is plain code over typed values, so test it against a [test host](aronia:$testing): publish entries in the old shape, run the migration, and read the result. With the `Article` from the expand step:

```csharp
using Aronia.Plans;
using Aronia.Reading;
using Aronia.Testing;
using Example.Model;
using Microsoft.Extensions.DependencyInjection;

[Fact]
public async Task The_migration_splits_tags_once()
{
    await using var host = await AroniaTestHost.StartAsync<StarterModel>(cms => cms
        .AddSite<MainSite>()
        .AddContentMigration<SplitArticleTags>());
    var article = await host.CreateAsync(new Article { Heading = "Ride to work", Tags = "cycling, commuting" }, MainSite.Definition, slug: "ride");
    await host.PublishAsync(article.Entry.Id);

    var dry = await host.ExecuteAsync(new RunContentMigration { Migration = "2027-04-split-article-tags" }, dryRun: true);
    Assert.Equal(article.Entry.Id, Assert.Single(dry.Steps).Entry);

    var run = await host.ExecuteAsync(new RunContentMigration { Migration = "2027-04-split-article-tags", Publish = true });
    Assert.True(run.Published);
    Assert.Empty(run.Skipped);

    var site = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
    var read = Assert.Single(await site.Query<Article>().ToListAsync(Ct));
    Assert.Equal(["cycling", "commuting"], read.Entry.Keywords);

    var again = await host.ExecuteAsync(new RunContentMigration { Migration = "2027-04-split-article-tags", Publish = true });
    Assert.True(again.AlreadyApplied);
}
```

`ExecuteAsync(…, dryRun: true)` is the dry run: the result lists the steps, and nothing is kept. A test host's entries are written in the current shape, so a value the C# type can't hold, or a field published before it existed, is hard to set up there. To try a migration on real content before production, run its dry run against a staging environment, or against a local copy [synced](aronia:$sync) from one.
