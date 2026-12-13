The Query API serves published content under `/api/query/v1`. Published reads require no authentication token. Passing a preview token (`arp_…`) overlays a [changeset](aronia:$changesets) or changeset stack on top of published content.

## Resolve a path

Rendering a page takes a single call that resolves a URL path to either a page or a [redirect](aronia:$routes):

```http
GET /api/query/v1/sites/main/resolve?path=/blog
```

The response includes the resolved entry, its route metadata, and its breadcrumbs (ancestors ordered from root downward). Redirects are returned as data rather than followed via HTTP, leaving the front end in control of the response.

## Listings

Collection listings support `where`, `sort`, and `select` parameters:

```http
GET /api/query/v1/sites/main/entries/post?sort=-publishedOn&limit=3&select=heading,summary,publishedOn,authors(name)
```

- `where` filters on a type's [`[Filterable]`](aronia:$content-model) fields and built-in system fields (`parent`, `ancestor`, `locale`, `publishedAt`, and other timestamps), supporting `and`, `or`, and `not` combinators.
- `sort` orders by `[Sortable]` fields, using a leading `-` for descending order.
- Each page returns up to 500 items, with `next` supplying the cursor for the next page.

## Field selection (`select`)

`select` controls the exact response shape. Referenced entries expand inline where you specify their nested fields, and image presets can be requested inline (`hero:card`). Unselected fields are omitted from the payload.

## Trees

`GET /api/query/v1/sites/main/tree?root=<id>&depth=2` traverses the page tree depth-first, annotating each page with `depth` and `hasChildren`. The JavaScript client's `cms.tree` pages through the response and assembles a nested tree structure.

## Batching

`batch` executes multiple queries in a single round trip and remains cacheable over HTTP GET. Use it for layouts that need navigation menus, site settings, and the active page together.

## Caching

Every response emits cache tags for the entries and queries it touched, so publishing purges only the pages affected by that change (see [Front ends](aronia:$front-ends)).
