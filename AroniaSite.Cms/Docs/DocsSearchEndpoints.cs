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
        app.MapMethods("/search", ["GET", "HEAD"], (string? q) => new SitePageResult<SearchPage>(new { Query = q }))
            .RequireRateLimit(RateLimitPolicies.Query);
        app.MapMethods("/search.json", ["GET", "HEAD"], AnswerAsync)
            .RequireRateLimit(RateLimitPolicies.Query);
        return app;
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
