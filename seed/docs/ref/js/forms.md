## `@aronia-cms/forms`

Draws and sends the forms editors build. [Add a contact form](aronia:$add-a-form) sets up the content model and the CMS, [Change how a form looks](aronia:$customize-forms) covers its appearance, and [Forms](aronia:$forms) explains what is stored. The package overview is in [JavaScript packages](aronia:$js-client). The Astro adapter mounts the endpoint with `forms` in [`aroniaMiddleware` options](aronia:$js-astro#forms-middleware-options), and TanStack Start mounts it with `forms` in [`aroniaHandler` options](aronia:$js-tanstack-start#forms-handler-options).

```sh
npm install @aronia-cms/forms
```

| Entry | For |
|---|---|
| `@aronia-cms/forms` | The framework-free contract of `POST /__aronia/form`, the endpoint handler, the sent cookie and the visitor messages. |
| `@aronia-cms/forms/react` | `<Form>` for React, which `@aronia-cms/tanstack-start` re-exports. |
| `@aronia-cms/forms/server` | The server request scope for server-rendered front ends such as Astro. |
| `@aronia-cms/forms/astro` | `<Form>` for Astro. |

### Root entry

- `parseSubmission(body, contentType, options)` and `readSubmission(request, options)` read a JSON body or, with `forms: true`, an `application/x-www-form-urlencoded` body, within the contract's limits (256 KiB, field lengths, answer keys), and return a `FormSubmissionBody` (`id`, `form`, `site`, `locale`, `page`, `instance`, `answers`, `hidden`, `previewToken`). The options `forms`, `requireSite` and `requireId` are all `false` by default. A refusal throws a `FormBodyError` with `status` `400`, `413` or `415`, a `detail`, and a message that never repeats a posted value.
- `isSameOriginPost(url, headers)` checks the same-origin rule: a sent `Sec-Fetch-Site` must be `same-origin`; else a sent `Origin` must name the request's host or the first `X-Forwarded-Host`; with neither, it is a non-browser client and is allowed. `withParameter(path, name, value)` sets one query parameter on a local path.
- The sent cookie and query parameter are `SENT_COOKIE` (`aronia_form_sent`, `SENT_COOKIE_MAX_AGE` is `60` seconds) and `SENT_QUERY` (`aronia_form`). `sentCookieValue`, `sentCookieHeader`, `cookiesOf`, `hasSentCookie`, `sentCookieMatches`, `hasSentQuery`, `bypassesFormCache`, `showsSentMessage`, `normalizeInstance` and `newSentQueryValue` read and write them.
- `messagesFor(locale, extra?)` and `formatMessage(template, ...args)` give the visitor's messages. `ENGLISH_MESSAGES` and `NORWEGIAN_MESSAGES` are built in; `extra` is a `FormMessagesInput`, an object by locale with partial `FormMessages`. A locale falls back one subtag at a time, then to English; `no` and `nn` use the Norwegian messages.
- `mediaTypeOf`, `isJsonContentType`, `hasUnusableCharacters`, `isUsableText`, `pageText` and `newSubmissionId` are the body helpers: the media type of a content type, whether text holds NUL or an unpaired surrogate, the page address trimmed for spam checks, and a new submission UUID.
- `isLocalPath(value)` says whether a text is a same-origin path: one leading `/`, no `//`, backslash, control character or dot segment (also `%2e`). `safeRedirectPath(value)` returns the path when it is local and at most 2048 characters, else `/`.
- `jsonAnswer(status, value, extra?)` and `emptyAnswer(status, extra?)` write a JSON or empty answer with `no-store` and the site's protective headers. `asciiLocation(location)` encodes a `Location` header as ASCII.
- `createFormEndpoint(options)` is the handler for `POST /__aronia/form`, documented below.
- `enhanceForms()` attaches the submit listener that sends every `form[data-aronia-form]` in place as JSON. `sendForm(form)` sends one form, and `collectAnswers(form)` reads its `answers[<key>]` fields.

#### Constants and types

- Constants: `MAX_BODY_BYTES` (`256 * 1024`), `MAX_SITE_LENGTH` (`100`), `MAX_LOCALE_LENGTH` (`100`), `MAX_HIDDEN_LENGTH` (`10000`), `MAX_PREVIEW_TOKEN_LENGTH` (`1000`), `MAX_INSTANCE_LENGTH` (`100`), `MAX_KEY_LENGTH` (`200`), `MAX_PAGE_LENGTH` (`2048`), `FORM_ENDPOINT` (`/__aronia/form`), `HONEYPOT_ATTRIBUTES`, `CMS_SUBMIT_PATH` (`/api/authoring/v1/forms/submit`), `VISITOR_ADDRESS_HEADER` (`Aronia-Visitor-Address`), `VISITOR_GROUPS_HEADER` (`Aronia-Visitor-Groups`) and `MAX_CMS_TIMEOUT_MS` (`10000`).
- Form data helpers: `createFormContext(form, options)`, `isLiveForm`, `INPUT_TYPES` (`shortText`, `longText`, `email`, `phone`, `number`, `date`, `choice`, `multipleChoice`, `checkbox` and `richText`, each mapped to its `form…Input` type key), `isChoice`, `isMultipleChoice`, `isCheckbox`, `isRichText`, `isAnswerInput`, `optionsOf`, `summaryIdOf`, `summaryItemText`, `inputIdOf`, `answerValues`, `answerChecked` and `autocompleteFor`.
- Types: `FormEntry`, `FormFields`, `FormInput`, `FormInputFields`, `FormOption`, `FormContext`, `FormField`, `FormOptions`, `FormState`, `FormPost`, `FormAnswers`, `FormProblem`, `FormAttributes`, `FieldAttributes`, `HoneypotAttributes`, `FormMessages`, `FormMessagesInput`, `FormSubmissionBody`, `ParseSubmissionOptions`, `FormEndpointOptions`, `FormOutcome` and `HeaderLookup`.

#### `createFormEndpoint` options

| Option | Default | What it does |
|---|---|---|
| `cmsUrl` | (required) | The CMS's origin, or its whole submit URL, or a function that returns it. |
| `token` | (required) | The service token with the scope `forms:submit`, or a function that returns it. |
| `visitorAddress` | (required) | `(request) => address \| null \| undefined`. Used for the rate limit and a spam check only. `createFormEndpoint` throws a `TypeError` without it. |
| `site` | `main` | The site to submit as, or a function of `(request, previewToken)`. |
| `fetch` | The global `fetch` | A `fetch` implementation. |
| `visitorGroups` | none | `(request) => groups \| null \| undefined`: the visitor's visibility groups from the site's own sign-in, sent in `Aronia-Visitor-Groups`. |
| `previewToken` | none | `(request) => token \| { token, site } \| null \| undefined`: the preview the site resolved for this post. |
| `renderPage` | none | `(request, post) => Response \| Promise<Response>` draws the posted page again for a plain post that needs it (`422`, `429` or `503`). |
| `messages` | English and Norwegian built in | Extra visitor messages by locale, or a function of the locale. |
| `timeoutMs` | `10000` | The most the site waits for the CMS, in milliseconds. The default is also the maximum. |
| `path` | `/__aronia/form` | The address the endpoint answers at. |
| `tagHeader` | `Cache-Tag` | The response header a drawn-again page's cache tags are in, removed from the answer. |
| `beforeRead` | none | `(request) => boolean \| Promise<boolean>` refuses a post before its body is read when it returns true, with `429`. |

### `@aronia-cms/forms/react`

```tsx
import { Form } from "@aronia-cms/forms/react";

<Form value={form} locale={locale} page={page} preview={preview} state={state} />
```

`value` is the form entry read whole. A stub, a draft, or `null` draws nothing, so a form that is not live draws nothing.

| Prop | Default | What it does |
|---|---|---|
| `value` | none | The form entry, or a reference stub or `null`. Only a form read whole and live is drawn. |
| `locale` | The form entry's locale | The language of the form and the visitor's messages. |
| `page` | `/` | The form's page, the path a plain post goes back to. |
| `instance` | `0` | Which copy of the form on the page: `0`, `1`, … up to `999`. |
| `preview` | `false` | Whether the form is drawn in a preview. It says so and stores nothing. |
| `state` | none | Kept answers, problems, notice or sent message: `{ instance?, answers?, problems?, notice?, sent?, sentMessage? }`. A state naming another instance is ignored. A later `null` for the same form, copy, page and language keeps the state before it. |
| `messages` | English and Norwegian built in | Extra messages by locale, or a function of the locale. |
| `endpoint` | `/__aronia/form` | The address a form posts to. |
| `className` | none | An extra class on the wrapper around the form. |
| `components` | none | Replaces the markup of one input type: `{ formEmailInput: MyEmailInput }`. The component gets `{ field, context }` (`FormInputComponentProps`). |
| `children` | none | Replaces the whole form: a node or a function of `ReactFormContext`, which includes `honeypot` as a React node. |
| `renderRichText` | The rich text's HTML, from `@aronia-cms/richtext` | Draws a rich text input's text. |

It also exports `FORM_ENDPOINT`, `createFormContext`, `enhanceForms` and the types `FormEntry`, `FormField`, `FormInput`, `FormMessages`, `FormMessagesInput`, `FormState`, `FormDataContext`, `ReactFormContext`, `FormContext`, `FormInputComponentProps`, `FormInputComponents` and `FormProps`.

A custom input gets `field` (a `FormField`) and `context` (a `FormContext`). `FormField` has `input`, `key`, `index`, `id`, `name`, `label`, `helpText`, `helpId`, `required`, `requiredText`, `error`, `errorId`, `describedBy`, `values`, `text`, `checked`, `invalid`, `autocomplete`, and `options`. `FormContext` has `form`, `formId`, `instance`, `locale`, `page`, `preview`, `sent`, `sentMessage`, `notice`, `messages`, `previewText`, `errorSummaryText`, `tryAgainText`, `cannotSendText`, `requiredText`, `submitText`, `endpoint`, `inputs`, `fields`, `problems`, `answers`, `hiddenFields`, `formAttributes`, `honeypot`, `summaryId`, `labelOf`, `idOf`, `errorIdOf`, `helpIdOf`, `nameOf`, `answerOf`, `problemOf`, `fieldAttributes`, and `fieldOf`. `ReactFormContext` is the same with `honeypot` as a React node. `FormOptions` holds `locale`, `page`, `instance`, `preview`, `state`, `messages` and `endpoint` for `createFormContext`.

The markup is unstyled and accessible, with labels, required indicators, `aria-describedby`, `aria-invalid`, an error summary before the inputs that takes focus, errors beside each input, and a honeypot out of the way of screen readers and keyboards. Its classes include `aronia-form`, `aronia-form-form`, `aronia-form-field`, `aronia-form-required`, `aronia-form-help`, `aronia-form-error`, `aronia-form-errors`, `aronia-form-notice`, `aronia-form-sent`, `aronia-form-preview`, `aronia-form-choices`, `aronia-form-choice`, `aronia-form-text` and `aronia-form-protection`. Without JavaScript the form posts normally. With it, the shared script sends it in place and shows the message, the errors, or the try-again notice without loading the page again.

### `@aronia-cms/forms/server`

For server-rendered front ends such as Astro:

- `withFormRequestScope(post, run, request?)` runs `run` in a fresh scope holding the post being drawn (or `null`) and the request the visitor sent (or `null`). `currentFormPost()` and `currentFormRequest()` read it.
- `formStateOf(request, formId, instance = 0)` returns the state of one form copy on the page being rendered: the problems, kept answers or notice of a plain post, or the sent state when the request has both the sent cookie and the `aronia_form` query parameter. It returns `null` on an ordinary page.
- `bypassesPageCacheForForm(request)` says whether the request must stay out of the page cache and be `no-store`: it carries the sent cookie or the form's query parameter.
- `warnOnDuplicateForm(formId, instance = 0)` notes one drawn copy in the request scope and, in development, warns once when two copies share a form id and instance. It returns whether it warned.
- `isDevelopment()` says whether this is a development server, from `NODE_ENV`, then Vite's `import.meta.env.DEV`.
- Types: `FormRequest`, `FormRequestScope`, `FormPost`, `FormState`.

### `@aronia-cms/forms/astro`

```astro
---
import Form from "@aronia-cms/forms/astro";
---
<Form value={form} locale="en" page="/contact" preview={false} />
```

| Prop | Default | What it does |
|---|---|---|
| `value` | none | The form entry read whole. A stub, a draft, or `null` draws nothing. |
| `locale` | The form entry's locale | The language of the form and the visitor's messages. |
| `page` | `/` | The form's page, the path a plain post goes back to. |
| `instance` | `0` | Which copy of the form on the page: `0`, `1`, … up to `999`. Give each copy of one form its own. Two copies with the same form id and instance warn once in development. |
| `preview` | `false` | Whether the form is drawn in a preview. |
| `state` | Read from the request | Kept answers, problems, notice or sent message. Left out, the component reads it from the request's form scope or from the sent cookie and the `aronia_form` query parameter. A prerendered page has none. |
| `messages` | English and Norwegian built in | Extra messages by locale, or a function of the locale. |
| `endpoint` | `/__aronia/form` | The address a form posts to. |
| `class` | none | An extra class on the wrapper around the form. |
| `components` | none | Replaces the markup of one input type: `{ formEmailInput: MyEmailInput }`. The component gets `field` and `context`. |
| `form` | none | Replaces the whole form with an Astro component that gets `context`. |

The component's external module calls `enhanceForms()` and puts the posted page's address back after a plain post's `422`, `429` or `503` page. Astro bundles the script, so no inline script is needed. Put a form on a page rendered on demand: a prerendered page cannot be drawn again, so without JavaScript a post with problems answers `422` with an empty body and a sent form shows no message.

