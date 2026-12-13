# Grammars

The TextMate grammars the docs' code blocks are highlighted with (`CodeHighlighter`), exported unchanged from Shiki's
`@shikijs/langs` 4.6.1, which is what the Astro front end highlighted them with: the languages `CodeHighlighter` lists
and every grammar they embed. Each grammar keeps the licence of its source; Shiki collects them, with their sources and
licences, in [shikijs/textmate-grammars-themes](https://github.com/shikijs/textmate-grammars-themes) (`packages/tm-grammars`).

To add a language, export its grammar (and those it embeds) from `@shikijs/langs` as `<name>.tmLanguage.json`, without
Shiki's own keys (`displayName`, `aliases`, `embeddedLangs`, `embeddedLangsLazy`), and list its names in `CodeHighlighter`.
