Let editors build forms in the admin and put them on your pages. This guide creates a form, puts it on a page of a Razor, TanStack Start or Astro site, draws it, and gives someone access to what visitors send.

For how forms work and what is stored, see [Forms](aronia:$forms).

:::callout{tone=note title="Version"}
Forms require Aronia 0.1.0-preview.26 or later. Razor sites draw them with `Aronia.Forms.Razor`. TanStack Start and Astro sites draw them with `@aronia-cms/forms`, Astro sites from 0.1.0-preview.27.
:::

## 1. Create the form

In a new project, the **Form** type appears after the site has the forms package ([steps 2 to 4](#2-add-the-packages)).

In the admin, create an entry of the type **Form**. Give it a title, and add its inputs with the **Add** button. When a list allows several input types, the button says **Add** and its menu names the types. Every input except rich text needs a label, and a choice needs at least one option. A form needs at least one input that asks for an answer, so rich text alone is not enough. Write the text on the send button. Write a message to show after sending, or choose a page on the same site to go to.

### Create the form from the page

You can create the form from the page it will be on. Open the page in the admin, click **Choose…** in its form field, and click **Create new…** in the picker.

The field is marked `[RequiresTargetLanguage]`, so the new form gets every language the page has. The language you are editing is created first, and the other languages are added empty. The dialog says which languages it gets, for example "Languages: English and Norwegian Bokmål."

Fill in the form and click **Done** to pick it. If a language cannot be added, the dialog names it. The form is created without that language. Click **Done** to pick it, and add the language later in the form's language menu.

A form created on its own offers a choice of the site's languages when the site has more than one and a `[RequiresTargetLanguage]` field can point to a form. It starts with the language the Form list is filtered on, else the site's default language. Select at least one language.

### Languages of a form

With `[RequiresTargetLanguage]` on the page's form field, a page cannot be published in a language its form does not have. When publishing is refused for this, the dialog says "Missing language" and names the form and the language, for example "Contact form doesn't have content in Norwegian Bokmål yet."

The dialog offers the hint "Add the language, then publish." beside a button such as **Add Norwegian Bokmål to Contact form**. The button adds the language to the form in the same layer, shared draft or changeset, and offers to open the form there. Without the right to change the form in that language, the dialog says why and shows no button.

A form that has the language but is not live, such as one whose time published has passed, does not stop the page. The page then shows no form. A fallback language does not count, so the form needs a variant in the page's own language.

Open the page and choose the form in its form field. Publish both the form and the page.

## 2. Add the packages

There are two .NET packages. `Aronia.Forms` has the content types, the submissions, the inbox, and the email. `Aronia.Forms.Razor` draws the forms on a Razor site and receives the posts.

Use the same version as your other Aronia packages. In a template project, add the versions to `Directory.Packages.props`:

```xml
<PackageVersion Include="Aronia.Forms" Version="$(AroniaVersion)" />
<PackageVersion Include="Aronia.Forms.Razor" Version="$(AroniaVersion)" />
```

Reference `Aronia.Forms` from the model project. A Razor host also references `Aronia.Forms.Razor`:

```xml
<!-- The model project -->
<PackageReference Include="Aronia.Forms" />

<!-- The host project of a Razor site -->
<PackageReference Include="Aronia.Forms.Razor" />
```

A TanStack Start or Astro front end draws the form with the npm package `@aronia-cms/forms`. The template project already has its adapter and `@aronia-cms/client`. Add the forms package to the front end:

```sh
npm install @aronia-cms/forms
```

TanStack Start and Astro sites send each submission to the CMS with a service token that has the scope `forms:submit`. Set it in the front end's environment as `ARONIA_FORMS_TOKEN`. To create one:

```sh
dotnet aronia login --admin --env production
dotnet aronia op tokens.create kind=service name="Website forms" scopes='["forms:submit"]' --env production
```

The secret is shown once. Keep it on the server.

## 3. Add forms to the content model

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

`[RequiresTargetLanguage]` refuses to publish the page in a language the form does not have. The page can still be published while the form is not live. It then shows no form. A form belongs to one site, so the page and the form are in the same site.

The TypeScript types for the front end, such as `FormEntry` and `Locale`, come from `dotnet aronia codegen`. `aronia dev` runs codegen by itself when the model changes.

## 4. Add forms to the host

Call `AddRazorForms()` in `Program.cs` of a Razor site. It adds both packages:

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

A host that serves TanStack Start or Astro calls `AddForms()` instead, without `Aronia.Forms.Razor`:

```csharp
using Aronia.Forms;

builder.AddAronia(cms => cms
    .UsePostgres(connectionString)
    .AddContentModel<SiteModel>()
    .AddSite<MainSite>()
    .AddForms()
    .AddAdmin());
```

The host creates the tables for submissions when it starts, on both PostgreSQL and SQLite.

Forms have built-in messages in English and Norwegian. If your site has another language, [add its messages](#add-messages-in-another-language).

## 5. Draw the form

A page with a form can still be served from the page cache. The form works without JavaScript, and a small script sends it without loading the page again.

The form comes without styles on every front end. Its elements have classes to style:

| Class | Element |
|---|---|
| `aronia-form` | The wrapper around everything the form draws |
| `aronia-form-form` | The `<form>` element |
| `aronia-form-field` | One input with its label, help text, and error |
| `aronia-form-required` | The text beside a required input's label |
| `aronia-form-help` | An input's help text |
| `aronia-form-error` | An input's error |
| `aronia-form-errors` | The list of errors above the inputs |
| `aronia-form-notice` | The notice when a form could not be sent or should be tried again |
| `aronia-form-sent` | The message after sending |
| `aronia-form-preview` | The note in a preview that nothing is sent |
| `aronia-form-choices` | The fieldset around a choice or several-choices group |
| `aronia-form-choice` | One option of a choice group, or a checkbox with its label |
| `aronia-form-text` | A rich text input's text |
| `aronia-form-protection` | The hidden honeypot wrapper |

:::callout{tone=warning title="Name your proxy"}
The host accepts 10 posts per minute from one visitor's address by default, outside development. Behind a reverse proxy, every visitor has the proxy's address until the site trusts the proxy, so all of them share that limit. On a Razor site, configure [`Aronia:ForwardedHeaders`](aronia:$deploy). On TanStack Start, `visitorAddress` returns the address with `getRequestIP()`. On Astro, `clientAddress` needs the adapter's proxy trust and the public host in `security.allowedDomains` ([below](#keep-astro-s-origin-check-on)).
:::

### On a Razor site

Add `@using Aronia.Forms.Razor` to `_Imports.razor`. Then include the reference in the page's template and draw it with `FormView`:

```razor
@inherits PageTemplate<ContactPage>
@attribute [Include(nameof(ContactPage.Form))]

<PageHead Title="@Entry.Heading" />
<h1>@Entry.Heading</h1>
<FormView Value="Entry.Form" />
```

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

### On a TanStack Start site

1. In `src/server.ts`, mount `POST /__aronia/form` with `aroniaHandler`:

   ```ts
   import handler, { createServerEntry } from "@tanstack/react-start/server-entry";
   import { getRequestIP } from "@tanstack/react-start/server";
   import { aroniaHandler } from "@aronia-cms/tanstack-start/server";

   const aronia = aroniaHandler({
     forms: {
       // The visitor's address for the form's rate limit only: the connection's, after the proxies the site trusts.
       visitorAddress: (request) => getRequestIP() ?? null,
     },
   });

   export default createServerEntry({ fetch: (request) => aronia(request, (r) => handler.fetch(r)) });
   ```

   `visitorAddress` has no default. Return the visitor's address from the request, after the proxies the site trusts, and never from a header the visitor sent. The endpoint uses it for the rate limit and a spam check only. The token is `forms.token` or `ARONIA_FORMS_TOKEN`, with the scope `forms:submit`. The CMS is the handler's `baseUrl`, else `ARONIA_URL`. The site is `forms.site`, else the handler's `site`, else `main`; in preview it is the preview's site. `forms.messages`, `forms.timeoutMs` and `forms.path` adjust it further. Without `forms`, the site has no forms endpoint.

2. Read the form whole and its state in server functions, for example in `src/server/forms.ts`:

   ```ts
   import { isAroniaError } from "@aronia-cms/client";
   import { formStateOf, withRequest, type FormState } from "@aronia-cms/tanstack-start/server";
   import { createServerFn } from "@tanstack/react-start";
   import { schema, type FormEntry, type Locale } from "../aronia.gen";
   import { cms } from "./cms";

   const isLocale = (value: unknown): value is Locale =>
     typeof value === "string" && (schema.sites.main.locales as readonly string[]).includes(value);

   export const loadForm = createServerFn({ method: "GET" })
     .validator((input: unknown): { id: string; locale: Locale } => {
       const { id, locale } = (input ?? {}) as { id?: unknown; locale?: unknown };
       if (typeof id !== "string" || !isLocale(locale)) {
         throw new TypeError("loadForm needs a form id and a locale.");
       }
       return { id, locale };
     })
     .handler(({ data }): Promise<FormEntry | null> =>
       withRequest(cms, async (client) => {
         try {
           const form = await client.entry(data.id, { type: "form", locale: data.locale });
           return form.locale === data.locale ? form : null;
         } catch (error) {
           if (isAroniaError(error, "not_found")) return null;
           throw error;
         }
       }),
     );

   export const readFormState = createServerFn({ method: "GET" })
     .validator((input: unknown): { formId: string; instance: string } => {
       const { formId, instance } = (input ?? {}) as { formId?: unknown; instance?: unknown };
       if (typeof formId !== "string" || typeof instance !== "string") {
         throw new TypeError("readFormState needs a form id and an instance.");
       }
       return { formId, instance };
     })
     .handler(({ data }): FormState | null => formStateOf(data.formId, data.instance));
   ```

   `loadForm` reads the form in the page's language. A form that is not published in that language returns `null`, and the form draws nothing. `readFormState` reads what the page shows after a post: the kept answers, the problems, the try again notice, or the sent message.

3. In the route's loader, read the form reference from the page, then the form and its state:

   ```tsx
   // src/routes/$.tsx
   import { loadForm, readFormState } from "../server/forms";

   const formRef = page.entry.type === "contactPage" ? page.entry.fields.form : null;
   const instance = "0";
   const form = formRef ? await loadForm({ data: { id: formRef.id, locale: page.entry.locale } }) : null;
   const state = form ? await readFormState({ data: { formId: form.id, instance } }) : null;
   ```

4. Draw the form in the page's template with `<Form>` from `@aronia-cms/forms/react`, which `@aronia-cms/tanstack-start` also re-exports:

   ```tsx
   import { Form } from "@aronia-cms/forms/react";

   <Form
     value={form}
     locale={entry.locale}
     page={page.route.path}
     instance={instance}
     preview={preview !== null}
     state={state}
   />
   ```

   `value` is the form read whole. A reference stub, a draft, or `null` draws nothing. `page` is the path a plain post goes back to. `locale` defaults to the form entry's locale, `page` defaults to `/`, `instance` defaults to `0`, and `preview` defaults to `false`.

To change one input's markup, pass a component under its input type with `components`. The component gets `field` and `context`, and the form draws the error text under it:

```tsx
// src/components/EmailInput.tsx
import type { FormInputComponentProps } from "@aronia-cms/forms/react";

export function EmailInput({ field }: FormInputComponentProps) {
  return (
    <>
      <label htmlFor={field.id}>{field.label}</label>
      {field.helpText !== null && field.helpId !== null ? (
        <p id={field.helpId} className="aronia-form-help">{field.helpText}</p>
      ) : null}
      <input
        type="email"
        id={field.id}
        name={field.name}
        defaultValue={field.text}
        required={field.required}
        autoComplete="email"
        aria-invalid={field.invalid ?? undefined}
        aria-describedby={field.describedBy ?? undefined}
      />
    </>
  );
}
```

```tsx
<Form value={form} locale={entry.locale} page={page.route.path} state={state} components={{ formEmailInput: EmailInput }} />
```

To replace the whole form, pass `children`, as a node or a function of the form's context. A replacement draws its own error summary, each input's error, the try-again notice, and the sent message, from `context.problems`, `context.problemOf(key)`, `context.notice`, `context.sent` and `context.sentMessage`:

```tsx
<Form value={form} locale={entry.locale} page={page.route.path} state={state}>
  {(context) => (
    context.sent ? (
      <p className="aronia-form-sent" role="status" tabIndex={-1} autoFocus>{context.sentMessage}</p>
    ) : (
      <form {...context.formAttributes}>
        {context.hiddenFields.map((hidden) => (
          <input key={hidden.name} type="hidden" name={hidden.name} value={hidden.value} />
        ))}
        {context.honeypot}
        {context.notice ? (
          <p className="aronia-form-notice" role="alert" tabIndex={-1} autoFocus>{context.tryAgainText}</p>
        ) : null}
        {context.problems.length > 0 ? (
          <div id={context.summaryId} className="aronia-form-errors" role="alert" tabIndex={-1} autoFocus>
            <p>{context.errorSummaryText}</p>
            <ul>
              {context.problems.map((problem) => (
                <li key={problem.key}>
                  <a href={`#${problem.inputId}`}>{problem.message}</a>
                </li>
              ))}
            </ul>
          </div>
        ) : null}
        <div {...context.fieldAttributes("email")}>
          <label htmlFor={context.idOf("email")}>{context.labelOf("email")}</label>
          <input
            id={context.idOf("email")}
            name={context.nameOf("email")}
            type="email"
            defaultValue={context.answerOf("email")[0] ?? ""}
            aria-invalid={context.problemOf("email") === null ? undefined : "true"}
            aria-describedby={context.problemOf("email") === null ? undefined : context.errorIdOf("email")}
          />
          {context.problemOf("email") !== null ? (
            <p id={context.errorIdOf("email")} className="aronia-form-error">{context.problemOf("email")}</p>
          ) : null}
        </div>
        <button type="submit">{context.submitText}</button>
      </form>
    )
  )}
