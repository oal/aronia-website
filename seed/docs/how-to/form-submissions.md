Send each form submission on to another system, such as a customer register or a team chat. This guide does it in two ways: with a job in the host, and with a webhook to a service that reads the submission.

You need a site [with forms](aronia:$add-a-form). To only get submissions by email, [add recipients to the form](aronia:$add-a-form#7-send-submissions-by-email) instead.

## How a submission is passed on

When a visitor sends a form, the host writes the event `form.submitted`. It has the ids of the submission and the form, the site, and the language. It never has the answers, so they do not end up in the event log or in a webhook's delivery history.

Your code gets the event and reads the answers with the operation `forms.getSubmission`. That takes the permission `forms.readSubmissions`.

Suspected spam does not cause an event. If someone marks it as **Not spam** later, the event is written then.

## With a job in the host

An [event handler](aronia:$event-handlers) receives the event and queues a [job](aronia:$jobs). The job reads the answers and calls the other system. If that system is down, the job is tried again.

```csharp
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Aronia.Events;
using Aronia.Forms;
using Aronia.Jobs;

public sealed class OnFormSubmitted : IEventHandler
{
    public static EventHandlerDefinition Definition => new("register.contacts", ["form.submitted"]);

    public Task HandleAsync(EventHandlerContext context, LoggedEvent e, CancellationToken ct)
    {
        var sent = e.Payload(FormsJsonContext.Default.FormSubmittedPayload);
        return context.Jobs.QueueAsync<SendContact, SendContactInput>(new(sent.Form, sent.Submission), ct: ct);
    }
}

public sealed record SendContactInput(Guid Form, Guid Submission);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(SendContactInput))]
public sealed partial class ContactJson : JsonSerializerContext;

public sealed class SendContact(IHttpClientFactory http) : IJob<SendContactInput>
{
    public static JobDefinition Definition => new("register.sendContact", null)
    {
        Description = "Sends a form submission to the customer register.",
    };

    public static JsonTypeInfo<SendContactInput> InputType => ContactJson.Default.SendContactInput;

    public async Task<JsonNode?> RunAsync(JobContext context, SendContactInput? input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        var submission = await context.ExecuteAsync(
            new GetFormSubmission { Form = input.Form, Submission = input.Submission }, cancellationToken);
        string? Answer(string name) => submission.Answers.FirstOrDefault(a => a.Name == name)?.Values.FirstOrDefault();

        using var response = await http.CreateClient().PostAsJsonAsync(
            "https://register.example.com/contacts",
            new { id = submission.Id, email = Answer("email"), message = Answer("message") },
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return null;
    }
}
```

`Answer` finds an answer by the input's **Name**, which the editor sets in the form. Use the name and not the label: a label is a text that can change and that differs between languages. For a choice, the value is the option's key, and the option's text is in `Options`.

Register both in `Program.cs`:

```csharp
builder.Services.AddHttpClient();
builder.AddAronia(cms => cms
    // …
    .AddRazorForms()
    .AddEventHandler<OnFormSubmitted>()
    .AddJob<SendContact, SendContactInput>());
```

A job acts as `system:{name}` and cannot read submissions until you let it. Give it a role with the permission in the host's configuration:

```json
{
  "Aronia": {
    "Access": {
      "Roles": {
        "formsReader": ["content.read", "forms.readSubmissions"]
      },
      "Grants": {
        "contacts": { "User": "system:register.sendContact", "Roles": ["formsReader"] }
      }
    }
  }
}
```

:::callout{tone=warning title="Keep the answers out of the job's result"}
A job's input, result, and errors are stored with the run, and people who may run jobs can read them. Return ids or nothing. Do not put an answer in an exception's message.
:::

A job that is tried again may send the same submission twice. Send the submission's id along, as the example does, so the other system can recognize it.

## With a webhook

Use this when the receiver runs somewhere else. Create a [webhook](aronia:$webhooks) for the event `form.submitted`. The receiver gets the ids and reads the answers from the Authoring API:

```sh
curl https://cms.example.com/api/authoring/v1/forms/{form}/submissions/{submission} \
  -H "Authorization: Bearer ars_..."
```

It needs a service token with the scope `forms:read` and a role that has the permission, such as the `formsReader` role above. You must have the permission yourself, for every site and language, to create the token:

```sh
dotnet aronia login --admin --env production
dotnet aronia op tokens.create kind=service name="Contacts" scopes='["forms:read"]' roles='["formsReader"]' --env production
```

The token can read and delete the submissions of every form, and change who gets them by email. Store it like a password.

## Check that it works

1. Send the form on the site.
2. Run `dotnet aronia jobs show register.sendContact`, or look under **System** in the admin. The latest run has succeeded.
3. For a webhook, look at its deliveries under **System**.

If the run's error says that `forms.getSubmission` needs the permission `forms.readSubmissions`, the job's role or grant is missing. If it says that there is no such submission, the submission was deleted before the job ran, or the job's grant does not cover the form's site.
