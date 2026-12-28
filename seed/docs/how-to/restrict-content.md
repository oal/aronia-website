Restrict an entry so only signed-in visitors, or visitors in particular groups, can read it. Then let those visitors in from your front end, with a read token and the visitor's groups. This guide covers setting an entry's visibility and admitting readers. For how visibility works, see [Members-only content](aronia:$visibility).

## What you need

- The groups you name are declared in the model assembly. See [Members-only content](aronia:$visibility) for declaring groups and type minimums.
- Changing visibility needs the permission `content.visibility`.
- Creating a read token needs `tokens.manage`.
- Your front end signs visitors in with its own accounts. The CMS does not sign your visitors in.

## Set an entry's visibility

In the admin, open the editor's **Details** tab to see who can read the entry: its own visibility, its type's minimum, and what it inherits from ancestor pages. Select **Change…** to allow everyone, signed-in visitors, or specific groups from your model. Open an asset from its card in the media library. Set its visibility the same way in the opened entry's **Details** tab. Restricted pages show a lock icon in the page tree.

Outside the admin, use the `entries.setVisibility` operation with the entry ID and a list of targets (`["public"]`, `["signedIn"]`, or group names). From the CLI:

```sh
dotnet aronia op entries.setVisibility entry=0195f3a2-5b1c-7d2e-8f3a-4b5c6d7e8f90 visibility=members,staff --dry-run
```

Agents call the `set_entry_visibility` MCP tool. You can also pass `visibility` to `entries.create` and to `create` or `set` steps in a [plan](aronia:$plans) (`visibility: [members]`).

Visibility changes follow the same drafting rules as moves.

In a changeset (including an agent's changeset), the change is recorded in the changeset, reviewed with the other changes, and applied when the changeset publishes. Changeset review displays it as a separate row and highlights any widening.

In the shared draft, changing visibility on a live entry applies on the site immediately by publishing and purging the cache. On an entry that is not live yet, the new visibility applies when the entry first publishes.

A dry run lists the first 100 pages whose effective visibility changes (with the total in `count`). For a tree page, that list includes the entry and its placed child pages when their effective visibility changes. An entry masked by its type minimum or an ancestor may list none. Narrowing visibility applies without extra confirmation.

:::callout{tone=warning title="Widening needs the dry run's confirm token"}
**Widening** lets visitors read content they could not read before, so it requires the dry run's confirm token. Moving a *published* page under a more public parent also widens its visibility, so `entries.move` lists the affected pages and requires confirmation the same way. Moving an unpublished page just sets its drafted parent. Its visibility takes effect when it first publishes.
:::

Changing visibility requires the `content.visibility` permission. The built-in `editor` and `admin` roles have it; `author` and `viewer` do not. The `content:write` scope covers it, so an agent can propose a change in its changeset for human review. Without this permission, the admin shows visibility as read-only. A [limited grant](aronia:$permissions) gives `content.visibility` only within its scope: a visibility change checks it where the entry is, a widening move checks it under the new parent, and widening found at publish checks it at the widening entry's place after the publish.

### Publishing check

Publishing checks one more rule: a required reference's target must be readable by everyone who can read the entry that refers to it. Publishing an entry with a required reference to a more restricted entry, or narrowing an entry that live entries require, is refused as `validation`/`referenceRestricted`. Optional references are allowed, and read as `null` for readers who cannot see the target.

## Let readers in

Your front end signs visitors in with its own account system, then tells the Query API which groups each visitor belongs to.

### Read tokens

A read token (`arr_…`) reads one site on the Query API and includes the groups it can access. It can read `public` content, `signedIn` content, and content for its configured groups. Creating a read token requires `tokens.manage`. From the CLI, sign in with `dotnet aronia login --admin`, then run:

```sh
dotnet aronia op tokens.create kind=read name=web site=main groups=members,staff
```

The secret is shown once. Keep it on the server and do not send it to a browser.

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

`@aronia-cms/client` sends `Aronia-Visitor-Groups` automatically when you pass a `visitor` to a request or create a scoped client with `withVisitor`. Pass `{ groups: [...] }` for a signed-in visitor (use an empty array if they belong to no groups), or `null` for an anonymous visitor:

```ts
const member = cms.withVisitor({ groups: ["members"] });
const anonymous = cms.withVisitor(null);
```

The header is sent only when the client has a token.

:::callout{tone=warning title="Without a visitor, the token reads with all its groups"}
Without a `visitor`, a client using a read token reads with all of the token's groups, so always pass `visitor` when rendering for a visitor.
:::

The Astro and TanStack Start adapters fail closed: without a `visitor`, every client they give you reads as an anonymous visitor, including `clientForRequest` in server routes and `Astro.locals.aronia.client` on prerendered pages. To read with all of the token's groups, ask for it with `withVisitor(undefined)`.

Use the group names your model and read token use. If your sign-in provider uses other names, map them first. Reads for a visitor whose group name has a comma or space fail with an error.

In Astro, pass `aroniaMiddleware` a `visitor` hook that reads your own sign-in state instead of trusting a request header:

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

A signed-in visitor's requests skip the page cache. A cacheable answer returns `private, max-age=0`, and a non-cacheable or error answer returns `no-store` (a route's own `private`/`no-store` wins on a cacheable status). The Astro content loader has no visitor, so it reads as an anonymous visitor and excludes members-only pages from a static build.

In TanStack Start, `aroniaHandler` takes the same hook: it is asked once per request before the cache (also when a preview cookie is present; a valid preview still reads its token's stack), and a signed-in visitor's request neither reads from nor fills the shared page cache. Its final answer is `private, max-age=0` for a non-error answer unless already `private` or `no-store`; an error answer (status 400 or above except 404/410) is `no-store` unless already `no-store`. An answer to any request carrying a preview cookie is never public.

The visitor reaches `loadPage` and `withRequest` of that request unless they name one themselves; a direct call can still pass `{ visitor }`:

```ts
// src/server.ts
const aronia = aroniaHandler({
  visitor: (request) => {
    const member = memberOf(request.headers.get("cookie"));
    return member ? { groups: member.groups } : null;
  },
});
```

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

When the model declares any groups, the groups you return must be declared in the model. Otherwise only the name rule applies: 1–64 ASCII characters without spaces, `|`, `&` or `,`. Responses read with visitor groups are not stored by a shared cache, and pages vary by `Cookie`.

## Check it worked

1. Run the change with `--dry-run` first, and check the list of pages whose effective visibility changes.
2. In the admin, open the entry's **Details** tab. It shows the entry's own visibility, its type's minimum, and what it inherits and from which page.
3. Read the entry as a visitor who is not in the group, and as a visitor who is. The first read is refused as `restricted`; see [Members-only content](aronia:$visibility) for the response. The second read returns the entry.
