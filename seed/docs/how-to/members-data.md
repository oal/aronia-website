Let signed-in members keep data of their own, such as a list of saved articles, in your app's tables in the Aronia host. The TanStack Start front end owns sign-in and the session, calls the host's endpoints with a short-lived signed token that names the member, and gives the same session's groups to Aronia through the `visitor` hook.

The examples reuse `Article` and `MainSite` from [Query published content from EF Core](aronia:$ef-core) and the `members` group from [Restrict content](aronia:$restrict-content).

```mermaid
sequenceDiagram
    accTitle: Calls that keep a member's data
    accDescr: The browser calls a TanStack Start server function with its session. The server function signs a short-lived member token and calls the host. The host verifies the token, rate-limits by member and joins the member's rows with published articles.
    participant B as Browser
    participant F as TanStack Start server
    participant H as Aronia host

    B->>F: Call a server function (session cookie)
    F->>F: Check the session and sign a 5-minute token
    F->>H: GET or POST /api/members/saved (Bearer token)
    H->>H: Verify the token, rate-limit by member
    H-->>F: The member's rows joined with published articles
    F-->>B: Rows or a status
```

## What you need

- A host with the [EF Core bridge](aronia:$ef-core) set up and a `DbContext` of your own.
- A TanStack Start front end with sign-in of your own that keeps the member and their groups in a session.
- The `Microsoft.AspNetCore.Authentication.JwtBearer` package in the host, version 10.0.x on .NET 10.
- `jose` or another library that signs RS256 tokens in the front end.
- A read token for the site with the groups its content uses, kept on the front end's server. [Restrict content](aronia:$restrict-content) shows how to create it.

## 1. Give the host a table for the member's rows

Add an entity that names the member and links to an entry with `Ref<T>`:

```csharp
// SavedArticle.cs
using Aronia;

public sealed class SavedArticle
{
    public Guid Id { get; set; }
    public string MemberId { get; set; } = "";
    public Ref<Article> Article { get; set; } = null!;
    public DateTime SavedAt { get; set; }
}
```

Add it to your `DbContext`:

```csharp
// ShopDb.cs
public sealed class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<SavedArticle> SavedArticles => Set<SavedArticle>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("shop");
        modelBuilder.Entity<SavedArticle>(saved =>
        {
            saved.ToTable("saved_articles");
            saved.HasKey(s => s.Id);
            saved.Property(s => s.MemberId).HasMaxLength(100);
            saved.HasIndex(s => new { s.MemberId, s.Article }).IsUnique();
        });
    }
}
```

`Ref<Article>` becomes a `uuid` column on PostgreSQL and a lowercase uuid `TEXT` column on SQLite, with no foreign key into Aronia's schema. The unique index on `MemberId` and `Article` makes the database refuse a second save of the same article by the same member.

Keep `SavedAt` a UTC `DateTime` if the app runs on SQLite. SQLite cannot sort a `DateTimeOffset` column and the query fails with `NotSupportedException`. [Query published content from EF Core](aronia:$ef-core) shows how to connect the context to Aronia, on PostgreSQL and on SQLite, and how to run its migrations.

## 2. Give the visitor hook the session's groups

Your sign-in owns the session. The examples use a signed `HttpOnly` cookie named `member_session` with `SameSite=Lax` and `Secure` in production. It carries the member's id and the visibility groups the site knows:

```ts
// src/server/session.server.ts
export interface Member {
  id: string;
  groups: string[];   // ["members"] for a member, [] for a signed-in visitor in no group
}

export function readMemberSession(value: string | undefined): Member | null { /* verify your session */ }

export function cookieValue(cookieHeader: string | null, name: string): string | null {
  for (const part of (cookieHeader ?? "").split(";")) {
    const [key, ...rest] = part.trim().split("=");
    if (key === name) return rest.join("=");
  }
  return null;
}

export function memberOfRequest(request: Request): Member | null {
  return readMemberSession(cookieValue(request.headers.get("cookie"), "member_session"));
}
```

Pass the session's member to `aroniaHandler`:

```ts
// src/server.ts
import handler, { createServerEntry } from "@tanstack/react-start/server-entry";
import { aroniaHandler } from "@aronia-cms/tanstack-start/server";
import { memberOfRequest } from "./server/session.server";

const aronia = aroniaHandler({
  visitor: (request) => {
    const member = memberOfRequest(request);
    return member ? { groups: member.groups } : null;
  },
});

export default createServerEntry({ fetch: (request) => aronia(request, (r) => handler.fetch(r)) });
```

