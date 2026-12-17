Published content is public by default: anyone can read it on the [Query API](aronia:$query-api) and on the site. To keep some of it for signed-in visitors, or for groups of them such as members or staff, give entries a visibility. The Query API then excludes restricted content for readers who can't access it, across every read path: REST, batches, GraphQL, search, trees, routes, and typed reads in .NET.

Visibility controls who can read *published* content on the site. It doesn't change who can edit it; that is handled by [permissions](aronia:$permissions). Drafts are never public either way: only a preview token reads them.

## Who may read an entry

An entry's own visibility is one of:

| Visibility | Who can read it |
|---|---|
| `public` | Everyone. The default. |
| `signedIn` | Any signed-in visitor, whatever their groups. |
| One or more groups, such as `members` or `members`, `staff` | A signed-in visitor in at least one of the groups. |

`public` can't be combined with anything else, and `signedIn` with a group is the same as `signedIn`, since a visitor in a group is signed in.

An entry's *effective* visibility, which is what readers are checked against, adds two things to its own:

- **Its type's minimum.** `[Visibility]` on a content type sets the least restricted visibility its entries can have. An entry can narrow it, never widen it.
- **Its ancestors.** A tree page must admit a reader at every level: its own visibility, and every page above it. A page created under a members-only section is members-only without anyone setting it, and a page can never be more public than its parent. Entries outside the tree, such as a collection mounted on a page or shared entries, don't inherit.

For example, a page set to `staff` under a section set to `members` can be read only by a visitor in both groups. In the Authoring API, `sys.visibility` is an entry's own visibility as a list of names (`["members", "staff"]`), and `sys.effectiveVisibility` its effective visibility as a list of requirements that must all hold, each a list of names any of which admits a reader (`[["members"], ["staff"]]`).

## Declaring groups and minimums

Groups are declared in the model assembly, once each:

```csharp
[assembly: VisibilityGroup("members", Label = "Members", Description = "Paying subscribers")]
[assembly: VisibilityGroup("staff", Label = "Staff")]
```

A group name starts with a lowercase letter and holds letters, digits, and hyphens; `public`, `signedIn`, and `nobody` are reserved. The schema manifest records the groups, and read tokens, the visitor header, and Razor's visitor groups are checked against them.

To make every entry of a type at least as restricted as a group, put `[Visibility]` on the type. It takes `Visibility.SignedIn` or declared groups:

```csharp
[Page("report")]
[Visibility("members")]
public sealed partial record Report : IPage<Report>
{
    // ...
}
```

[Field types and attributes](aronia:$field-types) lists where each attribute can go and the build errors (`ARN0036`) for a wrong one.

## Setting an entry's visibility

Editors set visibility in the admin: the editor's Details tab shows who can read the entry (its own visibility, its type's minimum, and what it inherits and from which page), and **Change…** picks everyone, signed-in visitors, or some of the model's groups. An asset's visibility is set the same way, from its card in the media library. The tree marks restricted pages with a lock.

Everywhere else it is the `entries.setVisibility` operation, which takes the entry and a list of names: `["public"]`, `["signedIn"]`, or groups. From the CLI, run it by name:

```sh
dotnet aronia op entries.setVisibility entry=0195f3a2-5b1c-7d2e-8f3a-4b5c6d7e8f90 visibility=members,staff --dry-run
```

Agents call the MCP tool `set_entry_visibility`. `entries.create` takes a `visibility` too, and so do a [plan](aronia:$plans)'s `create` and `set` steps (`visibility: [members]`).

A visibility change is drafted like a move:

- **In a changeset** (or by an agent, in its own changeset) the change is recorded there, reviewed with the rest, and applies when the changeset publishes. Changeset review shows it as its own row, and highlights a widening.
- **In the shared draft** a change to a live entry applies on the site at once, through publishing, so it purges the cache like a publish. An entry that isn't live takes it when it first publishes.

The dry run lists the pages whose effective visibility changes: the entry and the pages under it. Narrowing applies without extra confirmation. **Widening**, which lets anyone read something they couldn't before, needs the dry run's confirm token. Moving a page under a more public parent widens it too, so `entries.move` lists the same pages and requires confirmation the same way.

Changing visibility needs the permission `content.visibility`. The built-in `editor` and `admin` roles have it, `author` and `viewer` don't. The `content:write` scope covers it, so an agent can propose a change in its changeset for a person to review. Without the permission, the admin shows the visibility read-only. A [limited grant](aronia:$permissions) gives `content.visibility` only where its limits reach, and a widening needs it where the page will be after the publish.

