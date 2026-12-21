`Aronia.Assistant` adds an AI agent to the admin. Editors request changes in plain language, and the assistant applies edits inside a changeset for review and publishing. This guide shows how to install `Aronia.Assistant`, configure a model provider, set usage limits, and test it. For the editor workflow, see [The assistant](aronia:$admin-assistant).

The assistant runs inside your host and calls the model provider using an API key stored only on the host. If your team already uses an external AI tool, they can also connect it via [MCP](aronia:$agents); both work side by side.

## Before you start

Messages written by users and content read by the assistant are sent to your configured model provider. Members-only content is included whenever the signed-in user has access to it. Fields marked `[PersonalData]` are stripped from entry reads, diffs, and validation messages on a best-effort basis, though values can still appear in titles, search snippets, or slugs. Review your provider's data retention terms, or host a model on your own network.

## Install and register it

Add `Aronia.Assistant` at the same version as your other Aronia packages. In template projects, add the version to `Directory.Packages.props`:

```xml
<PackageVersion Include="Aronia.Assistant" Version="$(AroniaVersion)" />
```

Reference the package from the host project:

```xml
<PackageReference Include="Aronia.Assistant" />
```

Then call `AddAssistant()` alongside `AddAdmin()` in the host's `Program.cs`:

```csharp
using Aronia.Assistant;

builder.AddAronia(cms => cms
    .UsePostgres(connectionString)
    .AddContentModel<SiteModel>()
    .AddSite<MainSite>()
    .AddAdmin()
    .AddAssistant());
```

The assistant stays off until a model is configured.

## Choose a model

You can name your model configurations freely. The entry named `default` is used unless a user picks another model from the panel when starting a conversation.

### Anthropic

```json
{
  "Aronia": {
    "Assistant": {
      "Models": {
        "default": { "Protocol": "anthropic", "Model": "claude-sonnet-5-5" },
        "thorough": { "Protocol": "anthropic", "Model": "claude-opus-5-5", "Effort": "high" }
      }
    }
  }
}
```

Store each model's API key in environment variables or a secret store instead of `appsettings.json`:

```sh
Aronia__Assistant__Models__default__ApiKey=sk-ant-...
Aronia__Assistant__Models__thorough__ApiKey=sk-ant-...
```

API keys are never saved to the database, sent to the browser, or written to logs.

### OpenAI and compatible servers

The `openai` protocol uses the Chat Completions API, which works with OpenAI, Azure OpenAI, OpenRouter, Ollama, and vLLM. Set `Endpoint` to the server's base URL (when omitted, requests go to OpenAI). Your chosen model must support tool calls.

```json
{
  "Aronia": {
    "Assistant": {
      "Models": {
        "default": {
          "Protocol": "openai",
          "Endpoint": "http://models.internal.example.com:11434/v1",
          "Model": "your-model",
          "AllowPrivateNetwork": true
        }
      }
    }
  }
}
```

Outside development, the host blocks calls to loopback and private network addresses by default. Set `AllowPrivateNetwork` to `true` for models hosted on your internal network.

### Your own client

Any `IChatClient` from `Microsoft.Extensions.AI` is supported. Register it as a keyed singleton matching a configured model name, and the host uses it in place of the built-in client:

```csharp
builder.Services.AddKeyedSingleton<IChatClient>("default", myClient);
```

The key must still appear under `Aronia:Assistant:Models`, though `Model` can be omitted for a custom client. You are responsible for prompt caching and timeouts in your own client.

## Give it your house style

System instructions are prepended to every conversation to set tone, terminology, and rules. Store them in a Markdown file deployed with the host:

```json
{
  "Aronia": {
    "Assistant": { "InstructionsFile": "assistant.md" }
  }
}
```

```markdown
- Write in British English, in short sentences.
- Say "members", never "users".
- Leave the terms and conditions page alone.
```

The path is resolved relative to the host's content root, so ensure the file is copied to your publish output. For short inline text in configuration, use `Instructions` instead. Instructions guide model behavior but do not enforce access boundaries; enforce restrictions with [permissions](aronia:$permissions).

## Decide who may use it