Return `{ groups: [...] }` for a signed-in visitor and `null` for a signed-out one. The hook runs once per request, before the page cache. A signed-in visitor's request neither reads from nor fills the shared page cache, and its answer is `private, max-age=0`, or `no-store` on an error. [Restrict content](aronia:$restrict-content) covers the visitor header and the adapter's options.

A request with a preview cookie still calls the hook, so its answer stays private, but a valid preview reads the preview token's stack instead of the visitor's groups. The preview token ignores `Aronia-Visitor-Groups` and sees every visibility except fields marked `Visibility.Nobody`. A visitor's groups therefore never narrow or widen a preview, and a preview never widens a published read.

## 3. Sign a short-lived token that names the member

The front end signs a token whose `sub` is the member's id. Keep the private key in the server environment only:

```ts
// src/server/members.server.ts
import { SignJWT, importPKCS8 } from "jose";

const ISSUER = "https://app.example.com";
const AUDIENCE = "https://cms.example.com";
const HOST_URL = (process.env["ARONIA_URL"] ?? "http://localhost:5180").replace(/\/$/, "");

let privateKey: Promise<CryptoKey> | null = null;

export async function memberToken(memberId: string): Promise<string> {
  const pem = process.env["MEMBERS_PRIVATE_KEY"];
  if (!pem) throw new Error("Set MEMBERS_PRIVATE_KEY to the PEM private key.");
  privateKey ??= importPKCS8(pem, "RS256");
  return new SignJWT({})
    .setProtectedHeader({ alg: "RS256" })
    .setSubject(memberId)
    .setIssuer(ISSUER)
    .setAudience(AUDIENCE)
    .setIssuedAt()
    .setExpirationTime("5m")
    .sign(await privateKey);
}

export async function callMembersApi(memberId: string, path: string, init: RequestInit = {}): Promise<Response> {
  const token = await memberToken(memberId);
  const headers = new Headers(init.headers);
  headers.set("Authorization", `Bearer ${token}`);
  return fetch(`${HOST_URL}/api/members/saved${path}`, { ...init, headers });
}
```

`setSubject` takes the member id from the session, never from request input. The token lasts five minutes and is made again for each call. The issuer and audience are fixed strings that both servers know. `MEMBERS_PRIVATE_KEY` holds the PEM private key in the front end server's environment; the host has only the public key.

Call the host from server functions that read the session first:

```ts
// src/server/members.ts
import { createServerFn } from "@tanstack/react-start";
import { getCookie } from "@tanstack/react-start/server";
import { callMembersApi } from "./members.server";
import { readMemberSession, type Member } from "./session.server";

function currentMember(): Member {
  const member = readMemberSession(getCookie("member_session"));
  if (!member) throw new Error("Sign in first.");
  return member;
}

export const getSavedArticles = createServerFn({ method: "GET" }).handler(async () => {
  const member = currentMember();
  const response = await callMembersApi(member.id, "");
  if (!response.ok) throw new Error(`The members API answered ${response.status}.`);
  return { member, saved: await response.json() };
});

export const saveArticle = createServerFn({ method: "POST" })
  .validator((data: unknown) => {
    const articleId = (data as { articleId?: unknown } | null)?.articleId;
    if (typeof articleId !== "string" || !/^[0-9a-f-]{36}$/i.test(articleId)) throw new Error("articleId must be a UUID.");
    return { articleId };
  })
  .handler(async ({ data }) => {
    const member = currentMember();
    const response = await callMembersApi(member.id, `/${data.articleId}`, { method: "POST" });
    if (!response.ok) throw new Error(`The members API answered ${response.status}.`);
    return { ok: true };
  });
```

`removeSavedArticle` is the same with `{ method: "DELETE" }` to `/${data.articleId}`. Check sign-in inside every server function that touches member data. A route's `beforeLoad` or a hidden button does not stop a direct request to the server function's URL.

## 4. Verify the token in the host

Add the `Microsoft.AspNetCore.Authentication.JwtBearer` package to the host. Register a scheme named `Members` and a policy that uses it:

