Add a section to the admin from an admin extension. This guide adds an opening hours section with two pages, tabs, a link, and a list read through the Authoring API. You need Node 22.13 or later beside the .NET SDK.

:::callout{tone=warning title="The API is experimental"}
An extension built for one version of Aronia may need changes for the next. Build against the oldest version of Aronia you support, since a name added in a later version doesn't exist in an older admin. A section has no built-in page to fall back to, so when it fails the admin shows a failure page with what to do.
:::

## What a section is

A section is a place in the admin's panel with one or more pages of your own, drawn by your extension. Use one when people who work in the admin need a view or a workflow that the admin does not have, such as a summary over entries or a tool for one content type. An extension has at most one section, and its pages live under `/admin/{extension}`, where `{extension}` is the name you register it under.

The section's script runs with everything the signed-in person may do, including approving and publishing. Register only extensions you trust, and never install one from the admin.

## 1. Declare the section in C#

An admin extension is a script that your host, or a NuGet package it uses, registers with `AddAdminExtension`. Call `.Section(...)` on the registration:

```csharp
using Aronia.AspNetCore;
using Aronia.Hosting;

namespace Example.OpeningHours;

public static class OpeningHoursExtensions
{
    public static AroniaBuilder AddOpeningHours(this AroniaBuilder cms) =>
        cms.AddAdminExtension("opening-hours", extension => extension
            .Files(typeof(OpeningHoursExtensions).Assembly, "opening-hours")
            .Section(section => section
                .Title("en", "Opening hours")
                .Title("nb", "Åpningstider")
                .Icon("clock")
                .ShownFor("entries.find")));
}
```

`opening-hours` is the extension's name. It gives the section the address `/admin/opening-hours` and prefixes its editor keys. A name starts with a lowercase letter and holds at most 64 characters: lowercase letters, digits, or hyphens.

- `Title(language, text)` names the section in one UI language. The admin's UI languages are `en`, `nb`, `da`, `sv`, `de`, and `fr`. English is required; a language without its own title shows English.
- `Icon(name)` is one of the admin's icon names, shown beside the section's name in the panel and in Find. The panel leaves the icons out when its foot has four sections or more.
- `ShownFor(operations...)` names one or more operations from the operation catalog. The section shows only to a person who may run any of them. `entries.find` shows it to everyone who can read entries.

The host checks the declaration at startup. It does not start when the English title, the icon, or an operation is missing or unknown, when `Section` is called more than once, or when a section's extension has the name of one of the admin's own addresses: `assets`, `changesets`, `content`, `entries`, `people`, `preview`, `schema`, `settings`, `static`, `statistics`, or `system`. It also refuses a name registered twice, including `forms`, which `AddForms()` registers. The error names the extension and what to correct.

In the panel, extension sections sit in the foot before Statistics, in the order their extensions are registered. They are also offered in Find (`Ctrl+K`, or `⌘K` on a Mac) and in the bar's trail.

## 2. Write the section

Make a class library with the extension's npm project in a folder named `admin`, as for a field editor ([Give a field its own editor](aronia:$field-editor)):

```text
Example.OpeningHours/
  Example.OpeningHours.csproj
  OpeningHoursExtensions.cs
  admin/
    package.json
    tsconfig.json
    vite.config.ts
    src/
      index.tsx
      Section.tsx
      Section.module.css
```

In `admin/package.json`:

```json
{
  "name": "opening-hours-admin",
  "private": true,
  "type": "module",
  "scripts": { "build": "tsc --noEmit && vite build" }
}
```

Install the packages there. Use the version of the Aronia packages that matches your Aronia packages:

```sh
npm install -D @aronia-cms/admin-extensions@0.1.0-preview.29 @aronia-cms/client@0.1.0-preview.29 @tanstack/react-query@5 react@19 @types/react@19 typescript vite@8
```

In `admin/tsconfig.json`:

