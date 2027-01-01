`Aronia.Testing` runs .NET integration tests in-process against a real database and a fake clock. This reference lists what `AroniaTestHost.StartAsync<TModel>` takes, what the host gives you, how PostgreSQL is provided, and the sign-in helpers. For the steps of a test, see [Test your site](aronia:$testing).

## StartAsync parameters

`StartAsync<TModel>` adds the content model automatically, and its `configure` callback registers everything else the test needs: sites, `AddRazorSite<App>()`, event handlers, and jobs. It takes:

| Parameter | Default | What it does |
|---|---|---|
| `configure` | (required) | Registers sites and anything else on the `AroniaBuilder`. |
| `start` | `2027-03-01T09:00:00Z` (`AroniaTestHost.DefaultStart`) | Where the fake clock starts. |
| `configuration` | none | Extra configuration keys, such as `["Aronia:Roles"] = "web,worker"`. |
| `listen` | `false` | Listen on a real loopback port (`host.Address`) instead of serving in memory, for clients in other processes such as the CLI. |
| `server` | the shared server | The PostgreSQL server to create the database on; `await AroniaPostgres.GetVectorAsync()` for vector search. A test that names a server runs on PostgreSQL, also after `AroniaSqlite.UseInTests()`. |
| `contentRoot` | the test's own folder | The folder whose appsettings files the host reads. |

The test host validates `Aronia:Sites:{id}` settings like a real host, with one exception: it ignores site addresses from appsettings files for sites the test does not register. This lets a referenced host project copy its `appsettings.Development.json` to the test output without breaking tests that serve a different site. Sites named in the test's own `configuration` argument are still rejected if unregistered, so typos there fail the test.

## Host members

The host runs with `Aronia:Environment` set to `development` and gives you:

- `Authoring`: an Authoring API client signed in as the local developer (through a development token). `CreateAuthoringClient(token)` makes one with another bearer token, or none with `null`.
- `Query`: an anonymous Query API client.
- `ExecuteAsync(operation)` and `ExecuteConfirmedAsync(operation)`: run an operation through the executor as the local developer, the second confirming it with its dry run's token as a person would.
- `Clock`: the fake clock every timestamp comes from.
- `Services`: the host's service provider, for anything else.
- `ConnectionString`: the test's own database.
- `CreateHandler()`: an `HttpMessageHandler` for your own `HttpClient`, such as a visitor's.
- `RemoteAddress`: the address requests appear to come from (loopback by default).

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

## Test sign-in

`Aronia.Testing` includes local helpers for testing sign-in:

- `FakeOidcProvider.StartAsync()` runs a small OpenID Connect provider on a loopback port that signs its `User` (a `FakeOidcUser`) in at once. Pass its `HostConfiguration` (for `Aronia:Identity:Oidc`) or `ProviderConfiguration(name)` (for `Aronia:Identity:Providers:{name}`) as the host's configuration. `FakeOidcUser.Claims` adds ID token claims, such as groups for role mapping.
- `SoftwarePasskey` is a software WebAuthn authenticator, so the host runs the real passkey ceremony.
- `SignInBrowser` drives the sign-in pages with a passkey: `RegisterPasskeyAsync(link)` from an invitation or recovery link, `AuthorizeAsync(...)` through sign-in and consent, `PasswordSignInAsync`, `StepUpAsync`, and `ApproveDeviceAsync`. It talks to a real address, so start the host with `listen: true`.
