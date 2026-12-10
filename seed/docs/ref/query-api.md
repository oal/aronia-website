The Query API serves published content under `/api/query/v1`. No token is needed for published content; a preview token (`arp_…`) reads a stack of changesets over it.

## Resolve a path

A page render is one call: resolve a path to whatever lives there, a page or a redirect.

```http
GET /api/query/v1/sites/main/resolve?path=/blog
```

The result is the entry, its route, and its breadcrumbs (the ancestors, root first). A redirect is returned, not followed: the front end owns the response.

## Listings

Lists are queries with `where`, `sort` and `select`:

```http
GET /api/query/v1/sites/main/entries/post?sort=-publishedOn&limit=3&select=heading,summary,publishedOn,authors(name)
```

`where` takes a type's `[Filterable]` fields and the system fields (`parent`, `ancestor`, `locale`, `publishedAt` and the other timestamps), with `and`, `or` and `not`. `sort` takes `[Sortable]` fields, a leading `-` for descending. A page holds at most 500 items, and `next` is the cursor for the next one.

## Select

`select` decides the shape: referenced entries are expanded where you name their fields, and image presets are requested inline (`hero:card`). Fields you don't name aren't sent.

## Trees

`GET /api/query/v1/sites/main/tree?root=<id>&depth=2` walks the page tree depth first, each page with its `depth` and `hasChildren`. The client's `cms.tree` pages through it and nests the result.

## Batch

`batch` runs several queries in one round trip, and is cacheable over GET. It suits a layout that needs the menu, the settings and the page at once.

## Caching

Every response carries cache tags, and a publish purges exactly the pages that read what changed.