</Form>
```

Keep `context.formAttributes`, the hidden fields and `context.honeypot`. The script needs them. `renderRichText` draws a rich text input's text, and `messages` adds or changes visitor messages.

### On an Astro site

1. In `src/middleware.ts`, pass `forms` to `aroniaMiddleware`:

   ```ts
   import { aroniaMiddleware } from "@aronia-cms/astro";
   import { cms } from "./cms";

   export const onRequest = aroniaMiddleware(cms, {
     forms: {},
   });
   ```

   `forms: {}` mounts `POST /__aronia/form` with the defaults. The service token is `ARONIA_FORMS_TOKEN`, with the scope `forms:submit`. The CMS is the middleware's `baseUrl`, else the client's `baseUrl`, which in the starter reads `ARONIA_URL`. The site is the middleware's `site`, else `main`; in preview it is the preview's site. The visitor's address is Astro's `clientAddress`, never a request header. `forms.token`, `forms.site`, `forms.messages`, `forms.timeoutMs` and `forms.path` adjust it. Without `forms`, the site has no forms endpoint.

2. In the catch-all page, select the form whole and draw it with `<Form>` from `@aronia-cms/forms/astro`:

   ```astro
   ---
   import Form from "@aronia-cms/forms/astro";
   import { resolvePage } from "@aronia-cms/astro";

   const result = await resolvePage(Astro, { select: { "*": true, form: { "*": true } } });
   if (result.kind !== "page") return result.response;
   const { page, preview } = result;
   const form = page.entry.type === "contactPage" && page.entry.fields.form?.locale === page.entry.locale
     ? page.entry.fields.form
     : null;
   ---

   <Form value={form} locale={page.entry.locale} page={Astro.url.pathname} preview={preview !== null} />
   ```

   `value` is the form read whole. A reference stub, a draft, or `null` draws nothing. The form's locale must match the page's language, since a fallback does not count. `<Form>` reads the post's state from the request itself, including a sent message after a plain post. To pass the state yourself, read `formStateOf(Astro.request, formId, instance)` from `@aronia-cms/astro` or `@aronia-cms/forms/server` and pass it as `state`.

To change one input's markup, pass an Astro component under its input type with `components`. The component gets `field` and `context`, and the form draws the error text under it:

```astro
---
// src/components/EmailInput.astro
import type { FormContext, FormField } from "@aronia-cms/forms";

