In Aronia, a content type is a C# `partial record` marked with an attribute. A **page** has a URL route; a plain **entry** does not. Create a new file at `Example.Model/BlogPost.cs` to define a blog post:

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

## Rules live in code

- `required` enforces a value at publish time; drafts can stay incomplete while you work.
- Nullable types like `string?` mark optional fields.
- `[Localized]` gives every field a separate value per locale, while `[Invariant]` opts an individual field out.
- `[Filterable]` and `[Sortable]` allow the [Query API](aronia:$query-api) to filter and sort listings on that field.
- References are strictly typed: a `Refs<Person>` field can only point to `Person` entries.

## Save and let the schema update

Save the file. `aronia dev` rebuilds the model project and updates two generated files: `aronia.schema.json` (the schema manifest) and `aronia.graphql`. The host restarts, compares the new manifest against the database, and applies the schema plan. Additive changes apply automatically, while removals ask for confirmation. There is nothing extra to register. [The content model](aronia:$content-model) lists every rule you can express.

Your front-end types update at the same time because `aronia dev` runs codegen in watch mode. Outside the dev loop, run `dotnet aronia codegen` manually.

## Create and publish a post

Create your first post under the home page using the CLI. New writes go into the shared draft, so publish it right after. Publishing prompts for confirmation first (more on that in [part 5](aronia:$review-and-publish)):

```sh
dotnet aronia create post --parent / slug=hello heading="Hello" publishedOn=2026-12-10 body="The **first** post."
dotnet aronia publish <id>
```

Passing `--parent /` places the post under the home page, giving it the URL `/hello`. The `create` command prints the new entry's ID, and rich text fields accept Markdown directly on the command line.

Because the front end does not have a template for `post` yet, visiting `/hello` returns an error. Next, you will [add the template to render it](aronia:$render-it).
