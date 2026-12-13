import type { APIRoute } from "astro";
import type { Locale } from "../aronia.gen";
import { loadDocsTree } from "../lib/docs";
import { Linker, markdownResponse, originOf, outline } from "../lib/markdown";

/**
 * /llms.txt (https://llmstxt.org): what Aronia is and every docs page, linked to its Markdown view, for agents. It reads
 * through the request's client, so a publish purges it like any page.
 */
export const GET: APIRoute = async ({ locals, url }) => {
  const { client } = locals.aronia;
  const locale: Locale = "en";
  const origin = await originOf(client, url);
  const links = new Linker(origin.origin);
  const [home, docsIndex, changelog] = await Promise.all([
    client.resolve("/", { locale }).catch(() => null),
    client.entries("docsIndex", { locale, limit: 1 }),
    client.entries("changelogPage", { locale, limit: 1 }),
  ]);
  const summary = home !== null && home.kind === "entry" && "summary" in home.entry.fields ? (home.entry.fields.summary as string | null) : null;
  const parts = ["# Aronia"];
  if (summary) parts.push(`> ${summary}`);
  parts.push(
    "Every page of this site has a Markdown version at its path plus `.md` (the front page at `/index.md`, without its sections). " +
      `[llms-full.txt](${links.page("/llms-full.txt")}) has every docs page in one file.`,
  );
  const docs = docsIndex.items[0];
  if (docs?.sys.url) {
    const tree = await loadDocsTree(client, docs.id, locale);
    parts.push(`## Docs\n\n- [${docs.sys.title ?? "Docs"}](${links.markdown(docs.sys.url)}): the docs' front page\n${outline(tree, links)}`);
  }
  const log = changelog.items[0];
  if (log?.sys.url) parts.push(`## Optional\n\n- [${log.sys.title ?? "Changelog"}](${links.markdown(log.sys.url)}): every release, with its notes`);
  return markdownResponse(`${parts.join("\n\n")}\n`, { contentType: "text/plain; charset=utf-8", cacheable: origin.known });
};
