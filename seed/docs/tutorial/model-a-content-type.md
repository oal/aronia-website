A content type is a `partial record` with an attribute that says what it is. A page has a route, and an entry doesn't. Add a blog post in a new file, `Example.Model/BlogPost.cs`:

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

## The rules come from the code

- `required` makes a field required when publishing. Drafts may be incomplete.
- `string?` is optional.
- `[Localized]` on the type gives every field one value per locale, and `[Invariant]` opts a field out.
- `[Filterable]` and `[Sortable]` let the Query API filter and sort listings by the field.
- References are typed: a `Refs<Person>` field can only point at people.

## Build, and the schema follows

Save it. `aronia dev` rebuilds, and two files change: `aronia.schema.json` (the manifest) and `aronia.graphql`. The host restarts, sees the new manifest and applies the schema plan: steps that add things apply on their own, and steps that remove things need your confirmation. There is nothing to register.

The front end's types follow too: `aronia dev` runs codegen in watch mode. Outside the dev loop, run `dotnet aronia codegen`.

## Write a post

Create a post under the front page from the CLI. It goes into your shared draft, so publish it too. Publishing asks you to confirm first (more on that in part 5):

```sh
dotnet aronia create post --parent / slug=hello heading="Hello" publishedOn=2026-12-10 body="The **first** post."
dotnet aronia publish <id>
```

`--parent /` places the post under the front page, so its URL is `/hello`. The `create` command prints the new entry's id, and rich text takes Markdown on the command line.

Until the new type has a template, `/hello` shows an error. In the next part you render it.
