Add a custom section to the admin UI from an admin extension. This guide builds an **Opening hours** section with two pages, tabs, internal navigation, and a list fetched through the Authoring API.

You need Node 22.13 or later alongside the .NET 10 SDK.

:::callout{tone=warning title="Experimental API"}
The admin extensions API may change between releases. Build against the oldest version of Aronia you support, because exports added in newer releases do not exist in older admin builds. Unlike field editors, a section has no built-in fallback: if it fails to load or throws, the admin shows an error page.
:::

## What a section is

A section adds a top-level destination in the admin's left panel with one or more custom pages rendered by your extension. Use a section when editors need a view or workflow the built-in admin does not cover, such as a cross-entry summary or a dedicated tool for a specific content type. Each extension can register at most one section, mounted under `/admin/{extension}`.

A section runs with the signed-in user's full permissions, including approving and publishing. Register only extensions you trust; extensions cannot be installed or uploaded from the admin UI.

## 1. Declare the section in C#

An admin extension is a script that your host (or a NuGet package) registers with `AddAdminExtension`. Call `.Section(...)` on the builder:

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

`opening-hours` is the extension name. It determines the section's base URL (`/admin/opening-hours`) and prefixes any field editor keys the extension registers. Extension names must start with a lowercase letter, contain only lowercase letters, digits, or hyphens, and be at most 64 characters long.

