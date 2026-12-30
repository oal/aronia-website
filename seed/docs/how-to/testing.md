Aronia sites are tested against a real host and a real database, not mocks: PostgreSQL by default, or [SQLite](#test-on-sqlite) if that is what your site uses. For .NET, `Aronia.Testing` starts an in-process host per test, each with its own database, a fake clock, and HTTP clients for both APIs. For a JavaScript front end, `@aronia-cms/testing` provides Playwright fixtures that give each worker its own changeset on a running host.

This guide uses the project from [Create a project](aronia:$create-a-project), named `Example`, and the starter's model (`StarterModel`, `MainSite`, and its `Page` type). Use your own names and types in their place.

## The test project you start with

`dotnet new aronia` creates a test project next to the host, `Example.Tests`. It references the model and the host projects, plus `Aronia.Testing`, `xunit.v3`, `xunit.runner.visualstudio`, and the test SDK. Its `SiteTests.cs` has two working tests by default: a published page resolving on the Query API and an event handler queuing a job. It has three with `--frontend razor` (adding a page rendered by its Razor template), and four with `--starter blog` and `--frontend razor`.

Run them like any .NET tests. Unless the project uses SQLite or `ARONIA_TEST_POSTGRES` names a server you run, you need Podman or Docker, as `dotnet aronia dev` does:

```sh
dotnet test
```

## Start a host

Each test starts its own host and disposes it at the end:

```csharp
using System.Text.Json.Nodes;
using Aronia.Testing;
using Example.Model;

public sealed class SiteTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_published_page_resolves_on_the_query_api()
    {
        await using var host = await AroniaTestHost.StartAsync<StarterModel>(cms => cms.AddSite<MainSite>());
        // The first page of a site is its front page ("/"); the next goes under it.
        var home = await host.CreateAsync(new Page { Heading = "Home" }, MainSite.Definition, slug: "home");
        await host.PublishAsync(home.Entry.Id);
        var hello = await host.CreateAsync(new Page { Heading = "Hello" }, MainSite.Definition, slug: "hello", parent: home.Entry.Id);
        await host.PublishAsync(hello.Entry.Id);

        var resolved = JsonNode.Parse(await host.Query.GetStringAsync(new Uri("sites/main/resolve?path=/hello", UriKind.Relative), Ct))!;
        Assert.Equal("Hello", (string?)resolved["entry"]!["fields"]!["heading"]);
    }
}
```

:::callout{tone=warning title="The test host does not run Program.cs"}
The test host does not run your `Program.cs`. It maps `MapAronia()` only, so endpoints you map yourself in `Program.cs` are not there.
:::

`StartAsync<TModel>` adds the content model automatically, and the `configure` callback registers everything else the test needs: sites, `AddRazorSite<App>()`, event handlers, and jobs. The callback also runs once to build the template database (see below), so keep it deterministic.

`StartAsync<TModel>` takes:

| Parameter | Default | What it does |
|---|---|---|
| `configure` | (required) | Registers sites and anything else on the `AroniaBuilder`. |
| `start` | `2027-03-01T09:00:00Z` (`AroniaTestHost.DefaultStart`) | Where the fake clock starts. |
| `configuration` | none | Extra configuration keys, such as `["Aronia:Roles"] = "web,worker"`. |
| `listen` | `false` | Listen on a real loopback port (`host.Address`) instead of serving in memory, for clients in other processes such as the CLI. |
| `server` | the shared server | The PostgreSQL server to create the database on; `await AroniaPostgres.GetVectorAsync()` for vector search. A test that names a server runs on PostgreSQL, also after `AroniaSqlite.UseInTests()`. |
| `contentRoot` | the test's own folder | The folder whose appsettings files the host reads. |

The test host validates `Aronia:Sites:{id}` settings like a real host, with one exception: it ignores site addresses from appsettings files for sites the test does not register. This lets a referenced host project copy its `appsettings.Development.json` to the test output without breaking tests that serve a different site. Sites named in the test's own `configuration` argument are still rejected if unregistered, so typos there fail the test.

The host runs with `Aronia:Environment` set to `development` and gives you:

- `Authoring`: an Authoring API client signed in as the local developer (through a development token). `CreateAuthoringClient(token)` makes one with another bearer token, or none with `null`.
- `Query`: an anonymous Query API client.
- `ExecuteAsync(operation)` and `ExecuteConfirmedAsync(operation)`: run an operation through the executor as the local developer, the second confirming it with its dry run's token as a person would.
- `Clock`: the fake clock every timestamp comes from.
- `Services`: the host's service provider, for anything else.
- `ConnectionString`: the test's own database.
- `CreateHandler()`: an `HttpMessageHandler` for your own `HttpClient`, such as a visitor's.
- `RemoteAddress`: the address requests appear to come from (loopback by default).

## Test on SQLite

If your site uses [SQLite storage](aronia:$sqlite), run its tests on SQLite too. Call `AroniaSqlite.UseInTests()` once, before the first host starts:

```csharp
using System.Runtime.CompilerServices;
using Aronia.Testing;

internal static class Storage
{
    [ModuleInitializer]
    internal static void Use() => AroniaSqlite.UseInTests();
}
```

Each test host then gets its own SQLite file, and no container starts. Projects made with `--storage sqlite` already have this.

## How PostgreSQL is provided

You don't run a database for the tests. `Aronia.Testing` does this:

1. **One server per test run.** On first use it starts a `docker.io/library/postgres:18` container through Testcontainers, tuned for tests (`fsync`, `synchronous_commit`, and `full_page_writes` off), shared by every test in the process.
2. **A template database per content model.** Startup runs migrations and applies your model's schema plan to this template once per test run for each manifest hash. Because the template is keyed by the model alone, tests with different `configure` callbacks (such as different sites) share the template built by the first test, so keep `configure` deterministic.
3. **A cloned database per test.** Each `StartAsync` clones the template (`CREATE DATABASE … TEMPLATE`), which takes milliseconds. Tests run in parallel with no shared state, and disposing the host drops its database.

These environment variables change that:

| Variable | Effect |
|---|---|
| `ARONIA_TEST_POSTGRES` | A connection string to a server you run (as a superuser), used instead of the container. |
| `ARONIA_TEST_POSTGRES_IMAGE` | Another image for the container (default `docker.io/library/postgres:18`). |
| `ARONIA_TEST_PGVECTOR` | A connection string to a server with pgvector you run, for vector search tests. |
| `ARONIA_TEST_PGVECTOR_IMAGE` | The pgvector image (default `docker.io/pgvector/pgvector:pg18`). |
| `ARONIA_TEST_HOST_NETWORK` | `1` or `true` enables host-network mode; any other non-empty value disables it. Unset or empty falls back to Podman-socket detection on Linux. |
| `ARONIA_TEST_LOG` | A file the hosts append their warnings and errors to, to find the cause of a test's `500`. |
| `ARONIA_TEST_START_TIMEOUT` | Seconds to wait for a test server or test container to start, retries included (default `180`, at most 49 days). |

The pgvector server is a second shared server, started only when a test requests `server: await AroniaPostgres.GetVectorAsync()`. The default shared server remains plain PostgreSQL.

Starting a test server has a limit of 3 minutes, retries included. When it times out, the failure message says what was started and the ways on: `TESTCONTAINERS_RYUK_DISABLED=true`, `ARONIA_TEST_POSTGRES` or `ARONIA_TEST_PGVECTOR` with a server of your own, and `log_driver = "k8s-file"` under `[containers]` in `containers.conf` on Podman. After one shared server start times out, other tests waiting for that server fail at once with the same message instead of waiting again.

### Podman

With no `DOCKER_HOST` and no `/var/run/docker.sock`, `Aronia.Testing` uses the rootless Podman socket at `$XDG_RUNTIME_DIR/podman/podman.sock` (when it exists), setting `DOCKER_HOST` to it. With that socket, unless `ARONIA_TEST_HOST_NETWORK` says otherwise, the container runs on the host's network and listens on a free port of `127.0.0.1`, because rootless Podman's published ports stall mid-sized query results for about 40 ms. Testcontainers' reaper (Ryuk) works with rootless Podman; if it misbehaves on a machine, set `TESTCONTAINERS_RYUK_DISABLED=true`. The shared server is still removed when the test process exits.

If a container start hangs, the 3-minute limit fails the test and names the ways on. As well as `TESTCONTAINERS_RYUK_DISABLED=true`, you can run a Postgres server of your own with `ARONIA_TEST_POSTGRES` (and `ARONIA_TEST_PGVECTOR` for the pgvector server), or set `log_driver = "k8s-file"` under `[containers]` in `containers.conf` and restart Podman's service. Raise the limit with `ARONIA_TEST_START_TIMEOUT` when the first start has to download the images.

If your tests start their own containers, call `ContainerRuntime.Configure()` first, so they find Podman the same way.

## Seed content

For a few entries, create them from your C# types and publish them through the executor:

```csharp
var home = await host.CreateAsync(new Page { Heading = "Home", Summary = "The first page." }, MainSite.Definition, slug: "home");
await host.PublishAsync(home.Entry.Id);
```

`CreateAsync` writes a draft as the local developer; `PublishAsync` publishes it. For more than that, build a typed [plan](aronia:$plans) and apply it in one changeset:

```csharp
using Aronia.Plans;

var plan = host.Plan("Seed the site");
var home = plan.Create("home", new Page { Heading = "Home" }, MainSite.Definition, slug: "home");
plan.Create("about", new Page { Heading = "About", Summary = "Who we are" }, MainSite.Definition, parent: home, slug: "about");

var result = await host.ApplyAsync(plan.Publish());
Assert.True(result.Published);
Assert.Equal(plan.IdOf("about"), result.Steps[1].Entry);
```

Each step's entry ID is derived from the plan's namespace and the step's key (`plan.IdOf("about")`), so applying the same plan again changes nothing. Pass a namespace (`host.Plan(title, ns)`) to choose the namespace yourself. Without one, the namespace is derived from the title, so IDs are still stable as long as the title is unchanged. Without `Publish()`, the plan's changeset is left open for the test to review, schedule, or publish. `ApplyAsync` also takes a plan document (`PlanDocument`), and `dryRun: true` applies nothing.

Any other operation runs through `ExecuteAsync`, with the operation types from `Aronia.Operations.*`, or over HTTP through `host.Authoring`.

## Read it back

After the plan above, `host.Query` reads what an anonymous visitor would, as JSON from the [Query API](aronia:$query-api):

```csharp
var resolved = JsonNode.Parse(await host.Query.GetStringAsync(new Uri("sites/main/resolve?path=/about", UriKind.Relative), Ct))!;
Assert.Equal("entry", (string?)resolved["kind"]);
```

To read typed entries as a Razor template does, open a reader from the host's services:

```csharp
using Aronia.Reading;
using Microsoft.Extensions.DependencyInjection;

var site = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
var children = await site.Query<Page>().Where("parent", plan.IdOf("home")).ToListAsync(Ct);
Assert.Equal(["About"], children.Select(c => c.Entry.Heading));
```

`host.Authoring` reads drafts and changesets, as the admin does.

## Control time and scheduled publishing

Every timestamp comes from `host.Clock`, a `FakeTimeProvider`. Advance it to test time-dependent behavior.

:::callout{tone=warning title="Scheduled publishing does not run on its own"}
Because the test host runs only the `web` role, background schedules do not run automatically. Run the scheduled publisher directly after advancing the clock.
:::

In this example, a changeset updates the published front page one hour later:

```csharp
using Aronia.Operations.Changesets;
using Aronia.Operations.Entries;
using Microsoft.Extensions.DependencyInjection;

var tomorrow = await host.ExecuteAsync(new CreateChangeset { Title = "Tomorrow" });
await host.ExecuteAsync(new UpdateEntry { Entry = plan.IdOf("home"), Changeset = tomorrow.Id, Set = new JsonObject { ["heading"] = "Tomorrow's heading" } });
await host.ExecuteAsync(new ScheduleChangeset { Changeset = tomorrow.Id, PublishAt = host.Clock.GetUtcNow().AddHours(1) });

var publisher = host.Services.GetRequiredService<ScheduledPublisher>();
Assert.Equal(0, await publisher.RunDueAsync(Ct));   // not due yet

host.Clock.Advance(TimeSpan.FromHours(1));
Assert.Equal(1, await publisher.RunDueAsync(Ct));   // the one due changeset was handled
```

To run the real worker loop instead, pass `configuration: new Dictionary<string, string?> { ["Aronia:Roles"] = "web,worker" }`. Its loops tick on the fake clock, so a test advances the clock in small steps until what it waits for has happened.

## Run event handlers and jobs

[Event handlers](aronia:$event-handlers) and [jobs](aronia:$jobs) also run on the worker, which the test host doesn't run. Run them yourself, as the starter's test does:

```csharp
using Aronia.Jobs;
using Example.Cms.Reactions;
using Microsoft.Extensions.DependencyInjection;

await using var host = await AroniaTestHost.StartAsync<StarterModel>(cms => cms.AddSite<MainSite>()
    .AddEventHandler<OnPagePublished>()
    .AddJob<AnnouncePage, AnnouncePageInput>());
var home = await host.CreateAsync(new Page { Heading = "Home" }, MainSite.Definition, slug: "home");
await host.PublishAsync(home.Entry.Id);

await host.RunEventHandlersAsync(cancellationToken: Ct);                       // every handler, over every event so far
await host.Services.GetRequiredService<JobScheduler>().RunPendingAsync(Ct);    // the jobs they queued

var job = JsonNode.Parse(await host.Authoring.GetStringAsync(new Uri("jobs/pages.announce", UriKind.Relative), Ct))!;
Assert.Equal("succeeded", (string?)job["runs"]![0]!["state"]);
```

`RunEventHandlersAsync("pages.published")` runs one handler by name and returns how many events were handled. A test host's handlers start at the point where the host started, so they see only the events the test makes.

:::callout{tone=warning title="Wait before asserting event output"}
`WaitForEventsAsync()` waits until every event committed so far is readable. Event consumers read only up to the oldest open transaction on the server, so in a parallel test run another test's open transaction can briefly delay visibility of newly committed events. Call it before running any other event consumer directly and asserting its output.
:::

The search index is updated on the worker too. Run `host.Services.GetRequiredService<SearchIndexer>().RunAsync(Ct)` (from `Aronia.Search`) before testing a search.

## Restart the host or start a replica

- `RestartAsync()` stops the host and starts a new one over the same database, clock, and configuration, as a deploy would: startup runs the system migrations and the schema plan again. `RestartAsync(changes)` lays configuration changes over the old configuration (a `null` value clears a key), such as a staging environment opening a development database.
- `StartReplicaAsync()` starts a second host over the same database while the first keeps running. For a host that renders a Razor site, `StartReplicaAsync(new Dictionary<string, string?> { ["Aronia:Roles"] = "site" })` gives you a site-only host alongside the CMS. Dispose the replica before the first host.

:::callout{tone=note title="Dispose the new host after RestartAsync()"}
After `RestartAsync()`, the new host owns the database, so dispose the new host, not the old one. A replica from `StartReplicaAsync()` does not own the database, so dispose the replica before the first host, as above.
:::

## Test sign-in

`Aronia.Testing` includes local helpers for testing sign-in:

- `FakeOidcProvider.StartAsync()` runs a small OpenID Connect provider on a loopback port that signs its `User` (a `FakeOidcUser`) in at once. Pass its `HostConfiguration` (for `Aronia:Identity:Oidc`) or `ProviderConfiguration(name)` (for `Aronia:Identity:Providers:{name}`) as the host's configuration. `FakeOidcUser.Claims` adds ID token claims, such as groups for role mapping.
- `SoftwarePasskey` is a software WebAuthn authenticator, so the host runs the real passkey ceremony.
- `SignInBrowser` drives the sign-in pages with a passkey: `RegisterPasskeyAsync(link)` from an invitation or recovery link, `AuthorizeAsync(...)` through sign-in and consent, `PasswordSignInAsync`, `StepUpAsync`, and `ApproveDeviceAsync`. It talks to a real address, so start the host with `listen: true`.

## Test a Razor site

A Razor site renders inside the host, so a test asks the host for the page and checks the HTML. Register the site with `AddRazorSite<App>()` in `configure`, then send requests through `host.CreateHandler()`:

```csharp
using Aronia.Razor;
using Example.Cms;

[Fact]
public async Task A_published_page_is_rendered_by_its_template()
{
    await using var host = await AroniaTestHost.StartAsync<StarterModel>(cms => cms.AddSite<MainSite>().AddRazorSite<App>());
    var home = await host.CreateAsync(new Page { Heading = "Home", Summary = "The first page." }, MainSite.Definition, slug: "home");
    await host.PublishAsync(home.Entry.Id);

    using var visitor = new HttpClient(host.CreateHandler()) { BaseAddress = new Uri("http://localhost/") };
    var page = await visitor.GetStringAsync(new Uri("/", UriKind.Relative), Ct);
    Assert.Contains("<h1>Home</h1>", page, StringComparison.Ordinal);
}
```

Configure production settings when the test depends on them, such as `Aronia:Sites:main:Origin` in `configuration` for absolute URLs. To test custom endpoints such as [page endpoints](aronia:$razor-sites), register an `IAroniaEndpoints` implementation (from `Aronia.AspNetCore`) as a singleton in `configure` (`cms.Services.AddSingleton<IAroniaEndpoints, MyEndpoints>()`); `MapAronia()` will then map it. Static assets from `MapStaticAssets()` are not served by the test host.

Code that reads content instead of rendering HTML, such as a docs search helper, can be tested with a `SiteReader` from `SiteReaders` (see [Read it back](#read-it-back)).

## End-to-end tests with `@aronia-cms/testing`

`@aronia-cms/testing` runs [Playwright](https://playwright.dev) tests against a running host and front end. Tests run in parallel against one host without seeing each other's drafts, and published content changes only when a test publishes on purpose:

- Global setup applies a seed plan. Its IDs are deterministic, so running it again repairs any drift without changing other entries.
- Each worker gets its own changeset and a preview token for it. The fixture's `context` (not a context made with `browser.newContext()`) carries the token in the `aronia_preview` cookie (the same cookie set by the preview handshake), so the site displays the worker's drafts over published content without exposing other workers' drafts.
- The `cms` fixture writes into the worker's changeset and removes what the test created or changed afterward, unless you pass `keep: true`.
- A worker's published sandbox, under a parent page you choose, is created on first use (on the first `published: true` create or request for the `sandbox` fixture) and deleted when the worker exits.

```sh
npm install -D @aronia-cms/testing @playwright/test
```

### Define the seed

`definePlan` takes a plan typed against your generated `Schema`, so a misspelled type, field, or key is a type error, and returns the plan with each key's entry ID in `refs`:

```ts
// e2e/seed.ts
import { definePlan, type Plan } from "@aronia-cms/testing";
import type { Schema } from "../src/aronia.gen";

export const seed = definePlan({
  namespace: "6a0f3c2e-8d41-4b7a-9c5e-2f1d0b8a7e64",
  changeset: { title: "Seed the browser tests" },
  publish: true,
  steps: [
    { create: "page", key: "playground", site: "main", locale: "en", parent: { path: "/" }, fields: { slug: "playground", heading: "Playground" } },
    { create: "page", key: "greeting", site: "main", locale: "en", parent: { $key: "playground" }, fields: { slug: "greeting", heading: "Hello" } },
  ],
} as const satisfies Plan<Schema>);
```

`seed.refs.greeting` is the step's explicit `id` when the step names one, and otherwise UUIDv5 of the namespace and the key; `deterministicId(namespace, key)` computes only the latter. Pick your own namespace UUID.

### Wire up the fixtures

```ts
// e2e/global-setup.ts
import { aroniaGlobalSetup } from "@aronia-cms/testing/playwright";
import { seed } from "./seed";

export default aroniaGlobalSetup(seed, { site: "main" });
```

```ts
// e2e/fixtures.ts
import { aroniaTest } from "@aronia-cms/testing/playwright";
import { schema, type Schema } from "../src/aronia.gen";
import { seed } from "./seed";

export const test = aroniaTest<Schema>({
  site: "main",
  schema,
  sandbox: { type: "page", parent: seed.refs.playground, locale: "en", fields: (name) => ({ slug: name, heading: `Sandbox ${name}` }) },
});

export { expect } from "@aronia-cms/testing/playwright";
```

In `playwright.config.ts`, set `globalSetup: "./e2e/global-setup.ts"` and `use.baseURL` to the front end's address. The fixtures need `baseURL` to set the preview cookie.

The fixtures reach the host at `ARONIA_URL` (default `http://localhost:5180`) with the Authoring API token in `ARONIA_TOKEN`, which must be allowed to write, publish, and create preview tokens. Against a local development host, a loopback-only `Aronia:Authoring:DevelopmentToken` (see [Configuration](aronia:$configuration)) works. `baseUrl` and `token` can also be passed as options to `aroniaTest` and `aroniaGlobalSetup`.

### Write tests

```ts
// e2e/site.spec.ts
import { expect, test } from "./fixtures";
import { seed } from "./seed";

test("a draft shows in the worker's preview only", async ({ cms, page, browser }) => {
  await cms.update(seed.refs.greeting, { heading: "Draft heading" }, { locale: "en" });
  await page.goto("/playground/greeting");
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("Draft heading");

  // A browser context of your own has no preview cookie: it sees the published page.
  const visitor = await browser.newContext();
  const published = await visitor.newPage();
  await published.goto("/playground/greeting");
  await expect(published.getByRole("heading", { level: 1 })).toHaveText("Hello");
  await visitor.close();
});

test("published state comes from the worker's sandbox", async ({ cms, sandbox, page }) => {
  await cms.create("page", { slug: "live", heading: "Live in the sandbox" }, { published: true });
  await page.goto(`/playground/${sandbox.name}/live`);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("Live in the sandbox");
});
```

- `cms.create(type, fields, options)` drafts an entry in the worker's changeset, or with `published: true` publishes it in the sandbox (under its root unless `parent` says otherwise). `cms.update(id, fields, options)` changes an entry in the changeset; field names are checked against the schema.
- `cms.query` is a Query API client that reads through the worker's preview token: what the test's browser sees. `cms.authoring` is the Authoring API client, for any other operation.
- `test.use({ aroniaPreview: false })` turns the preview cookie off, so the browser sees published content only.

:::callout{tone=tip title="Filter listings by your own sandbox"}
Sandbox pages are published, so they appear in every worker's listings. A test that counts a listing should filter by its own sandbox (`sandbox.root` or `sandbox.name`) instead of asserting against the whole site.
:::

When a worker ends, its sandbox is deleted, its changeset abandoned, and its preview token revoked. A worker that crashes before then leaves them behind; the next run's global setup abandons other runs' worker changesets older than two hours and deletes the sandboxes they recorded. Pass `leftovers: false` to `aroniaGlobalSetup` to skip that, or `leftovers: { olderThanMs }` to change the age.

The Aronia repository's sample front end has a complete suite on these fixtures, in `samples/web/e2e`.
