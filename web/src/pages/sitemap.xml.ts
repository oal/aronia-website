import type { APIRoute } from "astro";
import { sitemap, type RouteItem } from "@aronia-cms/client";

/**
 * /sitemap.xml, from the routes listing (docs/spec/07-frontend.md#sitemaps-and-static-builds in the Aronia repo): every
 * published page with its last change. It reads through the request's client, so the response carries the routes'
 * cache tags and a publish purges it like any page.
 */
export const GET: APIRoute = async ({ locals, site }) => {
  if (!site) throw new Error("The sitemap needs the site's public URL: set `site` in astro.config.mjs.");
  const { client } = locals.aronia;
  const routes: RouteItem[] = [];
  for await (const page of client.pages(client.q.routes({ limit: 500 }))) routes.push(...page.items);
  return new Response(sitemap(routes, { baseUrl: site.origin }), {
    headers: { "Content-Type": "application/xml; charset=utf-8" },
  });
};
