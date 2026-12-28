By default, new Aronia projects store uploads on the local disk (`UseFileSystemBlobs`). This works on a single server with a persistent volume. If you run multiple replicas or containers without persistent local storage, use Amazon S3 (or an S3-compatible store such as Cloudflare R2 or MinIO) or Azure Blob Storage instead.

The blob store holds only raw file bytes. Asset metadata, media types, and references live in the database, and the host serves published assets through the Query API's asset URLs and unpublished uploads through the authoring `uploads.file` endpoint. Keep the bucket or container private because visitors never read from it directly.

## How blobs are keyed

Blobs are content-addressed using the SHA-256 hash of their bytes, so identical files uploaded twice share the same content hash. Each new put's key combines that hash with a unique ID generated at upload time, and the database row records the full key:

```text
blobs/ab/cd/abcd1234….<id>                 the uploaded file, by its SHA-256
transforms/ab/abcd1234…/<hash>.<id>.webp   a cached image render of that file
```

Because each new put gets a fresh key and its bytes never change, the cleanup job cannot accidentally delete a file that was re-uploaded concurrently. A re-upload of bytes whose file is still present reuses the existing key and only refreshes `last_uploaded_at`; a re-upload whose file is missing gets a fresh key. Files stored before `0.1.0-preview.9` keep their older keys without an ID. Cached image renders are regenerated automatically if missing, and re-uploading a file restores missing blob bytes. Setting `Prefix` prepends a path to every key (such as `aronia/blobs/ab/cd/…`) so one bucket can be shared across applications.

## Use S3 or an S3-compatible store

### 1. Add the package

Add `Aronia.Blobs.S3` at the same version as your other Aronia packages. In template projects, add the version to `Directory.Packages.props`:

```xml
<PackageVersion Include="Aronia.Blobs.S3" Version="$(AroniaVersion)" />
```

Reference the package from the host project:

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

`UseS3Blobs()` binds configuration from `Aronia:Blobs:S3`. You can also pass a callback that runs after binding, such as `UseS3Blobs(s3 => s3.Prefix = "cms")`.

### 3. Configure it

On AWS, only `Bucket` is required; `Region` is optional and defaults to the AWS SDK default when omitted. The AWS SDK resolves credentials from its default chain (environment variables, shared profile, or the IAM role of your container, task, or instance).

```text
Aronia__Blobs__S3__Bucket=example-cms-uploads
Aronia__Blobs__S3__Region=eu-north-1
```

For an S3-compatible store, also set `ServiceUrl`, plus `AccessKey` and `SecretKey` together if credentials are not in the SDK chain (setting only one is ignored). Setting `ServiceUrl` enables path-style URLs (`{endpoint}/{bucket}/{key}`) by default and signs requests for `Region` (`us-east-1` by default).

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
| `Bucket` | (required) | The bucket name. |
| `Prefix` | none | A key prefix inside the bucket, such as `cms/`. |
| `Region` | AWS SDK default | The AWS region. With `ServiceUrl`, the region requests are signed for (`us-east-1` by default). |
| `ServiceUrl` | AWS | An S3-compatible store's endpoint. |
| `ForcePathStyle` | `true` with `ServiceUrl`, else `false` | Use path-style URLs instead of virtual-host-style URLs. |
| `AccessKey`, `SecretKey` | none | Static credentials. Set both together; one alone is ignored. Omit them on AWS and use an IAM role. |
| `CreateBucket` | `false` | Create the bucket on first write if it does not exist. Intended for local stores and tests. |
| `PartSize` | 16 MiB | Multipart upload threshold. Files larger than this upload in parts (minimum 5 MiB). |

### 4. Grant the permissions it needs

The host reads, writes, and deletes objects under its prefix. On AWS, attach a policy like this to the host's IAM role or user:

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

:::callout{tone=warning title="Grant s3:ListBucket, not just object permissions"}
The host sends `HEAD` requests (`s3:GetObject`) to check whether keys exist before writing, during re-uploads, and when serving files or transforms. On AWS S3, a missing `s3:ListBucket` permission can cause `HEAD` requests for missing keys to return `403 Forbidden` instead of `404 Not Found`; that is AWS behaviour, and Aronia treats only `404` as missing. As a result, uploads fail and missing transforms or files return errors instead of re-rendering or returning `404`.
:::

Add `s3:CreateBucket` only if you enable `CreateBucket`.

Do not enable public access, CORS rules, or static website hosting on the bucket. Uploads stream through the host, and the host serves all files.

## Use Azure Blob Storage

### 1. Add the package and register the store

Add `Aronia.Blobs.Azure` the same way (`<PackageVersion Include="Aronia.Blobs.Azure" Version="$(AroniaVersion)" />` and a `PackageReference`), then replace `UseFileSystemBlobs(...)` in `Program.cs`:

