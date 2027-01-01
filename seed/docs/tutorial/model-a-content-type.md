In Aronia, a content type is a C# `partial record` marked with an attribute. A **page** has a URL route. A plain **entry** does not. Create a new file at `Example.Model/BlogPost.cs` to define a blog post:

```csharp
using Aronia;

namespace Example.Model;

[Page("post"), Localized]
public sealed partial record BlogPost : IPage<BlogPost>
{
    [Title, MaxLength(120)]
    public required string Heading { get; init; }

    public RichText Body { get; init; } = RichText.Empty;

    [Invariant, Filterable, Sortable]
    public required DateOnly PublishedOn { get; init; }
}
```

## How the attributes work

- `required` enforces a value at publish time. Drafts can stay incomplete while you work.
- Nullable types like `string?` mark optional fields.
- [`[Localized]`](aronia:$localization) gives every field a separate value per locale, while `[Invariant]` opts an individual field out.
- `[Filterable]` and `[Sortable]` allow the [Query API](aronia:$query-api) to filter and sort listings on that field.
- References are strictly typed: a `Refs<Page>` field can only point to `Page` entries.

## Save and let the schema update

Save the file. `aronia dev` rebuilds the model project and updates `aronia.schema.json` (the schema manifest) and `aronia.graphql`. When the host restarts, it compares the new manifest against the database and applies the [schema plan](aronia:$schema-migrations). Non-destructive changes apply automatically. An added required field needs a default or a migration that backfills it. [The content model](aronia:$content-model) explains the concepts behind the rules.

:::callout{tone=warning title="Destructive steps hold writes until you apply them"}
Destructive steps, such as removing a field or type with stored data, leave the schema pending. The host starts and reads work, but writes are refused until you apply explicitly with `dotnet aronia schema apply --allow-destructive`. Outside development, a person must first approve the plan, and you [apply it](aronia:$apply-a-schema-change) with `dotnet aronia schema apply --plan <hash>`, which implies `--allow-destructive`.
:::

`aronia dev` also watches the manifest for site changes. It restarts the host with the new site's origin and preview URL (using the host's own address for a Razor site or `--no-web`) and prints a note when the model gains a single site, when that site's id changes, or when its effective `hostPerLocale` locale changes. Adding a second site or removing the only one restarts it without site environment variables. A manifest caught mid-write is read again after a short wait. [Sites](aronia:$sites) and the [CLI reference](aronia:$cli) cover the site settings it watches.

For a headless front end, Aspire's `WithAronia(...)` sets the site at launch and does not watch the manifest, so update `site:` in the AppHost and restart it after changing a site. A Razor project has no `WithAronia` call, so renaming a site there needs only an AppHost restart. See [Run with Aspire](aronia:$aspire). If a change removes or renames the starter's seeded site or page type, see [Fix a local host that does not start](aronia:$troubleshoot-dev) for `dotnet aronia dev --reset`.

:::variant{for=headless}
The host restarts right away, and there is nothing extra to register in the model. Your front-end types update at the same time because `aronia dev` runs codegen in watch mode. Outside the dev loop, run `dotnet aronia codegen` manually.
:::

:::variant{for=razor}
Razor templates use the C# record directly, so there is no codegen. Instead, in a project with a site, the build checks that every page type has a template. `ARN0034` is a warning that this project's warnings-as-errors setting turns into a build failure, so until `post` has one the host fails to build with `ARN0034: No template renders 'BlogPost': its pages can't be shown. Add a Razor component with '@inherits PageTemplate<BlogPost>', or name the type in [assembly: WithoutView(typeof(BlogPost))].`, and the dev loop waits for a fix.

Add a stub now so the host can restart and apply the schema. Save it as `Example.Cms/Templates/PostTemplate.razor`:

```razor
@inherits PageTemplate<BlogPost>

<h1>@Entry.Heading</h1>
```

Inheriting `PageTemplate<BlogPost>` is all it takes to register the template. You will flesh it out in the next part.
:::

## Create and publish a post

Create your first post under the home page using the CLI. As a person at a terminal, new writes go into the [shared draft](aronia:$changesets) by default, so publish it right after. A changeset set as the current target with `aronia cs use`, or `--changeset`, sends the write there instead. `dotnet aronia publish <id>` publishes the shared draft only, so it does not publish an entry written to a changeset. Publishing asks for confirmation first (agents write to their own changeset, and non-interactive runs use a `--confirm` token instead), which [part 5](aronia:$review-and-publish) covers in detail:

```sh
dotnet aronia create post --parent / slug=hello heading="Hello" publishedOn=2026-12-10 body="The **first** post."
dotnet aronia publish <id>
```

Passing `--parent /` places the post under the home page at `/hello`. In `--json` (piped) output the new entry's ID is at `data.entry.id`; on a terminal it is the first token of the first line printed. Rich text fields accept Markdown directly on the command line.

:::variant{for=headless}
Because the front end does not have a template for `post` yet, visiting `/hello` returns an error. Next, you will [add the template to render it](aronia:$render-it).
:::

:::variant{for=razor}
Visit `http://localhost:5180/hello`: the stub shows the post's heading and nothing else. Next, you will [write the real template](aronia:$render-it).
:::
