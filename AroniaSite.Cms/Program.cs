using Aronia.Admin;
using Aronia.AspNetCore;
using Aronia.Mcp;
using Aronia.Media.NetVips;
using Aronia.Postgres;
using Aronia.Razor;
using Aronia.Statistics;
using AroniaSite.Cms;
using AroniaSite.Cms.Blog;
using AroniaSite.Cms.Docs;
using AroniaSite.Cms.Highlighting;
using AroniaSite.Cms.Performance;
using AroniaSite.Cms.Security;
using AroniaSite.Model;

// The Aronia host, which renders the site too (the Razor front end): App.razor is its document, Layouts/ what is around
// every page, Templates/ a component per page type, Components/ the sections and the docs' parts, wwwroot/ the styles,
// scripts and images. `aspire run` (or `aronia dev`) starts it with Postgres and the seed. At startup the
// system schema migrates and the content model's schema plan applies. AddMcp() serves the remote MCP server at /mcp
// with its OAuth flow and sign-in page: in development on this machine the local developer signs in there; people sign
// in with passkeys (invite them with aronia users invite; email goes out through Aronia:Email:Smtp) or through
// identity providers (Aronia:Identity:Oidc or Aronia:Identity:Providers, or WithOidc in the AppHost). Outside
// development set the host's public URL (Aronia:Identity:Issuer; the host doesn't start without it). AddAdmin() serves
// the review and approval UI at /admin: the approval links the CLI and MCP give open there.

// Bootstrap (docs/spec/09-security.md#identity): a user's first token on a host where nobody can sign in yet, for a user
// granted roles in Aronia:Access:Grants. In the container: dotnet AroniaSite.Cms.dll bootstrap-token <user> <name> [scope…]
//
// Without an email sender, the first administrator (an address granted roles in Aronia:Access:Grants) or anyone locked
// out gets a passkey through a recovery link printed on the server (valid for 24 hours; it starts with
// Aronia:Identity:Issuer, which this needs in development too). In the container:
//   dotnet AroniaSite.Cms.dll recovery-link <email>
// The host runs itself again to highlight code blocks (Highlighting/HighlightWorker.cs): the grammars' memory leaves with that
// process. Nothing else of the host starts there.
if (args is [HighlightBatch.Command, var batch, var folder])
{
    Environment.ExitCode = HighlightBatch.Run(batch, folder);
    return;
}

var bootstrap = args is ["bootstrap-token", _, _, ..];
var recoveryLink = args is ["recovery-link", _];
var builder = WebApplication.CreateBuilder(bootstrap || recoveryLink ? [] : args);

builder.AddAronia(cms => cms
    .UsePostgres(builder.Configuration.GetConnectionString("aronia")
        ?? throw new InvalidOperationException("Set ConnectionStrings:aronia."))
    .AddContentModel<SiteModel>()
    .AddSite<MainSite>()
    // Uploads on the local disk. For S3 (or MinIO) or Azure Blob, add the Aronia.Blobs.S3 or Aronia.Blobs.Azure package
    // and use .UseS3Blobs() or .UseAzureBlobs() here, configured under Aronia:Blobs:S3 or Aronia:Blobs:Azure.
    .UseFileSystemBlobs(builder.Configuration["Blobs:Root"] ?? Path.Combine(builder.Environment.ContentRootPath, "data", "blobs"))
    .UseNetVips()
    .AddMcp()
    .AddAdmin()
    // Counts views, searches, missing pages and what bots fetch, without cookies, for the admin's Statistics section. It counts
    // outside development (Aronia:Statistics:Enabled=true turns it on there too). Bots are counted on cached pages too (Aronia:PageCache).
    .AddStatistics()
    // The site, on every address that isn't the CMS's own (/admin, /api, /mcp and the rest, where no page can be published).
    .AddRazorSite<App>(site =>
    {
        // For the structured data in every page's head.
        site.SiteName = "Aronia";
        site.Organization = StructuredData.Organization(builder.Configuration["Aronia:Sites:main:Origin"]);
    }));
// Code blocks: highlighted in a child process and kept as files (Highlighting/), in Highlighting:Directory (a volume in production).
// Highlighting:Enabled=false shows them as plain text, for a server too small for a run beside the host.
var highlighting = new HighlightOptions
{
    Enabled = builder.Configuration.GetValue("Highlighting:Enabled", true),
    Directory = builder.Configuration["Highlighting:Directory"] ?? Path.Combine(builder.Environment.ContentRootPath, "data", "highlight"),
};
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(highlighting);
builder.Services.AddSingleton<HighlightWorker>();
builder.Services.AddHostedService(services => services.GetRequiredService<HighlightWorker>());
builder.Services.AddSingleton<HighlightedCode>();
// The docs' admin screenshots, from the Aronia.Admin.Demo package (Docs/AdminShots.cs).
builder.Services.AddSingleton<AdminShots>();

// Outside development name the site's address, for absolute URLs, the sitemap, the Markdown views and search engines, and
// say it may be indexed:
//
//   "Aronia": { "Sites": { "main": { "Origin": "https://getaronia.com", "Indexable": true } } }

// Behind a reverse proxy or load balancer, the per-IP throttles (recovery requests, password attempts) and the rate
// limits need the client's address, not the proxy's. Name your proxies, and only they may set it (X-Forwarded-For and
// -Proto), in appsettings.Production.json or the environment:
//
//   "Aronia": { "ForwardedHeaders": { "KnownProxies": [ "10.0.0.10" ], "KnownNetworks": [ "10.0.2.0/24" ] } }
//   Aronia__ForwardedHeaders__KnownProxies__0=10.0.0.10
//
// Outside development the rate limits are on and count anonymous requests per address, loopback included (a proxy on
// the same machine would otherwise switch them off for everyone); a page counts once, for its visitor. Kestrel on a
// Unix socket has no client address: every request there counts as one network unless a known proxy names the client.

var app = builder.Build();
if (bootstrap)
{
    string[] scopes = args.Length > 3 ? args[3..] : ["admin"];
    Console.WriteLine(await app.Services.IssueUserTokenAsync(args[1], args[2], scopes));
    return;
}
if (recoveryLink)
{
    var (link, expires) = await app.Services.IssueRecoveryLinkAsync(args[1]);
    Console.WriteLine($"Open this link to register a passkey for {args[1]} (it works once, until {expires:u}):");
    Console.WriteLine(link);
    return;
}
app.UseSiteSecurityHeaders();
app.UseAdminDemoCaching();
app.MapStaticAssets();
// /llms.txt and every page's Markdown view at its path plus .md.
app.MapMarkdownViews();
// The releases' measurements as a file, which the performance page links to.
app.MapReleaseResults();
// The blog's Atom feed at /blog/feed.xml.
app.MapBlogFeed();
// The docs search: its results page at /search (in the site's layout, without JavaScript too) and what the search box asks,
// /search.json (Docs/DocsSearchEndpoints.cs).
app.MapDocsSearch();
// The CMS's own addresses (/api, /admin, …) and, behind every other endpoint, the site's pages, sitemap.xml and robots.txt.
app.MapAronia();
app.Run();