```json
{
  "compilerOptions": {
    "target": "ES2022",
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "lib": ["ES2022", "DOM", "DOM.Iterable"],
    "jsx": "react-jsx",
    "strict": true,
    "skipLibCheck": true,
    "types": ["vite/client"],
    "noEmit": true
  },
  "include": ["src"]
}
```

In `admin/vite.config.ts`:

```ts
import { adminExtensionViteConfig } from "@aronia-cms/admin-extensions/vite";
import { defineConfig } from "vite";

export default defineConfig(adminExtensionViteConfig());
```

In `admin/src/index.tsx`, the default export names the component that draws every page of the section:

```tsx
import { defineExtension } from "@aronia-cms/admin-extensions";
import { OpeningHoursSection } from "./Section";

export default defineExtension({
  section: { component: OpeningHoursSection },
});
```

In `admin/src/Section.tsx`, one component routes on `path` and draws the pages:

```tsx
import { useState } from "react";
import { QueryClient, QueryClientProvider, useQuery } from "@tanstack/react-query";
import {
  Button,
  DocumentPage,
  DocumentPart,
  EntryLink,
  Loading,
  ProblemNotice,
  SectionLink,
  SectionTabs,
  TextAreaField,
  isSignInRequired,
  useAdminLanguage,
  useAuthoring,
  useLeaveQuestion,
  useMessages,
  useSectionNavigate,
  type SectionProps,
} from "@aronia-cms/admin-extensions";
import styles from "./Section.module.css";

const messages = {
  en: {
    title: "Opening hours",
    week: "The usual week",
    openWeek: "Open the usual week",
    openDays: "Show open days only",
    allDays: "Show all days",
    articles: "Articles",
    loading: "Loading…",
    empty: "No articles yet.",
    note: "Note",
    leaveTitle: "Leave without saving?",
    leaveText: "Your note is not saved.",
    stay: "Keep editing",
    leave: "Leave",
    notFound: "Opening hours has no page at this address.",
    open: "Open",
    closed: "Closed",
    days: { one: "{count} open day", other: "{count} open days" },
  },
  nb: {
    title: "Åpningstider",
    week: "Den vanlige uken",
    openWeek: "Åpne den vanlige uken",
    openDays: "Vis bare åpne dager",
    allDays: "Vis alle dager",
    articles: "Artikler",
    loading: "Laster…",
    empty: "Ingen artikler ennå.",
    note: "Notat",
    leaveTitle: "Forlate uten å lagre?",
    leaveText: "Notatet ditt er ikke lagret.",
    stay: "Fortsett å redigere",
    leave: "Forlat",
    notFound: "Åpningstider har ingen side på denne adressen.",
    open: "Åpent",
    closed: "Stengt",
    days: { one: "{count} åpen dag", other: "{count} åpne dager" },
  },
} as const;

// 1 January 2024 was a Monday.
const WEEK = [
  { date: new Date(Date.UTC(2024, 0, 1)), open: true },
  { date: new Date(Date.UTC(2024, 0, 2)), open: true },
  { date: new Date(Date.UTC(2024, 0, 3)), open: true },
  { date: new Date(Date.UTC(2024, 0, 4)), open: true },
  { date: new Date(Date.UTC(2024, 0, 5)), open: true },
  { date: new Date(Date.UTC(2024, 0, 6)), open: false },
  { date: new Date(Date.UTC(2024, 0, 7)), open: false },
];

function makeQueryClient() {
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

export function OpeningHoursSection(props: SectionProps) {
  const [client] = useState(makeQueryClient);
  return (
    <QueryClientProvider client={client}>
      <Pages {...props} />
    </QueryClientProvider>
  );
}

function Pages({ path, search }: SectionProps) {
  if (path.length === 0) return <Overview />;
  if (path.length === 1 && path[0] === "week") return <UsualWeek openOnly={search["open"] === "true"} />;
  return <MissingPage />;
}

function Tabs() {
  const t = useMessages(messages);
  return (
    <SectionTabs
      label={t("title")}
      tabs={[
        { label: t("title"), path: [] },
        { label: t("week"), path: ["week"] },
      ]}
    />
  );
}

function Overview() {
  const t = useMessages(messages);
  const navigate = useSectionNavigate();
  const api = useAuthoring();
  const articles = useQuery({
    queryKey: ["opening-hours", "articles"],
    queryFn: () => api.call("entries.find", { type: ["article"], limit: 5 }),
  });
  return (
    <DocumentPage title={t("title")}>
      <Tabs />
      <DocumentPart title={t("week")}>
        <Button variant="primary" onPress={() => navigate(["week"], { open: "true" })}>
          {t("openWeek")}
        </Button>
      </DocumentPart>
      <DocumentPart title={t("articles")}>
        {articles.isPending ? (
          <Loading label={t("loading")} />
        ) : articles.isError ? (
          <ProblemNotice error={articles.error} />
        ) : articles.data.items.length === 0 ? (
          <p>{t("empty")}</p>
        ) : (
          <ul className={styles.list}>
            {articles.data.items.map((item) => (
              <li key={item.id}>
                <EntryLink id={item.id}>{item.title || item.id}</EntryLink>
              </li>
            ))}
          </ul>
        )}
      </DocumentPart>
    </DocumentPage>
  );
}

function UsualWeek({ openOnly }: { openOnly: boolean }) {
  const t = useMessages(messages);
  const language = useAdminLanguage();
  const weekday = new Intl.DateTimeFormat(language, { weekday: "long", timeZone: "UTC" });
  const [note, setNote] = useState("");
  useLeaveQuestion(note.length > 0, {
    title: t("leaveTitle"),
    text: t("leaveText"),
    stay: t("stay"),
    leave: t("leave"),
  });
  const openDays = WEEK.filter((day) => day.open);
  const days = openOnly ? openDays : WEEK;
  return (
    <DocumentPage title={t("week")}>
      <Tabs />
      <DocumentPart title={t("week")}>
        <p>{t("days", { count: openDays.length })}</p>
        <ul className={styles.list}>
          {days.map((day) => (
            <li key={day.date.toISOString()} className={styles.day}>
              {weekday.format(day.date)}: {t(day.open ? "open" : "closed")}
            </li>
          ))}
        </ul>
        <TextAreaField label={t("note")} value={note} onChange={setNote} rows={2} />
        <SectionLink path={["week"]} search={openOnly ? {} : { open: "true" }} className={styles.link}>
          {t(openOnly ? "allDays" : "openDays")}
        </SectionLink>
      </DocumentPart>
    </DocumentPage>
  );
}

function MissingPage() {
  const t = useMessages(messages);
  return (
    <DocumentPage title={t("title")} description={t("notFound")}>
      <Tabs />
    </DocumentPage>
  );
}
```

