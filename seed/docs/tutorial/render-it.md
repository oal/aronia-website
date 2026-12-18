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
if (result.kind !== "page") return result.response;   // redirect, 404, or members-only refusal (401/403)
---
<PageTemplate templates={templates} page={result.page} />
```
:::

:::variant{for=razor}
With Razor, you don't write any routes. For every request, the host resolves the URL and renders the matching `PageTemplate<T>` component inside `App.razor` and the layout in `Example.Cms/Layouts/`.
:::

## Register a template per page type

:::variant{for=tanstack}
Templates are mapped to page types in `web/src/templates/index.ts`. As soon as you add a page type to the C# model, TypeScript flags the template registry with a compile error until you provide a template for it. Run typecheck to see it in action:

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
Templates are mapped to page types in `web/src/templates/index.ts`. As soon as you add a page type to the C# model, TypeScript flags the template registry with a compile error until you provide a template for it. Run typecheck to see it in action:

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
You already have: the stub from the previous part inherits `PageTemplate<BlogPost>`, which registers it automatically. The `ARN0034` build check catches missing templates, just like TypeScript's typecheck does for headless front ends.
:::

## Write the template

:::variant{for=tanstack}
Inside a template, `entry.fields` is fully typed from your C# model. A `DateOnly` arrives as an ISO date string, rich text arrives as a typed document, and references arrive as stubs with their title and URL. `useEditable` marks fields so that clicking them in the admin's preview opens them in the editor. Save the template at `web/src/templates/PostTemplate.tsx`:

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

Open `http://localhost:5181/hello` to see your post rendered, then run `npm run typecheck` again. It passes cleanly.
:::

:::variant{for=astro}
Inside a template, `entry.fields` is typed from your C# model: a `DateOnly` arrives as an ISO date string, rich text arrives as a typed document, and references arrive as stubs with their title and URL. Pass `Astro.locals.aronia.preview` to `editableFor` so clicking fields in the admin's preview opens them in the editor. Save the template at `web/src/templates/PostTemplate.astro`:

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
Inside a template, `Entry` is your C# record itself: `Entry.PublishedOn` is a `DateOnly` and `Entry.Body` is `RichText`, with no codegen in between. `Edit(...)` marks a field so that clicking it in the admin's preview opens it in the editor. Replace the stub in `Example.Cms/Templates/PostTemplate.razor`:

```razor
@inherits PageTemplate<BlogPost>

<PageHead />
<article>
    <h1 @attributes="Edit(p => p.Heading)">@Entry.Heading</h1>
    <time datetime="@Entry.PublishedOn.ToString("yyyy-MM-dd")">@Entry.PublishedOn.ToString("d MMMM yyyy")</time>
    <RichTextView Value="Entry.Body" Field="@nameof(Entry.Body)" Class="body" />
</article>
```

`PageHead` writes the page's title and SEO tags into the document's head. Open `http://localhost:5180/hello` to see your post rendered.
:::

## After a publish

:::variant{for=headless}
Rendered pages are cached using cache tags for every entry they read. When content is published, the host sends a signed webhook to the front end so only the pages affected by that publish are re-rendered. [Headless front ends](aronia:$headless) covers caching and revalidation in depth.
:::

:::variant{for=razor}
The host renders each page directly from published content on request, so published changes appear immediately with no separate front end to notify.
:::

Next, you will [have a coding agent revise the post](aronia:$let-an-agent-draft).
