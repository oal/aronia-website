If your front end runs outside the Aronia host (for example, Astro, TanStack Start, or another client of the [APIs](aronia:$apis)), you can publish the host as a native binary with .NET native AOT. A native binary starts faster, uses less memory, and needs no .NET runtime in its container.

Native AOT is optional. Standard publishing is the default and is usually the better choice unless startup time, memory, or image size matters for your deployment. A native build takes longer, requires a C toolchain, and restricts reflection in your own code.

:::callout{tone=note title="Version"}
Native AOT needs Aronia 0.1.0-preview.9 or later. `Aronia.Statistics`, listed below, needs 0.1.0-preview.17 or later.
:::

## Check that your host can use it

| Support | Components |
|---|---|
| Works | The `Aronia` package (the Query API, GraphQL, the Authoring API, the admin, sign-in, and remote MCP), `Aronia.Postgres`, `Aronia.Sqlite`, `Aronia.Assistant`, `Aronia.Statistics`, `Aronia.Media.NetVips`, `Aronia.Search.Vector`, `Aronia.Blobs.S3`, and `Aronia.Blobs.Azure` |
| Doesn't work | In-host sites rendered with `Aronia.Razor`, and the [EF Core bridge](aronia:$ef-core) (`Aronia.EntityFrameworkCore.Postgres` and `.Sqlite`), because both depend on reflection |

Your own code and any other packages you reference must also work under native AOT:

- Serialize JSON through a source-generated `JsonSerializerContext`, as a [job's input](aronia:$jobs) already does. Reflection-based serialization is disabled.
- Avoid finding or creating types with reflection at runtime.

Aronia's end-to-end tests run a native host on Linux x64. The sample references both the S3 and vector search packages, so their AOT analyzers run on every build. Other platforms may work, but are not tested.

:::callout{tone=warning title="S3, vector search, and Azure blobs are build-checked only"}
The end-to-end tests do not exercise S3 or vector search at runtime, and the sample does not reference Azure Blob Storage at all. Test all three yourself before relying on them.
:::

If your host cannot use native AOT, [ReadyToRun](aronia:$small-server) gives part of the startup improvement without these limits.

## Turn it on

Set `PublishAot` in the host's project file, along with the platform you deploy to:

```xml
<!-- Your CMS host .csproj (e.g. MySite.Cms/MySite.Cms.csproj) -->
<PropertyGroup>
  <PublishAot>true</PublishAot>
  <RuntimeIdentifiers>linux-x64</RuntimeIdentifiers>
  <!-- Keeps hot reload working in dotnet watch and aronia dev. -->
  <StartupHookSupport Condition="'$(Configuration)' == 'Debug'">true</StartupHookSupport>
</PropertyGroup>
<PropertyGroup Condition="'$(PublishAot)' == 'true'">
  <NuGetLockFilePath>packages.aot.lock.json</NuGetLockFilePath>
  <RestoreLockedMode>false</RestoreLockedMode>
</PropertyGroup>
```

`dotnet run` and `dotnet aronia dev` still run the host on the standard .NET runtime. Reflection-based JSON serialization stays disabled there, so a missing JSON context fails during development. Without the `StartupHookSupport` line, `PublishAot` also turns hot reload off. In the repository's sample, AOT is gated behind a conditional `$(ExampleAot)` property instead of being enabled unconditionally.

### Update the lock file

Run `dotnet restore` and commit the updated `packages.lock.json`. Publishing as native AOT also restores the native compiler's packages, so keep a separate AOT lock file for that graph instead of letting the publish restore rewrite `packages.lock.json`. The sample host, when `$(ExampleAot)` is true, points `NuGetLockFilePath` at `obj/packages.aot.lock.json` and sets `RestoreLockedMode` to `false`; `src/Aronia.Cli` instead commits a `packages.aot.lock.json` and points `NuGetLockFilePath` at it when `PublishAot` is true. The AOT lock file pins the native compiler to the version bundled with your SDK. Keep two things in mind:

If you build in locked mode (projects from the template do when `ContinuousIntegrationBuild` is set), restore with the same SDK version that your CI build uses. Pin that exact version in the build's SDK image instead of using the moving `10.0` tag. After an SDK update, run `dotnet restore --force-evaluate` again, with `PublishAot` on so the AOT lock file refreshes too, and commit the updated lock files.

If your SDK comes from a Linux distribution's packages, it may supply its own copies of the compiler packages that do not match nuget.org. Set `DisableImplicitLibraryPacksFolder` to `true` in `Directory.Build.props` and run `dotnet restore --force-evaluate`.

## Publish it

Publish on the operating system and processor architecture you deploy to, with the C toolchain installed (`clang` and the `zlib` headers on Debian and Ubuntu):

```sh
dotnet publish Example.Cms -c Release -o out
```

The binary targets the machine you publish on, so omit `-r`. Passing `-r` also applies to the model project and causes a locked restore to fail there.

Check the build warnings.

:::callout{tone=warning title="IL warnings may fail in the native binary"}
Any warning starting with `IL` flags code that compiled but might fail in the native binary. Template projects treat these warnings as errors and stop the build or publish; keep that setting enabled.
:::

In a container, build on the SDK image and run on `runtime-deps`, which includes the system libraries without .NET:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
RUN apt-get update && apt-get install -y --no-install-recommends clang zlib1g-dev
WORKDIR /src
COPY . .
RUN dotnet publish Example.Cms -c Release -o /app && rm -f /app/*.dbg /app/*.pdb

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0
WORKDIR /app
# Npgsql loads GSSAPI at startup and logs an error without it.
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*
RUN mkdir -p /data/blobs && chown app:app /data/blobs
ENV Blobs__Root=/data/blobs \
    ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app .
USER app
EXPOSE 8080
ENTRYPOINT ["./Example.Cms"]
```

Keep build output out of the Docker build context with a `.dockerignore` file:

```text
**/bin
**/obj
web/node_modules
```

On an ARM machine such as an Apple silicon Mac, build with `--platform linux/amd64` when targeting an x64 server. The `.dbg` file holds native debug symbols; store it outside the runtime image if you want readable crash dumps.

Configuration, volumes, and roles work the same way as on a standard host; see [Deploy Aronia to production](aronia:$deploy). Only host CLI invocations change, because there is no `.dll` file to pass to `dotnet`:

```sh
docker exec <cms container> ./Example.Cms recovery-link admin@example.com
```

## Check that it worked

1. `GET /health/ready` returns `200`.
2. Sign in at `/admin`, open an entry that has an image, and publish a change.
3. Run every custom job and event handler once, because they are the code most likely to behave differently under AOT.

A native host starts faster, uses less idle memory, and ships in a smaller container image without the .NET runtime. Actual numbers depend on your content model, GC settings, and traffic, so measure your own workload after publishing. See [Run Aronia on a small server](aronia:$small-server) for settings that lower memory usage further.
