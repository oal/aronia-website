import { defineTemplates } from "@aronia-cms/astro";
import type { Schema } from "../aronia.gen";
import ChangelogTemplate from "./ChangelogTemplate.astro";
import DocPageTemplate from "./DocPageTemplate.astro";
import DocsIndexTemplate from "./DocsIndexTemplate.astro";
import PageTemplate from "./PageTemplate.astro";
import ReleaseTemplate from "./ReleaseTemplate.astro";

/** The template for each page type. Adding a page type to the C# model makes this a type error until it has one. */
export const templates = defineTemplates<Schema>()({
  page: { component: PageTemplate, head: (entry) => ({ description: entry.fields.summary }) },
  docsIndex: { component: DocsIndexTemplate, head: (entry) => ({ description: entry.fields.intro }) },
  docPage: { component: DocPageTemplate, head: (entry) => ({ description: entry.fields.summary }) },
  changelogPage: { component: ChangelogTemplate, head: (entry) => ({ description: entry.fields.intro }) },
  release: { component: ReleaseTemplate, head: (entry) => ({ title: `Aronia ${entry.fields.version}`, description: entry.fields.summary }) },
});
