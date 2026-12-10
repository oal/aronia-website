import type { AroniaClient, EntryStub, TreeNode } from "@aronia-cms/client";
import type { BlockNode, ComponentLike, InlineNode, RichText } from "@aronia-cms/richtext";
import type { Locale, Schema } from "../aronia.gen";

/** A heading's anchor: lower case, words joined by hyphens ("Shared drafts and changesets" → "shared-drafts-and-changesets"). */
export function slugify(text: string): string {
  return text
    .normalize("NFKD")
    .replace(/[̀-ͯ]/g, "")
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "") || "section";
}

function inlineText(nodes: readonly InlineNode[] | undefined): string {
  return (nodes ?? []).map((node) => ("text" in node ? node.text : "")).join("");
}

/** A heading on a page, for its table of contents. */
export interface TocItem {
  id: string;
  text: string;
  level: number;
}

/**
 * Gives each top-level heading of a rich-text value an anchor (its own id if it has one, else one made from its text,
 * kept unique on the page), and returns the value with them and its level 2 and 3 headings for the table of contents.
 */
export function withHeadingIds<C extends ComponentLike>(value: RichText<C>): { value: RichText<C>; toc: TocItem[] } {
  const used = new Map<string, number>();
  const toc: TocItem[] = [];
  const content = value.content.map((node) => {
    if (node.type !== "heading") return node;
    const heading = node as Extract<BlockNode, { type: "heading" }>;
    const text = inlineText(heading.content);
    const base = heading.attrs.id ?? slugify(text);
    const seen = used.get(base) ?? 0;
    used.set(base, seen + 1);
    const id = seen === 0 ? base : `${base}-${seen + 1}`;
    if (heading.attrs.level === 2 || heading.attrs.level === 3) toc.push({ id, text, level: heading.attrs.level });
    return { ...heading, attrs: { ...heading.attrs, id } };
  });
  return { value: { ...value, content } as RichText<C>, toc };
}

/** A page in the docs navigation. */
export type DocsNode = TreeNode<{ id: string; type: string; sys: { title: string | null; url: string | null; parent: string | null }; fields: { summary?: string | null } }>;

/** The docs index a page belongs to: the page itself, or its nearest ancestor of that type. */
export function docsRootOf(entry: { id: string; type: string }, breadcrumbs: readonly EntryStub[]): string | null {
  if (entry.type === "docsIndex") return entry.id;
  return [...breadcrumbs].reverse().find((crumb) => crumb.type === "docsIndex")?.id ?? null;
}

/**
 * The docs tree under the index, three levels deep (kind, guide, part), with each page's heading and summary. Its cache
 * tags join the page's, so a publish that renames or moves a guide purges every docs page.
 */
export async function loadDocsTree(client: AroniaClient<Schema>, root: string, locale: Locale): Promise<DocsNode> {
  const tree = await client.tree({ root, depth: 3, locale, select: { heading: true, summary: true } });
  return tree.root as DocsNode;
}

/** Every page under the root in reading order (depth first): what "previous" and "next" step through. */
export function readingOrder(root: DocsNode): DocsNode[] {
  const pages: DocsNode[] = [];
  const walk = (node: DocsNode) => {
    for (const child of node.children) {
      pages.push(child);
      walk(child);
    }
  };
  walk(root);
  return pages;
}

/** A date as "8 December 2026". */
export function formatDate(iso: string): string {
  const [year, month, day] = iso.split("-").map(Number) as [number, number, number];
  return new Intl.DateTimeFormat("en-GB", { day: "numeric", month: "long", year: "numeric", timeZone: "UTC" }).format(Date.UTC(year, month - 1, day));
}