interface Props {
  field: FormField;
  context: FormContext;
}

const { field } = Astro.props;
---
<label for={field.id}>{field.label}</label>
{field.helpText !== null && field.helpId !== null && (
  <p id={field.helpId} class="aronia-form-help">{field.helpText}</p>
)}
<input
  id={field.id}
  name={field.name}
  type="email"
  value={field.text}
  required={field.required}
  aria-invalid={field.invalid ?? undefined}
  aria-describedby={field.describedBy ?? undefined}
/>
```

```astro
<Form
  value={form}
  locale={page.entry.locale}
  page={Astro.url.pathname}
  preview={preview !== null}
  components={{ formEmailInput: EmailInput }}
/>
```

To replace the whole form, pass `form`, an Astro component that gets `context`. A replacement draws its own error summary, each input's error, the try-again notice, and the sent message, from `context.problems`, `context.problemOf(key)`, `context.notice`, `context.sent` and `context.sentMessage`:

```astro
---
// src/components/ContactForm.astro
import type { FormContext } from "@aronia-cms/forms";

interface Props {
  context: FormContext;
}

const { context } = Astro.props;
---
{context.sent ? (
  <p class="aronia-form-sent" role="status" tabindex="-1" autofocus>{context.sentMessage}</p>
) : (
  <form
    method="post"
    action={context.formAttributes.action}
    class={context.formAttributes.className}
    novalidate
    data-aronia-form=""
    data-aronia-endpoint={context.formAttributes["data-aronia-endpoint"]}
    data-aronia-try-again={context.formAttributes["data-aronia-try-again"]}
    data-aronia-cannot-send={context.formAttributes["data-aronia-cannot-send"]}
    data-aronia-summary={context.formAttributes["data-aronia-summary"]}
    data-aronia-summary-id={context.formAttributes["data-aronia-summary-id"]}
  >
    {context.hiddenFields.map((hidden) => <input type="hidden" name={hidden.name} value={hidden.value} />)}
    <div class="aronia-form-protection" hidden aria-hidden="true">
      <input type="text" name="hidden" tabindex="-1" autocomplete="off" aria-hidden="true" />
    </div>
    {context.notice ? (
      <p class="aronia-form-notice" role="alert" tabindex="-1" autofocus>{context.tryAgainText}</p>
    ) : null}
    {context.problems.length > 0 ? (
      <div id={context.summaryId} class="aronia-form-errors" role="alert" tabindex="-1" autofocus>
        <p>{context.errorSummaryText}</p>
        <ul>
          {context.problems.map((problem) => (
            <li><a href={`#${problem.inputId}`}>{problem.message}</a></li>
          ))}
        </ul>
      </div>
    ) : null}
    <div {...context.fieldAttributes("email")}>
      <label for={context.idOf("email")}>{context.labelOf("email")}</label>
      <input
        id={context.idOf("email")}
        name={context.nameOf("email")}
        type="email"
        value={context.answerOf("email")[0] ?? ""}
        aria-invalid={context.problemOf("email") === null ? undefined : "true"}
        aria-describedby={context.problemOf("email") === null ? undefined : context.errorIdOf("email")}
      />
      {context.problemOf("email") !== null ? (
        <p id={context.errorIdOf("email")} class="aronia-form-error">{context.problemOf("email")}</p>
      ) : null}
    </div>
    <button type="submit">{context.submitText}</button>
  </form>
)}
```

```astro
<Form value={form} locale={page.entry.locale} page={Astro.url.pathname} preview={preview !== null} form={ContactForm} />
```

Keep the `data-aronia-*` attributes, the hidden fields and the honeypot. The shared script reads them.

#### Keep Astro's origin check on

Astro's own origin check, `security.checkOrigin`, stays on. Do not turn it off.

Behind a proxy that ends TLS, list the site's public host in Astro's `security.allowedDomains`, and have the proxy send `X-Forwarded-Proto: https` (and `X-Forwarded-Host` when it changes the host). Without the public host allowed, Astro refuses a plain form post that has no `Sec-Fetch-Site` before the middleware runs. Astro also trusts `X-Forwarded-For` for `clientAddress` only for hosts in `allowedDomains`.

```js
// astro.config.mjs
import { defineConfig } from "astro/config";

