An image's URL takes transform parameters: `?w=640&fmt=webp` asks the host for a 640-pixel WebP. A small set of transforms is served to anyone who asks, so the variants a cache has to hold stay few. Anything outside that set, such as a crop to an arbitrary height or a PNG, is served only with a signature, `sig`, that your server makes with the host's media signing key. This guide covers what needs a signature, how to make one, and how to manage the key.

## You may not need to sign anything

Aronia's own image helpers never sign. Razor's `<Picture>`, `imageUrl`, `imageSrcSet`, and `pictureOf` from `@aronia-cms/client`, and the `<Image>` components build their URLs from presets and width buckets only, which need no signature.

If the transform you want is the same each time, such as a 1200 × 630 crop for social cards, declare it as a preset on the model instead of signing it:

```csharp
[ImagePreset("social", Width = 1200, Height = 630, Fit = ImageFit.Cover)]
public sealed partial class SiteModel : IContentModel;
```

A preset defines its own height, fit, and formats, and anyone can request it by name (`?preset=social`), so it needs no key. See [Media](aronia:$media) for presets and the components that use them. Sign URLs when the transform varies with each use and can't be named ahead of time: a crop whose size comes from content, a focal point chosen per page, or a PNG for a tool that needs one.

## What needs a signature

| Unsigned | Signed only |
|---|---|
| `preset`, with an optional `w` from the width buckets and an optional `fmt` among the preset's formats | `h` (height) |
| `w` from the width buckets (`Aronia:Media:Widths`, `64` to `3840` by default), with an optional `fmt` of `avif`, `webp`, or `jpeg` | `w` outside the buckets |
| `dpr` of `1` or `2` | `dpr=3` |
| | `fit` (`cover`, `contain`, `fill`, `inside`) |
| | `q` (quality, `1` to `100`) |
| | `fp` (a focal point `x,y`, both from `0` to `1`) |
| | `fmt=png` |

Unsigned transforms are never larger than the image itself; signed ones can enlarge it. Neither renders more than `Aronia:Media:MaxDimension` (`8192`) pixels on a side.

A transform outside the unsigned set without a valid signature returns `403` with the problem `refused`, reason `signatureRequired`. A parameter that doesn't parse (a `fit` of `stretch`, an unknown parameter, or a parameter given twice) returns `400` `usage`, reason `badTransform`, whether signed or not.

### Read the policy

`GET /api/query/v1/media/policy` returns what the host allows, without a token:

```json
{
  "widths": [64, 128, 256, 384, 640, 750, 828, 1080, 1200, 1600, 1920, 2048, 2560, 3840],
  "formats": ["avif", "webp", "jpeg"],
  "dpr": [1, 2],
  "enlarge": false,
  "defaultQuality": 80,
  "maxDimension": 8192,
  "presets": [
    { "name": "social", "width": 1200, "height": 630, "fit": "cover", "formats": ["webp", "jpeg"] }
  ],
  "signed": {
    "parameters": ["w", "h", "fit", "fmt", "q", "dpr", "fp", "preset"],
    "formats": ["avif", "webp", "jpeg", "png"],
    "fits": ["cover", "contain", "fill", "inside"],
    "quality": { "min": 1, "max": 100 },
    "dpr": [1, 2, 3],
    "enlarge": true,
    "algorithm": "sig: base64url of the first 16 bytes of HMAC-SHA256 over '{assetId}?{the other parameters sorted by name, as name=value joined by &}'."
  }
}
```

The top level is what an unsigned URL can request; `signed` is what a signed one can add.

## How a signature is made

An image's URL, as the Query API returns it in the asset's `url`, looks like this:

```text
/api/query/v1/assets/0b6f5f8e-3c1a-4d2e-9f47-1a2b3c4d5e6f/harbour.jpg?v=4f1c2a8e0b7d
```

`v` names the file's current version (the first 12 hex digits of its SHA-256). To sign a transform of it:

1. **Take the parameters.** Every query parameter of the URL with the transform's added: `v` and the transform parameters. Omit `sig`, as well as `access` and `preview` if present (they authorize a restricted asset or preview, and are checked separately from the signature).
2. **Sort them by name**, comparing names as ordinal strings, and write each as `name=value`, joined with `&`. Write the values as they are, not percent-encoded: a focal point is `fp=0.5,0.3`.
3. **Prefix the asset's ID**, in lowercase with hyphens, followed by `?`:
   ```text
   0b6f5f8e-3c1a-4d2e-9f47-1a2b3c4d5e6f?fit=cover&fmt=webp&h=500&v=4f1c2a8e0b7d&w=500
   ```
4. **Compute HMAC-SHA256** of that string's UTF-8 bytes with the signing key (the bytes of the base64 key, not the base64 text).
5. **Keep the first 16 bytes** of the result and encode them as base64url without padding: 22 characters.
6. **Add it to the URL as `sig`**, with the other parameters percent-encoded as usual:
   ```text
   /api/query/v1/assets/0b6f5f8e-3c1a-4d2e-9f47-1a2b3c4d5e6f/harbour.jpg?v=4f1c2a8e0b7d&w=500&h=500&fit=cover&fmt=webp&sig=…
   ```

The order of the parameters in the URL doesn't matter; the host sorts them again. Because `v` is signed, a new file gives the asset a new URL, and its old signed URLs stop working with it: build signed URLs from the asset's current `url` each time you render.

A signed transform with `v` is served as immutable for a year, like an unsigned one, and is rendered once and kept in the host's transform cache.

## Sign in C#

In the Aronia host, use the host's own key and signer: `AssetServer.SigningKeyAsync` returns the key, configured or kept in the database, and `ImageTransform.Sign` makes the signature. This service adds a signed transform to an asset's URL:

