import type { APIRoute } from "astro";
import type { Locale } from "../aronia.gen";
import { docsFullMarkdown, Linker, markdownNotFound, markdownResponse, originOf } from "../lib/markdown";

/** /llms-full.txt: every docs page's text in reading order, in one Markdown file, for agents that want it all at once. */
export const GET: APIRoute = async ({ locals, url }) => {
  const { client } = locals.aronia;
  const locale: Locale = "en";
  const docsIndex = (await client.entries("docsIndex", { locale, limit: 1 })).items[0];
  if (!docsIndex) return markdownNotFound();
  const origin = await originOf(client, url);
  const links = new Linker(origin.origin);
  return markdownResponse(await docsFullMarkdown(client, docsIndex.id, locale, links), { contentType: "text/plain; charset=utf-8", cacheable: origin.known });
};
