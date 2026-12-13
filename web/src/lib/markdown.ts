import type { ResolvedPage } from "@aronia-cms/astro";
import type { AroniaClient } from "@aronia-cms/client";
import { toMarkdown, type BlockNode, type ComponentNode, type InlineNode, type RichText } from "@aronia-cms/richtext";
import type { Callout, Locale, Schema } from "../aronia.gen";
import { formatDate, loadDocsTree, readingOrder, type DocsNode } from "./docs";

/**
 * Plain Markdown views of the site's pages, for agents: every page has one at its path plus `.md` (`/docs/topics/routes`
 * → `/docs/topics/routes.md`, the front page at `/index.md`), and `/llms.txt` and `/llms-full.txt` list and join the
 * docs. Links are absolute, and a link to a page that has a Markdown view points at that view.
 */

export const MARKDOWN_TYPE = "text/markdown; charset=utf-8";

/** The Markdown view of a page path: `/` → `/index.md`, `/docs` → `/docs.md`. */
export function markdownPathOf(path: string): string {
  return path === "/" || path === "" ? "/index.md" : `${path.replace(/\/+$/, "")}.md`;
}

/** The page path of a Markdown view's path, or null when it isn't one: `/index.md` → `/`, `/docs.md` → `/docs`. */
export function pagePathOf(markdownPath: string): string | null {
  if (!markdownPath.endsWith(".md")) return null;
  const path = markdownPath.slice(0, -".md".length);
  return path === "/index" ? "/" : path;
}

/** Writes links: absolute on the site's origin, and to a page's Markdown view where it has one. */
export class Linker {
  constructor(private readonly origin: string) {}

  /** A page's URL, absolute. */
  page(url: string): string {
    return new URL(url, this.origin).href;
  }

  /** A page's Markdown view, absolute (only for a site path; anything else is returned as it is). Its anchor is dropped: the Markdown has no heading ids. */
  markdown(url: string): string {
    if (!url.startsWith("/") || url.startsWith("//")) return url;
    const parsed = new URL(url, this.origin);
    return new URL(markdownPathOf(parsed.pathname) + parsed.search, this.origin).href;
  }
}

const calloutLabel: Record<string, string> = { note: "Note", tip: "Tip", warning: "Warning" };