Publishing checks one more rule: a required reference's target must be readable by everyone who can read the entry that refers to it. Publishing an entry with a required reference to a more restricted entry, or narrowing an entry that live entries require, is refused as `validation`/`referenceRestricted`. Optional references are allowed, and read as `null` for readers who can't see the target.

## Fields only some readers get

`[Visibility]` on a field of an entry type restricts that field only. A reader without access gets the entry without the field: it is omitted, never `null`, so a hidden field can't be mistaken for an empty one. Use `Visibility.Nobody` for a field that is for authoring only and never reaches the Query API, not even in a preview.

```csharp
[Page("article")]
public sealed partial record Article : IPage<Article>
{
    [Title]
    public required string Heading { get; init; }

    [Visibility("members")]
    public RichText? MembersNote { get; init; }

    [Visibility(Visibility.Nobody)]
    public string? EditorNote { get; init; }
}
```

A field with a visibility must be nullable or a list, and can't be the title or a field the route uses. In typed reads it is `null` (a list empty) for a reader without access, and in the generated TypeScript and GraphQL it is optional. `where` or `sort` on it from a reader without access is refused as `usage`/`fieldHidden`. It is never indexed for search, full text or vector, whatever `[Searchable]` says, so a search can't find a public entry by a hidden value.

Field visibility is set in code only, never by editors.

## Letting readers in

The CMS doesn't sign your visitors in: your front end does, with its own accounts, and then tells the Query API which groups the visitor is in.

### Read tokens

A read token (`arr_…`) reads one site on the Query API, and includes the groups it can access. It reads `public` and `signedIn` content, and the content of its groups. Creating one needs `tokens.manage`; from the CLI, sign in with `dotnet aronia login --admin`, then:

```sh
dotnet aronia op tokens.create kind=read name=web site=main groups=members,staff
```

The secret is shown once. Keep it on the server: never send it to a browser.

### The visitor header

One read token serves every visitor. With each request, the front end sends `Aronia-Visitor-Groups` to narrow the token's access to the visitor's groups:

| Header | Reads as |
|---|---|
| `Aronia-Visitor-Groups: members, staff` | A signed-in visitor in those groups. Each must be one of the token's groups, or the request is `usage`/`badInput`: the header only ever narrows. |
| `Aronia-Visitor-Groups: signedIn` | A signed-in visitor in no group. An empty value means the same, but some HTTP clients drop empty headers. |
| `Aronia-Visitor-Groups: public` | An anonymous visitor: public content only. This also works on a private site, which needs the token. |
| No header | The token with all its groups. |

A preview token ignores the header and sees every visibility, except fields with `Visibility.Nobody`.

### Headless front ends

`@aronia-cms/client` sends the header automatically. Give a request a `visitor`, or make a client for one with `withVisitor`: a signed-in visitor is `{ groups: [...] }` (empty for one in no group), and `null` is an anonymous visitor.

```ts
const member = cms.withVisitor({ groups: ["members"] });
const anonymous = cms.withVisitor(null);
```

The header goes only with a token. Without a visitor, a client with a read token reads with all of the token's groups, so always pass one when rendering for a visitor.

The Astro and TanStack Start adapters fail closed: without a visitor, a request reads as an anonymous visitor. In Astro, give `aroniaMiddleware` a `visitor` hook that reads your own sign-in, never a request header:

```ts
import { aroniaMiddleware } from "@aronia-cms/astro";
import { cms } from "./cms";
import { memberOf } from "./members"; // your own sign-in

export const onRequest = aroniaMiddleware(cms, {
  visitor: async (context) => {
    const member = await memberOf(context.cookies);
    return member ? { groups: member.groups } : null;
  },
});
```

A signed-in visitor's requests skip the page cache and are `private`. The Astro content loader has no visitor, so it reads as an anonymous visitor and excludes members-only pages from a static build. In TanStack Start, pass `{ visitor }` to `loadPage`.

### Razor

In `Aronia.Razor`, map the request's user to groups with `RazorSiteOptions.VisitorGroups`. Return `null` for an anonymous visitor, and an empty list for one in no group. Sign visitors in with your own authentication scheme so they stay isolated from the CMS's editors:

```csharp
using Microsoft.AspNetCore.Authentication;

builder.Services.AddAuthentication().AddCookie("Visitors", cookie => cookie.LoginPath = "/sign-in");

builder.AddAronia(cms => cms
    // ...
    .AddRazorSite<App>(site =>
    {
        site.VisitorGroups = async context =>
        {
            var visitor = await context.AuthenticateAsync("Visitors");
            return visitor.Principal?.FindAll("group").Select(claim => claim.Value).ToList();
        };
        site.VisitorScheme = "Visitors";
    }));
```

