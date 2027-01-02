## `@aronia-cms/admin-extensions`

An admin extension is a script that adds field editors and, at most, one section to the admin. This page covers the npm package, the section API, and the registration on the host. Follow [Give a field its own editor](aronia:$field-editor) to add an editor, and [Give the admin a section of its own](aronia:$admin-section) to add a section.

:::callout{tone=warning title="The API is experimental"}
It may change in any release. Build against the oldest version of Aronia you support, since a name added in a later version doesn't exist in an older admin.
:::

| Entry | For |
|---|---|
| `@aronia-cms/admin-extensions` | `defineExtension`, the editor's and section's types, hooks, and components. They work only inside the admin. |
| `@aronia-cms/admin-extensions/vite` | The build configuration. Needs `vite` 8 or later. |

### `defineExtension`

The entry module's default export is `defineExtension({ editors, section })`.

`editors` maps an editor's name to:

- `component`: a React component that takes `EditorProps<V>`, where `V` is the value's type.
- `labelling`: `"input"` for one control, which the field's label points at through `id`, or `"group"` for several. Without it, the built-in editor's is used.

`section` is `{ component }`: one React component that takes `SectionProps` and draws every page of the section. An extension has at most one section.

## Field editors

An extension adds a field editor under a name that a model field names with `[Editor("{extension}/{editor}")]`.

### `EditorProps<V>`

| Prop | Type | What it is |
|---|---|---|
| `value` | `V \| null` | The field's value, `null` when it is empty |
| `onChange` | `(value: V \| null) => void` | Gives back the whole value. `null` clears the field. A field that can't be empty goes back to having no value, so one with a default shows its default again. |
| `readOnly` | `boolean` | The person can't change the field now. Changes are ignored. |
| `id`, `label`, `describedBy` | `string` | The control's id, its label, and the ids of the texts that describe it (`describedBy` may be `undefined`) |
| `placeholder` | `string \| null` | The hint for an empty field |
| `invalid` | `boolean` | The core has a problem with the field or something in it |
| `problems` | `EditorProblem[]` | The problems, each with `path` (relative to the field, `""` for the field itself), `code`, and `message` |
| `field` | `EditorField` | The field's `key`, `kind`, and whether it is `required` |

An editor for a plain object draws the whole object. Show problems inside it with `FieldProblems`. `[ReadOnly]` and `[Hidden]` on the object's own fields aren't passed on.

`TextInputField`, `SelectField`, and `TimeField` take `id`, `hideLabel`, `describedBy`, `isReadOnly`, and `isInvalid`. With `labelling: "input"`, pass the editor's `id` and `hideLabel`.

## Sections

A section is a place in the admin's panel with one or more pages of the extension's own, served at `/admin/{extension}`. Its script can do everything the signed-in person may do, including approving and publishing. None can be installed or uploaded in the admin.

### Declaring a section

Name the section in `.Section(...)` on the extension's registration:

```csharp
cms.AddAdminExtension("opening-hours", extension => extension
    .Files(typeof(OpeningHoursExtensions).Assembly, "opening-hours")
    .Section(section => section
        .Title("en", "Opening hours")
        .Title("nb", "Åpningstider")
        .Icon("clock")
        .ShownFor("entries.find")));
```

