`Aronia.Assistant` adds an agent to the admin. Editors ask for changes in words, and it does the work in a changeset they review and publish. This guide sets it up on a model you choose, limits what it may cost, and tests it. [The assistant](aronia:$admin-assistant) describes it from the editor's side.

It runs in your host and calls the model provider from there, with a key only the host has. If your team already uses an AI assistant, they can also connect that one over [MCP](aronia:$agents); the two work side by side.

## Before you start

**Decide what may leave the host.** The messages people write and the content the assistant reads are sent to the provider you configure. Members-only content is included when the person may read it. Fields marked `[PersonalData]` are left out when it reads an entry, but this is best effort: titles, search snippets, validation messages, and diffs are sent as they are. Check the provider's data retention terms, or run a model on your own network.

## Install and register it

Add the package at the same version as your other Aronia packages. In a project made from the template, add it to `Directory.Packages.props`:

```xml
<PackageVersion Include="Aronia.Assistant" Version="$(AroniaVersion)" />
```

and reference it from the host project:

```xml
<PackageReference Include="Aronia.Assistant" />
```

Then call `AddAssistant()` beside `AddAdmin()` in the host's `Program.cs`:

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

Models have names you pick. The one named `default` is used unless the person chooses another; with more than one, the panel lets them choose when they start a conversation.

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

The `openai` protocol is Chat Completions, which Azure OpenAI, OpenRouter, Ollama, and vLLM also speak. Set `Endpoint` to the server's base URL; without it, requests go to OpenAI. The model must support tool calls.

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

The name must still be listed under `Models`, with a `Model` id. Prompt caching and timeouts are then up to your client.

## Give it your house style

Instructions are added to what every conversation starts with: tone, terms, and what to leave alone. Keep them in a Markdown file deployed with the host:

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

The path is relative to the host's content root, so make sure the file is copied when you publish. Use `Instructions` instead for a short text in configuration. Instructions guide the model but aren't a boundary: what must not happen belongs in [permissions](aronia:$permissions).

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

The permission gives no other rights. The assistant acts as the person, with their grants and limits, and those are read again before every step. It writes only in its conversation's changeset, and it has no tool that publishes or approves. Changesets it has written in count as agents' work, so `Aronia:Approvals:AgentChangesets` and `Aronia:Approvals:FourEyes` apply to them.

## Limit the cost

`DailyBudget` is how many weighted tokens one person may use per day, in UTC. There is no limit unless you set one:

```json
{
  "Aronia": {
    "Assistant": { "DailyBudget": 2000000 }
  }
}
```

Tokens are weighted roughly as providers price them: input counts 1, writing to the provider's prompt cache 1.25, reading from it 0.1, and output 5. Set a model's own `Weights` if its prices differ. The budget is checked before each call to the model, so the last call of the day can go slightly over. When a provider doesn't report what a call used, the host charges an estimate that errs on the high side.

Other limits apply too: 25 tool calls per turn (`MaxStepsPerTurn`), a conversation size (`MaxConversationTokens`), one running turn per person, and 20 turns a minute (`Aronia:RateLimits:Assistant`). [Configuration](aronia:$configuration) lists them all.

The host stores token counts per person, day, and model, and removes them after 90 days. It stores no conversations. The `aronia.assistant.tokens` counter on the `Aronia.Assistant` meter reports the same counts to OpenTelemetry, by kind, so you can see how much comes from the cache.

## Let it use your own tools

An operation in your own module can be a tool for the assistant as well as for MCP. Set `Assistant` on its attribute:

```csharp
[McpTool("check_stock", Assistant = true, Title = "Check stock", Description = "How many of a product are in stock.")]
```

The tool runs with the person's rights, like any other. If its input has a `changeset`, it gets the conversation's. It can't write Aronia content outside that changeset, but what it does in your own systems is up to your code. Mark a tool with lasting effects as destructive, and give it a dry run, so the person is asked before it runs.

## Check that it works

`dotnet aronia doctor` says whether the assistant is on, and if not, why and what to do. It is off when:

- no model is configured
- the database was restored from another environment and hasn't been [adopted](aronia:$sync)
- the host is [site-only](aronia:$site-only-hosts)

Run the host with the admin as a single replica. A question the assistant asks is kept in the memory of the host that asked it, so after a restart it has to be asked again.

If answers arrive all at once instead of as they are written, a reverse proxy is buffering them. The host tells nginx not to (`X-Accel-Buffering: no`); in another proxy, turn buffering off for `/api/authoring/v1/assistant/`.

## Test it

`ScriptedChatClient` in `Aronia.Testing` is a model that answers from a list, so your tests call no provider. Configure a model and register the client under its name:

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
    configuration: new Dictionary<string, string?>
    {
        ["Aronia:Assistant:Models:default:Model"] = "scripted",
    });
```

`model.Requests` then holds every request the host sent: the messages, the tools, and your instructions. Only a person signed in to the admin can start a turn (`POST /api/authoring/v1/assistant/turns`), so sign someone in first with [`SignInBrowser`](aronia:$testing) and use the token from its `SessionTokenAsync`.
