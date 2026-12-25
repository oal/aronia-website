Turn on write mode for long-form content types, such as articles or guides, so entries open in the admin as a single document instead of a form beside the preview. You can also add placeholder hints to empty fields for editors.

You need a content model project and the admin (`AddAdmin()`). See [The entry editor](aronia:$admin-editor) for what write mode looks like. In a project made with `--starter blog`, posts already open in write mode, with placeholders in English and Norwegian.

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

    [Invariant, Display("Lead image")]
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

:::callout{tone=note title="Write mode changes only the editor"}
`[WriteMode]` goes on entry and page types. It changes nothing in storage, the APIs, or the schema plan.
:::

## Arrange the fields

Write mode derives the document layout directly from your model attributes:

- Shown fields without a `Group` flow down the page in field order (`[Display(Order)]`, then declaration order), except built-in, computed, and retired fields, which become chips even without a `Group`. If the first such place is a format-free text field, it renders as the title; a format-free text field immediately after it renders as the subtitle. Rich text fields edit inline, component lists render as blocks, and image fields render as image slots.
- Fields with a `Group` become chips under the title, arranged as one row per group, in the order the groups first appear. Selecting a chip opens that field's editor in a popover.

To move a field into the main document flow, remove its `Group`; to move it to a chip, add a `Group`. Because `Group` also defines sections in the standard form view, both layouts follow the same grouping. In the example above, the lead image sits below the summary because `Hero` is declared after `Summary`.

:::callout{tone=warning title="ARN0039 needs an ungrouped writing field"}
The build fails with `ARN0039` if a `[WriteMode]` type has no ungrouped writing field (a text, rich-text, or component-list field that is not grouped, hidden, or retired). It also fires when `[WriteMode]` is put on a component, asset, or plain-object type.
:::

## Add placeholders

`Placeholder` on `[Display]` sets the hint shown when a field is empty, including inputs, number inputs, text areas, the empty first paragraph of rich text, and write mode slots. It works on any field except a computed property, with or without write mode. Translate it in your labels files with the key `{type}.{field}:placeholder`; a plain-object field uses `{object}.{field}:placeholder`, with `{type}.{field}.{field}:placeholder` for one use of it looked up first:

```xml
<data name="article.heading:placeholder" xml:space="preserve">
  <value>Gi den en overskrift</value>
</data>
```

:::callout{tone=note title="Placeholders never leave the admin"}
A placeholder is admin metadata, like a description: it never reaches the Query API, GraphQL, or generated types.
:::

## Check that it worked

Build the model project, start the host, and open a new entry of the type in the admin in a wide window. It opens as a single document, unless you previously chose Canvas for this type: type a heading, press Enter to move to the summary, and press Enter again to move to the body text. The **Write / Canvas** switch in the header toggles between write mode and the standard layout; each user's choice is stored per type in their browser.

See [Field types](aronia:$field-types) for every attribute and diagnostic.
