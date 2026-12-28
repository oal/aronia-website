:::variant{for=tanstack}
The TanStack Start front end uses a single catch-all route at `web/src/routes/$.tsx`. Its loader asks the [Query API](aronia:$query-api) what lives at the requested URL, and the route renders the template registered for that content type:

```tsx
export const Route = createFileRoute("/$")({
  loader: ({ location }) => resolvePage({ data: location.pathname }),
  component: CatchAll,
});

function CatchAll() {
  const { page, preview } = Route.useLoaderData();
  return (
    <AroniaPreview session={preview}>
      <PageTemplate<Schema> templates={templates} page={page} />
    </AroniaPreview>
  );
}
```
:::

:::variant{for=astro}
The Astro front end uses a single catch-all route at `web/src/pages/[...path].astro`. It asks the [Query API](aronia:$query-api) what lives at the requested URL and renders the template registered for that content type:

```astro
---
import { resolvePage } from "@aronia-cms/astro";
const result = await resolvePage(Astro);
if (result.kind !== "page") return result.response;   // redirect, 404, 410 gone, or members-only refusal (401/403)
---
<PageTemplate templates={templates} page={result.page} />
```
:::

:::variant{for=razor}
With Razor, you don't write any routes. For every request, the host resolves the URL and renders the matching `PageTemplate<T>` component through the `<PageView>` in `App.razor`, inside the layout the template names or, by default, `MainLayout` in `Example.Cms/Layouts/`.
:::

## Register a template per page type

:::variant{for=tanstack}
Templates are mapped to page types in `web/src/templates/index.ts`. Once codegen has regenerated `web/src/aronia.gen.ts` (automatic under `aronia dev`; otherwise run `dotnet aronia codegen`), adding a page type to the C# model makes TypeScript flag the template registry with a compile error until you provide a template for it. Run typecheck to see the error:

```sh
cd web && npm run typecheck
```

Now add `post` to the registry:

```ts
import { PostTemplate } from "./PostTemplate";

export const templates = defineTemplates<Schema>()({
  page: PageTemplate,
  post: PostTemplate,
});
```
:::

:::variant{for=astro}
Templates are mapped to page types in `web/src/templates/index.ts`. Once codegen has regenerated `web/src/aronia.gen.ts` (automatic under `aronia dev`; otherwise run `dotnet aronia codegen`), adding a page type to the C# model makes TypeScript flag the template registry with a compile error until you provide a template for it. Run typecheck to see the error:

```sh
cd web && npm run typecheck
```

Now add `post` to the registry:

```ts
import PostTemplate from "./PostTemplate.astro";

export const templates = defineTemplates<Schema>()({
  page: { component: PageTemplate, head: (entry) => ({ description: entry.fields.summary }) },
  post: { component: PostTemplate },
});
```
:::

:::variant{for=razor}
You already registered the template in the previous part by inheriting `PageTemplate<BlogPost>`. The `ARN0034` warning (a build failure in this project, which treats warnings as errors) catches page types without a `PageTemplate<T>`, just as TypeScript's typecheck does for headless front ends.
:::

## Write the template

:::variant{for=tanstack}
Inside a template, `entry.fields` is fully typed from your C# model. A `DateOnly` arrives as an ISO date string, rich text arrives as a typed document, and references arrive as stubs carrying `sys.title` and `sys.url` (either may be `null`). `useEditable` marks fields so that clicking them in the admin's preview opens them in the editor. Save the template at `web/src/templates/PostTemplate.tsx`:

```tsx
import { RichText, useEditable, type TemplateProps } from "@aronia-cms/tanstack-start";
import type { Schema } from "../aronia.gen";

export function PostTemplate({ entry }: TemplateProps<Schema, "post">) {
  const { heading, publishedOn, body } = entry.fields;
  const editable = useEditable();
  return (
    <article>
      <h1 {...editable(entry, "heading")}>{heading}</h1>
      <time dateTime={publishedOn}>{publishedOn}</time>
      <RichText value={body} className="body" />
    </article>
  );
}
```

