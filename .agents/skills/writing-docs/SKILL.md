---
name: writing-docs
description: >-
  Write, rewrite, or audit technical documentation in seed/docs/ (or CMS doc
  entries) using ISO 24495-1 plain language principles, Wikipedia's Signs of AI
  Writing checklist, and this repo's Diátaxis rules in seed/docs/AGENTS.md. Use
  whenever the user asks to write, update, simplify, de-AI, or review docs.
---

# Writing docs

Clear technical docs let a reader find the right fact, understand it on the first
read, and use it without guessing. This skill combines three sources:

- **Diátaxis** ([`seed/docs/AGENTS.md`](../../../seed/docs/AGENTS.md)): what kind of page it is and what belongs on it.
- **ISO 24495-1:2023** ([`references/iso-24495-1.md`](./references/iso-24495-1.md)): plain language principles (Relevant, Findable, Understandable, Usable).
- **Wikipedia: Signs of AI writing** ([`references/ai-writing-signs.md`](./references/ai-writing-signs.md)): phrasing, structure, and formatting habits to remove.

If the repo's `seed/docs/AGENTS.md` and a general guideline ever disagree, follow `seed/docs/AGENTS.md`. Do not invent product claims or numbers; check [`PRODUCT.md`](../../../PRODUCT.md) and Aronia's source.

## Workflow

1. **Read the page and pick the Diátaxis kind.**
   Check whether the file is generated (for example, `seed/docs/ref/cli.md` says so at the top—change its source, not the generated file). Confirm the reader is doing one thing: learning (`tutorial/`), completing a task (`how-to/`), looking up a fact (`ref/`), or understanding a concept (`topics/`). Move off-kind passages to the right page and link them by plan key (`[Search](aronia:$search)`).

2. **Structure so readers can scan (Findable).**
   - Put the main point in the first paragraph: what this is or what the reader will do.
   - Use sentence-case headings that say what the section is about.
   - Keep paragraphs short (1–4 sentences, one idea each).
   - Use tables for option/field/flag matrices and numbered steps for procedures.
   - Break up dense bullet lists where each item packs multiple facts into one line.

3. **Write in plain language (Relevant, Understandable, Usable).**
   - One idea per sentence. Split long sentences that stack clauses, commas, or parentheticals.
   - Prefer active voice and address the reader as "you" in tutorials and how-to guides.
   - Use plain verbs: "is", "has", "runs", "reads", "returns", "writes".
   - Define an unavoidable technical term once, the first time it appears, or link to its topic guide.
   - In how-to guides, state prerequisites, steps, and how to verify the result.
   - Cut filler that does not help the reader decide or act.

4. **Remove AI-writing patterns.**
   Check the draft against [`references/ai-writing-signs.md`](./references/ai-writing-signs.md). Watch especially for these in this repo's docs:
   - **Inline-header bullet walls** (`- **Label:** ...`): rewrite as short paragraphs, subheadings, or a table unless each item is a genuinely independent term being defined.
   - **Em-dash splices (`—`)**: replace with a period, colon, comma, parentheses, or a table cell.
   - **Stacked parentheticals**: move extra detail to its own sentence, a table column, or a linked reference page.
   - **Negative parallelisms** ("not just X, it's Y", "not only X, but also Y"): state the fact directly.
   - **Copula avoidance** ("serves as", "functions as", "represents a"): use "is" or "has".
   - **Trailing `-ing` fluff** ("..., ensuring safety and streamlining setup"): drop it or state the actual mechanism in its own sentence.
   - **Promotional adjectives** ("seamless", "robust", "powerful", "effortless", "crucial", "comprehensive"): delete them or replace with concrete behavior.
   - **Rule of three**: do not pad lists to three items; list the real items.
   - **Chatbot openers/closers** ("Let's dive in", "Feel free to", "In summary"): delete them.

