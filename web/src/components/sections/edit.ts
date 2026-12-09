import type { EditableAttributes } from "@aronia-cms/preview";

/** Visual-editing attributes for one of a section's fields (`edit("heading")`), bound to the page and the section. */
export type Edit = (path: string) => EditableAttributes;
