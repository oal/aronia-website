using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AroniaSite.Cms.Security;

/// <summary>
/// The site's Content Security Policy: scripts only from the site and the page's own known inline scripts, styles from the
/// site, Google Fonts and inline style attributes (the code highlighter's colours and the docs' row variables), and nothing
/// framed from another origin. Aronia's own addresses (/admin, /api, /__aronia/preview…) set their own policies; those
/// answers are left as they are.
/// </summary>
public static class SiteSecurityHeaders
{
    public const string ContentSecurityPolicyHeader = "Content-Security-Policy";

    private static readonly string[] CmsPaths = ["/admin", "/api", "/auth", "/oauth", "/mcp", "/__aronia", "/.well-known"];

    public static string ContentSecurityPolicy { get; } = BuildContentSecurityPolicy();

    /// <summary>
    /// Adds the site's policy to answers that don't already have one (after the rest of the app sets its headers, before the
    /// response starts, so Aronia's CMS pages and assets keep theirs).
    /// </summary>
    public static IApplicationBuilder UseSiteSecurityHeaders(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        if (!IsCmsPath(context.Request.Path))
        {
            context.Response.OnStarting(() =>
            {
                if (!context.Response.Headers.ContainsKey(ContentSecurityPolicyHeader))
                {
                    context.Response.Headers[ContentSecurityPolicyHeader] = ContentSecurityPolicy;
                }
                return Task.CompletedTask;
            });
        }
        await next(context);
    });

    private static bool IsCmsPath(PathString path) => CmsPaths.Any(prefix => path.StartsWithSegments(prefix));

    private static string BuildContentSecurityPolicy()
    {
        var scripts = new List<string> { "'self'" };
        scripts.AddRange(InlineScripts.All.Select(HashOf).Distinct(StringComparer.Ordinal));
        return string.Join("; ",
        [
            "default-src 'self'",
            $"script-src {string.Join(' ', scripts)}",
            "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com",
            "font-src 'self' https://fonts.gstatic.com",
            "img-src 'self' data:",
            "connect-src 'self'",
            "frame-src 'self'",
            "form-action 'self'",
            "frame-ancestors 'self'",
            "base-uri 'none'",
            "object-src 'none'",
        ]);
    }

    private static string HashOf(string script) =>
        $"'sha256-{Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(script)))}'";
}