```csharp
// Program.cs
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var rsa = RSA.Create();
rsa.ImportFromPem(builder.Configuration["Members:PublicKey"]
    ?? throw new InvalidOperationException("Set Members:PublicKey to the PEM public key that verifies member tokens."));

builder.Services.AddAuthentication()
    .AddJwtBearer("Members", options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = "https://app.example.com",
            ValidAudience = "https://cms.example.com",
            IssuerSigningKey = new RsaSecurityKey(rsa),
            ValidAlgorithms = ["RS256"],
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Members", policy => policy.AddAuthenticationSchemes("Members").RequireAuthenticatedUser());
```

- `ValidIssuer` and `ValidAudience` must match the token's `iss` and `aud` claims, which come from `setIssuer` and `setAudience`.
- `IssuerSigningKey` is the RSA public key from `Members:PublicKey`. Set it from user secrets or an environment variable such as `Members__PublicKey="$(cat members-public.pem)"`. The private key stays on the front end.
- ASP.NET Core checks the lifetime by default (`ValidateLifetime` and `RequireExpirationTime`). `ClockSkew` shortens the default five-minute grace to 30 seconds, so a token past its `exp` claim is refused with `401` almost immediately.
- `ValidAlgorithms` accepts only `RS256`, the algorithm the front end signs with.
- `MapInboundClaims = false` keeps the JWT's `sub` claim under that name, so `FindFirst("sub")` finds the member id.
- The policy `Members` picks the `Members` scheme for the endpoints that ask for it, and no other endpoint uses it. Add both registrations yourself: Aronia registers no default ASP.NET Core authentication scheme and does not call `AddAuthorization`. Aronia's admin sign-in uses its own session cookie (`aronia_session`) and OIDC schemes (`aronia.oidc`).

## 5. Map the endpoints

```csharp
// MemberEndpoints.cs
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Aronia;
using Aronia.EntityFrameworkCore;
using MembersSample.Model;
using Microsoft.EntityFrameworkCore;

namespace MembersSample.Cms;

public static class MemberEndpoints
{
    public static void MapMembers(this WebApplication app)
    {
        var saved = app.MapGroup("/api/members/saved").RequireAuthorization("Members").RequireRateLimiting("members");

        saved.MapGet("/", async (ClaimsPrincipal user, ShopDb db, CancellationToken ct) =>
        {
            var memberId = MemberId(user);
            var rows = await (
                from row in db.SavedArticles
                where row.MemberId == memberId
                join article in db.Published<Article>(MainSite.Definition, "en") on row.Article equals article.Id
                orderby row.SavedAt descending
                select new { row.Id, Article = row.Article.Id, Heading = article.Field(a => a.Heading), row.SavedAt }
            ).ToListAsync(ct);
            return rows;
        });

        saved.MapPost("/{id:guid}", async (Guid id, ClaimsPrincipal user, ShopDb db, CancellationToken ct) =>
        {
            var memberId = MemberId(user);
            var article = new Ref<Article>(id);
            if (!await db.Published<Article>(MainSite.Definition, "en").AnyAsync(a => a.Id == article, ct))
            {
                return Results.NotFound();
            }
            if (await db.SavedArticles.AnyAsync(s => s.MemberId == memberId && s.Article == article, ct))
            {
                return Results.NoContent();
            }
            db.SavedArticles.Add(new SavedArticle
            {
                Id = Guid.CreateVersion7(),
                MemberId = memberId,
                Article = article,
                SavedAt = DateTime.UtcNow,
            });
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Another request saved the same article first.
                db.ChangeTracker.Clear();
            }
            return Results.NoContent();
        });

        saved.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, ShopDb db, CancellationToken ct) =>
        {
            var memberId = MemberId(user);
            var article = new Ref<Article>(id);
            var deleted = await db.SavedArticles
                .Where(s => s.MemberId == memberId && s.Article == article)
                .ExecuteDeleteAsync(ct);
            return deleted == 0 ? Results.NotFound() : Results.NoContent();
        });
    }

    private static string MemberId(ClaimsPrincipal user) =>
        user.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The member token has no sub claim.");
}
```

