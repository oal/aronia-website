namespace AroniaSite.Cms.Docs;

/// <summary>
/// How long the admin demo's scripts and styles are kept. Their names hold a hash of their content (<c>index-Dez5qzjx.js</c>), but
/// the static assets only know their own fingerprints, so they send these with <c>no-cache</c>: neither Cloudflare nor a
/// browser would keep the front page's largest download.
/// </summary>
public static class AdminDemoCaching
{
    /// <summary>What a file with its content's hash in its name is sent with.</summary>
    public const string Immutable = "public, max-age=31536000, immutable";

    private const string HashedFiles = "/" + AdminShots.Root + "static";

    /// <summary>Marks the demo's hashed files immutable. Other answers there (a 404 after an upgrade renamed a file) keep their own headers.</summary>
    public static IApplicationBuilder UseAdminDemoCaching(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        if (context.Request.Path.StartsWithSegments(HashedFiles))
        {
            context.Response.OnStarting(() =>
            {
                if (context.Response.StatusCode is StatusCodes.Status200OK or StatusCodes.Status206PartialContent or StatusCodes.Status304NotModified)
                {
                    context.Response.Headers.CacheControl = Immutable;
                }
                return Task.CompletedTask;
            });
        }
        await next(context);
    });
}