- `Title(language, text)` sets the section label for a UI language (`en`, `nb`, `da`, `sv`, `de`, or `fr`). English (`en`) is required and is used as the fallback for any language without a translation.
- `Icon(name)` sets one of the [admin icon names](aronia:$js-admin-extensions#section-icons), shown beside the section label in the panel and in Find. When the bottom of the panel has four or more sections, icons are hidden.
- `ShownFor(operations...)` lists one or more operations from the operation catalog. The section is visible only to users allowed to run at least one of them (`entries.find` shows it to anyone who can read entries).

The host validates every section declaration at startup and refuses to start if any of these are true:

- The English title is missing or empty, a title is repeated or uses an unsupported UI language, the icon is missing or unknown, or the operations list is empty or names an unknown operation.
- `.Section(...)` is called more than once on the same extension.
- The extension name is already registered (for example, `forms` is reserved by `AddForms()`), or collides with a built-in admin route (`assets`, `changesets`, `content`, `entries`, `people`, `preview`, `schema`, `settings`, `static`, `statistics`, or `system`).

Startup errors name the offending extension and what to fix.

In the admin UI, extension sections appear at the bottom of the left panel above **Statistics**, in registration order. They also appear in **Find** (`Ctrl+K`, or `⌘K` on macOS) and in the breadcrumb trail.

## 2. Write the section

Create a class library containing an `admin` folder for the extension's npm project, following the same layout as a field editor ([Give a field its own editor](aronia:$field-editor)):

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

Install the dependencies in `admin/`, matching the `@aronia-cms/*` versions to your host's Aronia version:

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

In `admin/src/index.tsx`, export the root component that renders every page in the section:

```tsx
import { defineExtension } from "@aronia-cms/admin-extensions";
import { OpeningHoursSection } from "./Section";

export default defineExtension({
  section: { component: OpeningHoursSection },
});
```

In `admin/src/Section.tsx`, route on `path` and render each view:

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

`OpeningHoursSection` is the single component the extension exports. The admin passes it `path` and `search`, and `Pages` selects which view to render: the overview at `/admin/opening-hours` or the usual week at `/admin/opening-hours/week`.

- `SectionTabs` renders the section's tabs. `path: []` points to the section's root page, and the active tab tracks the current URL.
- `Overview` queries article entries with `useAuthoring()` and React Query. `EntryLink` links to an entry's editor page in the admin, and the primary button uses `useSectionNavigate()` to open the week view with `?open=true`.
- `UsualWeek` reads `search["open"]`. `SectionLink` updates the query string on the same path without leaving the page. `Intl.DateTimeFormat` with `useAdminLanguage()` formats the weekday names, and `useMessages` handles labels and pluralization.
- `useLeaveQuestion` prompts before leaving while `note` has unsaved text.
- `Section.module.css` uses the admin's CSS custom properties so light and dark themes match automatically.

## 3. Build and embed the extension

Build the front-end bundle with the class library and embed the output as resources. In a project created from the template, add `Aronia.AspNetCore` to `Directory.Packages.props` if it is not already listed:

```xml
<PackageVersion Include="Aronia.AspNetCore" Version="$(AroniaVersion)" />
```

If you do not use central package management, specify `Version` directly on the `PackageReference`. In `Example.OpeningHours.csproj`:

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

Each embedded resource's logical name must start with `opening-hours/`, matching the prefix passed to `.Files(...)`, with `extension.json` at the root of that prefix.

## 4. Register the extension on the host

Reference the class library from your host project and call `AddOpeningHours()` beside `AddAdmin()`:

```csharp
using Example.OpeningHours;

builder.AddAronia(cms => cms
    // …
    .AddAdmin()
    .AddOpeningHours());
```

Without `AddAdmin()`, the registration has no effect.

## Routing inside a section

`SectionProps` passes the URL segments and query parameters after `/admin/{extension}`:

| URL | `path` | `search` |
|---|---|---|
| `/admin/opening-hours` | `[]` | `{}` |
| `/admin/opening-hours/week` | `["week"]` | `{}` |
| `/admin/opening-hours/week?open=true` | `["week"]` | `{ open: "true" }` |
| `/admin/opening-hours/my%20page?tag=a&tag=b` | `["my page"]` | `{ tag: '["a","b"]' }` |

`path` contains decoded path segments, and `search` stores every query parameter as a string (`?page=2` produces `"2"`, and repeated keys are JSON-encoded arrays). Navigating within the same section keeps the section component mounted so local state persists across subpages.

Use `SectionLink` for links inside the section, `useSectionNavigate()` for programmatic navigation (for example, after saving), and `EntryLink` to link to an entry in the admin. See [Routing inside a section](aronia:$js-admin-extensions#routing-inside-a-section) in the reference for all props and validation rules.

## Filter a list

Use `ListPage` instead of `DocumentPage` for a page with a list that users search or filter. The admin draws the filters in its side panel, counts the ones that are set, and adds **Clear filters**. It needs a version after `0.1.0-preview.29`.

```tsx
import { FilterChoice, ListPage, NothingMatches, useSectionNavigate, type SectionProps } from "@aronia-cms/admin-extensions";

const branches = [
  { id: "central", label: "Central", open: true },
  { id: "north", label: "North", open: false },
];

export function Branches({ path, search }: SectionProps) {
  const navigate = useSectionNavigate();
  const q = search["q"] ?? "";
  const show = search["show"] === "open" ? "open" : "all";
  const write = (nextQ: string, nextShow: "all" | "open") =>
    navigate(path, { ...(nextQ ? { q: nextQ } : {}), ...(nextShow === "open" ? { show: nextShow } : {}) }, { replace: true });
  const rows = branches.filter((branch) => (show === "all" || branch.open) && branch.label.toLowerCase().includes(q.toLowerCase()));
  return (
    <ListPage
      title="Branches"
      filters={{
        active: show === "open" ? 1 : 0,
        onClear: () => write("", "all"),
        count: { shown: rows.length },
        search: { label: "Search", value: q, onChange: (next) => write(next, show) },
        children: (
          <FilterChoice
            label="Show"
            value={show}
            onChange={(next) => write(q, next)}
            options={[
              { id: "all", label: "All" },
              { id: "open", label: "Open today" },
            ]}
          />
        ),
      }}
    >
      {rows.length === 0 ? (
        <NothingMatches icon="search" title="No branches match" />
      ) : (
        <ul>
          {rows.map((branch) => (
            <li key={branch.id}>{branch.label}</li>
          ))}
        </ul>
      )}
    </ListPage>
  );
}
```

The filters are in the URL, so they survive a reload. See [List pages](aronia:$js-admin-extensions#list-pages) in the reference for each property.

## Follow the chosen site

Ignore this part if your host has one site or your section covers them all. Otherwise, read the site switcher's choice with `useChosenSite()`, and use `useChangeCount()` to read again when content changes. Both need a version after `0.1.0-preview.29`. See [Hooks and helpers](aronia:$js-admin-extensions#hooks-and-helpers).

```tsx
import { useEffect } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Button, EntryLink, useAuthoring, useChangeCount, useChosenSite, useWorkingIn } from "@aronia-cms/admin-extensions";

export function SiteArticles() {
  const api = useAuthoring();
  const client = useQueryClient();
  const { ready, site, sites, choose } = useChosenSite();
  const { changeset } = useWorkingIn();
  const changes = useChangeCount();
  const articles = useQuery({
    queryKey: ["opening-hours", "articles", site, changeset],
    queryFn: () => api.call("entries.find", { type: ["article"], site, changeset, limit: 5 }),
    enabled: site !== null,
  });
  useEffect(() => {
    void client.invalidateQueries({ queryKey: ["opening-hours"] });
  }, [client, changes]);

  if (!ready) return null;
  if (site === null) {
    return sites.map((option) => (
      <Button key={option.id} onPress={() => choose(option.id)}>
        {option.label}
      </Button>
    ));
  }
  return articles.data?.items.map((item) => (
    <EntryLink key={item.id} id={item.id} changeset={changeset ?? undefined}>
      {item.title || item.id}
    </EntryLink>
  ));
}
```

Render the component inside your `QueryClientProvider`, and add loading and error states as in `Overview`.

`site` is `null` under **All sites**, so the example lets the user choose one. Choosing a site changes it for the whole admin in that tab.

`changeset` from `useWorkingIn()` makes the list show the changeset the user works in. Without it, the list shows the shared draft and leaves out entries created in the changeset.

The admin does not change your section's URL when the site changes. If the URL names something that belongs to one site, such as an entry, remove it yourself. See [The chosen site](aronia:$js-admin-extensions#the-chosen-site) for an example.

## Save where the user is working

A user works either in the shared draft or in a changeset. Ask `layerFor` where a change goes right before each write, and pass its answer to the operation. `useWorkingIn()` and `useRefreshAdmin()` need a version after `0.1.0-preview.29`. See [Hooks and helpers](aronia:$js-admin-extensions#hooks-and-helpers).

```tsx
import { useAuthoring, useRefreshAdmin, useWorkingIn } from "@aronia-cms/admin-extensions";

export function useCreateArticle(site: string) {
  const api = useAuthoring();
  const { layerFor } = useWorkingIn();
  const refreshAdmin = useRefreshAdmin();
  return async (heading: string) => {
    const changeset = await layerFor(null); // null: a new entry
    const created = await api.call("entries.create", {
      type: "article",
      site,
      ...(changeset ? { changeset } : { target: "shared" }),
      fields: { heading },
    });
    refreshAdmin(changeset);
    return { ...created, changeset };
  };
}
```

For an existing entry, pass its ID to `layerFor`. A changeset sent for approval takes changes only to entries already in it, so the answer can differ between entries.

Tell the user where the change goes, because a section has no **Edits go to** switch. `refreshAdmin` makes the rest of the admin show the change. See [Where edits go](aronia:$js-admin-extensions#where-edits-go) in the reference.

To let users create a page or redirect from your section, you can open the admin's own dialogs with values filled in. See [Creating entries and redirects](aronia:$js-admin-extensions#creating-entries-and-redirects).

## Data fetching, unsaved changes, and localization

`useAuthoring()` returns a typed Authoring API client running with the signed-in user's permissions. `useMe()` returns the current actor (or `null` while loading), and `useActorName()` formats an actor's display name.

The admin does not share `@tanstack/react-query` with extensions. Install it in `admin/package.json` and wrap your section in a `QueryClientProvider` so Vite bundles it. Do not retry signed-out requests: set `retry: (failureCount, error) => !isSignInRequired(error) && failureCount < 1`. Import `isAroniaError` from `@aronia-cms/admin-extensions`, never from `@aronia-cms/client`.

Destructive, publishing, or external operations require a dry run and its confirm token. Use `dryRun(api, operation, input)`, `confirmed(token)`, and `dryRunOutdated(error)`. See [Dry runs and confirm tokens](aronia:$js-admin-extensions#dry-runs-and-confirm-tokens) for an example and [Authoring API](aronia:$authoring-api#dry-runs-and-confirm-tokens) for the rules.

`useMessages(messages)` returns `t(key, params)` with English as the required base catalog (declare the object `as const` so TypeScript checks keys and `{name}` placeholders, and use `Intl.PluralRules` keys such as `one` and `other` with `count: number`). `useFormats()` provides `dateTime`, `relative`, `day`, `number`, and `languageName` in the admin UI language, and `useAdminLanguage()` returns the language code for custom `Intl` formatters. See [Translations, plurals, and dates](aronia:$js-admin-extensions#translations-plurals-and-dates).

`useLeaveQuestion(unsaved, texts)` opens the admin's confirmation dialog when navigating to another page and triggers the browser prompt on tab close or reload; query-only changes do not trigger it. See [`useLeaveQuestion`](aronia:$js-admin-extensions#useleavequestion).

For the full catalog of layout components (`DocumentPage`, `DocumentPart`, `EmptyDocument`, `SectionTabs`), UI controls (`Button`, form fields, `Dialog`, `Drawer`, `Toast`, `Notice`, `Badge`, `ProblemNotice`), hooks, and helpers, see the [Admin extensions package reference](aronia:$js-admin-extensions).

## Styling

Use CSS modules for extension styles, with `"types": ["vite/client"]` in `tsconfig.json` so TypeScript recognizes `.module.css` imports. The admin's Content Security Policy forbids inline `style` attributes, inline `<style>` tags, and cross-origin network requests: style with classes, and proxy any external service through an endpoint on your host.

Use the admin's CSS custom properties (such as `--surface`, `--text`, `--accent`, and `--space-2`) so your section follows light and dark themes, and make sure layouts work on narrow phone screens. See [Styling](aronia:$js-admin-extensions#styling) in the reference for the full list of tokens.

## Loading and error states

While a section's bundle loads, the admin renders the section title as the page heading and focuses it, adding a loading indicator after 400 ms. Once your section renders, focus moves to its `h1` unless the user has already moved focus elsewhere, so start every page with `DocumentPage` or an `h1`.

If the bundle fails to load, times out after 10 seconds, targets an incompatible API version, or throws during rendering or in an effect, the admin displays an error page (with a **Reload** action when recovery is possible) and logs technical details to the browser console. See [Loading and failure](aronia:$js-admin-extensions#loading-and-failure) in the reference for the exact states and messages.

## Check that it worked

Start the host and open `/admin`:

1. Confirm **Opening hours** appears at the bottom of the left panel above **Statistics** (with the clock icon if the footer has fewer than four sections) and open it.
2. Check that the overview renders the tabs and either the article list or **No articles yet.**
3. Click **The usual week**. The URL changes to `/admin/opening-hours/week`. Click **Show open days only**: `?open=true` is added and only open days remain in the list.
4. Type into the **Note** field and click **Opening hours** in the panel or tab bar. Confirm the leave prompt appears and **Keep editing** keeps you on the page.
5. Verify that a thrown render error shows the admin's error page with **Reload** and logs the error to the browser console.

For a complete extension combining a field editor and a section, see `samples/Example.OpeningHoursEditor` in the Aronia repository. To distribute a section across projects, pack the class library as a NuGet package and note that the script [runs with the signed-in user's full permissions](aronia:$content-model#editors-of-your-own).