- `MemberId` reads `sub` from the verified `ClaimsPrincipal`. The endpoints never read a member id from the URL, the query string or the body.
- The GET joins `SavedArticles` with `db.Published<Article>(MainSite.Definition, "en")` on `Article`. `Published` returns published documents only, so a row whose article is unpublished or deleted leaves the answer at once. By default it admits only public articles. For a restricted article, check the visitor's groups and pass `Reader.WithGroups(groups)`, as [Add likes and other counters](aronia:$likes-and-counters) shows.
- The POST checks `Published<Article>` first: an unknown or unpublished id answers `404`. It stores the member id from the token, a `Guid.CreateVersion7()` id and the time from the server. The `DbUpdateException` catch covers two saves of the same article racing on the unique index.
- The DELETE filters by member id and article id, so one member cannot delete another member's row.

## 6. Rate-limit each member

Aronia's built-in rate limits cover Aronia's own endpoints, not endpoints you map yourself. Register ASP.NET Core's rate limiter:

```csharp
// Program.cs
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("members", context =>
    {
        var memberId = context.User.FindFirst("sub")?.Value;
        var key = memberId is null ? $"anonymous:{context.Connection.RemoteIpAddress}" : $"member:{memberId}";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = memberId is null ? 20 : 60,
            Window = TimeSpan.FromMinutes(1),
        });
    });
});
```

Add the middleware before the endpoints, in this order:

```csharp
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapAronia();
app.MapMembers();
```

The `Members` policy authenticates the request's `Members` scheme, so `context.User` in the rate-limit partition holds the verified `sub` claim. Every request for one member shares the partition `member:<sub>`, whatever its IP address, and another member has a partition of its own. A request without a valid token is refused with `401` by the policy before it reaches the endpoint. Behind a reverse proxy, configure `Aronia:ForwardedHeaders` as [Deploy to production](aronia:$deploy) shows, so the fallback address is the client's.

## 7. Protect writes from other sites

Add TanStack Start's CSRF middleware for server functions in `src/start.ts`:

```ts
// src/start.ts
import { createCsrfMiddleware, createStart } from "@tanstack/react-start";

const csrfMiddleware = createCsrfMiddleware({
  filter: (ctx) => ctx.handlerType === "serverFn",
});

export const startInstance = createStart(() => ({
  requestMiddleware: [csrfMiddleware],
}));
```

`createCsrfMiddleware` checks `Sec-Fetch-Site` (default `same-origin`), then `Origin`, then `Referer`, on every request to a server function. A request that does not come from the site gets `403 Forbidden` before the handler runs.

Without a `src/start.ts`, TanStack Start installs the same middleware as a default. Defining `src/start.ts` replaces that default, so keep the middleware in the list.

A signed-in browser's request to a write server function also carries the session cookie. Use `createServerFn({ method: "POST" })` for writes, set the session cookie `HttpOnly`, `SameSite=Lax` or `Strict`, and `Secure` in production, and check the session inside the handler as `currentMember` does.

## 8. Handle unpublished and deleted entries

Rows in your table have no foreign key into Aronia's tables, so they stay when an article is unpublished or deleted.

The GET join with `db.Published<Article>` stops returning such a row at once, because unpublished and deleted entries have no published document. The POST check also refuses them with `404`. The member's list therefore hides the article without any cleanup.

To delete the rows as well, add an event handler:

```csharp
// PurgeSavedOnEntryRemoved.cs
using Aronia;
using Aronia.Events;
using Microsoft.EntityFrameworkCore;

namespace MembersSample.Cms;

public sealed class PurgeSavedOnEntryRemoved : IEventHandler
{
    public static EventHandlerDefinition Definition => new("members.purge-saved", ["entry.unpublished", "entry.deleted"]);

    public async Task HandleAsync(EventHandlerContext context, LoggedEvent e, CancellationToken cancellationToken)
    {
        if (e.Event.EntryId is not { } entryId)
        {
            return;
        }
        var db = context.Services.GetRequiredService<ShopDb>();
        var article = new Ref<Model.Article>(entryId);
        await db.SavedArticles.Where(s => s.Article == article).ExecuteDeleteAsync(cancellationToken);
    }
}
```

Register it with `.AddEventHandler<PurgeSavedOnEntryRemoved>()` in `AddAronia`.

The entry id is `e.Event.EntryId`. The `EntryUnpublishedPayload` and `EntryLifecyclePayload` records do not carry it. Handlers run on the worker after the write commits, at least once, as [Event handlers](aronia:$event-handlers) explains. `entry.unpublished` can fire more than once for one entry, because a publish or a takedown can unpublish parts or locales separately.

