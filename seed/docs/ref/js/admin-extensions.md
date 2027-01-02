## `@aronia-cms/admin-extensions`

An admin extension is a script that adds custom field editors and, optionally, one custom section to the admin UI. This reference covers the npm package, the section and editor APIs, and host registration. Follow [Give a field its own editor](aronia:$field-editor) to add a field editor, or [Give the admin a section of its own](aronia:$admin-section) to add a section.

:::callout{tone=warning title="Experimental API"}
This API may change in any release. Build against the oldest version of Aronia you support, because exports added in newer releases do not exist in older admin builds.
:::

| Entry point | Purpose |
|---|---|
| `@aronia-cms/admin-extensions` | `defineExtension` plus editor and section types, hooks, and components. Works only inside the admin UI. |
| `@aronia-cms/admin-extensions/vite` | Vite build helper (`adminExtensionViteConfig`). Requires `vite` 8 or later. |

### `defineExtension`

The entry module's default export must be `defineExtension({ editors, section })`.

`editors` maps each editor name to:

- `component`: a React component accepting `EditorProps<V>`, where `V` is the field value type.
- `labelling`: `"input"` for a single control linked to the field's label via `id`, or `"group"` for multiple controls. Omit to inherit the built-in editor's labelling.

`section` is `{ component }`: a single React component accepting `SectionProps` that renders every page of the section. An extension can declare at most one section.

## Field editors

An extension registers a field editor that model fields reference with `[Editor("{extension}/{editor}")]`.

### `EditorProps<V>`

| Prop | Type | Description |
|---|---|---|
| `value` | `V \| null` | Current field value, or `null` when empty. |
| `onChange` | `(value: V \| null) => void` | Updates the entire field value. Pass `null` to clear the field. A non-nullable field resets to unset, restoring its default if it has one. |
| `readOnly` | `boolean` | When `true`, the user cannot edit the field and changes are ignored. |
| `id`, `label`, `describedBy` | `string` | Control `id`, field label, and `aria-describedby` IDs (`describedBy` may be `undefined`). |
| `placeholder` | `string \| null` | Placeholder hint for an empty field. |
| `invalid` | `boolean` | `true` when validation reports a problem on the field or its nested values. |
| `problems` | `EditorProblem[]` | Validation problems, each with `path` (relative to the field; `""` for the field itself), `code`, and `message`. |
| `field` | `EditorField` | Field metadata: `key`, `kind`, and `required`. |

An editor for a plain object renders the entire object. Render nested validation errors with `FieldProblems`. `[ReadOnly]` and `[Hidden]` on the object's inner properties are not forwarded.

`TextInputField`, `SelectField`, and `TimeField` accept `id`, `hideLabel`, `describedBy`, `isReadOnly`, and `isInvalid`. When using `labelling: "input"`, forward the editor's `id` and set `hideLabel`.

## Sections

A section adds a top-level entry in the admin's left panel with one or more custom pages served under `/admin/{extension}`. Its script runs with the signed-in user's full permissions, including approving and publishing. Extensions cannot be installed or uploaded from the admin UI.

### Declaring a section

Configure the section via `.Section(...)` on `AddAdminExtension`:

```csharp
cms.AddAdminExtension("opening-hours", extension => extension
    .Files(typeof(OpeningHoursExtensions).Assembly, "opening-hours")
    .Section(section => section
        .Title("en", "Opening hours")
        .Title("nb", "Åpningstider")
        .Icon("clock")
        .ShownFor("entries.find")));
```

