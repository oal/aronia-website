By default, a new Aronia project keeps uploads on the local disk (`UseFileSystemBlobs`). That works on a single server with a persistent volume. With more than one replica, or containers that lose their disk on redeploy, keep blobs in Amazon S3 (or an S3-compatible store such as Cloudflare R2 or MinIO) or in Azure Blob Storage instead.

The blob store holds only file bytes. Asset metadata, media types, and references live in the database, and the host serves every file itself through the Query API's asset URLs. The bucket or container stays private: visitors never read from it directly.

## How blobs are keyed

Blobs are content-addressed: the same bytes uploaded twice are one blob, identified by their SHA-256 hash. A stored file's key combines that hash with a unique ID generated each time a file is stored, and the database row records the key:

```text
blobs/ab/cd/abcd1234….<id>                 the uploaded file, by its SHA-256
transforms/ab/abcd1234…/<hash>.<id>.webp   a cached image render of that file
```

A key is never used twice and its content never changes, so the cleanup job can't delete a file that was uploaded again in the meantime. Files stored before 0.1.0-preview.9 have keys without an ID, and keep them. Cached renders are regenerated whenever one is missing, and uploading a file again puts it back if it has gone missing from the store. A store's `Prefix` goes in front of every key (`aronia/blobs/ab/cd/…`), so one bucket can hold several things.

## Use S3 or an S3-compatible store

### 1. Add the package

Add `Aronia.Blobs.S3` at the same version as your other Aronia packages. In a project made from the template, add it to `Directory.Packages.props`:

```xml
<PackageVersion Include="Aronia.Blobs.S3" Version="$(AroniaVersion)" />
```

Then reference it from the host project:

```xml
<PackageReference Include="Aronia.Blobs.S3" />
```

### 2. Register the store

In `Program.cs`, replace `UseFileSystemBlobs(...)` with `UseS3Blobs()`:

```csharp
using Aronia.Blobs.S3;

builder.AddAronia(cms => cms
    .UsePostgres(builder.Configuration.GetConnectionString("aronia")
        ?? throw new InvalidOperationException("Set ConnectionStrings:aronia."))
    .AddContentModel<StarterModel>()
    .AddSite<MainSite>()
    .UseS3Blobs()
    .UseNetVips()
    .AddMcp()
    .AddAdmin());
```

`UseS3Blobs()` reads `Aronia:Blobs:S3` from configuration. It also takes a callback that runs after the configuration is bound, such as `UseS3Blobs(s3 => s3.Prefix = "cms")`.

### 3. Configure it

On AWS, set the bucket and region, and let the AWS SDK find credentials through its default chain: environment variables, the shared profile, or the role of the container, task, or instance.

```text
Aronia__Blobs__S3__Bucket=example-cms-uploads
Aronia__Blobs__S3__Region=eu-north-1
```

For an S3-compatible store, also set `ServiceUrl`, plus `AccessKey` and `SecretKey` when its credentials aren't in the SDK's chain. With a `ServiceUrl`, path-style URLs (`{endpoint}/{bucket}/{key}`) are on by default, as most compatible stores need, and requests are signed for `Region` (default `us-east-1`).

Cloudflare R2:

```text
Aronia__Blobs__S3__Bucket=example-cms-uploads
Aronia__Blobs__S3__ServiceUrl=https://<account-id>.r2.cloudflarestorage.com
Aronia__Blobs__S3__Region=auto
Aronia__Blobs__S3__AccessKey=<access key id>
Aronia__Blobs__S3__SecretKey=<secret access key>
```

MinIO on the same machine, creating its bucket on first use:

```text
Aronia__Blobs__S3__Bucket=aronia
Aronia__Blobs__S3__ServiceUrl=http://localhost:9000
Aronia__Blobs__S3__AccessKey=minioadmin
Aronia__Blobs__S3__SecretKey=minioadmin
Aronia__Blobs__S3__CreateBucket=true
```

| Key | Default | What it does |
|---|---|---|
| `Bucket` | (required) | The bucket. |
| `Prefix` | none | A key prefix inside the bucket, such as `cms/`. |
| `Region` | the SDK's | The AWS region. With `ServiceUrl`, the region requests are signed for (default `us-east-1`). |
| `ServiceUrl` | AWS | An S3-compatible store's endpoint. |
| `ForcePathStyle` | `true` with `ServiceUrl`, else `false` | Path-style instead of virtual-host-style URLs. |
| `AccessKey`, `SecretKey` | none | Static credentials. Omit them on AWS and use a role. |
| `CreateBucket` | `false` | Create the bucket on first write if it doesn't exist. Meant for local stores and tests. |
| `PartSize` | 16 MiB | Files larger than this are uploaded in parts. The minimum is 5 MiB. |

### 4. Grant the permissions it needs

The host reads, writes, and deletes objects under its prefix. On AWS, attach a policy like this to the host's role or user:

```json
{
  "Version": "2012-10-17",
  "Statement": [
    {
      "Effect": "Allow",
      "Action": [ "s3:GetObject", "s3:PutObject", "s3:DeleteObject", "s3:AbortMultipartUpload" ],
      "Resource": "arn:aws:s3:::example-cms-uploads/*"
    },
    {
      "Effect": "Allow",
      "Action": "s3:ListBucket",
      "Resource": "arn:aws:s3:::example-cms-uploads"
    }
  ]
}
```

