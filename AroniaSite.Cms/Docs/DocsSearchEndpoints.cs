using System.Text.Json.Nodes;
using Aronia.AspNetCore;
using Aronia.Query;
using Aronia.RateLimits;
using Aronia.Razor;
using Aronia.Reading;
using AroniaSite.Cms.Docs;
using AroniaSite.Cms.Templates;

namespace AroniaSite.Cms;

/// <summary>
/// The docs search's addresses: <c>/search?q=</c>, the results page in the site's layout (what the search box's last row
/// and pressing Enter open, and the search without JavaScript), and <c>/search.json?q=</c>, what the search box asks as you
/// type. Both are rate-limited like the site's pages, and kept at the edge for a few minutes (see <see cref="CacheControl"/>).
/// </summary>
public static class DocsSearchEndpoints
{
    /// <summary>
    /// How the answers are kept: a few minutes at the edge, not until a purge as pages are. Search reads Aronia's search index,
    /// which the indexer brings up to date a little after a publish, so a purge on publish can be followed by an answer that
    /// doesn't have the new page yet; a short life bounds how long that answer is served. The cache tags still purge sooner.
    /// </summary>
    public const string CacheControl = "public, max-age=0, s-maxage=300, stale-while-revalidate=60";

    /// <summary>How many results the search box shows.</summary>
    public const int BoxResults = 8;

    public static IEndpointRouteBuilder MapDocsSearch(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        // The Query policy, as the site's pages have: each new query misses the edge cache and runs a full-text search.
        app.MapMethods("/search", ["GET", "HEAD"], (string? q, string[]? kind, string[]? tag) => new SitePageResult<SearchPage>(new { Query = q, Kinds = kind, Tags = tag }))
            .RequireRateLimit(RateLimitPolicies.Query);
        app.MapMethods("/search.json", ["GET", "HEAD"], AnswerAsync)
            .RequireRateLimit(RateLimitPolicies.Query);
        app.MapMethods("/docs-index.json", ["GET", "HEAD"], IndexAsync)
            .RequireRateLimit(RateLimitPolicies.Query);
        return app;
    }

    /// <summary>
    /// A compact index of every docs page's title, address, kind, subject, summary and opening excerpt for instant
    /// client-side quick-jump filtering in the search dialog and previews of links, before escalating to full-text search
    /// on <c>/search.json</c>.
    /// </summary>
    private static async Task IndexAsync(HttpContext context, SiteReaders readers, QueryOptions query)
    {
        var site = await readers.OpenAsync(cancellationToken: context.RequestAborted);
        var treeTask = DocsSearch.TreeAsync(site, context.RequestAborted);
        var excerptsTask = DocsReading.ExcerptsAsync(site, context.RequestAborted);
        await Task.WhenAll(treeTask, excerptsTask);
        var tree = await treeTask;
        var excerpts = await excerptsTask;
        var pages = new JsonArray();
        if (tree is not null)
        {
            void Walk(DocsNode node, int depth, string? kind, string? group)
            {
                if (depth > 0 && node.Url is not null && node.Title is not null)
                {
                    pages.Add(new JsonObject
                    {
                        ["title"] = node.Title,
                        ["url"] = node.Url,
                        ["kind"] = kind ?? node.Title,
                        ["group"] = group,
                        ["summary"] = node.Summary,
                        ["excerpt"] = excerpts.GetValueOrDefault(node.Id),
                    });
                }
                foreach (var child in node.Children)
                {
                    var childKind = depth == 0 ? child.Title : kind;
                    var childGroup = depth switch
                    {
                        0 => null,
                        1 => child.Group,
                        _ => node.Title,
                    };
                    Walk(child, depth + 1, childKind, childGroup);
                }
            }
            Walk(tree, 0, null, null);
        }
        var response = context.Response;
        var tags = query.Budget(site.CacheTags, site.Scope.Site.Id);
        if (tags.Count > 0)
        {
            response.Headers[query.TagHeader] = string.Join(',', tags);
        }
        response.Headers.CacheControl = site.Personal ? "private, no-store" : CacheControl;
        response.Headers.XContentTypeOptions = "nosniff";
        await response.WriteAsJsonAsync(new JsonObject
        {
            ["pages"] = pages,
        }, context.RequestAborted);
    }

    private static async Task AnswerAsync(HttpContext context, string? q, SiteReaders readers, QueryOptions query)
    {
        var site = await readers.OpenAsync(cancellationToken: context.RequestAborted);
        var results = await DocsSearch.FindAsync(site, q, BoxResults, context.RequestAborted);
        var response = context.Response;
        var tags = query.Budget(site.CacheTags, site.Scope.Site.Id);
        if (tags.Count > 0)
        {
            response.Headers[query.TagHeader] = string.Join(',', tags);
        }
        response.Headers.CacheControl = site.Personal ? "private, no-store" : CacheControl;
        response.Headers.XContentTypeOptions = "nosniff";
        await response.WriteAsJsonAsync(new JsonObject
        {
            ["query"] = DocsSearch.Clean(q),
            ["results"] = new JsonArray([.. results.Select(result => (JsonNode)result.ToJson())]),
        }, context.RequestAborted);
    }
}