| Call | What it sets | Rule |
|---|---|---|
| `Title(language, text)` | The section's name in one UI language | `language` is `en`, `nb`, `da`, `sv`, `de`, or `fr`. `Title("en", "...")` is required. A language without its own text shows English. Each language at most once, with non-empty text. |
| `Icon(name)` | The icon beside the name in the panel, when its foot has fewer than four sections, and in Find | Required. One of [the section icons](#section-icons). |
| `ShownFor(operations...)` | Who sees the section | Required. One or more operation names from the operation catalog. The section shows when the person may run any of them (`access.mine`). |

The extension's name is the first part of the address, and the name the host checks:

- It starts with a lowercase letter and holds at most 64 characters: lowercase letters, digits, or hyphens.
- A section can't take one of the admin's own top-level addresses: `assets`, `changesets`, `content`, `entries`, `people`, `preview`, `schema`, `settings`, `static`, `statistics`, or `system`.
- No two extensions can have the same name. `AddForms()` registers `forms`.
- In the panel, extension sections are in the foot before Statistics, in the order their extensions are registered. They are also in Find (`Ctrl+K`, or `⌘K` on a Mac) and in the bar's trail.
- A person sees a section only with one of its operations. For others, it is hidden and its address is the admin's page not found.

The host refuses to start when a section has no English title, an empty or repeated title, a title in a language that isn't a UI language, no icon or an unknown one, no operation or an unknown one, is declared more than once, or has the name of one of the admin's own addresses. The error names the extension and what to correct.

### Section icons

`Icon(name)` on the section, and `Icon` in a component, take one of these names:

`home`, `inbox`, `folder`, `pencil`, `trash`, `restore`, `menu`, `filter`, `close`, `chevronDown`, `chevronUp`, `chevronRight`, `arrowLeft`, `arrowRight`, `check`, `plus`, `copy`, `more`, `history`, `arrowUp`, `arrowDown`, `upload`, `alert`, `clock`, `info`, `search`, `external`, `reload`, `link`, `globe`.

### Addresses inside the section

The admin serves every section at one route, `/$section/$`, under `/admin`. The extension's name is the first segment, and the rest is its own path. The component gets two props:

| Prop | Type | What it is |
|---|---|---|
| `path` | `readonly string[]` | The decoded path segments after the section's name: `[]` at `/admin/opening-hours`, `["week"]` at `/admin/opening-hours/week`, `["my page"]` at `/admin/opening-hours/my%20page`. Empty segments are dropped. |
| `search` | `Readonly<Record<string, string>>` | The address's search values as text: `?page=2` gives `"2"`, `?open=true` gives `"true"`, `?tag=a&tag=b` gives `'["a","b"]'`, and `?empty=` gives `""`. |

A change to `path` or `search` keeps the section mounted, so its component keeps its state.

- `SectionLink` links to a `path` and `search` inside the same section. `path` defaults to `[]` and `search` to `{}`. It takes `className`, `aria-label`, `aria-current`, and `data-testid`. A path segment that is `.` or `..`, or that contains `/` or `\`, throws `A section path can't leave the extension's own section.`.
- `SectionLink` is a plain link without `variant`. With `variant` (`primary`, `secondary`, `danger`, or `quiet`) it has the button look, with `size` `md` or `sm`, `icon` before the words as one of the section icons, and `tip` as a tooltip. A link with only an icon needs `tip` or `aria-label`.
- `useSectionNavigate()` returns `(path, search) => void` for the same target from code, such as after a save. The section host holds the target, so the component that called it may unmount.
- `EntryLink` opens an entry's page in the admin, at `/admin/entries/{id}`. It takes the entry's `id`, an optional `locale` and `changeset`, and the same `variant`, `size`, `icon`, `tip`, `className`, `aria-label`, and `data-testid` as `SectionLink`.
- `SectionTabs` takes the tabs' `label` and `tabs` and nothing else. Each tab has a `label`, a `path` (`[]` is the section's first page), and optional `search`, `count`, `exact`, and `testId`.
- The admin draws each tab with `SectionLink` and marks only the tab whose `path` is the address, or the longest one the address is below. A tab with `exact: true` is current only when its `path` is the address itself. `search` never counts, so a filter keeps its tab. Tabs must differ in path: tabs that differ only in search can't be told apart, so the first one is current.
- Counts are written in the admin's language. `0` shows; `null` and `undefined` do not. A tab's `testId` gives its count the same id with `-count` after it. Tabs that don't fit scroll sideways, and the current one is brought into view.

### Section components

- `DocumentPage` takes the page's `title`, which is its heading and its last step in the bar, `trail` for the steps before it, `description` for a line under the heading, `badge` for its state beside the name, `tools` for the quieter buttons beside the heading, and `mainAction` for the one main action in the bar. Start every page with `DocumentPage` or an `h1`.
- The section's own title is the first step of the `DocumentPage` trail, linked to the section's first page; on the first page it is not repeated. A trail step has a `label` and an optional `path` and `search`: without a `path` it is only words.
- `DocumentPart` is a part of the document in a card, with `title`, `description`, `badge`, `tools`, and children. Set `bare` when what it holds has a card of its own, such as a table. Give it an `id` only when something points at its heading.
- `EmptyDocument` says why there is nothing, with an `icon`, a `title`, and optional children. It draws a card, or uses the card of the `DocumentPart` it is in. Its children are drawn in a `div`, so they can be blocks.

## Components

| Component | What it is |
|---|---|
| `Button` | The admin's button, with `icon`, `tip`, `testId`, `variant` (`primary`, `secondary`, `danger`, `quiet`), `size` (`md`, `sm`), `isDisabled`, `isPending`, and `onPress`. `tip` also names a button that has only an icon. An icon-only button needs `tip` or `aria-label`. |
| `TextInputField` | The admin's one-line text input, with `label`, `value`, `onChange`, `id`, `hideLabel`, `describedBy`, `placeholder`, `description`, `errorMessage`, `isInvalid`, `isDisabled`, `isReadOnly`, `maxLength`, and `autoFocus`. |
| `TextAreaField` | The admin's text area, with `label`, `value`, `onChange`, `description`, `errorMessage`, `isInvalid`, `isRequired`, `isDisabled`, `maxLength`, `rows`, and `autoFocus`. |
| `SelectField<T>` | The admin's select, with `label`, `value`, `onChange`, `options` (`id`, `label`), `id`, `hideLabel`, `describedBy`, `isInvalid`, `isDisabled`, and `isReadOnly`. |
| `CheckboxField` | The admin's checkbox, with `isSelected`, `onChange`, `children`, `isDisabled`, and `describedBy`. |
| `TimeField` | The admin's time of day, with `label`, `value` as the core stores it (`09:00:00`) or `null`, `onChange`, `id`, `hideLabel`, `describedBy`, `isDisabled`, `isReadOnly`, and `isInvalid`. |
| `FieldProblems` | The core's problems under a field, with `problems` and an optional `id` for `describedBy`. Nothing when there are none. |
| `Notice` | The admin's notice, with `tone` (`success`, `warning`, `danger`, `info`), `title`, children, `role` (`alert` or `status`), and `testId`. |
| `Badge` | A small label with a `tone` of `neutral`, `accent`, `changeset`, `success`, `warning`, or `danger`, and a `testId`. |
| `Loading` | A quiet status line with a `label`, announced politely. |
| `ProblemNotice` | An `error` drawn as the admin draws a problem, with optional children for what to do. |
| `Icon` | One of the admin's stroke icons, by the same name as [the section icons](#section-icons). |
| `SiteName` | A site's `site` id with its mark and name in the UI language. Nothing for `null` or before the sites are read. |
| `Toast` | The admin's toast, in its place and announced. It takes a `ToastMessage` (`id`, `text`, optional `action` and `link`) or `null`, and `onClose`. |
| `NotFound` | The admin's page not found. |
| `Dialog` | The admin's dialog, drawn while mounted. See below. |
| `Drawer` | The admin's drawer, drawn while mounted. See below. |

Draw `Toast` once in the section. The page's live region stays mounted and is empty while a `Drawer` is open; the toast is then also drawn in the drawer, so its button can be reached and a toast said as the drawer closes is announced. A toast with an action takes the focus instead of the opener when nothing else has the focus.

### Dialogs and drawers

`Dialog` and `Drawer` wrap the admin's own React Aria dialogs. Never import `react-aria-components` in an extension. Both are drawn while they are mounted, and call `onClose` when Escape or a press outside dismisses them, unless `isDismissable` is false.

```tsx
import { useState } from "react";
import { Button, Dialog } from "@aronia-cms/admin-extensions";

export function DeleteSubmission() {
  const [open, setOpen] = useState(false);
  const close = () => setOpen(false);
  const remove = () => setOpen(false);
  return (
    <>
      <Button onPress={() => setOpen(true)}>Delete</Button>
      {open ? (
        <Dialog
          title="Delete the submission?"
          role="alertdialog"
          onClose={close}
          actions={
            <>
              <Button onPress={close}>Cancel</Button>
              <Button variant="danger" onPress={remove}>
                Delete
              </Button>
            </>
          }
        >
          <p>It goes away for good.</p>
        </Dialog>
      ) : null}
    </>
  );
}
```

```tsx
import { useState } from "react";
import { Button, Drawer } from "@aronia-cms/admin-extensions";

interface Submission {
  name: string;
  receivedAt: string;
  text: string;
}

export function SubmissionDrawer() {
  const [opened, setOpened] = useState<Submission | null>(null);
  const close = () => setOpened(null);
  const handle = () => setOpened(null);
  return (
    <>
      <Button onPress={() => setOpened({ name: "Ada Lovelace", receivedAt: "9 Dec 2026, 14:30", text: "We open at nine." })}>
        Open the submission
      </Button>
      {opened ? (
        <Drawer
          title={opened.name}
          description={opened.receivedAt}
          onClose={close}
          actions={
            <Button variant="primary" onPress={handle}>
              Mark as handled
            </Button>
          }
        >
          <p>{opened.text}</p>
        </Drawer>
      ) : null}
    </>
  );
}
```

| Prop | `Dialog` | `Drawer` |
|---|---|---|
| `title` | The heading, always | The heading, beside the drawer's own close button |
| `description` | | A line under the title |
| `actions` | The buttons at the foot | The buttons at the foot |
| `labelledBy` | | The id of a heading in the children, in place of `title` |
| `onClose` | Called by Escape or a press outside | Called by Escape, a press outside or the close button |
| `isDismissable` | `false` while something runs that must not be left | The same, and the close button is off |
| `role` | `alertdialog` for a question that must be answered | |
| `testId` | The dialog's test id | The drawer's. The close button has it with `-close` after it |

Put the way out first in `actions` and the main button last. The title and the buttons stay in reach while a long body scrolls.

Use `labelledBy` only for content that has its heading, close button and padding already, such as a panel that stands on the page where there is room and in a drawer where there isn't. The drawer then adds nothing of its own, and `title`, `description`, and `actions` are type errors.

Focus moves into the dialog or drawer when it opens and goes back to what opened it when it closes. When something else closes or the focus is lost, it goes back to the control that had it, or to the dialog or drawer itself when that control is disabled or gone, never to `body`, so Escape and the keyboard keep working.

A select's list, a toast, or another dialog over it keeps its own focus. When dialogs are stacked, Escape closes the topmost one first. When a dialog's opener is removed, the extension gives the focus a place itself, such as a heading on its page.

## Hooks and helpers

| Name | What it does |
|---|---|
| `useAuthoring()` | The whole Authoring API client (`@aronia-cms/client/authoring`) at the Authoring API's version, not this package's. It can do everything the signed-in person may. |
| `useMe()` | The signed-in person as an actor (`access.mine`'s actor), or `null` while the admin has not read them. |
| `useActorName()` | Returns `(actor) => string`, naming an actor the way the admin does: a known person's name, `Local developer`, `Aronia`, a service's client, or the id. |
| `useAdminLanguage()` | The UI language's code, such as `en` or `nb`. |
| `useMessages(messages)` | Returns `t(key, params)`, described under [Translations, plurals, and dates](#translations-plurals-and-dates). |
| `useFormats()` | Returns `dateTime`, `relative`, `day`, `number`, and `languageName`, all in the admin's UI language. |
| `useSectionNavigate()` | Returns `(path, search) => void` that goes to that place inside the section. |
| `useLeaveQuestion(unsaved, texts)` | Asks before leaving unsaved work. See below. |
| `dryRun(api, operation, input, options?)` | Runs a typed call as a dry run and returns `{ result, token }`. |
| `confirmed(token, options?)` | Gives the real call's options with the dry run's `confirmToken` when there was one. |
| `dryRunOutdated(error)` | Whether a confirmed call was refused because its dry run was out of date (`badConfirmToken`, `approvalStale`, or `contentChanged`). |
| `isSignInRequired(error)` | Whether a call failed because the person is signed out, the same way the admin's own queries decide it. Use it in React Query's `retry`. |
| `isAroniaError(error, code?)` | The admin's own copy of the client's check. Import it from this package, never from `@aronia-cms/client`. |

### Reading data with React Query

The admin shares only `react`, `react-dom`, `react/jsx-runtime`, and `@aronia-cms/admin-extensions`. It does not share React Query, the router, or React Aria. Install `@tanstack/react-query` in the extension's npm project, and Vite bundles it into the extension.

Create a `QueryClient` in the section component and wrap the pages in `QueryClientProvider`. Use `useAuthoring()` as the API client. Do not retry a call that failed because the person is signed out:

```tsx
import { QueryClient } from "@tanstack/react-query";
import { isSignInRequired } from "@aronia-cms/admin-extensions";

export function makeQueryClient() {
  return new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 0,
        refetchOnWindowFocus: true,
        retry: (failureCount, error) => !isSignInRequired(error) && failureCount < 1,
      },
    },
  });
}
```

`isAroniaError(error, code?)` checks an error's code with the admin's copy of the class. Import it from `@aronia-cms/admin-extensions`, never from `@aronia-cms/client`, and get the client from `useAuthoring()`: the build refuses a runtime import of `@aronia-cms/client` because bundling a second copy makes `isAroniaError` answer `false` for the admin's errors. Use `import type { JsonValue } from "@aronia-cms/client"` for types only.

### Dry runs and confirm tokens

Operations that publish, destroy, or reach outside Aronia ask for a confirmation. Run the call as a dry run, show what it would change, then send its confirm token with the real call:

```tsx
import { confirmed, dryRun, dryRunOutdated, type AuthoringClient } from "@aronia-cms/admin-extensions";