/** Text with the characters that would start Markdown emphasis, links or code escaped. */
export function escapeInline(text: string): string {
  return text.replace(/[\\`*_[\]]/g, "\\$&");
}

/** Rich text as Markdown: internal links to their pages' Markdown views, callouts as block quotes. */
export function richTextMarkdown<C extends Callout = never>(value: RichText<C>, links: Linker): string {
  const options = {
    component: (node: ComponentNode<Callout>) => {
      if (node.attrs.componentType !== "callout") return "";
      const { tone, title, text } = node.attrs.fields;
      const toneLabel = calloutLabel[tone] ?? "Note";
      const label = title ? `${toneLabel}: ${escapeInline(title)}` : toneLabel;
      const body = toMarkdown(withMarkdownLinks(text, links));
      return [`**${label}**`, body].filter((part) => part.length > 0).join("\n\n").split("\n").map((line) => (line.length > 0 ? `> ${line}` : ">")).join("\n");
    },
  };
  return toMarkdown(withMarkdownLinks(value, links), options as never);
}

/** The document with its internal links pointing at absolute Markdown views and its relative links made absolute. */
function withMarkdownLinks<C extends Callout>(value: RichText<C>, links: Linker): RichText<C> {
  const inline = (nodes: readonly InlineNode[]): InlineNode[] =>
    nodes.map((node) => {
      if (node.type !== "text" || !node.marks) return node;
      return {
        ...node,
        marks: node.marks.map((mark) => {
          if (mark.type !== "link") return mark;
          if (mark.attrs.kind === "internal") {
            const url = mark.attrs.ref.sys.url;
            return url === null ? mark : { ...mark, attrs: { ...mark.attrs, ref: { ...mark.attrs.ref, sys: { ...mark.attrs.ref.sys, url: links.markdown(url) } } } };
          }
          return mark.attrs.href.startsWith("/") && !mark.attrs.href.startsWith("//") ? { ...mark, attrs: { ...mark.attrs, href: links.page(mark.attrs.href) } } : mark;
        }),
      };
    });
  // Inline content sits in a block's `content`, and blocks nest (lists, quotes, tables), so walk every `content` array.
  const walk = (node: unknown): unknown => {
    if (node === null || typeof node !== "object" || !("content" in node) || !Array.isArray(node.content)) return node;
    const content = node.content as unknown[];
    const isInline = content.some((child) => typeof child === "object" && child !== null && "type" in child && (child.type === "text" || child.type === "hardBreak"));
    return { ...node, content: isInline ? inline(content as InlineNode[]) : content.map(walk) };
  };
  return { ...value, content: value.content.map((node) => (node.type === "component" ? node : (walk(node) as BlockNode))) } as RichText<C>;
}

/** A link list item: `- [Title](url): summary`. */
function item(title: string, url: string, summary: string | null | undefined): string {
  return `- [${escapeInline(title)}](${url})${summary ? `: ${summary}` : ""}`;
}

function join(...parts: (string | null | undefined | false)[]): string {
  return `${parts.filter((part): part is string => typeof part === "string" && part.trim().length > 0).join("\n\n")}\n`;
}

/** The Markdown view of a resolved page, by its type. */
export async function pageMarkdown(client: AroniaClient<Schema>, page: ResolvedPage<Schema>, links: Linker): Promise<string> {
  const locale = page.route.locale as Locale;
  const source = `Source: ${links.page(page.entry.sys.url ?? "/")}`;
  const entry = page.entry;
  switch (entry.type) {
    case "page": {
      // A page's sections (the front page's hero, features, figures, …) are laid out for the eye and only on its HTML page.
      const sections = entry.fields.sections.length > 0 && `This page's sections are on its HTML page. For the docs, start at [llms.txt](${links.page("/llms.txt")}).`;
      return join(`# ${entry.fields.heading}`, entry.fields.summary, richTextMarkdown(entry.fields.body, links), sections, source);
    }
    case "docPage": {
      const children = (await client.tree({ root: entry.id, depth: 1, locale, select: { heading: true, summary: true } })).root.children;
      const list = children
        .filter((child) => child.sys.url !== null)
        .map((child) => item(child.sys.title ?? "", links.markdown(child.sys.url!), "summary" in child.fields ? (child.fields.summary as string | null) : null));
      return join(`# ${entry.fields.heading}`, entry.fields.summary, richTextMarkdown(entry.fields.body, links), list.length > 0 && `## In this section\n\n${list.join("\n")}`, source);
    }
    case "docsIndex": {
      const tree = await loadDocsTree(client, entry.id, locale);
      const summaries = new Map(readingOrder(tree).map((node) => [node.id, node.fields.summary ?? null]));
      const groups = entry.fields.groups.map((group) => {
        const list = group.fields.links.filter((link) => link.sys.url !== null).map((link) => item(link.sys.title ?? "", links.markdown(link.sys.url!), summaries.get(link.id)));
        return join(`## ${group.fields.title}`, group.fields.text, list.join("\n")).trimEnd();
      });
      return join(`# ${entry.fields.heading}`, entry.fields.intro, ...groups, `## Every page\n\n${outline(tree, links)}`, source);
    }
    case "changelogPage": {
      const releases = await client.entries("release", { locale, sort: ["-releasedOn"], limit: 200, select: { version: true, releasedOn: true, summary: true } });
      const list = releases.items
        .filter((release) => release.sys.url !== null)
        .map((release) => item(`${release.fields.version} (${formatDate(release.fields.releasedOn)})`, links.markdown(release.sys.url!), release.fields.summary));
      return join(`# ${entry.fields.heading}`, entry.fields.intro, list.length > 0 ? list.join("\n") : "No releases yet.", source);
    }
    case "release":
      return join(`# Aronia ${entry.fields.version}`, `Released ${formatDate(entry.fields.releasedOn)}.`, entry.fields.summary, richTextMarkdown(entry.fields.body, links), source);
  }
}

