Likes, ratings, and similar numbers belong to an entry, but visitors change them and nobody reviews them. This guide keeps them in a table of your own beside Aronia's content, using likes on an article as the example. You add the table, an endpoint that counts a like, and a "most liked" list.

You need a host where the [EF Core bridge](aronia:$ef-core) is set up. The code uses that guide's `Article` and `MainSite`, with a `ShopDb` for this table.

## Check that it isn't content

Don't use a field on the content type for a number that visitors change. Each change to a field is a publish, which:

- stores a new version of the entry, and published versions are never removed
- purges the cached pages that show the entry or list its type
- drops the approval of an approved [changeset](aronia:$changesets) that holds the entry

A field is the right place when an editor sets the value, or when it should be reviewed, scheduled, or previewed with the rest of the entry.

To count page views, turn on [statistics](aronia:$add-statistics) instead.

## 1. Add the table

Use the entry's reference as the key, so each article has at most one row:

```csharp
using Aronia;
using Microsoft.EntityFrameworkCore;

public sealed class ArticleLikes
{
    public Ref<Article> Article { get; set; } = null!;
    public long Count { get; set; }
}

public sealed class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<ArticleLikes> Likes => Set<ArticleLikes>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("shop");
        modelBuilder.Entity<ArticleLikes>(likes =>
        {
            likes.ToTable("article_likes");
            likes.HasKey(l => l.Article);
        });
    }
}
```

All locales of an article share the row. To count per locale, add a `Locale` property and make it part of the key.

For an average rating, store the sum and the number of ratings, and divide when you read. Two visitors can then rate at the same time without overwriting each other.

Create the table with a migration:

```sh
dotnet ef migrations add ArticleLikes
dotnet ef database update
```

## 2. Count a like

Let the database do the addition. If you load the row, add one, and save it, two likes at the same moment can count as one.

```csharp
using Aronia;
using Aronia.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public static class LikeEndpoints
{
    public static void MapLikes(this WebApplication app)
    {
        var likes = app.MapGroup("/api/likes");

        likes.MapPost("/{id:guid}", async (Guid id, ShopDb db, CancellationToken ct) =>
        {
            var article = new Ref<Article>(id);
            if (!await db.Published<Article>(MainSite.Definition, "en").AnyAsync(d => d.Id == article, ct))
            {
                return Results.NotFound();
            }
            await AddLikeAsync(db, article, ct);
            return Results.NoContent();
        }).RequireRateLimiting("likes");

        likes.MapGet("/", async (Guid[] id, ShopDb db, CancellationToken ct) =>
        {
            var articles = id.Take(100).Select(i => new Ref<Article>(i)).ToList();
            var rows = await db.Likes.Where(l => articles.Contains(l.Article)).ToListAsync(ct);
            return rows.ToDictionary(l => l.Article.Id, l => l.Count);
        });
    }

    private static async Task AddLikeAsync(ShopDb db, Ref<Article> article, CancellationToken ct)
    {
        if (await IncrementAsync() > 0)
        {
            return;
        }
        db.Likes.Add(new ArticleLikes { Article = article, Count = 1 });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Another request added the row first.
            db.ChangeTracker.Clear();
            if (await IncrementAsync() == 0)
            {
                throw;
            }
        }

        Task<int> IncrementAsync() => db.Likes
            .Where(l => l.Article == article)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.Count, l => l.Count + 1), ct);
    }
}
```

The check against `Published<Article>` returns `404` for IDs that aren't published articles, so strangers can't fill the table with made-up rows. It covers the locale you pass and its fallbacks. If some articles exist only in another locale, check that locale too.

By default the check admits only `public` articles. For [restricted](aronia:$visibility) ones, check the visitor's access yourself and pass a matching `Reader`.

## 3. Limit how often a visitor can count

Aronia's own rate limits don't cover your endpoints. Add ASP.NET Core's rate limiter in `Program.cs`:

```csharp
using System.Threading.RateLimiting;

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("likes", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();
app.UseRateLimiter();
app.MapAronia();
app.MapLikes();
app.Run();
```

Behind a reverse proxy, set `Aronia:ForwardedHeaders` as described in [Deploy Aronia to production](aronia:$deploy). Otherwise all visitors share the proxy's address, and one limit.

:::callout{tone=warning title="A limit is not one like per person"}
Anyone can still like an article many times, slowly. To count each person once, require sign-in and store a row per person and article with a unique key on both.
:::

## 4. Show the number

Fetch the number in the browser, separately from the page. The page can then stay in caches while the number changes. Put the article's entry ID on the button and leave the count empty:

```html
<button type="button" data-like="0195…">Like <span></span></button>
```

Put the script in a file of its own, since a strict Content Security Policy blocks inline scripts:

```js
const button = document.querySelector("[data-like]");
if (button) {
  const id = button.dataset.like;
  const show = async () => {
    const response = await fetch(`/api/likes?id=${id}`);
    if (response.ok) button.querySelector("span").textContent = (await response.json())[id] ?? 0;
  };
  button.addEventListener("click", async () => {
    const response = await fetch(`/api/likes/${id}`, { method: "POST" });
    if (response.ok) {
      button.disabled = true;
      await show();
    }
  });
  show();
}
```

For a list of articles, send all the IDs in one request: `/api/likes?id=…&id=…`. Articles nobody has liked are missing from the answer.

### When the site has another address than the host

A headless site usually runs on its own origin. Use the host's full address in the script, and allow the site's origin in the host:

```csharp
builder.Services.AddCors(o => o.AddPolicy("likes", p => p.WithOrigins("https://www.example.com")));

// after builder.Build(), before UseRateLimiter()
app.UseCors();
```

Then add the policy to the endpoints with `app.MapGroup("/api/likes").RequireCors("likes")`. If your site sends a Content Security Policy, add the host's address to `connect-src`.

## 5. List the most liked

The [Query API](aronia:$query-api) can't sort by a value in your table, so sort in the host. Join the counts with the published articles, and keep those without a row as zero. Add this to `MapLikes`:

```csharp
likes.MapGet("/top", async (ShopDb db, CancellationToken ct) =>
    await db.Published<Article>(MainSite.Definition, "en")
        .LeftJoin(db.Likes, d => d.Id, l => l.Article, (d, l) => new { d, Count = l == null ? 0 : l.Count })
        .OrderByDescending(x => x.Count)
        .ThenByDescending(x => x.d.Field(a => a.PublishedOn))
        .Take(10)
        .Select(x => new { Id = x.d.Id.Id, x.Count })
        .ToListAsync(ct));
```

The bridge doesn't return URLs. Read the articles themselves by ID, up to 100 at a time, with `where[id][in]` in the Query API or `.WhereIn("id", ids)` on a Razor `SiteReader`. They come back in that query's own order, so put them in the order of your list afterwards.

A cached page with this list keeps its old order until it expires or is purged. If the order must be current, fetch the list in the browser too.

## Check it worked

Like a published article, then read its count:

```sh
curl -i -X POST http://localhost:5180/api/likes/<entry-id>
curl "http://localhost:5180/api/likes?id=<entry-id>"
```

The first command returns `204`, and the second returns the ID with its count. An unknown ID returns `404`, and a client over the limit gets `429`.

Open the article in the admin: its history has no new version.

## What to know when you run it

- The admin doesn't show the numbers, and [environment sync](aronia:$sync) doesn't copy them.
- A row stays when its article is unpublished or deleted, so the count is still there if the article comes back. To remove rows, handle `entry.deleted` in an [event handler](aronia:$event-handlers).
- [Restoring a version](aronia:$work-a-changeset) of the article doesn't change its count.