5. **Keep repo conventions intact.**
   - Link internally by plan key (`[Routes](aronia:$routes)`), never by path.
   - Keep `:::adminShot`, `:::callout`, `:::variant`, and ```` ```mermaid ```` syntax valid (`accTitle:` and `accDescr:` on diagrams).
   - Use straight quotes (`"` and `'`) in Markdown source.
   - Keep factual accuracy: do not drop conditions, defaults, error codes, or caveats just to make a sentence shorter. Move them to a clearer structure instead.

6. **Run the reader test and validate.**
   Ask the four ISO 24495-1 questions before finishing:
   - *Relevant:* Is anything missing that this reader needs? Can anything unrelated be cut or moved?
   - *Findable:* Can a reader scanning headings and the first line of each paragraph find the answer in seconds?
   - *Understandable:* Is every sentence clear on the first read without rereading?
   - *Usable:* Can the reader follow the steps, copy the command, or apply the rule right away?

   If you changed any headings, run `scripts/check-links.py` against the running site to verify internal links and `#anchors`.

## Examples from this repo's style

### Packed paragraph with stacked clauses

Before:
> Every query made on the request reads through that overlay, so listings and menus show the drafts too, not only the page. Pages are at the addresses publishing the drafts would give them: a draft that renames a page moves the pages below it too, a draft that points a collection's mount at another page moves the collection's entries there, a draft that clears the mount leaves them without an address, and discarding a draft puts the pages below it back at their published addresses.

After:
> Every query on the request reads through that overlay, including listings and menus. Pages resolve to the addresses they would get after publishing:
>
> - Renaming a page moves its child pages with it.
> - Changing a collection's mount moves the collection's entries to the new parent.
> - Clearing a collection's mount removes those entries' addresses.
> - Discarding a draft restores the published addresses.

### Inline-header bullet wall packing unrelated facts

Before:
> - **Graceful fallback:** Query embeddings are cached in memory (`QueryCacheSize: 1024`) and bounded by per-replica rate and concurrency budgets (`MaxQueryEmbeddingsPerMinute: 120`, `MaxConcurrentQueryEmbeddings: 4`). If the embedding budget is exhausted, `semantic` and `hybrid` queries automatically fall back to full-text search (`Aronia-Search-Fallback: fts`, `Cache-Control: no-store`) instead of returning an error. A provider that fails or returns the wrong dimensions is an error, though: `503` `unavailable`/`embeddingsUnavailable`.

After:
> Query embeddings are cached in memory (`QueryCacheSize`: `1024`). Each replica also limits calls with `MaxQueryEmbeddingsPerMinute` (`120`) and `MaxConcurrentQueryEmbeddings` (`4`).
>
> When that budget runs out, `semantic` and `hybrid` queries fall back to full-text search instead of failing. The response includes `Aronia-Search-Fallback: fts` and `Cache-Control: no-store`. If the embedding provider fails or returns the wrong vector size, the host returns `503` (`unavailable` / `embeddingsUnavailable`).

### AI phrasing and fluff

Before:
> Aronia serves as a comprehensive, robust CMS—it's not just about storing content, it's about empowering your team and agents seamlessly.

After:
> Aronia stores structured content for both editors and coding agents.

## Optional quick scan

When editing a page in `seed/docs/`, two fast checks help catch slips:

```sh
python3 scripts/check-docs-density.py seed/docs/<path>.md
rg -n '—|\b(serves as|stands as|functions as|represents a|not just|not only|crucial|pivotal|seamless|robust|leverage|utilize|comprehensive|effortless|streamline|empower|delve)\b' seed/docs/<path>.md
```

Treat hits as prompts to inspect, not blind find-and-replace rules. `check-docs-density.py` flags paragraphs or list items over 100 words, table cells over 55 words, and unbroken prose walls over 350 words. Split stacked rules into subheadings, tables, or short bullets instead of dropping caveats. A real table placeholder `—` or a necessary contrast like "not only X" in a reference entry is fine when it reads plainly.
