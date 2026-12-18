Assets in Aronia are full content entries with binary files stored as immutable, content-addressed **blobs**, each identified by its SHA-256 hash. They share the same draft, [changeset](aronia:$changesets), localization, reference-tracking, and publish lifecycle as pages and entries.

## Asset types

Aronia ships four built-in asset types in the `Aronia.Assets` namespace (`Image`, `Video`, `Audio`, and `File`), included automatically in your schema manifest whenever a content field references one (`Asset<Aronia.Assets.Image>` or `Asset<IImage>`). Each includes an invariant `Blob` field alongside localized metadata such as `Alt`, `Title`, and `Caption`.

You can also declare custom asset types by applying `[Asset("key")]` and implementing `IImage`, `IVideo`, `IAudio`, or `IFile` when you need extra metadata such as photographer credits or licensing terms:

```csharp
[Asset("photo"), Localized]
public sealed partial record Photo : IImage
{
    [Invariant]
    public AssetBlob? Blob { get; init; }

    [Title, Display("Alt text")]
    public string? Alt { get; init; }

    [Invariant]
    public string? Credit { get; init; }
}
```

Uploading a replacement file creates a new version pointing to a new SHA-256 blob without mutating the old one. Newly uploaded files remain private until their asset entry is published (in preview sessions, the host appends a short-lived `preview` grant parameter so editors can preview unpublished uploads).

## Image presets and transforms

Enable on-the-fly image transforms on the host with `Aronia.Media.NetVips` (`cms.UseNetVips()`). Declare reusable **image presets** on your content model class:

```csharp
[ImagePreset("card", Width = 640, Height = 360, Fit = ImageFit.Cover, Formats = [ImageFormat.Avif, ImageFormat.Webp])]
[ImagePreset("wide", Width = 1600, Fit = ImageFit.Inside)]
public sealed partial class SiteModel : IContentModel;
```

Request presets inline via `select` (`hero:card:wide`) on the [Query API](aronia:$query-api), or pass them to Razor's `<Picture>` component (`Preset="card"`) and the JavaScript `<Image>` components.

- **Unsigned transforms** allow any named `preset` (with optional width bucket and one of the preset's formats) or a configured width bucket `w` (default `[64..3840]`) with `fmt=avif`, `webp`, or `jpeg` (AVIF within its CPU budget, below) and `dpr` 1–2, never enlarging past the source dimensions.
- **Signed transforms** (`sig`) enable arbitrary height, crop fit (`cover`, `contain`, `fill`, `inside`), `fmt=png`, quality (`q`), `dpr=3`, and custom focal points (`fp=x,y`).
- **Focal points:** Editors set a focal point (`x`, `y` from `0` to `1`) on an image's `Blob` in the admin UI; `cover` crops honor it automatically so subjects stay centered across aspect ratios.
- **AVIF CPU budget:** Encoding AVIF is CPU-intensive. When `Aronia:Media:MaxConcurrentAvifEncodes` is saturated, Aronia serves WebP immediately (marked `Cache-Control: no-store` and `Aronia-Transform-Fallback: webp`) while a background job pregenerates the AVIF variant.

Inspect the active transform policy and limits at `GET /api/query/v1/media/policy`. For memory-constrained hosts, see [Run Aronia on a small server](aronia:$small-server).

## Blob stores and cleanup

Configure blob storage in `Program.cs`:

- **Local filesystem:** `cms.UseFileSystemBlobs(path)` — simplest for local development and single-node deployments.
- **S3 / S3-compatible (R2, MinIO, Spaces):** Install `Aronia.Blobs.S3`, call `cms.UseS3Blobs()`, and configure `Aronia:Blobs:S3`.
- **Azure Blob Storage:** Install `Aronia.Blobs.Azure`, call `cms.UseAzureBlobs()`, and configure `Aronia:Blobs:Azure` (Managed Identity via `ServiceUri` with `DefaultAzureCredential`, or a `ConnectionString`).

Built-in background jobs automatically garbage-collect unreferenced blobs once `Aronia:Media:BlobGracePeriod` (default 1 day) has passed since they were last uploaded, and prune unused cached image transforms after `Aronia:Media:TransformCacheRetention` (default 30 days).
