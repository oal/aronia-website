The front end has one catch-all route, `web/src/pages/[...path].astro`. It asks the Query API what lives at the requested path, and renders the template for that entry's type. In short:

```astro
---
import { resolvePage } from "@aronia-cms/astro";
const result = await resolvePage(Astro);
if (result.kind !== "page") return result.response;   // a redirect or a 404
---
<PageTemplate templates={templates} page={result.page} />
```

## A template per page type

Templates are registered per type in `web/src/templates/index.ts`. Once you add a page type to the C# model, the registry is a type error until the new type has a template. See it for yourself:

```sh
cd web && npm run typecheck
```

Then add the post to the registry:

```ts
import PostTemplate from "./PostTemplate.astro";

export const templates = defineTemplates<Schema>()({
  page: { component: PageTemplate, head: (entry) => ({ description: entry.fields.summary }) },
  post: { component: PostTemplate },
});
```

Inside a template, `entry.fields` is typed from the model. A `DateOnly` arrives as an ISO date string, rich text as a typed document, and a reference as a stub with its title and URL. Save this as `web/src/templates/PostTemplate.astro`:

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

Open `http://localhost:5181/hello` to see the post, and run `npm run typecheck` again: it passes.

## Publishing refreshes the page

Pages are cached by the cache tags of what they read. When something is published, the host posts a signed webhook to the front end, and only the pages that read what changed are rendered again.

In the next part, an agent changes the post.
