import type { ShikiConfig } from "astro";

/** What Astro's `<Code>` takes as a theme (shiki itself isn't a direct dependency). */
type Theme = Exclude<NonNullable<ShikiConfig["theme"]>, string>;

/**
 * The docs' syntax colours: the code-window tokens the demos use (`--code-*` and `--c-*` in demos.css), so a code
 * block in a guide reads like the code in the developer demo.
 */
export const codeTheme: Theme = {
  name: "aronia-code",
  type: "dark",
  colors: { "editor.background": "#15101d", "editor.foreground": "#e9e4f2" },
  settings: [
    { settings: { foreground: "#e9e4f2", background: "#15101d" } },
    { scope: ["comment", "punctuation.definition.comment"], settings: { foreground: "#8f86a3", fontStyle: "italic" } },
    { scope: ["keyword", "storage", "storage.type", "storage.modifier", "keyword.operator.new", "keyword.control"], settings: { foreground: "#ff8fc8" } },
    { scope: ["entity.name.type", "entity.name.class", "support.type", "support.class", "entity.other.attribute-name", "entity.name.tag", "meta.attribute"], settings: { foreground: "#b9a5ff" } },
    { scope: ["string", "string.quoted", "markup.inline.raw", "support.type.property-name.json"], settings: { foreground: "#9fe0b5" } },
    { scope: ["constant.numeric", "constant.language", "constant.other", "variable.other.enummember"], settings: { foreground: "#ffc98a" } },
    { scope: ["punctuation", "meta.brace", "keyword.operator"], settings: { foreground: "#c5b8d6" } },
  ],
};