In `admin/src/Section.module.css`:

```css
.list {
  display: grid;
  gap: var(--space-2);
  margin: 0;
  padding: 0;
  list-style: none;
}
.day::first-letter {
  text-transform: uppercase;
}
.link {
  color: var(--accent);
}
```

`OpeningHoursSection` is the only component the extension exports. The admin gives it `path` and `search`, and `Pages` chooses what to draw: the overview at `/admin/opening-hours` and the usual week at `/admin/opening-hours/week`.

- `SectionTabs` draws the two tabs. `path: []` is the section's first page, and the current tab follows the address.
- `Overview` reads article entries with `useAuthoring()` and React Query. `EntryLink` opens an entry's page in the admin. The button uses `useSectionNavigate()` to go to the week with `?open=true`.
- `UsualWeek` reads `search["open"]`. The `SectionLink` changes the search on the same path, so the page stays and only the filter changes. `Intl.DateTimeFormat` with `useAdminLanguage()` writes the day names, and `useMessages` writes the texts and the plural.
- The note is unsaved work, so `useLeaveQuestion` asks before the person leaves it.
- `Section.module.css` is a CSS module. It uses the admin's custom properties so light and dark mode follow.

## 3. Build and embed it

Build the section with the class library, and embed the files it makes. In a project made from the template, add the version to `Directory.Packages.props` unless it is there already:

```xml
<PackageVersion Include="Aronia.AspNetCore" Version="$(AroniaVersion)" />
```

In a project without central package versions, put `Version` on the `PackageReference` instead. In `Example.OpeningHours.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <DefaultItemExcludes>$(DefaultItemExcludes);admin/**</DefaultItemExcludes>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Aronia.AspNetCore" />
  </ItemGroup>
  <Target Name="BuildSection" BeforeTargets="AssignTargetPaths" Condition="'$(DesignTimeBuild)' != 'true'">
    <Exec Command="npm ci" WorkingDirectory="admin" Condition="!Exists('admin/node_modules')" />
    <Exec Command="npm run build" WorkingDirectory="admin" />
    <ItemGroup>
      <SectionFile Include="admin/dist/**" />
      <EmbeddedResource Include="@(SectionFile)" LogicalName="opening-hours/%(SectionFile.RecursiveDir)%(SectionFile.Filename)%(SectionFile.Extension)" WithCulture="false" />
    </ItemGroup>
  </Target>
</Project>
```

The logical name starts with `opening-hours/`, the prefix given to `Files` in the registration. The build output's `extension.json` must be at the root of that prefix.

## 4. Register it on the host

In `OpeningHoursExtensions.cs`, the registration you wrote in step 1 returns the builder. Reference the class library from the host, and call the method beside `AddAdmin()`:

```csharp
using Example.OpeningHours;

builder.AddAronia(cms => cms
    // …
    .AddAdmin()
    .AddOpeningHours());
```

Without `AddAdmin()`, the registration does nothing.

## Addresses inside the section

`SectionProps` gives the component the address after the section's name:

| Address | `path` | `search` |
|---|---|---|
| `/admin/opening-hours` | `[]` | `{}` |
| `/admin/opening-hours/week` | `["week"]` | `{}` |
| `/admin/opening-hours/week?open=true` | `["week"]` | `{ open: "true" }` |
| `/admin/opening-hours/my%20page?tag=a&tag=b` | `["my page"]` | `{ tag: '["a","b"]' }` |

`path` holds the decoded segments, and `search` holds each value as text. `?page=2` gives `"2"`, not a number, and a key written twice gives its values as a JSON list. A section that only changes its path or search stays mounted, so state in the component is kept while the person moves between its pages.

- `SectionLink` links to a `path` and `search` inside the same section. Its `path` defaults to `[]` and its `search` to `{}`. Without `variant` it is a plain link. With `variant` (`primary`, `secondary`, `danger`, or `quiet`) it has the button look, with `size` `md` or `sm`, `icon` before the words, and `tip` as a tooltip. A link with only an icon needs `tip` or `aria-label`. A path segment that is `.` or `..`, or that contains `/` or `\`, throws.
- `useSectionNavigate()` returns `(path, search) => void` for the same move from code, such as after a save. The section host holds the target, so the component that called it may unmount.
- `EntryLink` opens an entry's page in the admin. It takes the entry's `id` and an optional `locale` and `changeset`, plus the same look props as `SectionLink`.

## Read data, ask before leaving, and translate

`useAuthoring()` returns the Authoring API client at the Authoring API's version, so `api.call(operation, input)` can do everything the signed-in person may do. The type of each call comes from the operation catalog. `useMe()` returns the signed-in person as an actor, or `null` while the admin reads them, and `useActorName()` names an actor in the admin's language.

React Query is not shared with the admin: install `@tanstack/react-query` in the extension's npm project and wrap the section in `QueryClientProvider`, as the example does. Vite bundles it into the extension. Give the queries the admin's habits, and do not retry a signed-out call: set `retry: (failureCount, error) => !isSignInRequired(error) && failureCount < 1`.

Writes that publish, destroy, or reach outside Aronia need a dry run and its confirm token. `dryRun(api, operation, input)` runs the call and returns `{ result, token }`, `confirmed(token)` gives the options for the real call, and `dryRunOutdated(error)` is true when the dry run no longer matches the state. The [admin extensions reference](aronia:$js-admin-extensions#dry-runs-and-confirm-tokens) has the helpers and an example, and [Dry runs and confirm tokens](aronia:$authoring-api#dry-runs-and-confirm-tokens) has the rules.

`useMessages(messages)` returns `t(key, params)`. English is required, and a language without a text shows English. Keep the catalog in a variable with `as const` so TypeScript checks keys and placeholders. Numbers in `params` are written in the admin's language. A plural message uses the forms `zero`, `one`, `two`, `few`, `many`, and `other` (required) and picks one with `Intl.PluralRules` from the `count` number:

```tsx
import { useMessages } from "@aronia-cms/admin-extensions";