```csharp
using System.Text;
using Aronia;
using Aronia.Media;
using Microsoft.AspNetCore.WebUtilities;

public sealed class SignedImages(AssetServer assets)
{
    // Checked apart from the signature: kept in the URL, left out of what is signed.
    private static readonly string[] Unsigned = ["sig", RestrictedAssets.Parameter, PreviewAssets.Parameter];

    public async Task<string?> UrlAsync(IAssetReference? image, IReadOnlyDictionary<string, string> transform, CancellationToken cancellationToken = default)
    {
        if (image?.File?.Url is not { } url)
        {
            return null;
        }
        var query = url.IndexOf('?', StringComparison.Ordinal);
        var parameters = (query < 0 ? [] : QueryHelpers.ParseQuery(url[query..]))
            .ToDictionary(p => p.Key, p => p.Value.ToString(), StringComparer.Ordinal);
        foreach (var (name, value) in transform)
        {
            parameters[name] = value;
        }
        var signed = parameters.Where(p => !Unsigned.Contains(p.Key)).ToDictionary(StringComparer.Ordinal);
        parameters["sig"] = ImageTransform.Sign(await assets.SigningKeyAsync(cancellationToken), image.Id, signed);

        var result = new StringBuilder(query < 0 ? url : url[..query]);
        var separator = '?';
        foreach (var (name, value) in parameters)
        {
            result.Append(separator).Append(Uri.EscapeDataString(name)).Append('=').Append(Uri.EscapeDataString(value));
            separator = '&';
        }
        return result.ToString();
    }
}
```

Register it with `builder.Services.AddSingleton<SignedImages>()`, and call it where you render, for example from a Razor template with an `Asset<Image>` field:

```csharp
var src = await images.UrlAsync(Entry.Hero, new Dictionary<string, string> { ["w"] = "500", ["h"] = "500", ["fit"] = "cover", ["fmt"] = "webp" });
```

Outside the host, with the key from configuration, the signature is a few lines:

```csharp
using System.Security.Cryptography;
using System.Text;

static string Sign(byte[] key, Guid assetId, IEnumerable<KeyValuePair<string, string>> parameters)
{
    var canonical = assetId.ToString("D") + "?" + string.Join('&', parameters
        .Where(p => p.Key is not ("sig" or "access" or "preview"))
        .OrderBy(p => p.Key, StringComparer.Ordinal)
        .Select(p => $"{p.Key}={p.Value}"));
    var mac = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(canonical));
    return Convert.ToBase64String(mac.AsSpan(0, 16)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
```

## Sign in JavaScript

Sign on the server only: code that runs in the browser would expose the key. In a front end's server code on Node, with the key in your own environment variable (here `ARONIA_MEDIA_SIGNING_KEY`, the same value as the host's `Aronia:Media:SigningKey`):

```ts
import { createHmac } from "node:crypto";
import type { AssetStub } from "@aronia-cms/client";

const key = Buffer.from(process.env.ARONIA_MEDIA_SIGNING_KEY!, "base64");
// Checked apart from the signature: kept in the URL, left out of what is signed.
const unsigned = new Set(["sig", "access", "preview"]);

export function signedImageUrl(asset: AssetStub | null | undefined, transform: Record<string, string | number>): string | null {
  if (!asset?.url) return null;
  const url = new URL(asset.url, "http://relative.invalid");
  for (const [name, value] of Object.entries(transform)) url.searchParams.set(name, String(value));
  const canonical = [...url.searchParams]
    .filter(([name]) => !unsigned.has(name))
    .sort(([a], [b]) => (a < b ? -1 : a > b ? 1 : 0))
    .map(([name, value]) => `${name}=${value}`)
    .join("&");
  const sig = createHmac("sha256", key).update(`${asset.id.toLowerCase()}?${canonical}`).digest().subarray(0, 16).toString("base64url");
  url.searchParams.set("sig", sig);
  return url.origin === "http://relative.invalid" ? url.pathname + url.search : url.href;
}
```

```ts
const src = signedImageUrl(page.fields.hero, { w: 500, h: 500, fit: "cover", fmt: "webp" });
```

`URLSearchParams` decodes the values it reads and encodes the ones it writes, so the signature is made over the values as they are, as the host checks it. The asset's `url` is relative unless the host sets `Aronia:Media:BaseUrl`; the function keeps it as it came.

## The signing key

`Aronia:Media:SigningKey` is the key, as base64. Use at least 32 random bytes:

```sh
openssl rand -base64 32
```

When it isn't set, the host generates a 32-byte key once and stores it in the database (`system_keys`, as `media.signing`), so every replica of the host shares it without configuration. That works as long as only the host signs, through `AssetServer`. A signer outside the host, such as a JavaScript front end, can't read that key: set `Aronia:Media:SigningKey` yourself, and give the signer the same value.

When you set it, set the same value on every replica, and keep it in a secret store, not in `appsettings.json`. Each process reads the key once, when it first needs it, so a change takes effect when the replicas restart.

The key also signs other URLs the host gives out: preview asset URLs and the URLs of restricted assets. Changing it, including setting it for the first time on a host that used the stored key, has these effects:

- Signed transform URLs made with the old key return `403` from then on. Copies already in a browser's or CDN's cache keep being served until they expire, which for URLs with `v` can be a year. Pages containing signed URLs must be re-rendered: revalidate or republish them.
- Preview URLs' asset links stop working: open the preview again.
- Restricted asset URLs already handed out stop working before their expiration; readers get new ones on their next read.

There is no grace period with two keys, so change it when you can re-render the pages containing signed URLs.
