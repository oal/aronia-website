An Aronia host and its Postgres database can run comfortably in a few hundred megabytes of RAM, or even less. Out of the box, however, .NET, Npgsql, and Postgres assume memory is plentiful. This guide walks through the settings that bring both down to a small server, what each setting changes, and the trade-offs involved.

Your front end plays a role too. Its tag-indexed page cache (see [Headless front ends](aronia:$headless)) serves most reads without hitting the host, and each publish purges only the affected pages. That is what makes a small host practical: most visitors never touch it.

If one process serves your site, a SQLite file can replace Postgres altogether: see [Keep a small site in SQLite](aronia:$sqlite).

## What to expect

We benchmarked this site (running Aronia 0.1.0-preview.3 with around 20 pages) inside memory-limited containers. Your numbers will vary with your content, traffic, and image sizes, so treat these as a rough baseline:

- **Defaults:** The host used roughly 230–260 MB.
- **Tuned, read-only:** With every setting below applied, a read-only site ran with the host capped at 72 MB and Postgres at 48 MB (120 MB total), responding at roughly 7 ms p95.
- **Tuned, reads + publishing:** Peaked around 94 MB for the host and 61 MB for Postgres. Budget about 160 MB.
- **With large photo uploads:** Budget at least 256 MB, or configure swap (see [Images](#images)).

Running both services under 128 MB is realistic only for mostly read-heavy sites with modest concurrency. If you run a separate Node.js front end, budget memory for that process separately (an in-process Razor front end shares the host's memory budget).

## Switch to the workstation garbage collector

This single setting makes the biggest difference. ASP.NET Core defaults to the server garbage collector, which allocates a heap per CPU core and grows aggressively for throughput. The workstation collector maintains one heap and returns memory to the OS much sooner, and `ConserveMemory` makes it compact rather than grow. On this site, switching cut idle host memory from roughly 228 MB to 146 MB. A container's memory limit alone doesn't do the same: on two cores in 576 MB, the host ended a round of everyday work at 187 MB with these settings and 292 MB without.

Projects made from the template set both, in releases after 0.1.0-preview.10. For an older project, add them to the host's `.csproj` file:

```xml
<PropertyGroup>
  <ServerGarbageCollection>false</ServerGarbageCollection>
</PropertyGroup>
<ItemGroup>
  <RuntimeHostConfigurationOption Include="System.GC.ConserveMemory" Value="9" />
</ItemGroup>
```

Alternatively, set `DOTNET_gcServer=0` and `DOTNET_GCConserveMemory=9` in the environment to apply them without rebuilding.

Single requests are as fast with these settings. Many readers at once are slower: 16 at once took a sixth longer on two cores, and twice as long on 32. On a large machine that serves bursts of readers, set `ServerGarbageCollection` to `true` and leave out `ConserveMemory`.

## Cap the connection pool

By default, the host can open 6 Postgres connections per processor, at least 10 and at most 65: on a 2-core server that is 12, 9 for reads and 3 for authoring operations. Each connection spawns a Postgres backend process with its own memory footprint, which it keeps until the connection closes; idle connections close after a minute. Under traffic bursts, a large pool can still push Postgres past its memory limit and trigger an OOM kill.

Set `Maximum Pool Size` in your connection string. The host treats that number as its total budget, reserving roughly a quarter for operations (at least 2) and the rest for reads:

```text
Host=postgres;Database=aronia;Username=aronia;Password=…;Maximum Pool Size=6
```

A pool of 6 allocates 2 connections for operations and 4 for reads. You can also configure this in code:

```csharp
cms.UsePostgres(connectionString, o => o.MaxConnections = 6)
```

When all connections are busy, incoming requests wait for a free connection instead of failing immediately. The host also holds one dedicated `LISTEN` connection to wake background loops, and logs a startup warning if its total connection budget exceeds Postgres's `max_connections`.

## Tune Postgres for low memory

Postgres's defaults assume it can claim a substantial share of the machine. These settings keep its footprint small:

| Setting | Value | Why |
| --- | --- | --- |
| `shared_buffers` | `16MB` | Shared page cache (default is 128 MB). |
| `max_connections` | `20` | Each connection reserves memory. |
| `work_mem` | `2MB` | Per-sort and per-hash memory budget in queries. |
| `maintenance_work_mem` | `16MB` | Memory limit for `VACUUM` and index builds. |
| `wal_buffers` | `1MB` | Keeps WAL buffer overhead minimal. |
| `max_wal_size` | `64MB` | Reduces WAL files retained on disk. |
| `max_worker_processes` | `2` | Caps background worker processes. |
| `max_parallel_workers`, `max_parallel_workers_per_gather` | `0` | Disables parallel queries so no extra worker processes spawn. |
| `autovacuum_max_workers` | `1` | Limits autovacuum to a single worker. |
| `jit` | `off` | JIT compilation adds memory overhead without helping small queries. |
| `effective_cache_size` | `64MB` | Planner hint reflecting how much the OS caches. |

Set `max_connections` higher than the host's pool plus its `LISTEN` connection, a few slots for maintenance (`psql`, backups), and Postgres's superuser reserve (3 by default). With a pool size of 6, `20` leaves comfortable headroom.

## Return memory after image transforms

Image transforms run through libvips, which allocates memory via glibc's `malloc`. By default, glibc keeps an allocation arena per thread and retains memory after a burst of transforms, leaving host memory stuck near its peak. Set:

```text
MALLOC_ARENA_MAX=2
```

With this set, host memory returns to its baseline once transforms finish.

## Images

Image rendering consumes memory in proportion to source dimensions. On this site, transforming a 24-megapixel JPEG peaked at roughly 96 MB of host memory for a 1920 px output, 117 MB for 2560 px, and 145 MB for 3840 px. On a small server, your largest source images, not your traffic, set the memory floor.

Limit transforms to one image at a time on a single libvips thread:

```text
Aronia__Media__MaxConcurrentTransforms=1
Aronia__Media__LibvipsThreads=1
```

Then combine one or more of the following safeguards:

- Lower `Aronia:Media:MaxPixels` (64 megapixels by default) so the host rejects uploads larger than you can afford to decode. The limit is checked from image headers before decoding begins.
- Restrict `Aronia:Media:Widths`, the list of widths allowed in unsigned image URLs. Removing `2560` and `3840` prevents visitors from requesting the heaviest transforms.
- Add a small swap file so an occasional peak slows down briefly instead of crashing the container.

Rendered variants are cached, so each image size incurs this cost only once.

:::callout{tone=tip title="Resize large photos before uploading"}
If editors upload full-resolution camera photos, exporting them at 2,000–3,000 pixels on the long edge saves more memory than any server setting.
:::

## Publish a leaner build

Two .NET publish options trim memory usage and startup time further:

- **ReadyToRun** precompiles IL ahead of time, reducing JIT memory overhead at startup. Specify a runtime identifier: `linux-x64`, or `linux-arm64` for ARM servers.
- **Invariant globalization** omits ICU culture data.

```xml
<PropertyGroup>
  <ServerGarbageCollection>false</ServerGarbageCollection>
  <InvariantGlobalization>true</InvariantGlobalization>
  <PublishReadyToRun>true</PublishReadyToRun>
  <RuntimeIdentifiers>linux-x64</RuntimeIdentifiers>
</PropertyGroup>
```

```sh
dotnet publish -c Release -r linux-x64 --self-contained false
```

Template projects restore in locked mode when `ContinuousIntegrationBuild` is enabled. Because adding `RuntimeIdentifiers` updates the lockfile, run `dotnet restore` once locally and commit the updated `packages.lock.json`.

:::callout{tone=warning title="Invariant globalization and localized host pages"}
The host's built-in sign-in pages and emails support English and Norwegian. Under invariant globalization, .NET cannot construct the Norwegian culture, so leave `InvariantGlobalization` disabled if anyone uses the host in Norwegian. Razor pages also render in the host's culture under invariant globalization, since no locale's culture can be found.
:::

If your front end runs outside the host, you can go further and [publish a native AOT host](aronia:$native-aot), which has no JIT compiler at all. It replaces ReadyToRun and doesn't support Razor sites.

## Optional runtime knobs

These settings squeeze out a little more headroom at the margins:

- `DOTNET_GCConserveMemory=9` tells the GC to compact more aggressively to keep the heap small (scale of 0 to 9).
- `DOTNET_TieredPGO=0` disables dynamic profile-guided optimization, avoiding the memory cost of instrumented code and profile data.
- `DOTNET_GCHeapHardLimit` sets a hard cap on the managed heap in hexadecimal bytes (`0x2000000` = 32 MB). Without it, the GC allows the heap to grow to 75% of the container's memory limit.

:::callout{tone=warning title="Don't set the heap cap too low"}
With a 24 MB heap cap, publishing failed with `OutOfMemoryException`. Setting 32 MB or higher was reliable on this site.
:::

## Complete Docker Compose example

This Compose file brings together all of the settings above for Postgres and the CMS host, assuming your host `.csproj` includes the settings from [Publish a leaner build](#publish-a-leaner-build):

```yaml
services:
  postgres:
    image: docker.io/library/postgres:18
    restart: unless-stopped
    mem_limit: 64m
    environment:
      POSTGRES_USER: aronia
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:?set POSTGRES_PASSWORD}
      POSTGRES_DB: aronia
    command:
      - postgres
      - -c
      - shared_buffers=16MB
      - -c
      - max_connections=20
      - -c
      - work_mem=2MB
      - -c
      - maintenance_work_mem=16MB
      - -c
      - wal_buffers=1MB
      - -c
      - max_wal_size=64MB
      - -c
      - max_worker_processes=2
      - -c
      - max_parallel_workers=0
      - -c
      - max_parallel_workers_per_gather=0
      - -c
      - autovacuum_max_workers=1
      - -c
      - jit=off
      - -c
      - effective_cache_size=64MB
    volumes:
      - pgdata:/var/lib/postgresql

  cms:
    build:
      context: .
      dockerfile: deploy/cms.Dockerfile
    restart: unless-stopped
    mem_limit: 128m
    depends_on: [postgres]
    environment:
      ConnectionStrings__aronia: Host=postgres;Database=aronia;Username=aronia;Password=${POSTGRES_PASSWORD};Maximum Pool Size=6
      Aronia__Environment: production
      # The project file sets these; this does the same without a rebuild.
      DOTNET_gcServer: "0"
      DOTNET_GCConserveMemory: "9"
      DOTNET_GCConserveMemory: "9"
      DOTNET_TieredPGO: "0"
      # 48 MB (hexadecimal). Leave it out, or keep it at 32 MB or more.
      DOTNET_GCHeapHardLimit: "0x3000000"
      MALLOC_ARENA_MAX: "2"
      Aronia__Media__MaxConcurrentTransforms: "1"
      Aronia__Media__LibvipsThreads: "1"
      # Refuse uploads over 30 megapixels.
      Aronia__Media__MaxPixels: "30000000"
    volumes:
      - blobs:/data/blobs

volumes:
  pgdata:
  blobs:
```

Memory limits of 64 MB for Postgres and 128 MB for the host leave safe room for publishing and moderate image uploads. Tighten them only after observing your own peak usage. A full production deployment also needs settings like the site's public origin, initial admin bootstrap, and revalidation webhooks. See [Deploy Aronia to production](aronia:$deploy) and [this site's Compose file](https://github.com/oal/aronia-website/blob/main/docker-compose.yml) for a complete reference.

In your Dockerfile, restore as usual and pass the runtime identifier to `dotnet publish` (matching [this site's Dockerfile](https://github.com/oal/aronia-website/blob/main/deploy/cms.Dockerfile) with one addition):

```dockerfile
RUN dotnet publish MySite.Cms/MySite.Cms.csproj -c Release -o /app --no-restore \
    -r linux-x64 --self-contained false
```

## Verify under load

Monitor memory while browsing pages, publishing a changeset, and uploading an image:

```sh
docker stats
```

`docker stats` reports current usage. To check the high-water mark since container startup, read the cgroup's `memory.peak` file:

```sh
docker exec <cms container> cat /sys/fs/cgroup/memory.peak
```

If a container gets OOM-killed, `docker inspect` reports `"OOMKilled": true` and the host logs end abruptly without a shutdown message.

The host responds on `/health/ready` once startup completes, Postgres is reachable, and the schema has been applied (it turns unhealthy again if an event consumer's oldest pending event is older than `Aronia:Health:MaxOutboxLag`, 10 minutes by default; a lagging advisory consumer only makes it degraded):

```sh
curl -fsS http://localhost:8080/health/ready
```

Check `/health/ready` after restarts and keep an eye on `memory.peak` after lowering any limit. Memory spikes happen during publishes and image transforms, not while idle.