| Method | Sets | Rules |
|---|---|---|
| `Title(language, text)` | Section label for one UI language | `language` must be `en`, `nb`, `da`, `sv`, `de`, or `fr`. `Title("en", "...")` is required and acts as the fallback. Each language may be set at most once with non-empty text. |
| `Icon(name)` | Icon shown in Find and in the panel footer (hidden when the footer has four or more sections) | Required. Must be one of [the section icons](#section-icons). |
| `ShownFor(operations...)` | Visibility gate | Required. One or more operation names from the operation catalog. The section is shown when the user can run at least one of them (`access.mine`). |

Rules for the extension name and placement:

- Extension names must start with a lowercase letter, contain only lowercase letters, digits, or hyphens, and be at most 64 characters long.
- A section cannot use any reserved built-in admin route: `assets`, `changesets`, `content`, `entries`, `people`, `preview`, `schema`, `settings`, `static`, `statistics`, or `system`.
- Extension names must be unique (`AddForms()` registers `forms`).
- Extension sections appear at the bottom of the left panel above **Statistics**, in registration order, as well as in **Find** (`Ctrl+K`, or `⌘K` on macOS) and the breadcrumb trail.
- Users without any operation listed in `ShownFor` do not see the section and get the admin's **Page not found** view if they visit its URL.

The host refuses to start if a section declaration is invalid: missing English title, empty or duplicate language title, unsupported UI language, missing or unknown icon, missing or unknown operation, duplicate `.Section(...)` call, or a reserved or duplicate extension name. The startup error names the extension and what to fix.

### Section icons

Both `.Icon(name)` in C# and `<Icon name="..." />` in React accept these names:

`home`, `inbox`, `folder`, `pencil`, `trash`, `restore`, `menu`, `filter`, `close`, `chevronDown`, `chevronUp`, `chevronRight`, `arrowLeft`, `arrowRight`, `check`, `plus`, `copy`, `more`, `history`, `arrowUp`, `arrowDown`, `upload`, `alert`, `clock`, `info`, `search`, `external`, `reload`, `link`, `globe`.

### Routing inside a section

The admin mounts every section at `/admin/$section/$`. The extension name is the first segment, and everything after it is passed to the section component via `SectionProps`:

| Prop | Type | Description |
|---|---|---|
| `path` | `readonly string[]` | Decoded path segments after the section name: `[]` at `/admin/opening-hours`, `["week"]` at `/admin/opening-hours/week`, `["my page"]` at `/admin/opening-hours/my%20page`. Empty segments are stripped. |
| `search` | `Readonly<Record<string, string>>` | URL query parameters as strings: `?page=2` becomes `"2"`, `?open=true` becomes `"true"`, `?tag=a&tag=b` becomes `'["a","b"]'`, and `?empty=` becomes `""`. |

Changes to `path` or `search` keep the section component mounted, preserving local state between subpages.

- `SectionLink` navigates to a `path` (default `[]`) and `search` (default `{}`) inside the current section. It accepts `className`, `aria-label`, `aria-current`, and `data-testid`. A segment equal to `.` or `..`, or containing `/` or `\`, throws `A section path can't leave the extension's own section.`.
- Without `variant`, `SectionLink` renders as a plain link. With `variant` (`primary`, `secondary`, `danger`, or `quiet`), it renders as a button, supporting `size` (`md` or `sm`), `icon` (a section icon name), and `tip` (tooltip). Icon-only links must provide `tip` or `aria-label`.
- `useSectionNavigate()` returns `(path, search?, options?) => void` for programmatic navigation (such as after saving). `{ replace: true }` replaces the current browser history entry instead of adding one. It was added after `0.1.0-preview.29`, and an older admin ignores it. Navigation is handled by the section host, so the calling component can safely unmount.
- `EntryLink` links to an entry editor page at `/admin/entries/{id}`. It takes `id`, optional `locale` and `changeset`, and the same styling and accessibility props as `SectionLink` (`variant`, `size`, `icon`, `tip`, `className`, `aria-label`, `data-testid`).
- `SectionTabs` accepts `label` and `tabs`. Each tab defines `label`, `path` (`[]` for the root page), and optional `search`, `count`, `exact`, and `testId`.
- `SectionTabs` renders each tab with `SectionLink` and marks the tab whose `path` matches the URL (or is the longest prefix of the URL). Set `exact: true` to match only the exact path. Query parameters are ignored when matching active tabs, so filter changes keep the current tab active. Tabs must have distinct paths; tabs differing only by `search` cannot be distinguished, so the first match stays active.
- Tab counts are formatted in the admin UI language. `0` is displayed; `null` and `undefined` are omitted. When `testId` is set on a tab, its count receives `{testId}-count`. Overflowing tab bars scroll horizontally and keep the active tab in view.

### Section components

- `DocumentPage` renders a page's header and body. It accepts `title` (the `h1` heading and final breadcrumb), `trail` (preceding breadcrumb steps), `description` (subtitle), `badge`, `tools` (secondary header actions), and `mainAction` (primary top-bar action). Start every page with `DocumentPage` or an `h1`.
- `DocumentPage` prepends the section's title to the breadcrumb trail as a link to the section root (omitted on the root page itself). Each `trail` item takes `label` and optional `path` and `search`; items without `path` render as plain text.
- `DocumentPart` renders a card section with `title`, `description`, `badge`, `tools`, and `children`. Set `bare` when the child already supplies its own card (such as a table). Set `id` only when something links to the heading.
- `EmptyDocument` renders an empty state with `icon`, `title`, and optional `children`. It renders inside its own card unless placed inside a `DocumentPart`, and wraps `children` in a `div` so block elements are valid.

### List pages

`ListPage` is a `DocumentPage` whose search and filters are in the admin's side panel, as in the admin's own lists. Use it only in a section, and render one at a time. It accepts the `DocumentPage` props and `filters`:

| `filters` property | Type | Description |
|---|---|---|
| `active` | `number` | How many filters are set. Leave out the sort order and the search. The admin adds one when the search has text. |
| `onClear` | `() => void` | Clears the search and all filters in one navigation. |
| `count` | `{ shown: number; more?: boolean } \| null` | How many rows are shown, and whether there are more. Omit it or pass `null` while loading. |
| `search` | `{ label, value, onChange, testId? }` | The list's search field. `onChange` receives trimmed text when typing pauses or the user presses Enter. |
| `children` | `ReactNode` | The other filters, such as `FilterChoice`, `SelectField`, and `CheckboxField`. Put the sort order last. |

- `FilterChoice` shows every option of a filter at once. It accepts `label`, `value`, `options`, and `onChange`. Each option is `{ id, label, count? }`.
- `NothingMatches` goes in place of an empty list and accepts `icon` and `title`. It has a **Clear filters** button when a search or filter is set. Otherwise it looks like `EmptyDocument`. It works only inside `ListPage`.

On screens narrower than 1180 pixels the list comes first, and a button opens the panel.

Your section keeps the filters in its URL. Write them to `search` with `{ replace: true }`, so the Back button leaves the list in one step. Do not put them in `path`: a new path is a new page, which moves the focus to the heading. Keep a search for personal data, such as names or email addresses, in component state, because URLs end up in browser history and logs.

`ListPage`, `FilterChoice`, and `NothingMatches` were added after `0.1.0-preview.29`. An extension that imports one of them does not load in an older admin.

## Components

| Component | Description |
|---|---|
| `Button` | Admin button with `onPress`, `variant` (`primary`, `secondary`, `danger`, `quiet`), `size` (`md`, `sm`), `icon`, `tip`, `testId`, `isDisabled`, and `isPending`. Icon-only buttons must set `tip` or `aria-label` (`tip` also provides the accessible name). |
| `TextInputField` | Single-line text input with `label`, `value`, `onChange`, `id`, `hideLabel`, `describedBy`, `placeholder`, `description`, `errorMessage`, `isInvalid`, `isDisabled`, `isReadOnly`, `maxLength`, and `autoFocus`. |
| `TextAreaField` | Multi-line text input with `label`, `value`, `onChange`, `description`, `errorMessage`, `isInvalid`, `isRequired`, `isDisabled`, `maxLength`, `rows`, and `autoFocus`. |
| `SelectField<T>` | Dropdown select with `label`, `value`, `onChange`, `options` (`id`, `label`), `id`, `hideLabel`, `describedBy`, `isInvalid`, `isDisabled`, and `isReadOnly`. |
| `CheckboxField` | Checkbox with `isSelected`, `onChange`, `children`, `isDisabled`, and `describedBy`. |
| `TimeField` | Time-of-day input with `label`, `value` (`09:00:00` or `null`), `onChange`, `id`, `hideLabel`, `describedBy`, `isDisabled`, `isReadOnly`, and `isInvalid`. |
| `FieldProblems` | Renders validation problems below a field (`problems` and optional `id` for `describedBy`). Renders nothing when empty. |
| `Notice` | Inline callout with `tone` (`success`, `warning`, `danger`, `info`), `title`, `children`, `role` (`alert` or `status`), and `testId`. |
| `Badge` | Compact status pill with `tone` (`neutral`, `accent`, `changeset`, `success`, `warning`, `danger`) and `testId`. |
| `Loading` | Polite status line with `label` for loading states. |
| `ProblemNotice` | Renders an `error` using the admin's problem layout, with optional `children` for recovery instructions. |
| `Icon` | Renders one of the admin's stroke icons by name ([Section icons](#section-icons)). |
| `SiteName` | Displays a site's mark and localized name for a `site` ID. Renders nothing for `null` or while sites are loading. |
| `Toast` | Renders and announces a `ToastMessage` (`id`, `text`, optional `action` and `link`) or `null`, with `onClose`. |
| `NotFound` | Renders the admin's **Page not found** view. |
| `Dialog` | Modal dialog, open while mounted. See [Dialogs and drawers](#dialogs-and-drawers). |
| `Drawer` | Slide-over drawer, open while mounted. See [Dialogs and drawers](#dialogs-and-drawers). |

Render `Toast` once at the top level of your section. While a `Drawer` is open, the page's live region stays mounted but empty and the toast also renders inside the drawer, keeping its action reachable and ensuring toasts triggered as the drawer closes are still announced. A toast with an action receives focus when nothing else is focused.

### Dialogs and drawers

`Dialog` and `Drawer` wrap the admin's internal React Aria overlays. Never import `react-aria-components` directly in an extension. Both stay open while mounted and invoke `onClose` on Escape or outside click unless `isDismissable` is `false`.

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
| `title` | Heading (required) | Heading beside the drawer's close button |
| `description` | | Subtitle under the title |
| `actions` | Footer action buttons | Footer action buttons |
| `labelledBy` | | ID of an existing heading inside `children`, replacing `title` |
| `onClose` | Called on Escape or outside click | Called on Escape, outside click, or the close button |
| `isDismissable` | Set `false` while a blocking operation is running | Same, and also disables the close button |
| `role` | Set `alertdialog` for prompts requiring a response | |
| `testId` | Dialog test ID | Drawer test ID (close button uses `{testId}-close`) |

Place the cancel or dismiss button first in `actions` and the primary action last. The header and footer stay fixed while a tall body scrolls.

Use `labelledBy` only when the inner content already provides its own heading, close button, and padding (for example, a panel shown inline on wide screens and in a drawer on narrow screens). In that mode the drawer renders no chrome of its own, and passing `title`, `description`, or `actions` is a type error.

Focus moves into the dialog or drawer on open and returns to the trigger on close. If focus is lost while open, it returns to the previously focused control inside the overlay (or to the overlay itself if that control is disabled or removed), never to `body`, so Escape and keyboard navigation keep working.

Nested overlays such as select menus, toasts, or stacked dialogs manage their own focus, and Escape closes the topmost dialog first. If the trigger element is removed while a dialog is open, move focus explicitly (for example, to a page heading) after closing.

## Hooks and helpers

| Name | Description |
|---|---|
| `useAuthoring()` | Returns the Authoring API client (`@aronia-cms/client/authoring`), versioned with the Authoring API rather than this package. Runs with the signed-in user's permissions. |
| `useMe()` | Returns the signed-in user as an actor (from `access.mine`), or `null` while loading. |
| `useActorName()` | Returns `(actor) => string` using the admin's display conventions: user name, `Local developer`, `Aronia`, a service's client, or actor ID. |
| `useAdminLanguage()` | Returns the active UI language code, such as `en` or `nb`. |
| `useMessages(messages)` | Returns `t(key, params)`. See [Translations, plurals, and dates](#translations-plurals-and-dates). |
| `useFormats()` | Returns `dateTime`, `relative`, `day`, `number`, and `languageName` formatters in the admin UI language. |
| `useSectionNavigate()` | Returns `(path, search?, options?) => void` for programmatic navigation inside the section. |
| `useChosenSite()` | Returns the site switcher's choice. Sections only. See [The chosen site](#the-chosen-site). |
| `useWorkingIn()` | Returns where the user's edits go. Sections only. See [Where edits go](#where-edits-go). |
| `useChangeCount()` | Returns a number that goes up when content may have changed. Sections and field editors. See [Reading again after a change](#reading-again-after-a-change). |
| `useRefreshAdmin()` | Returns `(changeset) => void`, which makes the admin read content again. Sections only. See [Reading again after a change](#reading-again-after-a-change). |
| `useNewEntry(types)` | Returns a function that opens the admin's dialog for a new entry, or `null`. Sections only. See [Creating entries and redirects](#creating-entries-and-redirects). |
| `useNewRedirect()` | Returns a function that opens the admin's dialog for a redirect, or `null`. Sections only. See [Creating entries and redirects](#creating-entries-and-redirects). |
| `useLeaveQuestion(unsaved, texts)` | Prompts before leaving unsaved work. See [`useLeaveQuestion`](#useleavequestion). |
| `dryRun(api, operation, input, options?)` | Runs a typed operation as a dry run and returns `{ result, token }`. |
| `confirmed(token, options?)` | Returns call options with `confirmToken` attached when `token` is present. |
| `dryRunOutdated(error)` | Returns `true` when a confirmed call failed because its dry run is stale (`badConfirmToken`, `approvalStale`, or `contentChanged`). |
| `isSignInRequired(error)` | Returns `true` when a call failed because the user is signed out. Use in React Query's `retry` callback. |
| `isAroniaError(error, code?)` | Admin-scoped `AroniaError` type guard. Import from this package, never from `@aronia-cms/client`. |

`useChosenSite()`, `useWorkingIn()`, `useChangeCount()`, `useRefreshAdmin()`, `useNewEntry()`, and `useNewRedirect()` were added after `0.1.0-preview.29`. An extension that imports one of them does not load in an older admin.

### Reading data with React Query

The admin shares only `react`, `react-dom`, `react/jsx-runtime`, and `@aronia-cms/admin-extensions`. It does not share React Query, the router, or React Aria. Install `@tanstack/react-query` in the extension's npm project so Vite bundles it.

Create a `QueryClient` in your section component, wrap your views in `QueryClientProvider`, and call operations through `useAuthoring()`. Do not retry requests that fail because the user is signed out:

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

Always import `isAroniaError` from `@aronia-cms/admin-extensions` and obtain the client from `useAuthoring()`. The Vite plugin rejects runtime imports from `@aronia-cms/client` because bundling a second copy causes `isAroniaError` to return `false` for errors thrown by the admin. Type-only imports (`import type { JsonValue } from "@aronia-cms/client"`) are allowed.

### The chosen site

`useChosenSite()` returns the site switcher's choice in the current browser tab:

| Property | Type | Description |
|---|---|---|
| `ready` | `boolean` | `false` until the sites, the user's access, and the choice are known. Do not read content until it is `true`. |
| `site` | `string \| null` | The chosen site's ID. `null` while not ready, under **All sites**, when the user cannot read the chosen site, and when there is no site. |
| `allSites` | `boolean` | `true` when **All sites** is chosen. |
| `sites` | `readonly SiteOption[]` | The sites the user can read, as `{ id, label }` in the host's order. Empty while not ready. |
| `choose` | `(site: string) => void` | Chooses one of `sites` for the whole admin in this tab. Any other ID does nothing and logs an error to the browser console. Call it from a user action, never from an effect. |

When `site` is `null` and `sites` is not empty, let the user choose a site.

Changing the site keeps the section mounted and its URL unchanged. Remove whatever belonged to the previous site yourself. This example removes `entry`. Call it in the section's root component, which stays mounted between subpages:

```tsx
import { useEffect, useRef } from "react";
import { useChosenSite, useSectionNavigate, type SectionProps } from "@aronia-cms/admin-extensions";

export function useSiteAddress({ path, search }: SectionProps) {
  const { site } = useChosenSite();
  const navigate = useSectionNavigate();
  const before = useRef<string | null>(null);
  useEffect(() => {
    if (site === null) return; // Under All sites, keep the last site to compare with the next.
    const previous = before.current;
    before.current = site;
    if (previous === null || previous === site) return;
    const { entry, ...rest } = search;
    if (entry !== undefined) navigate(path, rest, { replace: true });
  }, [site, path, search, navigate]);
  return before;
}
```

If one click both chooses a site and navigates, this effect can override the click's URL. `useSiteAddress` returns `before` for this case: set `before.current` to the new site in the click handler before you call `choose`.

### Where edits go

`useWorkingIn()` returns where the user's edits go in the current browser tab: the shared draft or a changeset.

| Property | Type | Description |
|---|---|---|
| `changeset` | `string \| null` | The changeset the tab works in, or `null` for the shared draft. Use it for reading and for `EntryLink`, not for writing. |
| `layerShown` | `(entry: string \| null) => string \| null` | Where a write would go, from what the admin last read. Use it to tell the user before the write. |
| `layerFor` | `(entry: string \| null) => Promise<string \| null>` | Where a write goes, read fresh. Call it right before each write. |

Pass an entry ID, or `null` for a new entry. The answer is a changeset ID, or `null` for the shared draft. A changeset sent for approval takes changes only to entries already in it, and other changes go to the shared draft.

- Pass the answer of `layerFor` to the operation as `layer ? { changeset: layer } : { target: "shared" }`.
- `layerFor` rejects when the changeset cannot be read. Write nothing and show the error.
- `layerFor` does not check whether the user may write or whether the changeset is still open. The operation can still refuse the write. Show its error.
- With a dry run, call `layerFor` before it and again before the real call. Start again if the answers differ.

### Reading again after a change

`useChangeCount()` returns a number that goes up when content, a changeset, or what is published may have changed. Use it as an effect dependency, or store it beside data you keep and compare. It starts at `0` on each page load.

- Typing in a form does not raise it.
- Without live updates, other users' changes, uploads to the library, and a new, empty changeset do not raise it. Read again on a timer or on window focus too.

`useRefreshAdmin()` returns `(changeset: string | null) => void`. Call it after your section writes content, with the changeset it wrote to or `null` for the shared draft. It also raises the change count, so never call it because the count went up.

### Creating entries and redirects

`useNewEntry(types)` and `useNewRedirect()` each return a function that opens the admin's own dialog with values filled in. They return `null` until the admin knows what the user may do, when the user cannot create any of the types, and when no site is chosen. Hide your button then. `useNewRedirect()` also returns `null` when the content model has no redirect type.

`types` is `"pages"` for every page type, or a list of type keys. Components, assets, singletons, redirect types, and types the user cannot create are left out of a list.

```tsx
import { Button, useNewEntry, useNewRedirect } from "@aronia-cms/admin-extensions";

export function MissingPageActions({ term, path }: { term: string; path: string }) {
  const newPage = useNewEntry("pages");
  const newRedirect = useNewRedirect();
  return (
    <>
      {newPage ? <Button onPress={() => void newPage({ heading: `New page for ${term}`, title: term })}>Create page</Button> : null}
      {newRedirect ? <Button onPress={() => void newRedirect({ path })}>Create redirect</Button> : null}
    </>
  );
}
```

The new entry dialog accepts:

| Value | Type | Description |
|---|---|---|
| `heading` | `string` | The dialog's heading. Required. |
| `title` | `string` | The entry's title to begin with. |
| `locale` | `string \| null` | The language to begin with. The site's default is used if you omit it or the site does not have it. |

The redirect dialog accepts:

| Value | Type | Description |
|---|---|---|
| `path` | `string` | The path to redirect from, decoded and starting with `/`. Required. Do not encode it. The admin does. |
| `locale` | `string \| null` | The language the path is in, if you know it. |
| `suggestion` | `{ id, type, title, note? } \| null` | The page to redirect to, which the user can change. `note` says why you suggest it. |

Both functions return a promise that resolves when the dialog closes:

- It resolves to `{ id, type, locale, changeset }` for the created entry, or to `null` if nothing was created. `changeset` is `null` for the shared draft.
- It also resolves to `null` if another of these dialogs is open.
- `newRedirect` rejects with a `TypeError` if `path` does not start with `/`.

The admin chooses where the entry is saved, refreshes itself, and opens the entry in its editor. Do not navigate or call `useRefreshAdmin()` yourself. If the operation is refused, the dialog shows the error and keeps what the user entered. The dialog closes when your section changes path.

### Dry runs and confirm tokens

Operations that publish, destroy data, or contact external services require a dry run and confirmation token. Run `dryRun` first, display what will change, and pass the returned token to the real call:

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

`dryRun` sends `dryRun: true` and captures the `Aronia-Confirm-Token` response header. `confirmed(token)` attaches `confirmToken` if present while preserving any other options. `dryRunOutdated(error)` matches `badConfirmToken`, `approvalStale`, and `contentChanged`. See [Dry runs and confirm tokens](aronia:$authoring-api#dry-runs-and-confirm-tokens) for token rules and expiry.

### `useLeaveQuestion`

`useLeaveQuestion(unsaved, texts)` opens the admin's leave dialog when navigating to another page and triggers the browser prompt when closing or reloading the tab. `texts` takes `{ title, text, stay, leave }`. Query-only URL changes do not trigger the prompt, and nothing happens while `unsaved` is `false`.

### Translations, plurals, and dates

`useMessages(messages)` returns `t(key, params)`. Catalogs are keyed by UI language code (`en`, `nb`, `da`, `sv`, `de`, `fr`), with English as the required base:

- Missing translations fall back to English.
- A key missing from `en` is a compile-time type error.
- Dynamic keys must be typed as a literal union (such as `"open" | "closed"`), not `string`.
- Placeholders use `{name}` syntax, and numeric values in `params` are formatted in the active UI language.
- Declare the catalog `as const` (or inline in `useMessages(...)`) so TypeScript preserves literal strings and checks placeholder names.

A message value can be a string or a plural map with a required `other` form and optional `zero`, `one`, `two`, `few`, and `many` forms. `Intl.PluralRules` selects the form using `count` (`count: number` is required for plural messages) in the language of the catalog that supplied the text:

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

`useFormats()` formats values in the admin UI language:

| Method | Output |
|---|---|
| `dateTime(value)` | Medium-length date and time (`5 Dec 2026, 14:30`), or a dash for `null` or `undefined`. |
| `relative(value, now?)` | Relative time (`3 minutes ago`, `in 2 days`). |
| `day(value, style?)` | Date in UTC without a time: `short` for tables, `long` for prose. |
| `number(value)` | Locale-formatted number. |
| `languageName(code)` | Localized language name (`Norwegian Bokmål` for `nb`). |

Use `useAdminLanguage()` when calling `Intl` APIs directly, such as `Intl.DateTimeFormat`.

## Styling

Style extensions with CSS modules (include `"types": ["vite/client"]` in `tsconfig.json` for `.module.css` types). The admin's Content Security Policy blocks inline `style` attributes, inline `<style>` tags, and cross-origin network requests.

Use the admin's CSS custom properties so your UI follows light and dark themes automatically: `--text`, `--text-2`, `--text-3`, `--surface`, `--surface-2`, `--surface-3`, `--border`, `--border-strong`, `--control-border`, `--hover`, `--accent`, `--accent-soft`, `--accent-soft-text`, `--attn` (warning), `--focus`, `--danger`, `--success`, `--radius`, `--radius-sm`, `--radius-lg`, `--text-xs`, `--text-sm`, `--text-base`, `--text-md`, `--text-xl`, `--weight-medium`, `--weight-semibold`, `--weight-bold`, `--space-1` to `--space-5`, and `--shadow`.

Field editors can be as narrow as 320 px inside a form, so use container queries. Section pages must also fit phone screens.

## Loading and failure

While a section's bundle loads (up to 10 seconds), the admin displays the section title as the page heading and focuses it, adding a loading indicator after 400 ms. When the section renders, focus moves to its `h1` unless the user has already moved focus elsewhere. Unlike field editors, sections have no built-in fallback.

| Cause | Notice title and message | Actions |
|---|---|---|
| Bundle failed to load, timed out after 10 seconds, or still failed after one automatic reload | **Couldn't load this section**. The CMS may have been updated since you opened this tab, or it can't be reached right now. Reload to try again. If that doesn't help, tell an administrator. | **Reload**; **Go to {section title}** on subpages |
| Section threw during render or in an effect | **This section stopped working**. Changes you hadn't saved here may be lost. Reload to open it again. If it keeps happening, tell an administrator what you were doing. | **Reload**; **Go to {section title}** on subpages |
| Bundle targets a different API version | **This section can't be opened**. It was made for another version of the CMS, and reloading won't help. Ask an administrator to update it. | None |
| Host declared a section that the bundle does not export | **This section can't be opened**. It isn't set up correctly, and reloading won't help. Tell an administrator. | None |

If a script is missing after a deploy, the admin reloads once automatically for that build before showing the error page. Errors thrown in event handlers are logged to the console and leave the current view intact. Technical error details are written only to the browser console. Visiting an unregistered section or one whose operations you lack shows the admin's **Page not found** view. If `access.mine` fails, the admin shows a retryable error notice.

## `adminExtensionViteConfig(options)`

| Option | Default | Description |
|---|---|---|
| `entry` | `src/index.tsx` | Entry module path. |
| `outDir` | `dist` | Output directory. |
| `root` | Current directory | Base directory for relative paths. |
| `sourcemap` | `false` | Emit source maps when `true`. |

The build outputs the bundle script, stylesheet, and `extension.json` (which lists those assets and the extension API version). React and `@aronia-cms/admin-extensions` are externalized and supplied by the admin; all other dependencies are bundled.

`extensionManifest(script, styles)` builds the manifest object. The plugin rejects runtime imports from `@aronia-cms/client` (or any subpath): import `isAroniaError` from `@aronia-cms/admin-extensions`, get the client from `useAuthoring()`, and use `import type` for client types.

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

- Extension names must start with a lowercase letter, contain only lowercase letters, digits, or hyphens, and be at most 64 characters long.
- `Files(assembly, prefix)` embeds resources whose logical names start with `{prefix}/`, with `extension.json` at the root.
- `Editor(name)` registers a field editor referenced as `[Editor("rating/stars")]`. Editor names must start with a lowercase letter, contain only letters and digits, and be at most 64 characters long.
- `Section(configure)` registers the extension's single section. See [Declaring a section](#declaring-a-section).

Without `AddAdmin()`, `AddAdminExtension` has no effect.

| Startup condition | Host behavior |
|---|---|
| Duplicate extension or editor name, or invalid name | Refuses to start. |
| Invalid section declaration, or name collides with a built-in admin route | Refuses to start. |
| Missing files, invalid `extension.json`, or missing referenced asset | Refuses to start. |
| Extension built for another API version | Logs a warning; falls back to the built-in field editor or shows a section error page. |
| Model field references an unregistered editor | Logs a warning; uses the built-in field editor. |

## Field editor fallback

The admin loads an extension the first time a form renders one of its field editors. It falls back to the built-in editor (with a notice above the field) if the script:

- targets a different API version
- fails to load or times out after 10 seconds
- does not export an editor with that name
- throws while rendering

The field's current value is preserved, the next form retries the extension, and details are logged to the browser console.

## Types

In addition to functions and components, the package exports these public TypeScript types: `AdminExtension`, `AdminExtensionsApiVersion`, `AdminIconName`, `AdminActor`, `ActorLike`, `AuthoringCallOptions`, `AuthoringClient`, `AuthoringInput`, `AuthoringOperationName`, `AuthoringResult`, `BadgeProps`, `BadgeTone`, `ButtonProps`, `CheckboxFieldProps`, `ChosenSite`, `DialogProps`, `DocumentCrumb`, `DocumentPageProps`, `DocumentPartProps`, `DrawerProps`, `DryRun`, `EditorField`, `EditorProblem`, `EditorProps`, `EmptyDocumentProps`, `EntryLinkProps`, `ExtensionComponent`, `ExtensionEditor`, `ExtensionSection`, `FieldProblemsProps`, `FilterChoiceProps`, `Formats`, `IconProps`, `LeaveQuestionTexts`, `ListFilters`, `ListPageProps`, `LoadingProps`, `MadeEntry`, `Message`, `MessageCatalogs`, `MessageKeyOf`, `NewEntryValues`, `NewRedirectValues`, `NothingMatchesProps`, `NoticeProps`, `OpenNewEntry`, `OpenNewRedirect`, `Plural`, `ProblemNoticeProps`, `SectionLinkProps`, `SectionNavigate`, `SectionProps`, `SectionTab`, `SectionTabsProps`, `SectionTarget`, `SelectFieldProps`, `SelectOption`, `SiteNameProps`, `SiteOption`, `TextAreaFieldProps`, `TextInputFieldProps`, `TimeFieldProps`, `ToastMessage`, `ToastProps`, `Translate`, `WorkingIn`.
