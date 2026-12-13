// Receives Aronia's revalidate webhook and purges the named cache tags from Cloudflare's cache.
//
// Deploy it as a Worker (Workers & Pages → Create → Hello World, then paste this over the code) with:
//   WEBHOOK_SECRET  secret    the whsec_… value also set as Aronia__Webhooks__Endpoints__cloudflare__Secret
//   CF_API_TOKEN    secret    an API token with Zone → Cache Purge → Purge on getaronia.com
//   ZONE_ID         variable  getaronia.com's zone ID (the domain's Overview page, under API)
//
// Aronia signs each delivery the Standard Webhooks way and retries anything that isn't a 2xx (after 30 s, doubling), so
// a failed or rate-limited purge answers 503 and comes back later.
//
// Cloudflare's Free plan purges at most 100 tags per request and about 5 purge requests a minute. A message with more
// than 100 tags (a big re-seed) or the site-wide tag purges everything in one request instead.

const MAX_TAGS = 100;
const TOLERANCE_SECONDS = 5 * 60;

export default {
  async fetch(request, env) {
    if (request.method !== "POST") return new Response("Method not allowed", { status: 405 });

    const body = await request.text();
    if (!(await verify(request.headers, body, env.WEBHOOK_SECRET))) {
      return new Response("Bad signature", { status: 401 });
    }

    const message = JSON.parse(body);
    const tags = message?.data?.tags ?? [];
    // webhook.test and anything else without tags: nothing to purge.
    if (message.type !== "aronia.revalidate" || tags.length === 0) return new Response("ok");

    const everything = tags.length > MAX_TAGS || tags.some((tag) => tag.startsWith("s:"));
    const purge = everything ? { purge_everything: true } : { tags };

    const response = await fetch(`https://api.cloudflare.com/client/v4/zones/${env.ZONE_ID}/purge_cache`, {
      method: "POST",
      headers: { Authorization: `Bearer ${env.CF_API_TOKEN}`, "Content-Type": "application/json" },
      body: JSON.stringify(purge),
    });
    const result = await response.json().catch(() => null);
    if (!response.ok || !result?.success) {
      // Aronia keeps the first 2 KB of the answer on the delivery, so the reason shows in aronia webhooks deliveries.
      return new Response(`Purge failed: ${JSON.stringify(result?.errors ?? response.status)}`, { status: 503 });
    }
    return new Response(everything ? "purged everything" : `purged ${tags.length} tags`);
  },
};

// Standard Webhooks: webhook-signature holds "v1,<base64 HMAC-SHA256 of id.timestamp.body>", possibly several,
// space-separated; the key is the base64 after whsec_.
async function verify(headers, body, secret) {
  const id = headers.get("webhook-id");
  const timestamp = headers.get("webhook-timestamp");
  const signatures = headers.get("webhook-signature");
  if (!id || !timestamp || !signatures || !secret) return false;
  if (Math.abs(Date.now() / 1000 - Number(timestamp)) > TOLERANCE_SECONDS) return false;

  const key = await crypto.subtle.importKey(
    "raw", base64Bytes(secret.replace(/^whsec_/, "")), { name: "HMAC", hash: "SHA-256" }, false, ["verify"]);
  const signed = new TextEncoder().encode(`${id}.${timestamp}.${body}`);
  for (const entry of signatures.split(" ")) {
    const [version, signature] = entry.split(",");
    if (version !== "v1" || !signature) continue;
    // crypto.subtle.verify compares in constant time.
    if (await crypto.subtle.verify("HMAC", key, base64Bytes(signature), signed)) return true;
  }
  return false;
}

function base64Bytes(text) {
  return Uint8Array.from(atob(text), (c) => c.charCodeAt(0));
}
