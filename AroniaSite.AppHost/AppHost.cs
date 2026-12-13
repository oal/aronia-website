// The local dev loop (docs/spec/11-dx-testing.md#the-local-dev-loop): `aspire run` (or `dotnet run` here) starts
// Postgres with a persistent volume, the host, which renders the site, and the seed.

var builder = DistributedApplication.CreateBuilder(args);

// The host renders the site itself (Razor), on aronia.json's local environment's port, as under aronia dev. No TS types
// are needed, so codegen is off.
var aronia = builder.AddAronia<Projects.AroniaSite_Cms>("cms", new AroniaResourceOptions { Codegen = false });
// The remote MCP server (/mcp, in .mcp.json) signs the local developer in. To sign people in through your identity
// provider instead: aronia.WithOidc("https://login.example.com", "aronia", builder.AddParameter("oidc-secret", secret: true));

builder.Build().Run();
