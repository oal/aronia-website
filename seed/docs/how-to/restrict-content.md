Restrict an entry so only signed-in visitors, or visitors in particular groups, can read it. Then let those visitors in from your front end, with a read token and the visitor's groups. This guide covers setting an entry's visibility and admitting readers. For how visibility works, see [Members-only content](aronia:$visibility).

## What you need

- The groups you name are declared in the model assembly. See [Members-only content](aronia:$visibility) for declaring groups and type minimums.
- Changing visibility needs the permission `content.visibility`.
- Creating a read token needs `tokens.manage`.
- Your front end signs visitors in with its own accounts. The CMS does not sign your visitors in.

## Set an entry's visibility

Editors set visibility in the admin: the editor's Details tab shows who can read the entry (its own visibility, its type's minimum, and what it inherits and from which page), and **Change…** picks everyone, signed-in visitors, or some of the model's groups. An asset's visibility is set the same way, from its card in the media library. The tree marks restricted pages with a lock.

Everywhere else it is the `entries.setVisibility` operation, which takes the entry and a list of names: `["public"]`, `["signedIn"]`, or groups. From the CLI, run it by name:

```sh
dotnet aronia op entries.setVisibility entry=0195f3a2-5b1c-7d2e-8f3a-4b5c6d7e8f90 visibility=members,staff --dry-run
```

Agents call the MCP tool `set_entry_visibility`. `entries.create` takes a `visibility` too, and so do a [plan](aronia:$plans)'s `create` and `set` steps (`visibility: [members]`).

A visibility change is drafted like a move:

- **In a changeset** (or by an agent, in its own changeset) the change is recorded there, reviewed with the rest, and applies when the changeset publishes. Changeset review shows it as its own row, and highlights a widening.
- **In the shared draft** a change to a live entry applies on the site at once, through publishing, so it purges the cache like a publish. An entry that isn't live takes it when it first publishes.

The dry run lists the pages whose effective visibility changes. Those pages are the entry and the pages under it. Narrowing applies without extra confirmation. **Widening** lets anyone read something they couldn't before. Widening needs the dry run's confirm token. Moving a page under a more public parent also widens it. So `entries.move` lists the same pages. It requires confirmation the same way.

Changing visibility needs the permission `content.visibility`. The built-in `editor` and `admin` roles have it, `author` and `viewer` don't. The `content:write` scope covers it, so an agent can propose a change in its changeset for a person to review. Without the permission, the admin shows the visibility read-only. A [limited grant](aronia:$permissions) gives `content.visibility` only where its limits reach, and a widening needs it where the page will be after the publish.

### Publishing check

Publishing checks one more rule: a required reference's target must be readable by everyone who can read the entry that refers to it. Publishing an entry with a required reference to a more restricted entry, or narrowing an entry that live entries require, is refused as `validation`/`referenceRestricted`. Optional references are allowed, and read as `null` for readers who can't see the target.

## Let readers in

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

## Check it worked

1. Run the change with `--dry-run` first, and read the list of pages whose effective visibility changes.
2. In the admin, open the entry's Details tab. It shows its own visibility, its type's minimum, and what it inherits and from which page.
3. Read the entry as a visitor who is not in the group, and as a visitor who is. The first read is refused as `restricted`; see [Members-only content](aronia:$visibility) for the response. The second read returns the entry.