To use the assistant, a user needs the `assistant.use` permission. The built-in `admin`, `editor`, and `author` roles include it by default. Add it explicitly to any [custom role](aronia:$permissions) or any built-in role you override:

```json
{
  "Aronia": {
    "Access": {
      "Roles": {
        "translator": [ "content.read", "content.write", "assistant.use" ]
      }
    }
  }
}
```

The `assistant.use` permission grants no content permissions of its own. The assistant runs under the signed-in user's identity and re-checks their grants and limits before every step. It writes only to the conversation's changeset and has no tool to publish or approve changes. Changesets modified by the assistant are marked as agent work, so `Aronia:Approvals:AgentChangesets` and `Aronia:Approvals:FourEyes` apply.

## Limit the cost

Set `DailyBudget` to cap how many weighted tokens each user can spend per UTC day. By default there is no limit:

```json
{
  "Aronia": {
    "Assistant": { "DailyBudget": 2000000 }
  }
}
```

Token weights approximate provider pricing: input tokens count as `1`, cache writes as `1.25`, cache reads as `0.1`, and output tokens as `5`. Override `Weights` on a model if its pricing differs. The budget is checked before each model call, so the final call of a day can exceed the cap slightly. If a provider does not report token usage, the host charges a conservative upper estimate.

Additional built-in limits also apply: 25 tool calls per turn (`MaxStepsPerTurn`), a conversation token cap (`MaxConversationTokens`), one active turn per user, and 20 turns per minute (`Aronia:RateLimits:Assistant`). See [Configuration](aronia:$configuration) for the full list.

The host stores daily token counts per user and model for 90 days, and does not store conversation messages. The `aronia.assistant.tokens` counter on the `Aronia.Assistant` meter exports the same counts by token kind to OpenTelemetry so you can track cache usage.

## Let it use your own tools

You can expose operations from your own modules to both the assistant and MCP by setting `Assistant = true` on `[McpTool]`:

```csharp
[McpTool("check_stock", Assistant = true, Title = "Check stock", Description = "How many of a product are in stock.")]
```

The tool runs with the signed-in user's permissions. If its input model includes a `changeset` property, it receives the active conversation's changeset ID. While the tool cannot write Aronia content outside that changeset, any side effects in your own systems are controlled by your code. Mark tools with lasting side effects as destructive and provide a dry run so the admin prompts the user for confirmation before executing them.

## Check that it works

Run `dotnet aronia doctor` to verify whether the assistant is active and see how to resolve any issues. The assistant is disabled when:

- No model is configured.
- The database was restored from another environment and has not been [adopted](aronia:$sync).
- The host is running in [site-only](aronia:$site-only-hosts) mode.

Run the admin host as a single replica. Pending confirmation prompts live in the memory of the host instance that created them, so users must re-confirm if the host restarts.

If replies appear all at once instead of streaming, a reverse proxy is buffering responses. The host sends `X-Accel-Buffering: no` for nginx; for other proxies, disable response buffering on `/api/authoring/v1/assistant/`.

## Test it

Use `ScriptedChatClient` from `Aronia.Testing` to return predefined replies in tests without calling an external provider. Configure a model entry and register the scripted client under its name:

```csharp
using Aronia.Assistant;
using Aronia.Identity;
using Aronia.Testing;
using Microsoft.Extensions.AI;

var model = new ScriptedChatClient(
    ScriptedReply.Call("call_1", "find_entries", new { type = "article" }),
    ScriptedReply.Say("You have three articles."));

await using var host = await AroniaTestHost.StartAsync<SiteModel>(
    cms =>
    {
        cms.AddSite<MainSite>().AddIdentity().AddAssistant();
        cms.Services.AddKeyedSingleton<IChatClient>("default", model);
    },
    listen: true,
    configuration: new Dictionary<string, string?>
    {
        ["Aronia:Assistant:Models:default:Model"] = "scripted",
    });
```

After running, `model.Requests` contains every request sent by the host, including messages, tools, and instructions. Because only an admin-authenticated user can start a turn (`POST /api/authoring/v1/assistant/turns`), start the test host with `listen: true`, sign in using [`SignInBrowser`](aronia:$testing), and pass the token from `SessionTokenAsync`.
