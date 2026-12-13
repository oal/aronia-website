The Astro front end uses a single catch-all route at `web/src/pages/[...path].astro`. It asks the [Query API](aronia:$query-api) what lives at the requested URL and renders the template registered for that content type:

```astro
---
import { resolvePage } from "@aronia-cms/astro";
const result = await resolvePage(Astro);
if (result.kind !== "page") return result.response;   // a redirect or a 404
---
<PageTemplate templates={templates} page={result.page} />
```

## Register a template per page type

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

Inside a template, `entry.fields` is fully typed from your C# model. A `DateOnly` arrives as an ISO date string, rich text arrives as a typed document, and references arrive as stubs with their title and URL. Save the template at `web/src/templates/PostTemplate.astro`:

```astro
---
import RichText from "@aronia-cms/astro/RichText.astro";
import type { TemplateProps } from "@aronia-cms/astro";
import type { Schema } from "../aronia.gen";

type Props = TemplateProps<Schema, "post">;
const { entry } = Astro.props;
---
<article>
  <h1>{entry.fields.heading}</h1>
  <time datetime={entry.fields.publishedOn}>{entry.fields.publishedOn}</time>
  <RichText value={entry.fields.body} />
</article>
```

Open `http://localhost:5181/hello` to see your post rendered, then run `npm run typecheck` again. It passes cleanly.

## Tag-based cache invalidation

Rendered pages are cached using cache tags for every entry they read. When content is published, the host sends a signed webhook to the front end so only the pages affected by that publish are re-rendered. [Front ends](aronia:$front-ends) covers caching and revalidation in depth.

Next, you will [have a coding agent revise the post](aronia:$let-an-agent-draft).
