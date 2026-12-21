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
- `[Localized]` gives every field a separate value per locale, while `[Invariant]` opts an individual field out.
- `[Filterable]` and `[Sortable]` allow the [Query API](aronia:$query-api) to filter and sort listings on that field.
- References are strictly typed: a `Refs<Person>` field can only point to `Person` entries.

## Save and let the schema update

Save the file. `aronia dev` rebuilds the model project and updates `aronia.schema.json` (the schema manifest) and `aronia.graphql`. When the host restarts, it compares the new manifest against the database and applies the schema plan. Additive changes apply automatically, while removals ask for confirmation. [The content model](aronia:$content-model) lists every rule you can express.

`aronia dev` watches the manifest too. When a model with one site changes that site to another single site (a rename), it stops and restarts the host with the new site's origin and preview address and prints a note saying why; when it no longer has exactly one site (a second site is added or the site is removed), it restarts with no site environment variables. A Razor site or `--no-web` uses the host's own address for both. For the Aspire AppHost, `WithAronia` sets the site at launch and doesn't follow the manifest, so update `site:` in the AppHost's `WithAronia(...)` call and restart the AppHost after changing a site. If a change removes or renames the starter's seeded site or type, see [Troubleshooting](aronia:$create-a-project) for `aronia dev --reset`.

:::variant{for=headless}
The host restarts right away, and there is nothing extra to register in the model. Your front-end types update at the same time because `aronia dev` runs codegen in watch mode. Outside the dev loop, run `dotnet aronia codegen` manually.
:::

:::variant{for=razor}
Razor templates use the C# record directly, so there is no codegen. Instead, the build checks that every page type has a template. Until `post` has one, the host fails to build with `ARN0034: No template renders 'BlogPost'`, and the dev loop waits for a fix.

Add a stub now so the host can restart and apply the schema. Save it as `Example.Cms/Templates/PostTemplate.razor`:

```razor
@inherits PageTemplate<BlogPost>

<h1>@Entry.Heading</h1>
```

Inheriting `PageTemplate<BlogPost>` is all it takes to register the template. You will flesh it out in the next part.
:::

## Create and publish a post

Create your first post under the home page using the CLI. New writes go into the shared draft, so publish it right after. Publishing asks for confirmation first, which [part 5](aronia:$review-and-publish) covers in detail:

```sh
dotnet aronia create post --parent / slug=hello heading="Hello" publishedOn=2026-12-10 body="The **first** post."
dotnet aronia publish <id>
```

Passing `--parent /` places the post under the home page at `/hello`. The `create` command prints the new entry's ID at `data.entry.id`. Rich text fields accept Markdown directly on the command line.

:::variant{for=headless}
Because the front end does not have a template for `post` yet, visiting `/hello` returns an error. Next, you will [add the template to render it](aronia:$render-it).
:::

:::variant{for=razor}
Visit `http://localhost:5180/hello`: the stub shows the post's heading and nothing else. Next, you will [write the real template](aronia:$render-it).
:::
