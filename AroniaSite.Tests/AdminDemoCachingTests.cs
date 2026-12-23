using AroniaSite.Cms.Docs;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;

namespace AroniaSite.Tests;

/// <summary>The admin demo's hashed files are kept for good, a missing one isn't kept, and nothing else's caching changes.</summary>
public sealed class AdminDemoCachingTests
{
    [Theory]
    [InlineData("/admin-demo/static/index-Dez5qzjx.js", 200, AdminDemoCaching.Immutable)]
    [InlineData("/admin-demo/static/index-Dez5qzjx.js", 304, AdminDemoCaching.Immutable)]
    [InlineData("/admin-demo/static/index-gone.js", 404, "no-store")]
    [InlineData("/admin-demo/gone.js", 404, "no-cache")]
    [InlineData("/admin-demo/index.html", 200, "no-cache")]
    [InlineData("/admin/static/index.js", 200, "no-cache")]
    [InlineData("/docs", 200, "no-cache")]
    public async Task Only_the_demos_hashed_files_are_immutable(string path, int status, string expected)
    {
        var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
        app.UseAdminDemoCaching();
        app.Run(context =>
        {
            context.Response.StatusCode = status;
            context.Response.Headers.CacheControl = "no-cache";
            return Task.CompletedTask;
        });
        var response = new TestResponseFeature();
        var context = new DefaultHttpContext();
        context.Features.Set<IHttpResponseFeature>(response);
        context.Request.Path = path;
        await app.Build()(context);
        await response.StartAsync();
        Assert.Equal(expected, response.Headers.CacheControl.ToString());
    }
}
