A module gives agents a tool by declaring an operation and marking it `[McpTool]`. Both MCP servers then list it with the operation's input schema (plus `dryRun` and `confirmToken` for a write), its annotations, and its confirmation flow, and run it through the executor as the signed-in user. This guide shows how to declare the operation, register it, and check that it appears as a tool.

## Declare the operation

Mark the operation with `[Operation]`, give it an HTTP endpoint with `[HttpEndpoint]`, and name the tool with `[McpTool]`:

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using Aronia.Operations;

[Operation("sample.wordCount", Effect = Effect.Read, Scope = Scopes.ContentRead,
    Summary = "Count the words in a text.")]
[HttpEndpoint("POST", "sample/word-count")]
[McpTool("count_words", Title = "Count words", Description = "Count the words in a text.")]
[OperationExample("Count words", """{ "text": "Hello world" }""")]
public sealed record WordCount : IOperation<WordCountResult>
{
    public required string Text { get; init; }
}

public sealed record WordCountResult(int Words);

internal sealed class WordCountHandler : IOperationHandler<WordCount, WordCountResult>
{
    public ValueTask<WordCountResult> Handle(WordCount op, OperationContext ctx, CancellationToken ct) =>
        ValueTask.FromResult(new WordCountResult(op.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length));
}

[OperationCatalog]
public static partial class SampleOperations;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(WordCount))]
[JsonSerializable(typeof(WordCountResult))]
public sealed partial class SampleJsonContext : JsonSerializerContext;
```

`[McpTool(name)]` takes a snake_case name. `Title` defaults to the name with spaces, and `Description` defaults to the operation's `Summary`. Write the description for the model: say what the tool does and when to use it.

## Register it on the host

Register the module's catalog on the host. The source generator fills in `Descriptors` and `AddHandlers`:

```csharp
builder.AddAronia(cms => cms
    // …
    .AddOperations(SampleOperations.Descriptors, SampleOperations.AddHandlers, SampleJsonContext.Default)
    .AddMcp());
```

## Rules the build checks

- Every `[Operation]` must name its `Effect` and its `Scope`; the build fails with `ARN0105` otherwise. Use `Scope = Scopes.None` when signing in is enough.
- Name the operation's `Permissions` too when its scope is `admin`, one of your own, or `Scopes.None`. Those scopes ask for no permission by themselves, so without `Permissions` everyone who can sign in to the admin can run the operation, whatever their role. The build warns (`ARN0106`) when such an operation writes. If it is meant for everyone, put `#pragma warning disable ARN0106` before its `[Operation]`.
- An operation declared `NoAgents = true` is not listed by either MCP server, nor offered to the admin assistant, despite `[McpTool]`; agents and the assistant are refused by the executor.
- The operation's `Effect`, `Destructive`, and `Idempotent` set the [annotations](aronia:$mcp-tools#annotations), and whether a call goes through the [confirmation flow](aronia:$mcp-tools#dry-runs-confirmations-and-approvals). Declare `Effect.External` for anything that reaches outside Aronia, such as sending email: agents then need a confirm token for it on every surface, the Authoring API included.
- The stdio server calls operations over the Authoring API, so a tool needs an `[HttpEndpoint]` to work there.
- Set `Assistant = true` to offer the tool to the [admin assistant](aronia:$add-assistant) too.
- Don't reuse a built-in tool's name. `whoami`, `describe_schema`, and an earlier operation's name aren't listed again, but `preview_link` and the stdio-only tools are added after the operations without a check, so a clash lists the name twice.

## Add an SDK tool on the remote server

The remote server can also host tools written against the MCP C# SDK, alongside the catalog's:

```csharp
using System.ComponentModel;
using ModelContextProtocol.Server;

builder.AddAronia(cms => cms
    // …
    .AddMcp(mcp => mcp.WithTools<GreetingTools>()));

// In its own file, or after Program.cs's top-level statements:
[McpServerToolType]
public sealed class GreetingTools
{
    [McpServerTool(Name = "greet"), Description("Say hello.")]
    public static string Greet(string name) => $"Hello, {name}";
}
```

The stdio server does not list them. `mcp.Server` exposes the SDK's `IMcpServerBuilder` for other SDK configuration.

:::callout{tone=warning title="SDK tools bypass the operation executor"}
Tools written against the MCP C# SDK run as host code outside the operation executor, so permission checks, dry runs, and confirmations do not apply. For anything that changes content, declare an operation with `[McpTool]` instead.
:::

## Check that it worked

1. Build the host and check that there are no `ARN0105` or `ARN0106` warnings for the operation.
2. Connect a client as described in [Connect an MCP client](aronia:$connect-an-mcp-client).
3. List the server's tools. `count_words` appears with its arguments and annotations.
4. Call it. A read tool returns its result at once; a write tool without `dryRun` or `confirmToken` goes through the dry-run and confirmation flow when its effect requires it.
5. If you use the stdio server, confirm that the operation has an `[HttpEndpoint]`; without one it works only on the remote server.

To see the full tool list and the annotation rules, read [MCP tools](aronia:$mcp-tools).