Open `http://localhost:5181/hello` to see your post rendered, then run `npm run typecheck` again. It now passes.
:::

:::variant{for=astro}
Inside a template, `entry.fields` is typed from your C# model. A `DateOnly` arrives as an ISO date string, rich text arrives as a typed document, and references arrive as stubs carrying `sys.title` and `sys.url` (either may be `null`). Pass `Astro.locals.aronia.preview` to `editableFor` so clicking fields in the admin's preview opens them in the editor. Save the template at `web/src/templates/PostTemplate.astro`:

```astro
---
import { editableFor, type TemplateProps } from "@aronia-cms/astro";
import RichText from "@aronia-cms/astro/RichText.astro";
import type { Schema } from "../aronia.gen";

type Props = TemplateProps<Schema, "post">;
const { entry } = Astro.props;
const editable = editableFor(Astro.locals.aronia.preview);
---
<article>
  <h1 {...editable(entry, "heading")}>{entry.fields.heading}</h1>
  <time datetime={entry.fields.publishedOn}>{entry.fields.publishedOn}</time>
  <RichText value={entry.fields.body} />
</article>
```

Open `http://localhost:5181/hello` to see your post rendered, then run `npm run typecheck` again.
:::

:::variant{for=razor}
Inside a template, `Entry` is your C# record itself. `Entry.PublishedOn` is a `DateOnly` and `Entry.Body` is `RichText`, with no codegen step. `Edit(...)` marks a field so that clicking it in the admin's preview opens it in the editor. Replace the stub in `Example.Cms/Templates/PostTemplate.razor`:

```razor
@using System.Globalization
@inherits PageTemplate<BlogPost>

<PageHead />
<article>
    <h1 @attributes="Edit(p => p.Heading)">@Entry.Heading</h1>
    <time datetime="@Entry.PublishedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)">@Entry.PublishedOn.ToString("d MMMM yyyy", CultureInfo.CurrentCulture)</time>
    <RichTextView Value="Entry.Body" Field="@nameof(Entry.Body)" Class="body" />
</article>
```

The title comes from the default head `PageView` renders (or pass `Title=`); a template's own `<PageHead />` only adds or changes description, SEO tags, and other head content. Open `http://localhost:5180/hello` to see your post rendered.
:::

## List related entries

:::variant{for=razor}
A template reads other entries through `Site`, the reader for the request. List the latest posts at the bottom of each post:

```razor
<section>
    <h2>Latest posts</h2>
    @foreach (var post in _latest)
    {
        <p><a href="@UrlOf(post)">@post.Entry.Heading</a></p>
    }
</section>

@code {
    private IReadOnlyList<EntryRead<BlogPost>> _latest = [];

    protected override async Task OnInitializedAsync()
    {
        _latest = await Site.Query<BlogPost>()
            .OrderByDescending(p => p.PublishedOn)
            .Take(5)
            .ToListAsync();
    }
}
```

`Site.Query<BlogPost>()` reads posts as the visitor sees them. In preview, that is the draft stack instead of only published posts, and the page's cache tags include what it read, so publishing a post purges the pages that list it. [Razor sites](aronia:$razor-sites) covers filters, projections, and search on the same reader.
:::

## After a publish

:::variant{for=headless}
In `aronia dev`, the default page cache is off, so every request renders the page again. Once `ARONIA_REVALIDATE_SECRET` is set and a `revalidate` webhook is registered, rendered pages are cached using cache tags for every entry they read, and when content is published the host sends a signed webhook to the front end so only the pages affected by that publish are purged. Purged pages re-render on their next request. [Headless front ends](aronia:$headless) explains caching and revalidation.
:::

:::variant{for=razor}
The host renders each page directly from published content on request, so published changes appear immediately with no separate front end to notify.
:::

Next, you will [have a coding agent revise the post](aronia:$let-an-agent-draft).