export async function publish(api: AuthoringClient, entry: string) {
  const preview = await dryRun(api, "entries.publish", { entry });
  try {
    await api.call("entries.publish", { entry }, confirmed(preview.token));
  } catch (error) {
    if (dryRunOutdated(error)) {
      // The state changed since the dry run: run dryRun again and show the new result.
    }
    throw error;
  }
}
```

`dryRun` passes `dryRun: true` and captures the `Aronia-Confirm-Token` header the call returned. `confirmed(token)` adds `confirmToken` when there was one and leaves the other options alone. `dryRunOutdated(error)` is true for `badConfirmToken`, `approvalStale`, and `contentChanged`. The full rules for tokens, their expiry, and when they are required are in [Dry runs and confirm tokens](aronia:$authoring-api#dry-runs-and-confirm-tokens).

### useLeaveQuestion

`useLeaveQuestion(unsaved, texts)` asks in the admin's own dialog before the person moves to another page, and asks the browser before closing or reloading the tab. `texts` is `{ title, text, stay, leave }`. It does not ask when only the search changes. Nothing happens while `unsaved` is false.

### Translations, plurals, and dates

`useMessages(messages)` gives `t(key, params)`. The catalogs are keyed by UI language code (`en`, `nb`, `da`, `sv`, `de`, `fr`). English is the type's basis:

- A text missing in the admin's language shows in English.
- A key missing in English is a type error.
- Keys chosen at run time need a literal type, such as `"open" | "closed"`, not `string`.
- Write a placeholder as `{name}`. Numbers in `params` are written in the admin's language.
- Write the catalog beside the call with `as const`, or inline in `useMessages(...)`, so TypeScript keeps the literal texts and checks placeholders.

A message is text or its plural forms. `other` is required, and `zero`, `one`, `two`, `few`, and `many` are optional. `Intl.PluralRules` picks the form in the language of the catalog the text came from, from `count`. A plural message requires `count: number`:

```tsx
import { useMessages } from "@aronia-cms/admin-extensions";

