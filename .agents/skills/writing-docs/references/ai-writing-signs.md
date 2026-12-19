# Signs of AI writing (adapted for technical docs)

Adapted from [Wikipedia: Signs of AI writing](https://en.wikipedia.org/wiki/Wikipedia:Signs_of_AI_writing) (WikiProject AI Cleanup). No single item proves text is AI-written; the problem is clusters of these habits making docs vague, repetitive, and tiring to read.

Use this list when drafting or auditing docs.

## 1. Puffery and promotional tone

AI models tend to write like a brochure instead of a manual. In documentation, praise hides facts.

- **Watch for:** "crucial", "pivotal", "seamless", "robust", "effortless", "powerful", "comprehensive", "cutting-edge", "rich", "innovative", "game-changing", "testament to", "plays a key/significant role", "unlock", "elevate", "streamline", "empower".
- **Fix:** Delete the adjective or replace it with a concrete, verifiable fact.
  - Bad: "Aronia provides a seamless, robust publishing workflow."
  - Good: "Changes stay in a draft changeset until you publish them."

## 2. Negative parallelisms

A rhetorical contrast that knocks down a point nobody argued.

- **Watch for:** "It's not just X, it's Y", "It's not about X, it's about Y", "not only X, but also Y", "more than just a…", "X rather than Y" when used purely for cadence.
- **Fix:** State what the thing actually is or does.
  - Bad: "Search isn't just keyword matching—it's a unified discovery experience."
  - Good: "Search supports full-text matching, semantic vector search, and a hybrid of both."
  - Exception: Keep a real factual distinction ("The token covers the overlay, not only the current page" → or even clearer: "The overlay applies to listings and menus as well as the current page").

## 3. Rule of three (forced triads)

Grouping adjectives, bullets, or examples into sets of three even when there are two or four real points.

- **Watch for:** "fast, flexible, and secure"; "create, edit, and manage"; three-item closing lists that repeat earlier text.
- **Fix:** List the exact items that matter. Two is fine; five is fine.

## 4. Copula avoidance

Using inflated verbs instead of plain "is", "are", or "has".

- **Watch for:** "serves as", "stands as", "functions as", "acts as", "presents", "represents a", "boasts", "features", "offers".
- **Fix:** Use "is", "has", or a concrete action verb.
  - Bad: "`Aronia.Search.Vector` serves as the package that enables semantic search."
  - Good: "`Aronia.Search.Vector` adds semantic search."

## 5. Superficial `-ing` analyses and vague generalizations

Tacking a participle clause onto the end of a sentence to sound thorough without adding concrete facts.

- **Watch for:** "..., ensuring reliability", "..., enabling teams to move faster", "..., highlighting the importance of", "..., making it ideal for", "..., providing a consistent experience".
- **Fix:** Cut the clause, or write a separate sentence explaining *how* it actually works.
  - Bad: "Snippets return plain text with offsets, ensuring XSS protection."
  - Good: "Snippets return plain text and UTF-16 `start`/`end` offsets instead of HTML, so your front end controls escaping."

## 6. Formulaic transitions and AI vocabulary

Words and transitions that LLMs overuse at much higher rates than human technical writers.

- **Transitions:** "Additionally,", "Furthermore,", "Moreover,", "In addition,", "In summary,", "In conclusion,", "Overall,", "Ultimately,", "Importantly,", "Notably,".
- **Vocabulary:** "delve", "tapestry", "beacon", "underscore", "showcase", "leverage", "utilize", "facilitate", "foster", "enhance", "navigate", "realm", "landscape", "nuanced", "holistic", "myriad", "plethora", "ever-evolving", "cornerstone".
- **Fix:** Use "also", "use", "help", or drop the transition entirely and let paragraph order carry the logic.

## 7. Formatting and punctuation tells

Mechanical formatting makes docs look generated and slows down scanning.

- **Inline-header vertical lists:** Bullet lists where every item starts with **`**Bold phrase:**`** followed by a colon that repeats or summarizes the sentence.
  - Fix: Use prose paragraphs, `###` subheadings, or a table. Reserve bold lead-ins for short glossaries or genuinely scannable key-value definitions.
- **Excessive boldface:** Bolding ordinary product names, phrases, or every key noun inside running prose.
  - Fix: Use backticks for code, identifiers, flags, and config keys. Use bold rarely, only for true warnings or UI labels.
- **Overused em dashes (`—`):** Using em dashes to splice extra clauses or as list separators (`- **Key** — Description`). Note: Wikipedia flags heavy em-dash use as a classic/historical LLM tell (2022–2026); in technical docs, a period, colon, comma, or table is also easier to read.
  - Fix: Split into two sentences, use a colon or parentheses, or convert to a Markdown table.
- **Rigid Title Case headings:** Capitalizing every word in headings (`## Configuring Your Search Index`).
  - Fix: Use sentence case (`## Configure the search index`), matching `seed/docs/AGENTS.md`.
- **Curly quotes in Markdown source:** Smart quotes (`“ ” ‘ ’`) instead of straight ASCII quotes (`" '`).
- **Decorative emojis:** Emojis in headings or bullet prefixes.

## 8. Vague attributions and unsupported claims

- **Watch for:** "Experts recommend", "Many developers prefer", "Industry standards dictate", "Observers note".
- **Fix:** Give the concrete technical reason, cite the relevant doc or spec, or remove the claim.

## 9. Chatbot artifacts and meta-commentary

- **Watch for:** "Let's dive in!", "In this section, we will explore…", "As you can see above…", "Feel free to…", "Hope this helps!", "Remember that…", "It's worth noting that…".
- **Fix:** Start directly with the fact or instruction. End after the last useful step or link.

## 10. Structural monotony

- **Watch for:** Every section having the exact same shape (intro sentence → 3 bold bullets → 1-sentence summary), or every paragraph having the exact same length and rhythm.
- **Fix:** Let the content decide the shape. Some sections need a 2-sentence explanation; some need a table; some need a code block and one warning.