const messages = {
  en: { days: { one: "{count} open day", other: "{count} open days" } },
  nb: { days: { one: "{count} åpen dag", other: "{count} åpne dager" } },
} as const;

function OpenDays({ count }: { count: number }) {
  const t = useMessages(messages);
  return <p>{t("days", { count })}</p>;
}
```

`useFormats()` gives `dateTime`, `relative`, `day`, `number`, and `languageName`, all in the admin's UI language. `useAdminLanguage()` returns the language code for any other formatting, such as `Intl.DateTimeFormat`.

`useLeaveQuestion(unsaved, texts)` asks in the admin's dialog before the person leaves unsaved work, and asks the browser on closing or reloading the tab. `texts` has `title`, `text`, `stay`, and `leave`. A change of search alone does not ask. The example calls it with `note.length > 0`; without unsaved work, it does nothing.

## The public components and hooks

These are the components and hooks an extension's section draws with. The [reference](aronia:$js-admin-extensions) has their props and behavior.

| Name | For |
|---|---|
| `DocumentPage` | The page: its heading, its place in the trail, its description, badge, tools, main action, and body. |
| `DocumentPart` | One part of the page in a card, with a title, description, badge, tools, and optional bare layout. |
| `EmptyDocument` | What a page says when it has nothing to show. |
| `SectionTabs` | The section's tabs, linked inside the section and current by the address. |
| `SectionLink` | A link to a path and search inside the section. |
| `useSectionNavigate` | A function that goes to a path and search inside the section. |
| `EntryLink` | A link to an entry's page in the admin, with an optional locale and changeset. |
| `NotFound` | The admin's page not found. |
| `Loading` | A quiet loading line with a label. |
| `ProblemNotice` | An error drawn as the admin draws a problem, with what to do under it. |
| `Badge` | A small label with a tone: `neutral`, `accent`, `changeset`, `success`, `warning`, or `danger`. |
| `Icon` | One of the admin's icons, by the same name a section's `Icon` takes. |
| `SiteName` | A site's name with its mark. |
| `Toast` | The admin's toast, announced once it is drawn. |
| `Button` | The admin's button, with `onPress`, `variant`, `size`, `icon`, `tip`, `isDisabled`, and `isPending`. |
| `TextInputField`, `TextAreaField`, `SelectField`, `CheckboxField`, `TimeField`, `FieldProblems` | The admin's form controls and the core's problems under a field. |
| `Notice` | The admin's notice, with a `tone` of `success`, `warning`, `danger`, or `info`. |
| `Dialog`, `Drawer` | The admin's dialog and drawer, drawn while they are mounted. |
| `useAuthoring` | The Authoring API client for the signed-in person. |
| `useMe`, `useActorName` | The signed-in person and the admin's names for actors. |
| `useMessages` | `t(key, params)` from your message catalogs, in the admin's language. |
| `useFormats` | Dates, relative times, days, numbers, and language names in the admin's language. |
| `useAdminLanguage` | The admin's language code, such as `en` or `nb`. |
| `useLeaveQuestion` | Ask before leaving unsaved work. |
| `isSignInRequired` | Whether a call failed because the person is signed out, for React Query's `retry`. |
| `dryRun`, `confirmed`, `dryRunOutdated` | Run a write as a dry run, use its confirm token, and detect an outdated one. |
| `isAroniaError` | The admin's check for an `AroniaError` by code. Import it here, never from `@aronia-cms/client`. |

## Styling

Import a CSS module for the extension's styles. TypeScript needs `"types": ["vite/client"]` in `tsconfig.json` to read `.module.css` imports. The admin's content security policy allows no `style` attributes, no inline `<style>`, and no requests to other origins: style with classes, and call another service through an endpoint on your host.

Use the admin's public custom properties, which follow light and dark mode: `--text`, `--text-2`, `--text-3`, `--surface`, `--surface-2`, `--surface-3`, `--border`, `--border-strong`, `--control-border`, `--hover`, `--accent`, `--accent-soft`, `--accent-soft-text`, `--attn` (a warning), `--focus`, `--danger`, `--success`, `--radius`, `--radius-sm`, `--radius-lg`, `--text-xs`, `--text-sm`, `--text-base`, `--text-md`, `--text-xl`, `--weight-medium`, `--weight-semibold`, `--weight-bold`, `--space-1` to `--space-5`, and `--shadow`.

An editor is as wide as its form, which can be 320 px: use container queries. A section's page also has to fit a phone.

## What the person sees while it loads and when it fails

While the section's script loads, the admin shows the section's title as the page heading and focuses it. After 400 ms it also shows a quiet loading line. When your page draws, the admin moves focus to its `h1` unless the person moved the focus meanwhile, so start every page with `DocumentPage` or an `h1`.

A section has no built-in page to fall back to. When it fails, the admin shows a failure page, and the technical reason goes only to the browser's console:

| What happened | What the person sees | What they can do |
|---|---|---|
| The script failed to load, took more than 10 seconds, or still failed after the admin's one automatic reload | **Couldn't load this section**: "The CMS may have been updated since you opened this tab, or it can't be reached right now. Reload to try again. If that doesn't help, tell an administrator." | **Reload**, and **Go to {section title}** on a page other than the first |
| The section threw while drawing or in an effect | **This section stopped working**: "Changes you hadn't saved here may be lost. Reload to open it again. If it keeps happening, tell an administrator what you were doing." | **Reload**, and **Go to {section title}** on a page other than the first |
| The script was built for another API version | **This section can't be opened**: "It was made for another version of the CMS, and reloading won't help. Ask an administrator to update it." | Nothing |
| The host declared a section that the script does not export | **This section can't be opened**: "It isn't set up correctly, and reloading won't help. Tell an administrator." | Nothing |
| The section is not registered, or the person lacks its operations | The admin's **Page not found** | Nothing |

A missing script after an upgrade makes the admin reload itself once for that build before it gives up. A throw in an event handler goes only to the console and leaves the page as it is.

## Check that it worked

Start the host and open `/admin`.

1. **Opening hours** appears in the panel's foot before Statistics, with the clock icon when the foot has fewer than four sections. Open it.
2. The overview shows the tabs and the articles, or the text **No articles yet.**
3. Click **The usual week**. The address is `/admin/opening-hours/week`. Click **Show open days only**: the address gains `?open=true` and the list keeps only the open days.
4. Type in the note and click **Opening hours** in the panel or the other tab. The admin asks before leaving unsaved work, and **Keep editing** stays on the page.
5. When a section fails, the admin shows a failure page with **Reload** instead of a blank page, and the reason is in the browser's console.

For a complete extension with an editor and a section together, see `samples/Example.OpeningHoursEditor` in the Aronia repository. To share a section with other sites, pack the class library as a NuGet package. Tell its users that the script [can do everything the signed-in person may](aronia:$content-model#editors-of-your-own).
