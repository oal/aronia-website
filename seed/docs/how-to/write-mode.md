Turn on write mode for long-form content types, such as articles or guides, so they are edited in the admin as a single document instead of on their page.

You need a content model project and the admin (`AddAdmin()`). See [The entry editor](aronia:$admin-editor) for what write mode looks like. In a project made with `--starter blog`, posts already open in write mode, with placeholders in English and Norwegian, and the templates render those placeholders on the previewed page. To add placeholders and show them on the previewed page, see [Show placeholders in empty fields](aronia:$field-placeholders).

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

- Shown fields without a `Group` flow down the page in field order (`[Display(Order)]`, then declaration order), except built-in, computed, and retired fields, which become chips even without a `Group`. If the first such place is a format-free text field, it renders as the title; a format-free text field immediately after it renders as the subtitle. Rich text fields edit inline, component lists render as blocks, and image fields render as image slots. A single-component place renders as a block (or a line that adds one), and any other ungrouped kind uses its own editor in the flow.
- Fields with a `Group` become chips under the title, arranged as one row per group, in the order the groups first appear. Ungrouped built-in, computed and retired fields form a chip row of their own, before the grouped rows. Selecting a chip opens that field's editor in a popover.

A computed property takes `[Display]` with `Name`, `Description`, `Group`, and `Order`. Its chip shows the translated label, in its group and order. With `[Hidden]` it has no chip.

To move a field into the main document flow, remove its `Group`; to move it to a chip, add a `Group`. Because `Group` also defines sections in the standard form view, both layouts follow the same grouping. In the example above, the lead image sits below the summary because `Hero` is declared after `Summary`.

When a rich-text field starts with a heading (as new articles with starting content often do), the editor places the cursor in an empty paragraph below that heading. These temporary paragraphs make room to type and are never saved.

:::callout{tone=warning title="ARN0039 needs an ungrouped writing field"}
The build fails with `ARN0039` if a `[WriteMode]` type has no ungrouped writing field (a text, rich-text, or component-list field that is not grouped, hidden, or retired). It also fires when `[WriteMode]` is put on a component, asset, or plain-object type.
:::

## Check that it worked

Build the model project, start the host, and make a new entry of the type in the admin. It opens as a single document: type a heading, press Enter to move to the summary, and press Enter again to move to the body text.

**Edit** in the bar shows the document, and **Browse** shows the entry's page.

See [Field types](aronia:$field-types) for every attribute and diagnostic.
