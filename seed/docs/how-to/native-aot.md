An Aronia host whose front end runs elsewhere (Astro, TanStack Start, or anything that reads the [APIs](aronia:$apis)) can be published as a native binary with .NET's native AOT. The host starts in a fraction of the time, uses less memory, and needs no .NET runtime in its container.

It is optional: an ordinary publish is the default, and the better choice when none of that matters to you. The native build is slower, needs a C toolchain, and asks more of the code you add.

:::callout{tone=note title="Version"}
Native AOT needs a version of Aronia after 0.1.0-preview.8.
:::

## Check that your host can use it

| | |
|---|---|
| Works | The `Aronia` package (the Query API, GraphQL, the Authoring API, the admin, sign-in, and remote MCP), `Aronia.Assistant`, `Aronia.Media.NetVips`, `Aronia.Search.Vector`, `Aronia.Blobs.S3`, and `Aronia.Blobs.Azure` |
| Doesn't work | A site rendered in the host with `Aronia.Razor`, and the [EF Core bridge](aronia:$ef-core), `Aronia.EntityFrameworkCore`. Both depend on reflection |

Your own code and the other packages you reference have to work under native AOT too:

- Serialize JSON through a source-generated `JsonSerializerContext`, as a [job's input](aronia:$jobs) already does. Reflection-based serialization is off.
- Avoid finding or creating types by reflection at runtime.

Aronia is tested as a native binary on Linux x64. Other platforms may work, but aren't tested.

For a host that can't use it, [ReadyToRun](aronia:$small-server) gives some of the startup gain without these limits.

## Turn it on

Set `PublishAot` in the host's project file, with the platform you deploy to:

```xml
<!-- Example.Cms/Example.Cms.csproj -->
<PropertyGroup>
  <PublishAot>true</PublishAot>
  <RuntimeIdentifiers>linux-x64</RuntimeIdentifiers>
</PropertyGroup>
```

Run `dotnet restore` and commit the updated `packages.lock.json`: projects from the template restore in locked mode when `ContinuousIntegrationBuild` is set.

`dotnet run` and `dotnet aronia dev` still run the host the ordinary way, but with reflection-based JSON already off, so a missing JSON context shows up while you develop.

## Publish it

Publish on the operating system you deploy to, with its C toolchain installed (clang and the zlib headers on Debian and Ubuntu):

```sh
dotnet publish Example.Cms -c Release -o out
```

The binary is for the machine you publish on, so leave out `-r`: it would reach the model project too, and fail a locked restore there.

Read the warnings. One that starts with `IL` names code that may fail in the native binary even though it compiled. Projects from the template treat warnings as errors, so there it stops the publish; keep it that way.

In a container, build on the SDK image and run on `runtime-deps`, which has the system libraries but no .NET:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
RUN apt-get update && apt-get install -y --no-install-recommends clang zlib1g-dev
WORKDIR /src
COPY . .
RUN dotnet publish Example.Cms -c Release -o /app && rm -f /app/*.dbg /app/*.pdb

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0
WORKDIR /app
# Npgsql loads GSSAPI at startup.
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*
RUN mkdir -p /data/blobs && chown app:app /data/blobs
ENV Blobs__Root=/data/blobs \
    ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app .
USER app
EXPOSE 8080
ENTRYPOINT ["./Example.Cms"]
```

Keep `bin`, `obj`, and `web/node_modules` out of the build with a `.dockerignore`. The `.dbg` file holds the native debug symbols; store it somewhere if you want readable crash dumps.

Configuration, volumes, and roles are the same as for any host: see [Deploy Aronia to production](aronia:$deploy). Only the host's commands change, since there is no `.dll` to run:

```sh
docker exec <cms container> ./Example.Cms recovery-link admin@example.com
```

## Check that it worked

1. `GET /health/ready` answers `200`.
2. Sign in at `/admin`, open an entry that has an image, and publish a change.
3. Run every job and event handler of your own once. They are the code most likely to behave differently.

As a rough guide, we ran a newly created project in a container both ways. The native host was ready about 0.1 seconds after a restart instead of 0.65, used about 115 MB idle instead of 150 MB, and its image was 205 MB instead of 335 MB. Under load the memory use of the two comes closer, so measure with your own content. [Run Aronia on a small server](aronia:$small-server) has the settings that lower it further.