const messages = {
  en: { submissions: { one: "{count} submission", other: "{count} submissions" } },
  nb: { submissions: { one: "{count} innsending", other: "{count} innsendinger" } },
  fr: {
    submissions: {
      one: "{count} envoi",
      many: "{count} envois",
      other: "{count} envois",
    },
  },
} as const;

export function SubmissionCount({ count }: { count: number }) {
  const t = useMessages(messages);
  return <p>{t("submissions", { count })}</p>;
}
```

`useFormats()` uses the admin's UI language for all of these:

| Method | What it returns |
|---|---|
| `dateTime(value)` | A date and time, medium length (`5 Dec 2026, 14:30`), or a dash for `null` or `undefined`. |
| `relative(value, now?)` | How long ago or until (`3 minutes ago`, `in 2 days`). |
| `day(value, style?)` | A day alone, in UTC: `short` in tables, `long` in a sentence. |
| `number(value)` | A number in the admin's language. |
| `languageName(code)` | A language's name in the admin's language (`Norwegian Bokmål` for `nb`). |

`useAdminLanguage()` is the language code for any other formatting with `Intl`, such as `Intl.DateTimeFormat`.

## Styling

Import a CSS module. TypeScript needs `"types": ["vite/client"]` in `tsconfig.json` for it. The admin's content security policy allows no `style` attributes and no inline `<style>`, and refuses requests to other origins.

Use the admin's public custom properties, which follow its light and dark mode: `--text`, `--text-2`, `--text-3`, `--surface`, `--surface-2`, `--surface-3`, `--border`, `--border-strong`, `--control-border`, `--hover`, `--accent`, `--accent-soft`, `--accent-soft-text`, `--attn` (a warning), `--focus`, `--danger`, `--success`, `--radius`, `--radius-sm`, `--radius-lg`, `--text-xs`, `--text-sm`, `--text-base`, `--text-md`, `--text-xl`, `--weight-medium`, `--weight-semibold`, `--weight-bold`, `--space-1` to `--space-5`, and `--shadow`.

An editor is as wide as its form, which can be 320 px: use container queries. A section's page also has to fit a phone.

## Loading and failure

While a section's script loads (up to 10 seconds), the admin shows the section's title as the page heading and focuses it; after 400 ms it also shows a quiet loading line. When the extension draws its page, focus moves to its `h1` unless the person moved it meanwhile. A section has no built-in page to fall back to.

| Cause | Notice title and text | Buttons |
|---|---|---|
| The script failed to load, took more than 10 seconds, or still failed after the automatic reload | **Couldn't load this section**. The CMS may have been updated since you opened this tab, or it can't be reached right now. Reload to try again. If that doesn't help, tell an administrator. | **Reload**; **Go to {section title}** on a page other than the first |
| The section threw while drawing or in an effect | **This section stopped working**. Changes you hadn't saved here may be lost. Reload to open it again. If it keeps happening, tell an administrator what you were doing. | **Reload**; **Go to {section title}** on a page other than the first |
| The script was built for another API version | **This section can't be opened**. It was made for another version of the CMS, and reloading won't help. Ask an administrator to update it. | None |
| The host declared a section that the script does not export | **This section can't be opened**. It isn't set up correctly, and reloading won't help. Tell an administrator. | None |

A missing script after an upgrade makes the admin reload itself once for that build. A throw in an event handler goes only to the console and leaves the page as it is. The technical reason for a failure is written only to the browser's console. An unknown section, or one whose operations the person lacks, is the admin's page not found. If `access.mine` fails, the admin shows the problem with a way to try again.

## `adminExtensionViteConfig(options)`

| Option | Default | What it is |
|---|---|---|
| `entry` | `src/index.tsx` | The entry module |
| `outDir` | `dist` | Where the files are written |
| `root` | The current folder | The folder the others are relative to |
| `sourcemap` | `false` | Whether to write source maps |

The build writes the script, its styles, and `extension.json`, which names them and the version of the API. React and this package come from the admin. Every other dependency is bundled.

`extensionManifest(script, styles)` makes the manifest object. The build refuses a runtime import of `@aronia-cms/client` or any of its paths: import `isAroniaError` from `@aronia-cms/admin-extensions`, get the Authoring API client from `useAuthoring()`, and use `import type` for types from `@aronia-cms/client`.

## `AddAdminExtension`

```csharp
cms.AddAdminExtension("rating", extension => extension
    .Files(typeof(RatingExtensions).Assembly, "rating")
    .Editor("stars")
    .Section(section => section
        .Title("en", "Ratings")
        .Icon("plus")
        .ShownFor("entries.find")));
