import type { APIRoute } from "astro";
import { resolvePage } from "@aronia-cms/astro";
import type { Schema } from "../aronia.gen";
import { Linker, markdownNotFound, markdownPathOf, markdownResponse, originOf, pageMarkdown, pagePathOf } from "../lib/markdown";

/**
 * The Markdown view of any page: its path plus `.md` (`/docs/topics/routes.md`, the front page at `/index.md`), for
 * agents. It resolves the page's path like the catch-all page does, through the request's client, so the response
 * carries the page's cache tags and a publish purges it; a redirect points at the target's Markdown view.
 */
export const GET: APIRoute = async (context) => {
  const path = pagePathOf(context.url.pathname);
  if (path === null) return markdownNotFound();
  const result = await resolvePage<Schema>(context, { path });
  if (result.kind === "notFound") return markdownNotFound();
  if (result.kind === "redirect") {
    const location = result.response.headers.get("Location");
    if (location === null) return result.response;
    const target = new URL(location, context.url);
    const sameOrigin = target.origin === context.url.origin || (location.startsWith("/") && !location.startsWith("//"));
    const markdown = sameOrigin ? new URL(markdownPathOf(target.pathname) + target.search + target.hash, target).href : target.href;
    return new Response(null, { status: result.response.status, headers: { Location: markdown } });
  }
  const origin = result.site?.origin ? { origin: result.site.origin, known: true } : await originOf(result.client, context.url);
  const links = new Linker(origin.origin);
  return markdownResponse(await pageMarkdown(result.client, result.page, links), { cacheable: origin.known });
};
