An Aronia host whose front end runs elsewhere (Astro, TanStack Start, or anything that reads the [APIs](aronia:$apis)) can be published as a native binary with .NET's native AOT. The host starts in a fraction of the time, uses less memory, and needs no .NET runtime in its container.

It is optional: an ordinary publish is the default, and the better choice when none of that matters to you. The native build is slower, needs a C toolchain, and is stricter about the code you add.

:::callout{tone=note title="Version"}
Native AOT needs Aronia 0.1.0-preview.9 or later.
:::

## Check that your host can use it

| | |
|---|---|
| Works | The `Aronia` package (the Query API, GraphQL, the Authoring API, the admin, sign-in, and remote MCP), `Aronia.Postgres`, `Aronia.Sqlite`, `Aronia.Assistant`, `Aronia.Media.NetVips`, `Aronia.Search.Vector`, `Aronia.Blobs.S3`, and `Aronia.Blobs.Azure` |
| Doesn't work | A site rendered in the host with `Aronia.Razor`, and the [EF Core bridge](aronia:$ef-core), `Aronia.EntityFrameworkCore`. Both depend on reflection |

Your own code and the other packages you reference have to work under native AOT too:

- Serialize JSON through a source-generated `JsonSerializerContext`, as a [job's input](aronia:$jobs) already does. Reflection-based serialization is off.
- Avoid finding or creating types by reflection at runtime.

Aronia's end-to-end tests run a native host on Linux x64. They don't exercise S3, Azure Blob Storage, or vector search, so try those yourself before you rely on them. Other platforms may work, but aren't tested.

For a host that can't use it, [ReadyToRun](aronia:$small-server) gives some of the startup gain without these limits.

## Turn it on

Set `PublishAot` in the host's project file, with the platform you deploy to:

```xml
<!-- Your CMS host .csproj (e.g. MySite.Cms/MySite.Cms.csproj) -->
<PropertyGroup>
  <PublishAot>true</PublishAot>
  <RuntimeIdentifiers>linux-x64</RuntimeIdentifiers>
  <!-- Keeps hot reload working in dotnet watch and aronia dev. -->
  <StartupHookSupport Condition="'$(Configuration)' == 'Debug'">true</StartupHookSupport>
</PropertyGroup>
```

`dotnet run` and `dotnet aronia dev` still run the host on the ordinary .NET runtime, with reflection-based JSON already off so a missing JSON context surfaces during development. (The repository's own sample gates AOT behind a conditional `$(ExampleAot)` property rather than hard-coding it.) Without the `StartupHookSupport` line, `PublishAot` also turns hot reload off.

### Update the lock file

Run `dotnet restore` and commit the updated `packages.lock.json`. It now pins the native compiler to the version bundled with your SDK, which matters in two cases:

- **You build in locked mode** (projects from the template do when `ContinuousIntegrationBuild` is set). Restore with the same SDK version the build uses, and pin that version in the build's SDK image instead of the moving `10.0` tag. After an SDK update, restore again and commit the result.
- **Your SDK comes from a Linux distribution's packages.** It may supply its own copies of the compiler packages, which then don't match the ones on nuget.org. Set `DisableImplicitLibraryPacksFolder` to `true` in `Directory.Build.props`, delete `microsoft.dotnet.ilcompiler` and `microsoft.net.illink.tasks` from `~/.nuget/packages`, and run `dotnet restore --force-evaluate`.

## Publish it

Publish on the operating system and processor architecture you deploy to, with the C toolchain installed (clang and the zlib headers on Debian and Ubuntu):

```sh
dotnet publish Example.Cms -c Release -o out
```

The binary is for the machine you publish on, so omit `-r`: it would also apply to the model project and fail a locked restore there.

Read the warnings. Any warning starting with `IL` flags code that might fail in the native binary even though it compiled. Template projects treat warnings as errors, so it stops the build or publish; keep it that way.

In a container, build on the SDK image and run on `runtime-deps`, which has the system libraries but no .NET:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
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

Keep build output out of the image's build with a `.dockerignore`:

```text
**/bin
**/obj
web/node_modules
```

On an ARM machine, such as a Mac with Apple silicon, build with `--platform linux/amd64` for an x64 server. The `.dbg` file holds the native debug symbols; store it somewhere if you want readable crash dumps.

Configuration, volumes, and roles are the same as for any host: see [Deploy Aronia to production](aronia:$deploy). Only the host's commands change, since there is no `.dll` to run:

```sh
docker exec <cms container> ./Example.Cms recovery-link admin@example.com
```

## Check that it worked

1. `GET /health/ready` returns `200`.
2. Sign in at `/admin`, open an entry that has an image, and publish a change.
3. Run every custom job and event handler once. They are the code most likely to behave differently.

In general, a native host starts substantially faster, uses less idle memory, and ships in a smaller container image because no .NET runtime is included. Exact figures depend on your content model, GC settings, and traffic, so measure on your own workload after publishing. See [Run Aronia on a small server](aronia:$small-server) for settings that lower memory usage further.