The groups you return must be ones the model declares. A page read with them is never stored by a shared cache, and pages vary by `Cookie`.

## When a reader isn't admitted

Reading a restricted page directly, by path, URL, or ID, returns the problem reason `restricted`, so a front end can ask the visitor to sign in instead of showing a 404. The visitor had the URL already, so little is revealed:

- `401` with the code `unauthenticated`, for a signed-out reader (no token, or the header says `public`);
- `403` with the code `refused`, for a signed-in reader who doesn't meet the visibility requirement.

The problem's `visibility` says what the page needs, as requirements, and the response is `Cache-Control: no-store`. In GraphQL it is an error with `extensions.code: "restricted"`. A singleton the reader can't access returns `not_found`, and a fallback route or a redirect from an old path leads to the page, which then returns `restricted`.

Everywhere else restricted content is simply absent: listings, search, trees, routes, and breadcrumbs exclude it, and references to it are `null`.

In the front-end libraries:

- `@aronia-cms/client` throws a `RestrictedError` (test with `isRestrictedError`). Its `signedIn` is `false` for a `401` and `true` for a `403`, and `visibility` holds the requirements.
- Astro's `resolvePage` returns `{ kind: "restricted", error, response }`, where `response` is the bare `401` or `403`; render your own "sign in to read this" page with it.
- In .NET typed reads, resolving a path gives a `ResolvedRestricted`, with `SignedIn` and `Visibility`, and reading an entry throws the problem.
- In Razor, a restricted page responds with the `VisitorScheme`'s challenge (not signed in) or forbid (signed in), or a plain `401` or `403` without one. Set `RazorSiteOptions.OnRestricted` to render a custom page instead. The response is `private, no-store` before it runs.

## Restricted files

An asset's file follows the asset's visibility. A restricted asset's URL includes a signature, `&access=…`, that covers the file and expires at the end of the hour after the one it was read in, so a URL stays the same across reads within the hour and a leaked one stops working within two hours. Only readers who can access the asset get the signed URL; everyone else gets `null` in its place. The image helpers in `@aronia-cms/client`, the Astro components, and Razor's `<Picture>` add their parameters to the signed URL and keep it, so nothing in a front end has to sign anything.

The plain URL of a restricted file, or one with a wrong or expired signature, is refused as `refused`/`signatureRequired` (`403`), for the file and every transform of it. A signed file is served `private`.

A public asset in a members-only field is as public as the asset: make the asset restricted too.

## Search, sitemaps, and caching

- **Search.** Full-text and semantic search on the Query API return only what the reader can access. Fields with a visibility are never indexed.
- **Sitemaps.** `Aronia.Razor`'s `sitemap.xml` reads as an anonymous visitor, so it lists public pages only. Build a headless sitemap from the routes listing read the same way, with `withVisitor(null)` on a client that has a read token.
- **Caching.** Every Query API response read with a token is `Cache-Control: private`, with `Vary: Authorization` (and `Aronia-Visitor-Groups` when the request sends that header), so a shared cache never keeps it. Responses read without a token hold public content only. A visibility change purges like a publish: the entry's cache tags, its listings, the routes of the pages whose visibility changed, and the entries that reference it.
- **Webhooks** read as an authoring actor and see everything. Each entry event includes the entry's effective `visibility`, and a webhook with `visibility: public` sends only IDs for entries the public can't read. See [Webhooks](aronia:$webhooks).
- **The EF Core bridge** filters entries by visibility, but not fields. See [Query published content from EF Core](aronia:$ef-core).

## Changing the model

A [schema plan](aronia:$schema-migrations) never makes content more public without asking:

- Widening a type's `[Visibility]` minimum, or widening or removing a field's `[Visibility]`, is a **destructive** step: more readers get the content, so it applies only as destructive steps do: with `dotnet aronia schema apply --allow-destructive` in development, and outside it once a reviewer has approved the plan. Narrowing applies like any other change, though a field that narrows isn't consumer-safe, as front ends must handle it missing.
- Removing a group is refused while entries name it.
- To rename a group, keep the old name in `RenamedFrom` on the group's own attribute. The plan rewrites stored visibilities and read tokens' groups and purges the site; front ends that send the old name as a visitor's group must move to the new one.

```csharp
[assembly: VisibilityGroup("subscribers", Label = "Subscribers", RenamedFrom = ["members"])]
```
