`Aronia.Assistant` adds an agent to the admin. Editors ask for changes in plain language, and it applies the edits in a changeset they can review and publish. This guide shows how to configure it with your chosen model, set cost limits, and test it. [The assistant](aronia:$admin-assistant) covers it from the editor's perspective.

It runs in your host and calls the model provider from there, with a key only the host has. If your team already uses an AI assistant, they can also connect that one over [MCP](aronia:$agents); the two work side by side.

## Before you start

**Decide what can leave the host.** Messages users write and content the assistant reads are sent to the configured model provider. Members-only content is included when the user can read it. Fields marked `[PersonalData]` are withheld from entry reads, diffs, and validation messages, though this is best effort: titles, search snippets, and slugs can still leak through. Check the provider's data retention terms, or run a model on your own network.

## Install and register it

Add the package at the same version as your other Aronia packages. In a project made from the template, add it to `Directory.Packages.props`:

```xml
<PackageVersion Include="Aronia.Assistant" Version="$(AroniaVersion)" />
```

and reference it from the host project:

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

You choose the names for your models. The one named `default` is used unless the user picks another; when multiple models are configured, the panel lets them choose when starting a conversation.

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

Put each model's API key in the environment or a secret store rather than `appsettings.json`:

```sh
Aronia__Assistant__Models__default__ApiKey=sk-ant-...
Aronia__Assistant__Models__thorough__ApiKey=sk-ant-...
```

Keys are never stored in the database, sent to the browser, or logged.

### OpenAI and compatible servers

The `openai` protocol is Chat Completions, which Azure OpenAI, OpenRouter, Ollama, and vLLM also support. Set `Endpoint` to the server's base URL; without it, requests go to OpenAI. The model must support tool calls.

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

Outside development, the host refuses to call loopback and private addresses. `AllowPrivateNetwork` allows it for that model, which a server on your own network needs.

### Your own client

Any `IChatClient` from Microsoft.Extensions.AI works. Register it under a configured model's name, and the host uses it instead of the built-in client:

```csharp
builder.Services.AddKeyedSingleton<IChatClient>("default", myClient);
```

The name must still be listed under `Models` (no `Model` ID is needed for a custom client). Prompt caching and timeouts are then up to your client.

## Give it your house style

Instructions are added to the start of every conversation: tone, terminology, and what to leave alone. Keep them in a Markdown file deployed with the host:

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

The path is relative to the host's content root, so make sure the file is copied when you publish. Use `Instructions` instead for short inline text in configuration. Instructions guide the model but aren't a boundary: what must not happen belongs in [permissions](aronia:$permissions).

## Decide who may use it

Using the assistant needs the `assistant.use` permission. The built-in `admin`, `editor`, and `author` roles have it. A [custom role](aronia:$permissions) needs it listed, and so does a built-in role you have replaced:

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

This permission grants no other permissions. The assistant acts as the signed-in user, with their grants and limits, which are re-read before every step. It writes only to its conversation's changeset and has no tool to publish or approve. Changesets it modifies count as agent work, so `Aronia:Approvals:AgentChangesets` and `Aronia:Approvals:FourEyes` apply to them.

## Limit the cost

`DailyBudget` sets how many weighted tokens a user can consume per day (UTC). There is no limit unless you set one:

```json
{
  "Aronia": {
    "Assistant": { "DailyBudget": 2000000 }
  }
}
```

Tokens are weighted roughly as providers price them: input counts 1, writing to the provider's prompt cache 1.25, reading from it 0.1, and output 5. Set a model's own `Weights` if its prices differ. The budget is checked before each call to the model, so the last call of the day can go slightly over. When a provider doesn't report what a call used, the host charges an estimate that errs on the high side.

Other limits apply too: 25 tool calls per turn (`MaxStepsPerTurn`), a conversation size limit (`MaxConversationTokens`), one active turn per user, and 20 turns per minute (`Aronia:RateLimits:Assistant`). [Configuration](aronia:$configuration) lists them all.

The host stores token counts per user, day, and model, and removes them after 90 days. It does not store conversations. The `aronia.assistant.tokens` counter on the `Aronia.Assistant` meter reports the same counts to OpenTelemetry, by kind, so you can see how much comes from the cache.

## Let it use your own tools

An operation in your own module can be a tool for the assistant as well as for MCP. Set `Assistant` on its attribute:

```csharp
[McpTool("check_stock", Assistant = true, Title = "Check stock", Description = "How many of a product are in stock.")]
```

The tool runs with the user's permissions, like any other. If its input includes a `changeset`, it receives the conversation's changeset. It can't write Aronia content outside that changeset, though what it does in your own systems is up to your code. Mark a tool with lasting effects as destructive and give it a dry run so the user is prompted for confirmation before it runs.

## Check that it works

`dotnet aronia doctor` reports whether the assistant is enabled, and if not, why and how to fix it. It is off when:

- no model is configured
- the database was restored from another environment and hasn't been [adopted](aronia:$sync)
- the host is [site-only](aronia:$site-only-hosts)

Run the host with the admin as a single replica. Pending confirmation prompts are kept in the memory of the host that issued them, so they must be asked again after a restart.

If responses arrive all at once instead of streaming as they are written, a reverse proxy is buffering them. The host tells nginx not to (`X-Accel-Buffering: no`); in another proxy, turn buffering off for `/api/authoring/v1/assistant/`.

## Test it

`ScriptedChatClient` in `Aronia.Testing` returns replies from a predefined list, so your tests don't call a provider. Configure a model and register the client under its name:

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

`model.Requests` then holds every request the host sent: messages, tools, and your instructions. Only a user signed in to the admin can start a turn (`POST /api/authoring/v1/assistant/turns`), so pass `listen: true` and sign someone in with [`SignInBrowser`](aronia:$testing), then use the token from `SessionTokenAsync`.