```

- The name has lowercase letters, digits, and hyphens, and starts with a letter. At most 64 characters.
- `Files(assembly, prefix)` takes the embedded resources whose logical names start with `{prefix}/`. `extension.json` must be at the root.
- `Editor(name)` adds an editor, which a field names as `[Editor("rating/stars")]`. Letters and digits, starting with a lowercase letter. At most 64 characters.
- `Section(configure)` adds the extension's one section. See [Declaring a section](#declaring-a-section).

Without `AddAdmin()`, it does nothing.

| At startup | What the host does |
|---|---|
| A name or an editor registered twice, or an invalid name | Doesn't start |
| A section with an invalid declaration, or with the name of one of the admin's own addresses | Doesn't start |
| No files, no valid `extension.json`, or a file it names is missing | Doesn't start |
| An extension built for another version of the API | Logs a warning. The admin uses the built-in editor, or shows a failure page for a section. |
| A field names an editor that no extension has | Logs a warning. The admin uses the built-in editor. |

## When the built-in editor takes over

The admin loads an extension the first time a form shows one of its editors. It uses the built-in editor, with a line above it that says so, when the script:

- was built for another version of the API
- can't be loaded, or takes more than 10 seconds
- has no editor of that name
- throws while it draws

The value is kept. The next form tries the extension again. The reason is in the browser's console.

## Types

The package exports these public types beside the functions and components: `AdminExtension`, `AdminExtensionsApiVersion`, `AdminIconName`, `AdminActor`, `ActorLike`, `AuthoringCallOptions`, `AuthoringClient`, `AuthoringInput`, `AuthoringOperationName`, `AuthoringResult`, `BadgeProps`, `BadgeTone`, `ButtonProps`, `CheckboxFieldProps`, `DialogProps`, `DocumentCrumb`, `DocumentPageProps`, `DocumentPartProps`, `DrawerProps`, `DryRun`, `EditorField`, `EditorProblem`, `EditorProps`, `EmptyDocumentProps`, `EntryLinkProps`, `ExtensionComponent`, `ExtensionEditor`, `ExtensionSection`, `FieldProblemsProps`, `Formats`, `IconProps`, `LeaveQuestionTexts`, `LoadingProps`, `Message`, `MessageCatalogs`, `MessageKeyOf`, `NoticeProps`, `Plural`, `ProblemNoticeProps`, `SectionLinkProps`, `SectionNavigate`, `SectionProps`, `SectionTab`, `SectionTabsProps`, `SectionTarget`, `SelectFieldProps`, `SelectOption`, `SiteNameProps`, `TextAreaFieldProps`, `TextInputFieldProps`, `TimeFieldProps`, `ToastMessage`, `ToastProps`, `Translate`.
