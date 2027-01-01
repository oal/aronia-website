Turn on write mode for long-form content types, such as articles or guides, so they are edited in the admin as a single document instead of on their page. You can also add placeholder hints to empty fields for editors.

You need a content model project and the admin (`AddAdmin()`). See [The entry editor](aronia:$admin-editor) for what write mode looks like. In a project made with `--starter blog`, posts already open in write mode, with placeholders in English and Norwegian, and the templates render those placeholders on the previewed page.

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

## Add placeholders

`Placeholder` on `[Display]` sets the hint shown when a field is empty. Starting content holds real content only; use `Placeholder` for a hint in an empty field. You can declare it on any field except a computed property, with or without write mode. The admin shows it in text, number, decimal, color, date, time, instant, slug and JSON editors (including their text areas) and in the empty first paragraph of rich text, except when the field is read-only, when the input editors drop the placeholder. Write-mode places use the same editors.

Other editors show no hint in the admin. An empty asset, component or component-list field can still surface its hint on the previewed page through `sys.hints`. Translate it in your labels files with the key `{type}.{field}:placeholder`; a plain-object field uses `{object}.{field}:placeholder`, with `{type}.{field}.{field}:placeholder` for one use of it looked up first:

```xml
<data name="article.heading:placeholder" xml:space="preserve">
  <value>Gi den en overskrift</value>
</data>
```

:::callout{tone=note title="Placeholders never reach published output"}
A placeholder is admin metadata, like a description. Published Query API responses, GraphQL schemas, and generated types never include it. A Query API (REST) preview read that asks for field hints gets it in `sys.hints`; GraphQL preview reads carry no `sys.hints`, even with the header. The hint helpers below render it on the page from a REST preview read.
:::

## Show placeholders on the previewed page

In preview, an empty field renders nothing, so an editor writing a new entry sees a gap with no label. To show the field's placeholder there, render a hint next to the field's value. A hint renders only in preview, only when the field is empty and declares a placeholder, and never in published HTML.

In React and TanStack Start, import `FieldHint` and pass the entry or a component view's `edit` with the field's name:

```tsx
import { FieldHint, useEditable, usePreview } from "@aronia-cms/tanstack-start";

const { heading, summary } = entry.fields;
const editable = useEditable();
const preview = usePreview() !== null;

<h1 {...editable(entry, "heading")}>
  {heading}
  <FieldHint of={entry} field="heading" />
</h1>
{(summary !== null || preview) && (
  <p className="summary" {...editable(entry, "summary")}>
    {summary}
    <FieldHint of={entry} field="summary" />
  </p>
)}
```

Import it from `@aronia-cms/react` in a React app. In a component view, use `<FieldHint of={edit} field="headline" />`.

In Astro, import `@aronia-cms/astro/FieldHint.astro` and use the same props:

```astro
---
import { editableFor } from "@aronia-cms/astro";
import FieldHint from "@aronia-cms/astro/FieldHint.astro";
const { entry } = Astro.props;
const preview = Astro.locals.aronia.preview;
const editable = editableFor(preview);
---
<h1 {...editable(entry, "heading")}>{entry.fields.heading}<FieldHint of={entry} field="heading" /></h1>
{(entry.fields.summary !== null || preview !== null) && (
  <p class="summary" {...editable(entry, "summary")}>
    {entry.fields.summary}
    <FieldHint of={entry} field="summary" />
  </p>
)}
```

In Razor, `@Hint` is available on `PageTemplate<T>` and `ComponentView<T>`:

```razor
<h1 @attributes="Edit(a => a.Heading)">@Entry.Heading@Hint(a => a.Heading)</h1>
@if (Entry.Summary is not null || Request.Preview is not null)
{
    <p class="summary" @attributes="Edit(a => a.Summary)">@Entry.Summary@Hint(a => a.Summary)</p>
}
```

For an entry read in a listing, pass the entry: `@Hint(article, a => a.Heading)`.

Guard an optional field's element so it renders in preview while the field is empty. The guard `summary !== null || preview` in React and Astro, or `Entry.Summary is not null || Request.Preview is not null` in Razor, keeps the element in preview and leaves it out of the published page when the field is empty. Without the guard, the published page would contain an empty paragraph; guarding only on the field's value would give the hint nowhere to render.

Hints appear for a text field that is `null` or `""`, a null or empty rich-text document, a `null` asset, a `null` component, and a null or empty component list. Other field kinds get none. A field marked `[Hidden]`, `[ReadOnly]`, or `[Retired]`, or one the reader can't see, gets none. Whitespace and `[Format]` text are not empty.

In the admin's Edit mode, clicking a hint on the page opens its field, and double-clicking a plain-text hint edits it in place from empty. A write-mode type is edited as a document there, so its hints on the page show in Browse. The hint text is never saved as the field's value; it comes back if the field is cleared. A preview opened in a tab of its own shows hints too, in the preview token's language. A page in a review hides hints. See [Placeholders in empty fields](aronia:$preview#placeholders-in-empty-fields) for how hints behave and how to style them.

## Check that it worked

Build the model project, start the host, and make a new entry of the type in the admin. It opens as a single document: type a heading, press Enter to move to the summary, and press Enter again to move to the body text.

**Edit** in the bar shows the document, and **Browse** shows the entry's page. On the page, an empty field with a placeholder and a hint element shows the placeholder on the page until you type in the field.

See [Field types](aronia:$field-types) for every attribute and diagnostic.