/** The docs tree as a nested list of links to the pages' Markdown views. */
export function outline(root: DocsNode, links: Linker, depth = 0): string {
  return root.children
    .filter((node) => node.sys.url !== null)
    .map((node) => {
      const line = `${"  ".repeat(depth)}${item(node.sys.title ?? "", links.markdown(node.sys.url!), node.fields.summary)}`;
      const nested = outline(node, links, depth + 1);
      return nested.length > 0 ? `${line}\n${nested}` : line;
    })
    .join("\n");
}

/** Demotes a page's headings so it nests under its own heading in a joined document (`#` → `##`), outside code. */
function demoteHeadings(markdown: string): string {
  let fence: string | null = null;
  return markdown
    .split("\n")
    .map((line) => {
      const opener = /^ {0,3}(`{3,}|~{3,})/.exec(line);
      if (opener) {
        if (fence === null) fence = opener[1]!;
        else if (opener[1]!.startsWith(fence[0]!) && opener[1]!.length >= fence.length) fence = null;
        return line;
      }
      return fence === null && /^#{1,5} /.test(line) ? `#${line}` : line;
    })
    .join("\n");
}

/** Every docs page's text, in reading order, under the docs index: `/llms-full.txt`. */
export async function docsFullMarkdown(client: AroniaClient<Schema>, docsIndexId: string, locale: Locale, links: Linker): Promise<string> {
  const tree = await loadDocsTree(client, docsIndexId, locale);
  const bodies = new Map<string, { heading: string; summary: string | null; body: RichText<Callout> }>();
  for await (const page of client.pages(client.q.entries("docPage", { locale, limit: 100, select: { heading: true, summary: true, body: true } }))) {
    for (const doc of page.items) bodies.set(doc.id, doc.fields);
  }
  const sections = readingOrder(tree)
    .filter((node) => node.sys.url !== null && bodies.has(node.id))
    .map((node) => {
      const doc = bodies.get(node.id)!;
      return join(`## ${doc.heading}`, `Source: ${links.page(node.sys.url!)}`, doc.summary, demoteHeadings(richTextMarkdown(doc.body, links))).trimEnd();
    });
  return join(`# ${tree.sys.title ?? "Aronia docs"}`, ...sections);
}

/**
 * The site's public origin (`cms.site()`), or the request's when the host can't say. `known` is false then: a response
 * with links on the request's origin (behind a proxy, possibly an internal one) must not be cached.
 */
export async function originOf(client: AroniaClient<Schema>, url: URL): Promise<{ origin: string; known: boolean }> {
  try {
    const origin = (await client.site()).origin;
    return origin === null ? { origin: url.origin, known: false } : { origin, known: true };
  } catch {
    return { origin: url.origin, known: false };
  }
}

/**
 * A Markdown (or plain text) response. Not `cacheable` (its links fell back on the request's origin), it is `no-store`,
 * which the middleware keeps, so the page cache doesn't serve it until the next publish.
 */
export function markdownResponse(body: string, options: { contentType?: string; cacheable: boolean }): Response {
  const headers: Record<string, string> = { "Content-Type": options.contentType ?? MARKDOWN_TYPE, "X-Robots-Tag": "noindex" };
  if (!options.cacheable) headers["Cache-Control"] = "no-store";
  return new Response(body, { headers });
}

/** A plain 404 for a Markdown view with no page behind it (not the HTML 404 page). */
export function markdownNotFound(): Response {
  return new Response("Not found\n", { status: 404, headers: { "Content-Type": "text/plain; charset=utf-8" } });
}
