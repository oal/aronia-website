Let editors build forms in the admin and put them on your pages. This guide adds the forms packages to a Razor site, gives a page type a field for a form, draws the form, and gives someone access to what visitors send. [On a TanStack Start site](#on-a-tanstack-start-site) and [on an Astro site](#on-an-astro-site) you draw the same form with the npm package.

For how forms work and what is stored, see [Forms](aronia:$forms).

:::callout{tone=note title="Version"}
Forms require Aronia 0.1.0-preview.26 or later. Razor sites draw them with `Aronia.Forms.Razor`, and TanStack Start sites with `@aronia-cms/forms/react`. Astro sites draw them with `@aronia-cms/forms/astro`, from 0.1.0-preview.27.
:::

## 1. Add the packages

There are two packages. `Aronia.Forms` has the content types, the submissions, and the inbox. `Aronia.Forms.Razor` draws the forms on a Razor site and receives the posts.

Use the same version as your other Aronia packages. In a template project, add both to `Directory.Packages.props`:

```xml
<PackageVersion Include="Aronia.Forms" Version="$(AroniaVersion)" />
<PackageVersion Include="Aronia.Forms.Razor" Version="$(AroniaVersion)" />
```

Reference `Aronia.Forms` from the model project, and `Aronia.Forms.Razor` from the host project:

```xml
<!-- The model project -->
<PackageReference Include="Aronia.Forms" />

<!-- The host project -->
<PackageReference Include="Aronia.Forms.Razor" />
```

## 2. Add forms to the content model

Name the package on your model class, which is `StarterModel` in a project from the template. Then give a page type a field that refers to a form:

```csharp
using Aronia;
using Aronia.Forms;

[ContentModel(Include = typeof(IFormInput))]
public sealed partial class SiteModel : IContentModel;

[Page("contactPage"), Localized]
public sealed partial record ContactPage : IPage<ContactPage>
{
    [Title]
    public required string Heading { get; init; }

    [RequiresTargetLanguage]
    public Ref<FormEntry>? Form { get; init; }
}
```

`[RequiresTargetLanguage]` refuses to publish the page in a language the form does not have. The page can still be published while the form is not live. It then shows no form.

## 3. Add forms to the host

Call `AddRazorForms()` in `Program.cs`. It adds both packages (a headless host calls `AddForms()` instead):

```csharp
using Aronia.Forms.Razor;

builder.AddAronia(cms => cms
    .UsePostgres(connectionString)
    .AddContentModel<SiteModel>()
    .AddSite<MainSite>()
    .AddRazorForms()
    .AddAdmin()
    .AddRazorSite<App>());
```

The host creates the tables for submissions when it starts, on both PostgreSQL and SQLite.

Forms have built-in messages in English and Norwegian. If your site has another language, [add its messages](#add-messages-in-another-language).

## 4. Draw the form

Add `@using Aronia.Forms.Razor` to `_Imports.razor`. Then include the reference in the page's template and draw it with `FormView`:

```razor
@inherits PageTemplate<ContactPage>
@attribute [Include(nameof(ContactPage.Form))]

<PageHead Title="@Entry.Heading" />
<h1>@Entry.Heading</h1>
<FormView Value="Entry.Form" />
```

A page with a form can still be served from the page cache. The form works without JavaScript, and a small script sends it without loading the page again.

The form comes without styles. Its elements have classes to style:

| Class | Element |
|---|---|
| `aronia-form` | The wrapper around everything `FormView` draws |
| `aronia-form-form` | The `<form>` element |
| `aronia-form-field` | One input with its label, help text, and error |
| `aronia-form-required` | The text beside a required input's label |
| `aronia-form-help` | An input's help text |
| `aronia-form-error` | An input's error |
| `aronia-form-errors` | The list of errors above the inputs |
| `aronia-form-notice` | The message when a form could not be sent |
| `aronia-form-sent` | The message after sending |
| `aronia-form-preview` | The note in a preview that nothing is sent |

:::callout{tone=warning title="Name your proxy"}
The host accepts 10 posts per minute from one visitor's address by default. Behind a reverse proxy, every visitor has the proxy's address until you [configure `Aronia:ForwardedHeaders`](aronia:$deploy), so all of them share that limit.
:::

## 5. Give someone access to the submissions

No built-in role can read submissions, and that includes `admin`. Add `forms.readSubmissions` to a role in the host's configuration:

```json
{
  "Aronia": {
    "Access": {
      "Roles": {
        "admin": ["*", "forms.readSubmissions"],
        "formsReader": ["content.read", "forms.readSubmissions"]
      }
    }
  }
}
```

This also gives the permission to administrators, because only someone who has it can give it to others. If your administrators should not read submissions, leave out the `admin` line and [give `formsReader` in the configuration](aronia:$permissions#grants) instead.

Restart the host. Then give `formsReader` to the people who answer submissions, under **People** in the admin. They can hold it together with another role, such as `editor`.

The permission covers reading, exporting, and deleting submissions, and changing who gets them by email. In local development, the local developer already has it.

## 6. Create the form

In the admin, create an entry of the type **Form**. Give it a title, add its inputs, and write the text on the send button. Every input needs a label, and a choice needs at least one option. Then write a message to show after sending, or choose a page to go to.

Open the page and choose the form in its form field. Publish both.

## 7. Send submissions by email

Email is optional. Submissions are always in the admin, under **Forms**.

Configure an SMTP server for the host. All settings are under [Email](aronia:$configuration#email-aronia-email):

```text
Aronia__Email__From=Example <no-reply@example.com>
Aronia__Email__Smtp__Host=smtp.example.com
Aronia__Email__Smtp__UserName=...
Aronia__Email__Smtp__Password=...
Aronia__Admin__Origin=https://cms.example.com
```

`Aronia:Admin:Origin` is where people open the admin. The email links to the inbox there.

Then open **Forms** in the admin, choose the form, and write the addresses under **Recipients**, one per line.

The email contains the answers. To send only a link to the inbox, set `Aronia__Forms__EmailLinkOnly=true`.

## On a TanStack Start site

The CMS host registers `AddForms()` and includes `typeof(IFormInput)` in its content model, as above, without `Aronia.Forms.Razor`. The TanStack Start site draws and sends the form with `@aronia-cms/forms`:

1. Add `@aronia-cms/forms` to the site's packages. `@aronia-cms/tanstack-start` re-exports its `Form` and mounts its endpoint.
2. In `src/server.ts`, mount `POST /__aronia/form` with `aroniaHandler`:

   ```ts
   import { getRequestIP } from "@tanstack/react-start/server";

   const aronia = aroniaHandler({
     forms: {
       // The visitor's address for the form's rate limit only: the connection's, after the proxies the site trusts.
       visitorAddress: (request) => getRequestIP() ?? null,
     },
   });
   ```

   `visitorAddress` has no default. The handler reads the service token from `ARONIA_FORMS_TOKEN` (scope `forms:submit`) and the CMS from `ARONIA_URL` or `baseUrl`.
3. In the page's loader, read the form whole (a form that isn't live in the page's language is `null`, and draws nothing) and read its state with `formStateOf(formId, instance)` from `@aronia-cms/tanstack-start/server`. Then draw it:

   ```tsx
   import { Form } from "@aronia-cms/forms/react";

   <Form value={form} locale={entry.locale} page={page.route.path} instance={0} preview={preview} state={state} />
   ```

   Give each copy of a form on a page its own `instance` (`0`, `1`, …). `components` replaces one input's markup, `children` replaces the whole form, and `messages` adds or changes the visitor's messages per language. The [JavaScript packages reference](aronia:$js-client#aronia-cms-forms) lists the framework-free exports too.
4. Make a service token with the scope `forms:submit` and set it as `ARONIA_FORMS_TOKEN` on the site:

   ```sh
   dotnet aronia login --admin --env production
   dotnet aronia op tokens.create kind=service name="Website forms" scopes='["forms:submit"]' --env production
   ```

In a plain form post with errors, TanStack Start draws the posted page again with status `422`, outside the page cache and with `no-store`, so the errors and the answers stay in the form.

## On an Astro site

The CMS host registers `AddForms()` and includes `typeof(IFormInput)` in its content model, as above, without `Aronia.Forms.Razor`. The Astro site draws and sends the form with `@aronia-cms/forms`:

1. Add `@aronia-cms/forms` to the site's packages.
2. In `src/middleware.ts`, mount the endpoint by adding `forms: {}` to `aroniaMiddleware`:

   ```ts
   export const onRequest = aroniaMiddleware(cms, {
     forms: {},
   });
   ```

   The middleware reads the service token from `ARONIA_FORMS_TOKEN` (scope `forms:submit`) and mounts `POST /__aronia/form`. `forms.site` chooses the form's site, defaulting to the middleware's `site`, else `main`. The visitor's address for the rate limit is Astro's `clientAddress`, never a request header. `forms.messages`, `forms.timeoutMs`, and `forms.path` adjust the endpoint.

3. Make a service token with the scope `forms:submit` and set it as `ARONIA_FORMS_TOKEN` on the site, as [for TanStack Start](#on-a-tanstack-start-site) above.
4. In the page's template, read the form whole and draw it with `<Form>` from `@aronia-cms/forms/astro`:

   ```astro
   ---
   import { resolvePage } from "@aronia-cms/astro";
   import Form from "@aronia-cms/forms/astro";

   const result = await resolvePage(Astro, { select: { "*": true } });
   if (result.kind !== "page") return result.response;
   const { page, preview } = result;
   const form = page.entry.fields.form;
   ---
   <Form value={form} locale={page.entry.locale} page={Astro.url.pathname} preview={preview !== null} />
   ```

   A form that isn't live in the page's language is a stub or `null`, and draws nothing. Leave out `state` and `<Form>` reads the post's state, including errors and answers, from the request. Give each copy of a form on a page its own `instance` (`0`, `1`, …). `components` replaces one input's markup, `form` replaces the whole form, `messages` adds or changes visitor texts, and `class` adds a class to the wrapper. The [JavaScript packages reference](aronia:$js-client#aronia-cms-forms) lists every prop.

   Put the form on a page rendered on demand, not a prerendered one. A plain post with errors draws the posted page again with status `422`, outside the page cache and with `no-store`, so the errors and answers stay in the form. Behind a proxy that ends TLS, list the site's public host in Astro's `security.allowedDomains` and send `X-Forwarded-Proto: https`; Astro's own origin check refuses a plain form post without `Sec-Fetch-Site` when the public host isn't allowed.

See [`@aronia-cms/astro`](aronia:$js-client#aronia-cms-astro) and [Security](aronia:$security) for the middleware options and headers.

## Check that it works

1. Open the page and send the form without filling in a required input. The input shows an error, and the answers you gave are still there.
2. Fill it in and send it. The page shows the message you wrote, or opens the page you chose.
3. Open **Forms** in the admin and choose the form. Your submission is at the top of the inbox.

If the page shows no form, check that the form is published in the page's language.

## Add messages in another language

A visitor sees English messages when the site's language has none, and the host logs a warning about it when it starts. On a Razor site, add a language in `Program.cs`:

```csharp
using Aronia.Forms;

builder.AddAronia(cms => cms
    // …
    .AddForms(forms => forms.AddMessages("sv", new FormMessages
    {
        Required = "Fältet måste fyllas i.",
        Email = "Ange en giltig e-postadress.",
        Sent = "Tack. Dina svar har skickats.",
        // … every message you leave out stays in English
    }))
    .AddRazorForms());
```

`TooShort`, `TooLong`, and the other messages about a limit have a placeholder, `{0}`, for the limit.

On a TanStack Start or Astro site, pass `messages` to `<Form>` (or to the handler's `forms.messages`) instead. It adds languages or changes texts by locale.

## On site-only hosts

A [site-only host](aronia:$site-only-hosts) sends each submission to the CMS host over HTTP. Create a service token that can send submissions and nothing else:

```sh
dotnet aronia login --admin --env production
dotnet aronia op tokens.create kind=service name="Website forms" scopes='["forms:submit"]' --env production
```

Set the token and the CMS host's origin on the site-only host:

```text
Aronia__Forms__Forward__Url=https://cms.example.com
Aronia__Forms__Forward__Token=ars_...
```

Without them, the site-only host logs a warning when it starts, and visitors are asked to try again. A CMS host refuses to start when they are set.

## Replace the markup

To change one input's markup, write a view for its type. It replaces the package's view:

```razor
@inherits FormInputView<EmailInput>
@using Aronia.Forms
<label for="@InputId">@Value.Label</label>
<input type="email" id="@InputId" name="@InputName" value="@Text" autocomplete="email"
       required="@Value.Required" @attributes="Aria" />
```

To change what is around the inputs, give `FormView` content of its own. `form.Fields` draws every input with its label and error:

```razor
<FormView Value="Entry.Form" Context="form">
    @if (form.Sent)
    {
        <p role="status">@form.SentMessage</p>
    }
    else
    {
        <form @attributes="form.FormAttributes">
            @foreach (var (name, value) in form.HiddenFields)
            {
                <input type="hidden" name="@name" value="@value" />
            }
            @form.Honeypot
            @if (form.Notice)
            {
                <p role="alert">@form.TryAgainText</p>
            }
            @if (form.Problems.Count > 0)
            {
                <p role="alert">@form.ErrorSummaryText</p>
            }
            @form.Fields
            <button>@form.SubmitText</button>
        </form>
        <script type="module" src="@form.ScriptUrl"></script>
    }
</FormView>
```

Keep the hidden fields and the honeypot. The site needs the first to know which form was sent, and the second to catch spam.

## Next steps

- [Add your own form input](aronia:$add-a-form-input)
- [Pass form submissions on to another system](aronia:$pass-on-form-submissions)
