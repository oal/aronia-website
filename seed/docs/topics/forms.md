Editors build forms in the admin, and visitors send them on the site. The optional package `Aronia.Forms` stores what they send and shows it in an inbox. This page explains how the parts work together, how long submissions are kept, and what happens to spam.

To set it up, see [Add a contact form](aronia:$add-a-form). Razor, TanStack Start, and Astro sites can draw and send the forms editors build.

## When to use a form from an editor

A form that an editor builds suits questions whose answers a person reads: contact, feedback, sign-up for an event. An editor can add a question without a developer or a deploy.

Write an [ordinary endpoint](aronia:$razor-sites#forms) for a form that your code acts on, such as an order or a login. There the fields are typed in C#, and a change to them is a change to the code.

## A form is an entry

A form is an entry of the type `form`, with drafts, versions, changesets, and languages like any other. It belongs to one site. A page refers to it, so one form can be on several pages.

A form created from a page gets every language of the page. A form created on its own offers the editor a choice of languages only when the site has several languages and a `[RequiresTargetLanguage]` field can refer to a form. With `[RequiresTargetLanguage]` on the page's form field, a page cannot be published in a language its form does not have. A form that has the language but is not live does not stop the page, and the page then shows no form.

The inputs are a [matched list](aronia:$content-model#matched-lists). Every language has the same inputs in the same order, with its own labels, help texts, and options. Adding a question in one language adds it in the others, where its texts are to be translated.

| Input | Answer |
|---|---|
| Short text, long text | Text, with an optional smallest and largest length |
| Email, phone | Checked for the right form |
| Number, date | With an optional smallest and largest value |
| One choice, several choices | Among the editor's options |
| Checkbox | A statement the visitor agrees to |
| Rich text | None. It is text between the inputs. |

A site can [add inputs of its own](aronia:$add-a-form-input).

A form that is not live shows nothing on the published page. To close a form at a given time, set when the form is unpublished, as for [any other entry](aronia:$content-model#publish-until).

## What happens when a visitor sends

```mermaid
sequenceDiagram
    accTitle: How a submission is handled
    accDescr: The browser posts the form to the site. The site passes it to the CMS, which checks and stores it, writes the event, and answers. Then it sends the email.
    participant B as Browser
    participant S as Site
    participant C as CMS
    B->>S: Post the form
    S->>C: Pass it on
    C->>C: Check, store, write event
    C-->>S: Sent, or problems
    S-->>B: Message or errors
    C->>C: Send the email
```

The form posts to the site's own address, `/__aronia/form`. On a host with both the site and the CMS, the rest happens in the same process.

The server checks every answer against the form as it is published at that moment. The visitor gets the errors beside the inputs, with the answers kept. Nothing is stored until every answer is accepted.

A page with a form can still be cached. That is why the form has no antiforgery token. Instead, the site refuses a post that comes from another origin.

In a [preview](aronia:$preview), the answers are checked, but nothing is stored or sent. The form says so.

## Spam

Each form has a hidden field that people do not see. A post that fills it in is suspected spam. You can add a check of your own, such as a captcha service, by registering an `IFormSpamCheck`:

```csharp
builder.Services.AddScoped<IFormSpamCheck, MySpamCheck>();
```

Suspected spam is stored, but causes no email and no event. The visitor gets the same answer as for any other submission. In the admin it is under **Spam**. When someone chooses **Not spam**, the submission moves to the inbox and is kept for the usual time. Its email and event are sent then, unless they were sent before someone marked it as spam.

One visitor's address can post 10 times per minute by default, outside development. The address is not stored.

## The inbox

**Forms** in the admin lists every form with its number of unhandled submissions. Open a form to read them, mark them as handled, delete them, or export them as CSV.

The inbox is for reading and sorting submissions. It has no replies or assignments. For that, [pass them on](aronia:$pass-on-form-submissions) to a system made for it.

Agents cannot read submissions. An agent can list the forms and their numbers, and help build a form.

## Who can read submissions

Reading takes the permission [`forms.readSubmissions`](aronia:$permissions#explicit-permissions). No built-in role has it, not even `admin`, because submissions often contain personal data. You name it in a role in the host's configuration.

Someone without the permission still sees the forms and how many submissions they have.

A grant can be limited to a site or to a language. Someone who may read one language only cannot export the form's submissions, and does not see its recipients or how many submissions it has.

## How long submissions are kept

Submissions are deleted after 30 days. The host can change that with `Aronia:Forms:DefaultRetentionDays`, and an editor can set the number of days for each form, up to `Aronia:Forms:MaxRetentionDays` (365 by default).

Suspected spam is deleted 7 days after it was received or marked as spam, or earlier if the submission's usual time is up before that.

The usual time is set when a submission is received. Changing the form's number of days later applies to new submissions only.

If someone deletes a form, its submissions stay in the inbox until their time is up. Emails that are waiting are still sent.

## Email

A form can have up to 50 recipients. Each gets an email of their own, in the language of the submission. Replying goes to the visitor, when the form has an email input and it was filled in.

The addresses are not part of the form's content. They are set under **Recipients** in the inbox and take effect at once, without publishing.

An email that fails is tried 8 times over about an hour. After that, the inbox shows that the email failed. If the host has no email sender, the inbox shows it at once. The submission itself is not affected.

A mail server that accepts a message and then stops answering can cause a recipient to get the same email more than once.

## Where answers are stored

Answers are in the forms package's own tables, and in the emails sent to recipients. They are not in the event log, webhook deliveries, job runs, the search index, or the host's logs. [Environment sync](aronia:$sync) does not copy them.

A backup of the database contains them, so [restored copies](aronia:$backups) do too.
