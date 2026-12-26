# Writing the docs

The docs follow [Diátaxis](https://diataxis.fr/): every page is exactly one of four kinds, and the kind is its folder and its
first-level parent in `seed/plan.yaml`.

| The reader is… | Kind | Folder | Title |
|---|---|---|---|
| learning, by doing | Tutorial | `tutorial/` | the step: "Model a content type" |
| working, and needs to get something done | How-to guide | `how-to/` | the goal, as an imperative: "Put a CDN in front" |
| working, and needs a fact | Reference | `ref/` | the thing described: "Query API" |
| studying, and wants to understand | Explanation, called **Topic guide** here | `topics/` | the subject, so that "About …" fits: "Drafts and changesets" |
| choosing, and needs to compare Aronia with another CMS | Comparison | `compare/` | the other CMS: "Aronia and Strapi" |

## Pick the kind first

Ask what the reader is doing, not what the feature is: a feature usually needs a piece in several kinds. Semantic search is
explained in `topics/search.md`, set up in `how-to/semantic-search.md`, and its settings are listed in
`ref/configuration.md`. Extend the page that already covers the subject in that kind before adding one.

## Write to the kind

- **Tutorial.** One path that works for everyone, on the sample project, with a visible result at each step. Explain in a
  sentence and link to the topic guide for the rest. There is one tutorial; a new task is nearly always a how-to guide.
- **How-to guide.** Starts from a real goal and a reader who knows the basics. What they need, then the steps, then how to check
  that it worked. Branch where real situations differ. Give the options this goal needs and link to the reference for all of them.
- **Reference.** Complete, neutral and consistent: every option, default, limit and error, in the order of the thing described,
  with short examples of use.
- **Topic guide.** How it works and why: the design, the trade-offs, when to choose what, how it relates to the rest. Code
  illustrates an idea; a procedure belongs in a how-to guide.
- **Comparison.** Facts about both systems, checked against primary sources and dated. State where the other CMS is stronger
  and where Aronia is weaker. No scores and no overall verdict. Migration pain is inference, labelled as inference. Full pages
  are `comparisonPage`s: structured identity facts and the differences that decide (in `plan.yaml`), with the detail prose in
  `compare/<slug>.md` as the body. The hub (`compare/index.md`, a `docPage`) gives short sections for CMSs without a full page,
  and lists the full pages below its text.

When a passage serves another kind's reader, move it to a page of that kind and link to it. Some existing pages still mix kinds
(topic guides with procedures and tables of options): follow this file, not them, and when you rewrite such a section, move it.

## At a glance

A page can open with a box of what a new reader most needs to know: the optional field `atAGlance`, above the text. Without
it, the page has no box.

- One or two sentences, then up to five bullets. Paragraphs, lists, bold, italic, inline code and links only.
- Pick what the reader must not miss: what it is for, what to do first, what goes wrong. It is not a list of the sections.
- Say nothing that isn't in the text too. The search doesn't read the box, so a fact only there can't be found.
- Don't repeat the summary, which is right above it. If the text's introduction then says the same, shorten the introduction.
- Link a bullet to the section it is about: `[Set up purging](#3-purge-by-tag-on-publish)`.
- Leave it out of a short page and of the kinds' `index.md` pages.

In `seed/plan.yaml` it goes before `body`:

```yaml
      atAGlance:
        $markdown: |
          A sentence or two.

          - A bullet.
```

## Callouts

A box in the text, colored by its tone, for what a reader skimming past the paragraph would regret missing:

- `warning` (amber): what breaks, loses data or opens a hole if they miss it.
- `tip` (green): a shortcut or a better way. The reader can do without it.
- `note` (periwinkle): a fact that changes how to read what is around it, such as a version or an exception.

```md
:::callout{tone=warning title="Database first, then blobs"}
Copying blobs first can leave the database pointing to a file missing from the backup.
:::
```

- Give it a title that makes the point on its own, and one to three sentences.
- At most one per section, and never two in a row: when everything is highlighted, nothing is.
- Move the text out of the paragraph, don't repeat it. A step the reader must do stays in the steps.

## Keyboard shortcuts

Write a shortcut as inline code with a plus between the keys, `` `Ctrl+K` ``, and a Mac's with its symbols, `` `⌘K` ``. The site
shows it as keys instead of code. That needs a modifier first; a key on its own is plain text: press Enter.

## Pictures

- **A ```` ```mermaid ```` fence** for how things relate or follow each other: states, the order of messages, what runs where.
  Few nodes and short labels, top-down, at most five participants in a sequence. Look at it 390 px wide: it should fit without
  scrolling sideways.
- **An `:::adminShot`** for what the admin looks like and where to click. The pictures are demonstration content: where a reader
  could take it for their own project, say so.
- Give every diagram an `accTitle:` and an `accDescr:` that says what it shows. No theme, colors or other styling in the
  source: the site adds them.
- The text must stand without the picture: everything a reader needs is in the prose too. Check each arrow in Aronia's source.

## The quickstart

`quickstart.md` is not a page: it is the first topic on /docs, above the tutorial, and the one exception to the four kinds. It gets a
reader to a running blog in about a minute and teaches nothing. Keep it to one set of commands per front end and how to open and
edit the result; explanations belong in the tutorial. Run the commands when you change them. Its screenshots are in `seed/files/`.

## Add a page

1. Write the text in the kind's folder. A page generated from source says so at its top: change the source, not the page.
2. Add its `docPage` to `seed/plan.yaml` with the kind as `parent`: the key
   `tutorial`, `how-to`, `topics`, `reference` or `compare` (its folder is `ref/` for reference, and `compare/` for
   comparison). The summary says what the reader gets from the page.
3. Link it from the kind's `index.md`, and from a group of the `docsIndex` in the plan, so it shows on /docs. The
   first group is the tutorial and its parts only: anything else there turns off its numbered layout.
4. Link it with the pages of the other kinds on the same subject, in both directions, by plan key: `[Search](aronia:$search)`.
5. Seed the running site and run `scripts/check-links.py`: 0 broken.
