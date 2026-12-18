using System.Net;
using System.Security.Cryptography;
using System.Text;
using AroniaSite.Cms.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;

namespace AroniaSite.Tests;

/// <summary>The site's Content Security Policy: its own inline scripts are hashed, and the CMS's own answers are left alone.</summary>
public sealed class SiteSecurityHeadersTests
{
    [Fact]
    public async Task Site_pages_carry_the_policy_and_CMS_paths_keep_their_own_headers()
    {
        var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
        app.UseSiteSecurityHeaders();
        app.Run(context =>
        {
            if (context.Request.Path == "/own-policy")
            {
                context.Response.Headers[SiteSecurityHeaders.ContentSecurityPolicyHeader] = "default-src 'self'";
            }
            return Task.CompletedTask;
        });
        var pipeline = app.Build();

        async Task<IHeaderDictionary> HeadersAsync(string path)
        {
            var response = new TestResponseFeature();
            var context = new DefaultHttpContext();
            context.Features.Set<IHttpResponseFeature>(response);
            context.Request.Path = path;
            await pipeline(context);
            // What the server does when the response starts, after the app has set its headers.
            await response.StartAsync();
            return response.Headers;
        }

        var site = await HeadersAsync("/docs");
        Assert.Equal(SiteSecurityHeaders.ContentSecurityPolicy, site[SiteSecurityHeaders.ContentSecurityPolicyHeader].ToString());

        var own = await HeadersAsync("/own-policy");
        Assert.Equal("default-src 'self'", own[SiteSecurityHeaders.ContentSecurityPolicyHeader].ToString());

        foreach (var path in new[] { "/admin/", "/api/query/v1/schema", "/auth/session", "/oauth/authorize", "/mcp", "/__aronia/preview", "/.well-known/oauth-authorization-server" })
        {
            Assert.False((await HeadersAsync(path)).ContainsKey(SiteSecurityHeaders.ContentSecurityPolicyHeader), path);
        }
    }

    [Fact]
    public void The_policy_allows_only_the_site_and_its_own_inline_scripts()
    {
        var policy = SiteSecurityHeaders.ContentSecurityPolicy;
        Assert.Contains("default-src 'self'", policy);
        Assert.Contains("style-src 'self' 'unsafe-inline' https://fonts.googleapis.com", policy);
        Assert.Contains("font-src 'self' https://fonts.gstatic.com", policy);
        Assert.Contains("frame-ancestors 'self'", policy);
        Assert.Contains("object-src 'none'", policy);
        Assert.DoesNotContain("script-src 'self' 'unsafe-inline'", policy);

        foreach (var script in InlineScripts.All)
        {
            var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(script)));
            Assert.Contains($"'sha256-{hash}'", policy);
        }
    }

    /// <summary>A response feature that records OnStarting callbacks and runs them once, as the server does on WriteAsync.</summary>
    private sealed class TestResponseFeature : IHttpResponseFeature
    {
        private readonly List<(Func<object, Task> Callback, object State)> _starting = [];

        public int StatusCode { get; set; } = (int)HttpStatusCode.OK;

        public string? ReasonPhrase { get; set; }

        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();

        public Stream Body { get; set; } = Stream.Null;

        public bool HasStarted { get; private set; }

        public void OnStarting(Func<object, Task> callback, object state) => _starting.Add((callback, state));

        public void OnCompleted(Func<object, Task> callback, object state) { }

        public async Task StartAsync()
        {
            if (HasStarted)
            {
                return;
            }
            HasStarted = true;
            foreach (var (callback, state) in _starting)
            {
                await callback(state);
            }
        }
    }
}