export default defineConfig({
  output: "server",
  security: {
    allowedDomains: [{ hostname: "www.example.com", protocol: "https" }],
  },
});
```

The starter fills `allowedDomains` from `ARONIA_ALLOWED_HOSTS`.

#### An endpoint at the posted page

Astro has no public way to tell a page route from an endpoint before rendering. When the posted page's address is an endpoint, a plain post with problems runs it as a `GET` of that address, never as a `POST` to `/__aronia/form`. Put forms on page routes, or make sure the `GET` of the endpoint has no side effects.

Put a form on a page rendered on demand. A prerendered page cannot be drawn again, so without JavaScript a post with problems answers `422` with an empty body, and a sent form shows no message.

### Several forms or several copies of one form

Different forms have different ids, so each form on a page starts at instance `0`. Two copies of the same form need different instances.

- On Razor, `FormView` numbers the copies itself, in the order they render. You do not pass an instance.
- On TanStack Start, give each `<Form>` its own `instance` prop and read each copy's state with the same instance:

  ```tsx
  const [state0, state1] = await Promise.all([
    readFormState({ data: { formId: form.id, instance: "0" } }),
    readFormState({ data: { formId: form.id, instance: "1" } }),
  ]);

  <Form value={form} locale={locale} page={path} instance={0} state={state0} />
  <Form value={form} locale={locale} page={path} instance={1} state={state1} />
  ```

  A state that names another instance is ignored by this copy.

- On Astro, two copies of one form need an explicit `instance`, because the default is `0`:

  ```astro
  <Form value={form} locale={locale} page={path} instance={0} />
  <Form value={form} locale={locale} page={path} instance={1} />
  ```

  `<Form>` reads the state of its own instance. A state you pass with another copy's instance is ignored.

In development, two copies with the same form id and instance warn once in the console. In production, copies without different instances would share ids and answers, so give every copy its own `instance`.

Input ids include the form's id, its instance and the input's place, so two forms or the same form twice have unique ids. A `422` page puts the answers and errors on the posted copy only.

### The page after sending

After a visitor sends a form, they see the message the editor wrote in the form's place, or the page the editor chose.

- With JavaScript, the script sends the form in place as JSON. A successful answer shows the message in the form's place, or takes the browser to the success page.
- Without JavaScript, the browser posts a plain form. The answer is `303` to the success page, or `303` to the form's page with the query parameter `aronia_form` and a minute-long `aronia_form_sent` cookie. The page shows the sent message only when it has both the cookie of that form and copy and the parameter. A request with that cookie or parameter is never served from the page cache and is `no-store`.
- On TanStack Start, the loader reads the sent state with `formStateOf(formId, instance)`. On Astro, `<Form>` reads it from the request.

An ordinary page with a form stays cacheable. Only the post's answer and the page that depends on it stay out of the cache.

On Astro, after a plain post with problems, the browser's address stays at `/__aronia/form` without JavaScript. With JavaScript, the component's script puts the posted page's address back. The script is bundled by Astro and needs no inline script.

### Error messages

The server checks every answer against the form as it is published now. The visitor gets the errors beside the inputs, with their answers kept. Nothing is stored until every answer is accepted. Too many posts in a minute, or a CMS that did not answer, shows the try again notice and keeps the answers.

- With JavaScript, a `422` answer lists the problems in a summary before the inputs, writes each error beside its input, and keeps the answers. The summary takes focus. A malformed post, a form that is no longer there, or a body over 256 KiB shows that the form could not be sent for `400`, `404` or `413`.
- Without JavaScript, the server draws the posted page again with status `422`, the errors, the answers and the summary. On TanStack Start and Astro, that render is `no-store` and stays out of the page cache.
- Without JavaScript, a malformed post, a bad media type, a form that is no longer there, or a body over 256 KiB gets a bare `400`, `415`, `404` or `413`, with no page. A `429` or `503` draws the posted page again with the try-again notice and the answers kept, or gets that bare status when the page cannot be drawn. On Razor, a `429` is read under the `query` rate limit, so a page limit that refuses it also gives a bare `429`.

English and Norwegian messages are built in. To add another language or change a text, see [Add messages in another language](#add-messages-in-another-language).

## 6. Give someone access to the submissions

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

## Check that it works

1. Open the page and send the form without filling in a required input. The input shows an error, and the answers you gave are still there.
2. Fill it in and send it. The page shows the message you wrote, or opens the page you chose.
3. Open **Forms** in the admin and choose the form. Your submission is at the top of the inbox.

If the page shows no form, check that the form is published in the page's language.

## Add messages in another language

A visitor sees English messages when the site's language has none, and the host logs a warning about it when it starts.

On a Razor site, add a language in `Program.cs`:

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

On TanStack Start and Astro, pass `messages` to `<Form>` and to the handler or middleware's `forms` option:

```tsx
const messages = {
  sv: {
    required: "Fältet måste fyllas i.",
    email: "Ange en giltig e-postadress.",
    sent: "Tack. Dina svar har skickats.",
  },
};

<Form value={form} locale={locale} page={path} state={state} messages={messages} />
```

On TanStack Start, pass the same object as `aroniaHandler({ forms: { visitorAddress, messages } })`. On Astro, pass it as `aroniaMiddleware(cms, { forms: { messages } })`. A message you leave out keeps the built-in text for that language, or English when the language has none.

`TooShort`, `TooLong`, and the other messages about a limit use `{0}` for the limit. `NumberRange` and `DateRange` use `{0}` and `{1}`.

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

## Next steps

- [Add your own form input](aronia:$add-a-form-input)
- [Pass form submissions on to another system](aronia:$pass-on-form-submissions)