```csharp
using Aronia.Blobs.Azure;

builder.AddAronia(cms => cms
    // …
    .UseAzureBlobs()
    // …
);
```

`UseAzureBlobs()` binds `Aronia:Blobs:Azure` and also accepts a configuration callback that runs after binding.

### 2. Configure it

To authenticate with managed identity, workload identity, environment credentials, or your local Azure CLI sign-in, set `ServiceUri` to the account's blob endpoint. The store uses `DefaultAzureCredential`:

```text
Aronia__Blobs__Azure__ServiceUri=https://examplecms.blob.core.windows.net
Aronia__Blobs__Azure__Container=uploads
```

Alternatively, provide a storage connection string (such as an account key or Azurite in development):

```text
Aronia__Blobs__Azure__ConnectionString=DefaultEndpointsProtocol=https;AccountName=examplecms;AccountKey=…;EndpointSuffix=core.windows.net
Aronia__Blobs__Azure__Container=uploads
```

One of `ServiceUri` or `ConnectionString` is required.

:::callout{tone=note title="ConnectionString takes precedence over ServiceUri"}
If both are set, `ConnectionString` takes precedence.
:::

| Key | Default | What it does |
|---|---|---|
| `Container` | (required) | The container name: 3 to 63 lowercase letters, digits, and hyphens. |
| `ServiceUri` | none | The account's blob endpoint, authenticated with `DefaultAzureCredential`. |
| `ConnectionString` | none | A storage connection string, used instead of `ServiceUri`. |
| `Prefix` | none | A name prefix inside the container. |
| `CreateContainer` | `false` | Create the container on first write if it does not exist. Intended for local stores and tests. |
| `BlockSize` | 8 MiB | Block upload threshold. Files larger than this upload in blocks (minimum 1 MiB). |

### 3. Grant the permissions it needs

Assign the **Storage Blob Data Contributor** role on the container (or storage account) to the host's identity so it can read, write, and delete blobs. Create the container in advance and keep `CreateContainer` set to `false` in production so the identity needs permissions only on that container. Leave the container's public access level set to private.

## Move existing files off the filesystem

Aronia does not have a built-in command to copy blobs between arbitrary stores. If the old host is configured as a [sync source](aronia:$sync) and a pull into the new host has recorded fall-through blobs, `dotnet aronia sync files` (added in `0.1.0-preview.10`) fetches only those files that still fall through and are still used by an asset, not every file in the old store. A store switch on the same database, or a host that has not pulled first, has no fall-through rows for it to fetch.

You can also copy the files directly because blob keys are identical across stores. The filesystem store places each key at the same relative path under its root (`/data/blobs/blobs/ab/cd/…`), so copy the root directory's contents to the target bucket or container (under `Prefix`, if configured).

What the copy must preserve:

- **Exact relative paths.** `blobs/ab/cd/<sha256>.<id>` under the root must map to `blobs/ab/cd/<sha256>.<id>` in the bucket (or `<prefix>/blobs/…`). Do not rename or flatten directories, because the database stores each exact key.
- **Unchanged file bytes.** Object metadata such as `Content-Type` does not matter because the host serves files with the media type stored in the database.

What you can leave behind:

- **`transforms/`:** Cached image renders. Copying them avoids re-rendering on first request, though the host regenerates any missing render automatically.
- **`*.tmp` files:** Incomplete uploads.

### Steps

1. Copy the files while the old host still runs. For S3 or an S3-compatible store, use the AWS CLI:
   ```sh
   aws s3 sync /data/blobs/blobs s3://example-cms-uploads/blobs --exclude "*.tmp"
   # R2 or MinIO: add --endpoint-url https://<account-id>.r2.cloudflarestorage.com
   ```
   For Azure, use AzCopy:
   ```sh
   azcopy copy "/data/blobs/blobs" "https://examplecms.blob.core.windows.net/uploads" --recursive --exclude-pattern "*.tmp"
   ```
   Each command creates `blobs/` at the top of the bucket or container. Add the prefix to the target path if you use one.
2. Deploy the host with `UseS3Blobs()` or `UseAzureBlobs()` and its configuration.
3. Run the copy command a second time to transfer any files uploaded between the first sync and the switchover.
4. Open several assets (such as images in the admin) to verify they load. Any missing file returns `404` with `"file is missing from the blob store"`.
5. Keep the old volume until you have verified all files.

Two background jobs handle cleanup across all store types: `blobs.collect` deletes unreferenced blobs after `Aronia:Media:BlobGracePeriod` (one day by default, from last upload), and `transforms.cleanup` deletes cached renders after `Aronia:Media:TransformCacheRetention` (30 days, from last use). Pregenerated AVIF renders are kept by `transforms.cleanup` and go with their blob when `blobs.collect` removes it. See [Media](aronia:$media) for details on assets and transforms.