The host checks whether keys exist with HEAD requests (`s3:GetObject`) before writes, on re-uploads, and when reading a file or transform. On AWS S3, without `s3:ListBucket` on the bucket, a HEAD request for a *missing* key returns `403 Forbidden` instead of `404 Not Found`, so uploads fail and missing transforms or files error instead of re-rendering or returning 404. Add `s3:CreateBucket` only if you enable `CreateBucket`.

The bucket needs no public access, no CORS rules, and no website hosting. Uploads stream through the host, and the host serves every file.

## Use Azure Blob Storage

### 1. Add the package and register the store

Add `Aronia.Blobs.Azure` the same way (`<PackageVersion Include="Aronia.Blobs.Azure" Version="$(AroniaVersion)" />` and a `PackageReference`), and replace `UseFileSystemBlobs(...)` in `Program.cs`:

```csharp
using Aronia.Blobs.Azure;

builder.AddAronia(cms => cms
    // …
    .UseAzureBlobs()
    // …
);
```

`UseAzureBlobs()` reads `Aronia:Blobs:Azure`, and also takes a callback that runs after the configuration is bound.

### 2. Configure it

With a managed identity (or workload identity, environment credentials, or your Azure CLI sign-in in development), give the account's blob endpoint as `ServiceUri`. The store signs in with `DefaultAzureCredential`:

```text
Aronia__Blobs__Azure__ServiceUri=https://examplecms.blob.core.windows.net
Aronia__Blobs__Azure__Container=uploads
```

Or give a connection string, such as an account key's or Azurite's in development:

```text
Aronia__Blobs__Azure__ConnectionString=DefaultEndpointsProtocol=https;AccountName=examplecms;AccountKey=…;EndpointSuffix=core.windows.net
Aronia__Blobs__Azure__Container=uploads
```

A connection string wins when both are set. The store needs one of the two.

| Key | Default | What it does |
|---|---|---|
| `Container` | (required) | The container: 3 to 63 lowercase letters, digits, and hyphens. |
| `ServiceUri` | none | The account's blob endpoint, signed in with `DefaultAzureCredential`. |
| `ConnectionString` | none | A storage connection string, used instead of `ServiceUri`. |
| `Prefix` | none | A name prefix inside the container. |
| `CreateContainer` | `false` | Create the container on first write if it doesn't exist. Meant for local stores and tests. |
| `BlockSize` | 8 MiB | Files larger than this are uploaded in blocks. The minimum is 1 MiB. |

### 3. Grant the permissions it needs

Give the host's identity the **Storage Blob Data Contributor** role on the container (or the account). It reads, writes, and deletes blobs. Create the container beforehand and leave `CreateContainer` off in production, so the identity needs no permissions beyond that container. Keep the container's public access level at private.

## Move existing files off the filesystem

Aronia has no generic command to copy blobs between arbitrary stores (though if the old host is configured as a [sync source](aronia:$sync), `dotnet aronia sync files` — added in 0.1.0-preview.10 — fetches every missing file into the new store). Because keys are identical in every store, copying the files directly works. The filesystem store keeps each key at the same path under its root (`/data/blobs/blobs/ab/cd/…`), so copy the root's contents to the bucket or container, under `Prefix` if you set one.

What the copy must preserve:

- **The relative paths, exactly.** `blobs/ab/cd/<sha256>.<id>` in the root becomes `blobs/ab/cd/<sha256>.<id>` in the bucket (or `<prefix>/blobs/…`). Don't rename or flatten anything: the database records each key.
- **The bytes, unchanged.** Content type and other object metadata don't matter, because the host serves files with the media type it recorded at upload.

What you can leave behind:

- **`transforms/`**: cached image renders. Copying them saves rendering work, but the host renders any missing one again on first request.
- **`*.tmp` files**: unfinished writes.

### Steps

1. Copy the files while the old host still runs. For S3 or an S3-compatible store, with the AWS CLI:
   ```sh
   aws s3 sync /data/blobs/blobs s3://example-cms-uploads/blobs --exclude "*.tmp"
   # R2 or MinIO: add --endpoint-url https://<account-id>.r2.cloudflarestorage.com
   ```
   For Azure, with AzCopy:
   ```sh
   azcopy copy "/data/blobs/blobs" "https://examplecms.blob.core.windows.net/uploads" --recursive --exclude-pattern "*.tmp"
   ```
   Each command creates `blobs/` at the top of the bucket or container. Add the prefix to the target path if you use one.
2. Deploy the host with `UseS3Blobs()` or `UseAzureBlobs()` and its configuration.
3. Copy again. Uploads made between the first copy and the switch are only on the old disk, and a second `sync` copies just those.
4. Open a few assets, such as images in the admin, and check that they load. A file that wasn't copied returns `404` with "file is missing from the blob store".
5. Keep the old volume until you're sure nothing is missing.

Blobs that nothing references are deleted by a background job once `Aronia:Media:BlobGracePeriod` (one day by default) has passed since they were last uploaded, and cached renders after `Aronia:Media:TransformCacheRetention` (30 days). Both work the same in every store. See [Media](aronia:$media) for how assets and transforms work.
