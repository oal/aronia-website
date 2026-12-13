An Aronia host and its Postgres database can run in a few hundred megabytes, or less. Out of the box they don't try to: .NET, Npgsql and Postgres are tuned for machines with memory to spare. This guide covers the settings that bring the host and Postgres down to a small server, what each one does, and what it costs.

The front end matters too. Its page cache, indexed by cache tag (see [Front ends](aronia:$front-ends)), answers most reads without asking the host, and a publish purges only the pages it changed. That is why a small host is realistic: most visitors never reach it.

## What to expect

We measured this site (Aronia 0.1.0-preview.3, about 20 pages) in containers with memory limits. Your numbers will differ with your content, your traffic and the size of your images, so treat these as a rough guide:

- As shipped, the host used about 230–260 MB.
- With every setting below, a site that only serves reads ran with the host limited to 72 MB and Postgres to 48 MB (120 MB in all), and answered in about 7 ms at the 95th percentile.
- Reads and publishing together peaked at about 94 MB for the host and 61 MB for Postgres. Budget about 160 MB.
- If editors upload large photos, allow about 256 MB, or add swap (see [Images](#images)).

So under 128 MB for both works only for a site that is mostly read, with modest concurrency. These numbers leave out the front end's own Node process: give it its own budget.

## Use the workstation garbage collector

This is the biggest single setting. ASP.NET uses the server garbage collector, which keeps a heap per core and grows them generously for throughput. The workstation collector keeps one heap and gives memory back sooner. On this site it took the idle host from about 228 MB to 146 MB.

Set it in the host's project file:

```xml
<PropertyGroup>
  <ServerGarbageCollector>false</ServerGarbageCollector>
</PropertyGroup>
```

Or set `DOTNET_gcServer=0` in the environment, which needs no rebuild.

## Limit the connection pool

By default the host may open 65 connections to Postgres: 50 for reads and 15 for operations. Every connection is a Postgres backend process with its own memory. Under a burst of requests the pool grows, and in our tests Postgres was killed for running out of memory.

Set `Maximum Pool Size` in the connection string. The host takes it as its whole budget and splits it, about a quarter for operations (at least 2) and the rest for reads:

```text
Host=postgres;Database=aronia;Username=aronia;Password=…;Maximum Pool Size=6
```

Six gives 2 connections for operations and 4 for reads. You can set the same budget in code instead:

```csharp
cms.UsePostgres(connectionString, o => o.MaxConnections = 6)
```

A request that finds the pool full waits for a connection rather than failing. The host also keeps one connection for `LISTEN`, which wakes its background loops. At startup it logs a warning if its budget doesn't fit under Postgres's `max_connections`.

## Tune Postgres for a small machine

Postgres's defaults assume it can use a fair share of the machine. These settings make it small:

| Setting | Value | Why |
| --- | --- | --- |
| `shared_buffers` | `16MB` | The shared page cache; the default is 128 MB. |
| `max_connections` | `20` | Each connection reserves memory. |
| `work_mem` | `2MB` | Memory per sort or hash in a query. |
| `maintenance_work_mem` | `16MB` | Memory for vacuum and index builds. |
| `wal_buffers` | `1MB` | |
| `max_wal_size` | `64MB` | Fewer WAL files kept on disk. |
| `max_worker_processes` | `2` | |
| `max_parallel_workers`, `max_parallel_workers_per_gather` | `0` | No parallel queries, so no extra processes. |
| `autovacuum_max_workers` | `1` | |
| `jit` | `off` | JIT compilation costs memory and doesn't pay off for small queries. |
| `effective_cache_size` | `64MB` | A planner hint: how much the OS caches. |

Keep `max_connections` above the host's pool, plus the `LISTEN` connection, plus a few for yourself (`psql`, backups) and for the superuser reserve (3 by default). With a pool of 6, 20 is comfortable.

## Return memory after image renders

Image transforms run through libvips, which allocates with glibc's `malloc`. glibc keeps an arena per thread and holds on to memory a render used, so the host's memory stays at its peak after a burst of renders. Set:

```text
MALLOC_ARENA_MAX=2
```

With it, the host went back to its baseline after renders.

## Images

Rendering an image takes memory in proportion to its size. On this site, rendering a 24-megapixel JPEG peaked at about 96 MB of host memory for a 1920-pixel width, 117 MB for 2560 pixels and 145 MB for 3840 pixels. So your largest source images set the host's floor, not your traffic.

Render one image at a time, on one libvips thread:

```text
Aronia__Media__MaxConcurrentTransforms=1
Aronia__Media__LibvipsThreads=1
```

Then pick one or more of these:

- Lower `Aronia:Media:MaxPixels` (64 megapixels by default), so the host refuses uploads larger than you can afford to render. It is checked from the image's header, before decoding.
- Limit `Aronia:Media:Widths`, the widths a URL may ask for without a signature. Without 2560 and 3840 in the list, nobody can ask for the largest renders.
- Give the machine a small swap file, so a rare peak is slow instead of fatal.

Renders are cached, so each size of each image costs this once.

:::callout{tone=tip title="Process large photos before upload"}
If editors upload photos straight from a camera, asking them to export at 2–3000 pixels on the long side does more for memory than any setting.
:::

## Publish smaller

Two publish settings save a little memory and startup time:

- **ReadyToRun** compiles the code ahead of time, so less of it is compiled in memory at startup. It needs a runtime identifier: `linux-x64`, or `linux-arm64` on an ARM server.
- **Invariant globalization** leaves out the ICU culture data.

```xml
<PropertyGroup>
  <ServerGarbageCollector>false</ServerGarbageCollector>
  <InvariantGlobalization>true</InvariantGlobalization>
  <PublishReadyToRun>true</PublishReadyToRun>
  <RuntimeIdentifiers>linux-x64</RuntimeIdentifiers>
</PropertyGroup>
```

```sh
dotnet publish -c Release -r linux-x64 --self-contained false
```

The template's projects restore from a lock file, in locked mode when `ContinuousIntegrationBuild` is set. `RuntimeIdentifiers` adds the runtime to the lock file: run `dotnet restore` once after adding it, and commit the updated `packages.lock.json`.

:::callout{tone=warning title="Invariant globalization and the host's own pages"}
The host's sign-in pages and emails come in English and Norwegian. In invariant mode .NET can't create the Norwegian culture, so leave invariant globalization off if anyone uses the host in Norwegian.
:::

Native AOT isn't an option: the host doesn't support it today, and it wouldn't save much over ReadyToRun.

## Optional runtime settings

These help at the margins:

- `DOTNET_GCConserveMemory=9` makes the collector compact harder to keep the heap small (0 to 9).
- `DOTNET_TieredPGO=0` turns off dynamic profile-guided optimisation, which saves the memory its instrumented code and data take.
- `DOTNET_GCHeapHardLimit` caps the managed heap. The value is in hexadecimal bytes: `0x2000000` is 32 MB. In a container without it, the collector allows itself 75% of the container's limit.

:::callout{tone=warning title="Don't cap the heap too low"}
With a 24 MB heap cap, publishing failed with `OutOfMemoryException`. 32 MB or more was safe on this site.
:::

## A complete example

A Compose file for Postgres and the host, with every setting above. It assumes the host's project file has the settings from [Publish smaller](#publish-smaller).

```yaml
services:
  postgres:
    image: postgres:18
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
      # The project file sets the workstation collector; this does the same without a rebuild.
      DOTNET_gcServer: "0"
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

The limits here, 64 MB for Postgres and 128 MB for the host, leave room for publishing and moderate images. Lower them only after you have watched your own peaks. A real deployment needs more of the host's settings (its public URL, the first administrator, the front end's webhook); see the Compose file in [this site's repository](https://github.com/oal/aronia-website/blob/main/docker-compose.yml) for a complete one.

The image's Dockerfile restores as usual and publishes for the runtime, as in [this site's](https://github.com/oal/aronia-website/blob/main/deploy/cms.Dockerfile) with one change:

```dockerfile
RUN dotnet publish MySite.Cms/MySite.Cms.csproj -c Release -o /app --no-restore \
    -r linux-x64 --self-contained false
```

## Check it

Watch memory while you browse the site, publish a changeset and upload an image:

```sh
docker stats
```

`docker stats` shows current use. For the highest use since the container started, read its cgroup's `memory.peak`:

```sh
docker exec <cms container> cat /sys/fs/cgroup/memory.peak
```

If a container was killed for running out of memory, `docker inspect` says so (`"OOMKilled": true`), and the host's log ends without a shutdown message.

The host answers `/health/ready` once it has started, the database answers and the schema is applied:

```sh
curl -fsS http://localhost:8080/health/ready
```

Check it after a restart, and keep watching `memory.peak` for a while after you change a limit: the peaks come from publishing and image renders, not from the quiet hours.
