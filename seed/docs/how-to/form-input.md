Add an input of your own to the forms editors build. This guide adds an order number that is checked against a pattern: you write a record for the input, a check of the visitor's answer, and a view that draws it.

You need a Razor site [with forms](aronia:$add-a-form).

## 1. Write the input

Write a record in the model project that implements `IFormInput`:

```csharp
using System.Text.RegularExpressions;
using Aronia;
using Aronia.Forms;

[Component("orderNumberInput"), Display("Order number")]
public sealed partial record OrderNumberInput : IFormInput
{
    public required string Label { get; init; }

    public string? HelpText { get; init; }

    [Invariant]
    public bool Required { get; init; }

    [Invariant]
    public string? Name { get; init; }

    public string? Check(FormAnswer answer, FormCheckContext context)
    {
        if (answer.IsEmpty)
        {
            return null;
        }
        if (answer.Text is not { } text || !OrderNumber().IsMatch(text.Trim()))
        {
            return context.Locale == "nb"
                ? "Skriv ordrenummeret slik: A-12345."
                : "Write the order number like this: A-12345.";
        }
        return null;
    }

    [GeneratedRegex(@"^[A-Z]-\d{5}\z")]
    private static partial Regex OrderNumber();
}
```

The properties are what an editor fills in for each input:

| Property | Purpose |
|---|---|
| `Label` | The text beside the input. The editor writes one for each language. |
| `HelpText` | An optional text that explains what to write. |
| `Required` | Whether the visitor must answer. |
| `Name` | An optional name for the answer in the CSV export and in your own code. |

Mark `Required` and `Name` with `[Invariant]`, so they are the same in every language. The host refuses to start without it.

You can add properties of your own, such as a prefix or a limit that the editor sets. Mark those that are not texts with `[Invariant]` too.

## 2. Check the answer

`Check` returns a message for the visitor, or `null` when the answer is fine. It runs on the server for every submission, before anything is stored.

- `answer.Text` is the answer when the visitor sent one value. `answer.Values` has all of them.
- `answer.IsEmpty` is true when nothing was filled in. The package has already refused an empty answer to a required input, so here it means that the visitor left out an optional one.
- `context.Locale` is the visitor's language, and `context.Messages` has the built-in messages in it.

:::callout{tone=warning title="The answer is text from a stranger"}
Anyone can post anything to the form's address, whatever your view allows. Check everything you rely on here, and never write the answer to a log.
:::

## 3. Draw the input

Write a view in the host project that inherits `FormInputView<T>`. The base class gives it the ids, the answer, and the attributes that tie the error and the help text to the input:

```razor
@using Aronia.Forms.Razor
@inherits FormInputView<OrderNumberInput>
<label for="@InputId">
    @Value.Label
    @if (Value.Required)
    {
        <span class="aronia-form-required" aria-hidden="true">@RequiredIndicator</span>
    }
</label>
@if (HelpId is not null)
{
    <p id="@HelpId" class="aronia-form-help">@Value.HelpText</p>
}
<input type="text" id="@InputId" name="@InputName" value="@Text"
       required="@Value.Required" @attributes="Aria" />
```

`FormView` draws the error below the input, so the view does not have to.

| Member | Value |
|---|---|
| `Value` | The input as the editor filled it in |
| `InputId`, `InputName` | The control's `id` and `name` |
| `Text` | What the visitor wrote, when the page is shown again with errors |
| `Values`, `Checked` | The same for an input with several values, and for a checkbox |
| `Error` | The error message, or `null` |
| `HelpId` | The id for the help text, or `null` when there is none |
| `Aria` | The `aria-invalid` and `aria-describedby` attributes |

The host finds the view by its type. There is nothing to register.

## Check that it works

1. Start the host and open a form in the admin. **Order number** is among the inputs you can add.
2. Add it to the form and publish.
3. Send `12345` on the page. The input shows your message. Then send `A-12345`, and the submission is in the inbox.

## Leave out a built-in input

Name the inputs your site should not have in `Except`:

```csharp
[ContentModel(Include = typeof(IFormInput), Except = [typeof(PhoneInput)])]
public sealed partial class SiteModel : IContentModel;
```
