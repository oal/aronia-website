`Placeholder` on `[Display]` sets the hint shown when a field is empty. The admin shows it in the field's editor, and a preview of the site can show it on the page where the field would render. This guide adds a placeholder, translates it, and shows it on the previewed page in Razor, Astro, or TanStack Start.

You need a content model project, the admin (`AddAdmin()`), and live preview set up for your front end ([Set up preview and click-to-edit](aronia:$set-up-preview)). See [Turn on write mode](aronia:$write-mode) for the document layout, [Live preview and click-to-edit](aronia:$preview) for how preview works, and [Field types](aronia:$field-types) for every attribute.

## Add a placeholder to a field

Set `Placeholder` on `[Display]`:

```csharp
[Title, MaxLength(120), Display("Heading", Placeholder = "Give it a heading")]
public required string Heading { get; init; }
```

Starting content holds real content only; use `Placeholder` for a hint in an empty field. You can declare it on any field except a computed property, with or without write mode. The admin shows it in text, number, decimal, color, date, time, instant, slug and JSON editors (including their text areas) and in the empty first paragraph of rich text, except when the field is read-only, when the input editors drop the placeholder. Write-mode places use the same editors.

Other editors show no hint in the admin. An empty asset, component or component-list field can still surface its hint on the previewed page through `sys.hints`.

## Translate a placeholder

Translate it in your labels files with the key `{type}.{field}:placeholder`; a plain-object field uses `{object}.{field}:placeholder`, with `{type}.{field}.{field}:placeholder` for one use of it looked up first:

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

What to write depends on the front end:

:::variant{for=tanstack}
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

Import `FieldHint` from `@aronia-cms/react` in a React app.
:::

:::variant{for=astro}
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
:::

:::variant{for=razor}
In Razor, `@Hint` is available on `PageTemplate<T>` and `ComponentView<T>`:

```razor
<h1 @attributes="Edit(a => a.Heading)">@Entry.Heading@Hint(a => a.Heading)</h1>
@if (Entry.Summary is not null || Request.Preview is not null)
{
    <p class="summary" @attributes="Edit(a => a.Summary)">@Entry.Summary@Hint(a => a.Summary)</p>
}
```

For an entry read in a listing, pass the entry: `@Hint(article, a => a.Heading)`.
:::

In a React or Astro component view, use `<FieldHint of={edit} field="headline" />`.

Guard an optional field's element so it renders in preview while the field is empty. The guard `summary !== null || preview` in React and Astro, or `Entry.Summary is not null || Request.Preview is not null` in Razor, keeps the element in preview and leaves it out of the published page when the field is empty. Without the guard, the published page would contain an empty paragraph; guarding only on the field's value would give the hint nowhere to render.

## Which fields get hints

Hints appear for a text field that is `null` or `""`, a null or empty rich-text document, a `null` asset, a `null` component, and a null or empty component list. Other field kinds get none. A field marked `[Hidden]`, `[ReadOnly]`, or `[Retired]`, or one the reader can't see, gets none. Whitespace and `[Format]` text are not empty.

## How hints are requested and localized

The preview read asks the host for hints with the `Aronia-Hints: 1` header, and the response carries `sys.hints` with the key and value shape listed in [What the markup looks like](aronia:$preview#what-the-markup-looks-like). A shared component's hint key uses its own entry and a path from its root. A preview opened in a tab of its own shows hints too. [Stega and empty-field hints](aronia:$query-api#stega-and-empty-field-hints) lists the Query API's side.

The preview token's language (chosen by `preview.createToken`'s `language`, else the creator's stored language, else the model's own) picks the labels and placeholders with a per-key fallback to the model's `[Display]` text. The admin makes preview tokens in the language it shows, so changing the admin language updates them. Published reads, read tokens, visitor tokens, and GraphQL ignore the header, and a published page's HTML, ETag, and cache tags never change.

## Style hints

The overlay styles hints with its injected stylesheet: full-strength italic text with a dashed underline, so a hint does not pass for the site's prose, and `user-select: none`, so copying the page leaves hints out. While a hint is edited in place (`data-aronia-editing`), that style stops applying. Asset and component hints are dashed frames instead. Set these custom properties in the site's CSS to adjust them:

| Property | Default | What it styles |
|---|---|---|
| `--aronia-hint-color` | `currentColor` | Hint text |
| `--aronia-hint-border` | The current text color | Dashed border of an asset or component hint |
| `--aronia-hint-height` | `8rem` | Minimum height of an asset or component hint |
| `--aronia-hint-radius` | `6px` | Corner radius of an asset or component hint |

## How hints behave in the admin

In the admin's Edit mode, clicking a hint on the page opens its field, and double-clicking a plain-text hint edits it in place from empty. Alt-click copies the `aronia get` command only for a preview opened in its own tab, not in the admin; there Alt-click opens the field.

The hint text is never saved as the field's value; it comes back if the field is cleared. A preview opened in a tab of its own shows hints too, in the preview token's language. A write-mode type is edited as a document there, so its hints on the page show in Browse. A page in a review hides hints.

When the form beside the preview saves a plain-text hint's value, the overlay hides the hint without waiting for the page to reload, and restores it when the field is cleared. Asset and component hints update on reload. A comparison frame (`compare=1` in the preview link) and a static picture (`static=1`) hide hints with their overlay stylesheet. Hints add no preview protocol message or version.

## Check that it worked

1. Build the model project, start the host, and make a new entry of a type with a placeholder in the admin. The field's editor shows the placeholder.
2. Open the entry's page in preview, either in the admin or with a preview link opened in its own tab. The empty field shows its hint on the page, in the preview token's language.
3. Type into the field and save. The hint disappears. Clear the field and the hint comes back.
4. Open the published page, or exit preview. It has no hint element and no placeholder text.