`entry.deleted` can be followed by `entry.restored` when an editor restores the entry. Deleting rows on `entry.deleted` loses them for good. If a restored article should keep its members' saved rows, keep the rows and let the join hide the article while it is gone, or mark the rows instead of deleting them.

## 9. Keep tokens and keys on the server

- Put the local session helpers, the member token signing and the CMS client in `*.server.ts` files, or import them only from server functions. TanStack Start's import protection refuses to import a `*.server.ts` file from client code.
- `MEMBERS_PRIVATE_KEY`, `SESSION_SECRET`, `ARONIA_READ_TOKEN` and `ARONIA_URL` belong in the front end's server environment. Do not prefix them with `VITE_`, and never return them from a server function or a loader.
- The host's `Members:PublicKey` is a public key. The private key and the CMS read token never go to the host's browser either.
- After a production build, check that the client bundle holds none of them:

```sh
grep -rl "BEGIN PRIVATE KEY\|arr_" dist/client
```

It prints nothing when the secrets stay on the server.

## 10. App table in the host or in the front end's own database

Both choices work for a member's data. Pick where the data lives.

In the host, as in this guide, one database holds content and app rows. The EF Core bridge joins them in one SQL statement, `Published<T>` checks existence and visibility, and event handlers react to publish, unpublish and delete. Choose this when rows refer to entries, need joins, reports or admin screens, or when several clients read the same rows. It costs one authenticated API between the front end and the host: the member token and the endpoints here.

In the front end's own database, a server function reads and writes your database next to the session. There is one session and no second API between two servers. Content is read by id through the Query API: `cms.entry(id, { type: "article" })` for one entry, or `cms.entries("article", { where: { id: { in: ids } } })` for up to 100 entries, as the [Query API](aronia:$query-api) documents.

Pass the visitor with `withRequest(cms, ...)` or `cms.withVisitor(...)` so restricted entries stay restricted and previews work. Choose this when the data is small, belongs to one member's screen, and needs no SQL join with content or content lifecycle events. Back up this database yourself: `storage.backup` copies Aronia's database only.

## 11. How to test it

Start the host with the public key and the front end with its secrets:

```sh
# host
Members__PublicKey="$(cat members-public.pem)" dotnet run --project MembersSample.Cms

# front end (a production build; the development server works the same way)
ARONIA_URL=http://localhost:5180 \
ARONIA_READ_TOKEN=arr_... \
SESSION_SECRET="$(openssl rand -hex 32)" \
MEMBERS_PRIVATE_KEY="$(cat members-private.pem)" \
pnpm start
```

Then check:

1. A request without a token is refused by the host:

    ```sh
    curl -i http://localhost:5180/api/members/saved/
    ```

    It answers `401 Unauthorized` with `WWW-Authenticate: Bearer`.

2. A token with another audience, an expired token and a malformed token also answer `401`.

3. In the front end, sign in as `member-a`, save an article and check the list. Sign in as `member-b` in another browser context: the list is empty. Each member sees only their own rows.

4. Rate limits follow the token. Brute-force one member's token, for example with a small script that signs a token for `member-a`, and send 61 GET requests within a minute. The first 60 answer `200`, the 61st answers `429`, and `member-b`'s next request still answers `200`.

5. Unpublish the saved article with `dotnet aronia unpublish <id>`. The member's list is empty, the handler deletes the row, and `POST /api/members/saved/<id>` answers `404`. Publish it again to continue.

6. Replay a POST to a server function with the member's cookie and `Origin: https://evil.example`: the front end answers `403 Forbidden`. A request with no `Origin`, `Referer` or `Sec-Fetch-Site` header also gets `403`. With `Origin: http://localhost:3000`, it reaches the function.

7. Call a protected server function without the session cookie: it fails with `Sign in first.` and returns no rows.

8. Open a preview link while signed out: the members-only fields appear, because a preview reads the preview token's stack and ignores the visitor's groups.

For automated tests, [Test your site](aronia:$testing) covers `AroniaTestHost`, event handlers and custom endpoints. Note that `AroniaTestHost` maps only `MapAronia()`, so register your endpoints as an `IAroniaEndpoints` singleton in `configure`, or start the host, to test them. [Test a front end with Playwright](aronia:$test-a-front-end) covers the browser flow with `@aronia-cms/testing`.
