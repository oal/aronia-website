Turn on write mode for a content type that is mostly writing, such as an article or a guide, so its entries open in the admin as one document rather than a form beside the preview. You also give its empty fields hints for editors.

You need a content model project and the admin (`AddAdmin()`). See [The entry editor](aronia:$admin-editor) for what write mode looks like.

## Mark the type

Add `[WriteMode]` to the type:

```csharp
[Page("article"), Localized, WriteMode, Display("Article")]
public sealed partial record Article : IPage<Article>
{
    [Title, MaxLength(120), Display("Heading", Placeholder = "Give it a heading")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Display("Summary", Placeholder = "Say what it's about in a sentence or two")]
    public string? Summary { get; init; }

    [Display("Lead image")]
    public Asset<Aronia.Assets.Image>? Hero { get; init; }

    [Display("Text", Placeholder = "Start writing, or type / for headings, lists and quotes")]
    public RichText<Quote> Body { get; init; } = RichText<Quote>.Empty;

    [Invariant, Display("Published on", Group = "Details")]
    public required DateOnly PublishedOn { get; init; }

    [Invariant, Display("Author", Group = "Details")]
    public Ref<Author>? Author { get; init; }

    [Display("Sections")]
    public Components<ISection> Sections { get; init; } = [];
}
```

`[WriteMode]` goes on entry and page types. It changes nothing in storage, the APIs, or the schema plan.

## Arrange the fields

Write mode lays the entry out from what the model already says:

1. **Fields without a `Group` flow down the page**, in their order (`[Display(Order)]`, then the order you declare them). The first one, if it is a text field, is the title. A text field right after it is the subtitle. Rich text is written in place, a list of components is built as blocks, and an image is a picture place.
2. **Fields with a `Group` become chips** under the title, one row per group. A chip opens the field's editor in a popover.

So to move a field into the flow, take its `Group` away; to make it a chip, give it one. Groups also make the sections of the ordinary form, so the two layouts move together. In the example, the lead image sits under the summary because `Hero` is declared after `Summary`.

The build fails with `ARN0039` if a `[WriteMode]` type has nothing to write in outside a group: no text, rich-text, or component-list field that isn't grouped, hidden, or retired.

## Add placeholders

`Placeholder` on `[Display]` is the hint an empty field shows: in inputs, text areas, rich text's empty first paragraph, and write mode's places. It works on any field, with or without write mode. Translate it in your labels files with the key `{type}.{field}:placeholder`:

```xml
<data name="article.heading:placeholder" xml:space="preserve">
  <value>Gi den en overskrift</value>
</data>
```

A placeholder is admin metadata, like a description: it never reaches the Query API, GraphQL, or generated types.

## Check it

Build the model project, start the host, and open a new entry of the type in the admin at a wide window. It opens as one document: type a heading, press Enter to reach the summary, and Enter again to reach the text. The header's **Write / Canvas** switch changes to the ordinary layout and back; each person's choice is kept per type in their browser.

See [Field types](aronia:$field-types) for every attribute and diagnostic.
