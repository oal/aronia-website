---
name: Aronia
description: The marketing site for Aronia, the open-source agent-first headless CMS. Midnight - the berry's black-violet, periwinkle light, a wine undertone - with the product as proof.
colors:
  night: "#0b0920"
  night-2: "#14112e"
  ink: "#f1f2fb"
  ink-2: "#b6badc"
  ink-3: "#8f93bb"
  line: "rgb(195 201 242 / .14)"
  rule: "rgb(195 201 242 / .3)"
  peri: "#c3c9f2"
  wine: "#8a1a4e"
  pin: "#c92c74"
  paper: "#f7f7fc"
  paper-ink: "#1b1838"
  code-bg: "#120f29"
  code-bar: "#1a1638"
  code-line: "#2a2650"
  code-ink: "#eceefa"
  syntax-keyword: "#ff8fc8"
  syntax-type: "#b9a5ff"
  syntax-string: "#9fe0b5"
  syntax-number: "#ffc98a"
typography:
  display:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "clamp(44px, 5.6vw, 84px)"
    fontWeight: 750
    lineHeight: 0.98
    letterSpacing: "-0.04em"
  headline:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "clamp(32px, 3.8vw, 56px)"
    fontWeight: 750
    lineHeight: 1.02
    letterSpacing: "-0.035em"
  picker:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "clamp(32px, 3.6vw, 52px)"
    fontWeight: 700
    lineHeight: 1.1
    letterSpacing: "-0.03em"
  request:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "clamp(22px, 2.1vw, 30px)"
    fontWeight: 600
    lineHeight: 1.25
    letterSpacing: "-0.02em"
  numeral:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "clamp(56px, 6.2vw, 96px)"
    fontWeight: 700
    lineHeight: 1
    letterSpacing: "-0.045em"
    fontFeature: "tnum"
  wordmark:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "30px"
    fontWeight: 680
    lineHeight: 1
    letterSpacing: "-0.035em"
  title:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "19px"
    fontWeight: 700
    lineHeight: 1.25
  lead:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "clamp(17px, 1.3vw, 19px)"
    fontWeight: 400
    lineHeight: 1.55
  body:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "17px"
    fontWeight: 400
    lineHeight: 1.55
  label:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "15px"
    fontWeight: 650
  small:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "13.5px"
    fontWeight: 400
  mono:
    fontFamily: "JetBrains Mono, ui-monospace, monospace"
    fontSize: "15px"
    fontWeight: 400
rounded:
  focus: "4px"
  step: "6px"
  control: "8px"
  panel: "12px"
  frame: "14px"
  band: ".36em"
  pill: "999px"
spacing:
  gutter: "clamp(16px, 3.4vw, 48px)"
  actions-gap: "12px"
  head-gap: "24px"
  heading-below: "36px"
  section-top: "clamp(80px, 10vw, 140px)"
  start-block: "clamp(96px, 11vw, 160px)"
  content-max: "1320px"
components:
  button-pill:
    backgroundColor: "{colors.ink}"
    textColor: "{colors.night}"
    typography: "{typography.label}"
    rounded: "{rounded.pill}"
    padding: "9px 18px"
  button-pill-hover:
    backgroundColor: "{colors.peri}"
    textColor: "{colors.night}"
  button-pill-big:
    backgroundColor: "{colors.ink}"
    textColor: "{colors.night}"
    rounded: "{rounded.pill}"
    padding: "14px 24px"
  button-pill-ghost:
    backgroundColor: "transparent"
    textColor: "{colors.ink}"
    rounded: "{rounded.pill}"
    padding: "14px 24px"
  picker-band:
    backgroundColor: "{colors.night-2}"
    textColor: "{colors.ink}"
    typography: "{typography.picker}"
    rounded: "{rounded.band}"
    height: "1.5em"
  step-button:
    backgroundColor: "transparent"
    textColor: "{colors.ink-2}"
    rounded: "{rounded.step}"
    width: "30px"
    height: "26px"
  demo-frame:
    backgroundColor: "{colors.night-2}"
    rounded: "{rounded.frame}"
    padding: "10px"
  changeset-card:
    backgroundColor: "{colors.paper}"
    textColor: "{colors.paper-ink}"
    rounded: "{rounded.panel}"
    padding: "18px 20px 16px"
  command-block:
    backgroundColor: "{colors.night-2}"
    textColor: "{colors.ink}"
    typography: "{typography.mono}"
    rounded: "{rounded.panel}"
    padding: "24px 28px"
  code-window:
    backgroundColor: "{colors.code-bg}"
    textColor: "{colors.code-ink}"
    rounded: "{rounded.panel}"
---

# Design System: Aronia

## Overview

**Creative North Star: "Midnight"**

The page is the berry's own night: a black-violet ground (`night`), type in cool near-white, and one periwinkle accent taken from where the berry catches the light. A wine undertone, the berry's juice, shows only in small moments (text selection, a changeset's "In review" state). The front page opens with the product itself: one headline, and under it the real admin, running on demonstration content, beside a list of jobs that each open a part of it. Then it turns to developers: a C# record and what comes from it (with the field privacy and access rules beneath it, including the `[PersonalData]` and `[Visibility("members")]` guardrails and a Public reader / Member Query API response switch), the operations agents share with the admin, what else is in the box, and a form that writes the commands for a new project. The earlier hero, agent request and picker are still section types, but no page uses them.

The world is dark only, by decision (`color-scheme: dark`; no light theme, no theme switch). It is flat: there is no gradient, glow or key light anywhere on the page. Density is calm: a 1320px content measure, generous section spacing, hairline rules instead of cards, and two-column sections that set a heading and its text beside the thing it explains. Figtree carries everything, including the wordmark; JetBrains Mono appears only in code and commands.

The berry is the logo and nothing more: the live WebGL berry (the "Midnight" preset, with a stronger rim light on dark grounds) sits in the header beside the wordmark. Copy markets the CMS in glossary words; there are no berry, health or botanical metaphors.

**Key Characteristics:**
- One flat black-violet ground (`night`) with a single raised step (`night-2`) for containers.
- Figtree throughout, heavy (700-750) and tightly tracked at display sizes; one accent, periwinkle.
- White pill buttons that turn periwinkle on hover; a ghost pill as the secondary action.
- A front page that opens on the real admin, and demos the visitor works: a job list, a record's fields with its privacy and access rules, a project form.
- Copy beside its evidence: heading and text in one column, points, commands or a demo in the other.

## Colors

A near-black violet ground, three steps of cool lilac-white ink, one periwinkle accent, and a wine undertone used sparingly.

### Primary
- **Berry Highlight Periwinkle** (`peri`): the one accent. The headline's second line, every `:focus-visible` outline, inline `code` outside long text, the unit after a number, group headings, the `$` in commands, the current docs link's rule, the agent's quoted request, and the pill hover. 12.06:1 on `night`.

### Secondary
- **Berry Wine** (`wine`): the `::selection` background under white text (8.98:1) and the text of the "In review" state on the changeset card. Never a surface or a large fill.
- **Pin Wine** (`pin`): the numbered pins on the docs' admin screenshots and the ring round their areas. White on it is 5.13:1; it is 4.61:1 on the admin's light ground and 3.81:1 on `night`.

### Neutral
- **Midnight** (`night`): the page ground and the pill's text colour.
- **Midnight Raised** (`night-2`): the one raised step: the demo frame, the command block, the picker's band.
- **Cool White** (`ink`): headings, strong text, the selected picker option, pill backgrounds. 17.53:1.
- **Muted Lilac** (`ink-2`): body copy, the sub, role copy, nav links at rest, descriptions. 10.28:1.
- **Dim Lilac** (`ink-3`): footnotes, the "I am" lead, the hero note, the demo credit, status lines, the footer. 6.57:1.
- **Hairline** (`line`, periwinkle at 14%): dividers between list rows, the footer's top rule, inset edges of containers.
- **Rule** (`rule`, periwinkle at 30%): the stronger structural line above each point and number, under each group heading and the picker band's edge.
- **Paper** (`paper`) and **Paper Ink** (`paper-ink`): the light surface of the hero's changeset card (15.93:1) and the skip link. Not a page ground.

### Code
Code windows, the hero's command reveal and docs code blocks share one dark scheme: `code-bg` ground, `code-bar` title bar, `code-line` dividers, `code-ink` text, `ink-3` for comments and dim text, and syntax in `syntax-keyword`, `syntax-type`, `syntax-string` and `syntax-number`. The server-side highlighter uses the same values.

### Named Rules
**The One Accent Rule.** Periwinkle is the only accent on the site's own surfaces. Wine is an undertone, not a second accent: selection, one state label, and the numbered pins on the docs' admin screenshots. The one exception is a tip or warning callout (in the docs, release notes and blog posts), tinted in the code scheme's green (`syntax-string`) or amber (`syntax-number`) so its kind shows at a glance; use those colours nowhere else outside code.

**The Flat Night Rule.** No gradient, glow or coloured light on any section. Depth is the step from `night` to `night-2`, inset hairlines, and one long soft shadow under the objects that show the product.

**The Demos in Admin Tokens Rule.** The editor demo is the Aronia admin's own build (the `Aronia.Admin.Demo` package, at `/admin-demo/`), so it brings its Enamel tokens (violet actions `#4a40b4`, light surfaces). Any drawing of an admin control on the site uses those colours (the hero card's "Open preview" button is that violet); code is drawn in the code scheme above.

## Typography

**Display Font:** Figtree (with system-ui, sans-serif), variable 400-800
**Body Font:** Figtree (with system-ui, sans-serif)
**Label/Mono Font:** JetBrains Mono 400 (with ui-monospace, monospace)

**Character:** one modern grotesque, the admin's own face, set heavy and tight at the top and plain at reading size; mono marks only what a visitor would type or read as code.

### Hierarchy
- **Display** (750, clamp 44-84px, 0.98, -0.04em): the hero headline, max 14em, balanced; the accent line in `peri`. Beside a demo it is clamp 44-76px. Over the admin tour it is clamp 36-54px at line height 1, so the admin is in the first screen.
- **Headline** (750, clamp 32-56px, 1.02, -0.035em): every section's `h2`, 36px below it (20px in a two-column section, where text follows).
- **Picker** (700, clamp 32-52px, 1.1, -0.03em): the "I am" sentence; clamp(26px, 8vw, 32px) at 360px and below.
- **Request** (600, clamp 22-30px, 1.25, -0.02em): the agent request quoted in the hero, in `peri`.
- **Numeral** (700, clamp 56-96px, 1, -0.045em, tabular figures): measured numbers; the unit is clamp 20-34px in `peri`.
- **Title** (700, 19px, 1.25): point titles; feature names are 650 at 18px; the changeset title 700 at 21px.
- **Lead** (400, clamp 17-19px): the hero sub, max 36em (33em beside a demo).
- **Body** (400, 17px/1.55): default text, antialiased.
- **Label** (15px): nav links 500, pills 650; group headings 700 at 16px in `peri`.
- **Small** (13.5-15px): credit, hero note, status and source lines in `ink-3`.
- **Mono** (400): inline `code` at .86em, in `peri` on the front page and in `ink` on a faint fill in long text (see Docs); the command block at 15px; code windows 12-13px; docs code 14.5px.
- **Wordmark** (680, 30px in the header, 26px in the footer, -0.035em): the word "aronia" in lower case, set as text.

### Named Rules
**The No Eyebrows Rule.** No kicker, eyebrow or uppercase tracked label above a heading. A section opens with its `h2`. Group headings ("For editing") are real `h3`s in sentence case naming the list below.

**The Plain Voice Rule.** Headings state what the product does, in glossary words (entry, changeset, review, operation). Market the CMS; no wordplay on the berry.

## Layout

- **Gutter:** `clamp(16px, 3.4vw, 48px)` on every block (header, hero, sections, footer).
- **Measure:** the header, hero and every section are capped at 1320px plus gutters and centred. Reading pages (docs, changelog, prose pages) use a 44-46rem column.
- **Rhythm:** sections start `clamp(80px, 10vw, 140px)` below the previous; the start block has `clamp(96px, 11vw, 160px)` above and below; the hero top is `clamp(28px, 6svh, 80px)` beside a demo.
- **Two columns, copy beside evidence:** the hero with a demo is `1.05fr | 1fr` (gap `clamp(40px, 6vw, 96px)`); steps are `.8fr | 1fr`, the heading and text beside a 2 x 2 grid of points; start is `1fr | 1.1fr`, the copy beside the commands; the selector is `auto | 1fr`, the picker beside role copy; the admin tour is `230-290px | 1fr`, the jobs beside the admin; the content type demo is `1fr | 1.35fr`, the record beside what it gives, with its privacy and access rules in two equal columns beneath; operations and the project builder are `.8fr | 1.2fr`. Numbers and feature groups are 3 equal columns. All tracks `minmax(0, 1fr)`.
- **Equal space per role:** role copy and demos each share one grid cell; hidden panels stay `visibility: hidden`, so switching never moves the page. Inside a container under 760px, hidden demos are removed instead, because their heights differ too much.
- **Breakpoints:**
  - **1000px:** steps, start, selector, groups and numbers stack to one column.
  - **1000px:** the hero with a demo stacks too, gap 48px.
  - **720px:** on-page nav links (`.wide`) hide; points go to one column; the demo frame drops its padding, fill and shadow; the footer stacks.
  - **520px:** the changeset card tightens and drops the type column.
  - **540px:** the header's Get started pill hides. **400px:** off-page links after the first two hide. If the header still doesn't fit (large system text), the nav wraps under the logo instead of widening the page.
  - **360px:** the picker type shrinks.
  - Demos respond to their own width with container queries (760px), not the viewport. The editor demo renders the admin at 1280 x 800 and scales it to the frame.

## Elevation & Depth

Flat surfaces on a flat ground. Depth comes from the step to `night-2`, inset hairlines and translucent periwinkle fills (8-10% on hover). There are no cards with drop shadows; the exceptions are long, soft, low shadows that seat the product on the page.

### Shadow Vocabulary
- **Seat** (`box-shadow: inset 0 0 0 1px var(--line), 0 40px 80px -40px rgb(0 0 0 / .9)`): the demo frame.
- **Card seat** (`box-shadow: 0 40px 80px -36px rgb(0 0 0 / .85), 0 0 0 1px rgb(255 255 255 / .06)`): the hero's changeset card.
- **Band** (`box-shadow: inset 0 0 0 1px var(--rule), 0 10px 30px -12px rgb(0 0 0 / .6)`): the picker's band.
- **Inset edge** (`box-shadow: inset 0 0 0 1px var(--line)`): the command block and docs code blocks.
- **Ghost ring** (`box-shadow: inset 0 0 0 1.5px rgb(195 201 242 / .5)` (periwinkle at 50%, about 3.6:1), `ink-2` on hover): the ghost pill's border.

### Named Rules
**The Hairline Not Card Rule.** Lists, points, numbers and feature rows are separated by 1px rules (`line` or `rule`), never boxed. Only things that show the product or hold something to copy get a container: the demo frame, the changeset card, the command block, code. The exceptions are "At a glance" on docs pages, boxed so readers can tell it from the text and skip it, callouts in long text, boxed so readers skimming it stop at them, and the small fill behind inline code and outline round a key in long text.

## Shapes

Round where you press, soft where you look. Actions and state labels are full pills (999px); the demo frame is 14px; the changeset card, code windows, command block and docs code 12px; the drawn admin button 8px; the step chevrons and wheel focus rings 6px; the global focus ring 4px; the picker band .36em so it scales with the type. Icons are inline SVG strokes (2.2 on the chevrons, 1.8 in demos), never glyphs or icon fonts.

## Components

### Header
- **Structure:** flex row, space-between, gap 24px, padding 18px by the gutter, capped at the content measure. Brand on the left: the 40px live berry canvas (drawn at 48px, inset -4px; a static WebP fallback without WebGL) and the Figtree wordmark, 10px apart, labelled "Aronia, home". The header and berry hold still across page navigations (view transitions, .16s crossfade).
- **Nav:** 15px weight 500, gap `clamp(12px, 2vw, 28px)`; links `ink-2`, `ink` on hover, 6px block padding; ends in a regular pill. Collapses as listed under Layout; there is no menu button.

### Logo
The live WebGL berry, "Midnight" preset (shadow `#030209`, mid `#0e0b24`, lit `#221d48`, highlight `#c3c9f2`, rim `#4c5fc4`, juice `#8a1a4e`), mounted with `ground: 'dark'`, which raises the rim (`#7d92f4`, intensity 2.3), the key light and the highlight (`#d4d9fb`) so the near-black berry keeps its outline on `night`. It floats gently and keeps its pose across navigations. The wordmark is text; the Organic Flare outlines are kept in `assets/brand/` only.

### Pill Buttons
- **Shape:** full pill (999px).
- **Primary:** `ink` background, `night` text, 650 at 15px, padding 9px 18px. **Big:** 16.5px, padding 14px 24px (hero and start).
- **Hover:** background turns `peri` and the pill lifts 1px; `.2s` on the house ease.
- **Ghost:** transparent with the ghost ring and `ink` text; hover fills periwinkle at 8% and the ring goes to `ink-2`.
- **Pairs:** primary then ghost, in an actions row (wrap, gap 12px); left-aligned in two-column sections, centred in a centred hero.

### Hero
Centred on its own; with a demo, a two-column grid with copy on the left. Headline, `ink-2` sub, a big primary and ghost pill pair, then an optional 15px `ink-3` note.

### Agent Request (signature)
The hero's demo, a `figure` captioned "Demonstration content". Small `ink-3` speaker lines ("You, to your coding agent"; "The agent, a few minutes later"), the request in request type and `peri`, a one-line reply, then the changeset card on `paper`: kind and title, a pill state "In review" (wine on a pale pink), a meta line, rows of operation (New in green, Changed in blue), type, name and locales between pale hairlines, and a foot with the admin's violet "Open preview" button and a text toggle "Show the commands it ran". The toggle reveals real CLI commands in the code scheme, joined to the card's bottom edge. The reply, card and rows rise in once, in order, when the figure is first in view (.5s each, staggered from .5s to 1.65s).

### Picker Wheel (signature)
The sentence "I am [an editor | a developer | an agent]" in picker type; the lead in `ink-3`, the choice in `ink`.
- **Structure:** a vertical `role="tablist"` labelled "I am"; three tabs stacked in one grid cell and placed on a drum by `--o`: `translateY(o * 1.1em) rotateX(o * -34deg) scale(1 - |o| * .34)`, opacity `1 - |o| * .42`, `perspective: 600px`. An option that wraps round the back jumps without animating.
- **Band:** `night-2`, 1.5em tall behind the chosen row, with the Band shadow; `#1c1940` on hover.
- **Steps:** two chevron buttons (30 x 26px) at the band's end, with hit areas extended to about 44px; hover fills periwinkle at 10%.
- **Interaction:** click, chevrons, arrow keys, Home and End, a drag on the wheel, a horizontal swipe on the demo. Never on scroll (`touch-action: pan-y`). A choice is written to the URL hash and read back on load.
- **Motion:** options move `.55s` (opacity `.45s`) on the house ease; role copy enters with an 8px rise (`.5s`); a demo enters from the side the user moved toward (`.6s`, 32px, scale .99, 3px blur).

### Demo Frame
The product, framed: `night-2` fill, 14px radius, 10px padding, the Seat shadow. The agent demo is code windows (`code-*`) with a 38px bar, a `role="img"` and a one-sentence label. The developer demo is made of the same code windows but works: a sample project to browse, with three changes to make (add, rename and remove a field) that run through the schema plan, the generated types and the page; everything it shows is how Aronia behaves, checked against its source. The editor demo is an iframe that loads only when chosen and near the viewport. A 13.5px `ink-3` credit below. At 720px the frame dissolves.

### Points
The steps section: heading and an `ink-2` paragraph (max 28em) beside an ordered 2 x 2 grid; each point has a `rule` top border, 18px above, a 19px 700 title and 16px `ink-2` text. One column at 720px.

### Numbers
A `dl` in three columns, each under a `rule` line: the numeral first visually, unit in `peri`, then the description in `ink-2`, max 22em. A 15px `ink-3` source line with a link to the method follows. Only measured figures with a named source.

### Admin Tour (signature)
The front page's opening. The headline and a short intro with a big pill pair share a row (`1.6fr | 1fr`, aligned at the bottom), over a job list and the demo. The jobs are hairline rows (600 at 18px, `ink-2`, `ink` when open); the open one unfolds a 15.5px text with a "Read more" link (`.4s`, house ease). One job opens the agent demo instead of the admin: an agent translating an article, with an MCP tools / CLI switch, in the code scheme; the admin window and its full-screen link hide while it is open. The admin is 1280 x 800, scaled to its frame (12px radius, the Seat shadow without its inset edge): the scene's screenshot at once, then the live admin over it when it has drawn (`.25s` fade). The admin window and the agent demo take turns in the same spot, the closed one removed from layout so its caption cannot show through or stretch the admin window; the two agent panes do the same. Choosing a job leaves focus on its button. At 1000px the jobs become a row of pills that scrolls sideways (`peri` when open), with the text and its link under the picture. Below 720px only the screenshot or the open demo shows, and "Open it full screen" opens the admin at the phone's own width. Without scripts every job's text shows, over the first job's demo.

### Content Type Demo (signature)
A C# record in the code scheme, its fields as buttons (periwinkle at 16% when chosen, 7% on hover), with what each rule means under it. Beside it, what comes from the record: the editor's form on `paper`, the TypeScript type, the query and the MCP call. The chosen field lights up in all of them at once (`.25s`). Every sample is what Aronia really generates or accepts; check them against the package when its output changes. At 1000px the record is over its results; at 720px they are one column.

Below the bench, a hairline rule introduces the privacy and access rules a field can carry: a heading and text, then two equal columns of code windows. The first shows `Person.cs` with `[PersonalData]`, the second `Article.cs` with `[Visibility("members")]` and a `string?` note, each with a Copy button in its bar, a `h4` heading, text and an `ink-3` note with a left rule and top spacing. Below the members text, a quiet 44px tab pair (Public reader / Member) switches the Query API response in panels that share one grid cell, so neither height moves the page; the note sits below it. Without scripts the tabs hide and both responses stack. At 1000px the rules header stacks and at 720px the code columns stack.

### Operations Table
Heading and text beside a real table: what a person does (650 at 18px), the MCP tool and the CLI command in mono, in hairline rows under a `rule`. It scrolls sideways in its own box on a phone.

### Project Builder
Heading and text beside a form: a name field (`night-2`, 10px radius, the ghost ring), and choices as radio tiles (10px radius, the ghost ring; `peri` with `night` text when chosen). The tiles are boxed because they are pressed. Under them, at full width, the command block beside a code window with a post's template in the chosen front end. The changing command wraps between options, unlike other command blocks, so nothing chosen is out of sight. What the project needs and a Copy pill sit under the commands. The templates share one grid cell, so no choice moves the page. Without scripts the form is hidden and the commands are the first choices'.

### Feature Groups
Three columns: a 700 16px `peri` `h3` over a `rule` line, then rows separated by hairlines (16px block padding): name 650 at 18px in `ink`, description 15.5px in `ink-2`.

### Start
Two columns: the heading, an `ink-2` paragraph (max 32em), the big pill pair and a 15px `ink-3` status line, beside the command block (`night-2`, inset edge, 12px radius, 24px 28px padding, mono 15px, one command per line, scrolls sideways rather than wrapping, a `peri` `$` that is not selectable).

### Benchmarks (the performance page)
- **Opening:** a page with sections but no hero opens with its `h1` and summary at the content measure (`.page-open`), so the text starts where the sections do.
- **Choices:** a ring-edged pill (`.seg`) holds two or three options; the chosen one is `ink` with `night` text. The storage counts for every section at once. Without scripts the choices are hidden, and the page shows the latest release on Postgres.
- **Tasks:** hairline rows of name, bar and time, under group headings in `peri`. A bar's length is its time on the group's scale, and it fills in that time when pressed, linearly: never slow it down or ease it. With reduced motion it appears whole after that time.
- **Memory:** a square a megabyte, filled column by column: Aronia in `peri`, Postgres in `#6d6fb0`, free in `#1c1940`, each named with its number beside the drawing.
- **Releases:** three charts a row, each one `peri` line from zero with an `ink` dot; the pointer reads the same release in all of them, and a table holds every value. One measure and one storage per chart, never two lines or two scales.

### Docs
Three columns (240px nav, a 46rem text column, 200px contents), collapsing to a disclosure at 860px. Nav links carry a 1px `line` left rule that turns `peri` on the current page. Prose is `ink-2` with `ink` headings and links underlined in `peri`; code blocks are 12px, inset edge, mono 14.5px in the code scheme. Inline code in the docs, release notes and blog posts is `ink` on `peri` at 13% (13.8:1; 5px radius, padding .14em .36em, repeated on each line it wraps to), because `peri` text is only 1.17:1 against the `ink-2` around it. In headings and table headers it has no fill and takes their colour. A keyboard shortcut is an outlined label per key, as on the search field: Figtree 500 at .8em in `ink`, a 1px `rule` edge, 5px radius, no fill, so a key is not taken for code. Diagrams (Mermaid) sit in the same container: `code-bar` boxes with `ink-3` edges and lines, 15px Figtree, `ink` in the boxes and `ink-2` (9.8:1) on the lines, no other colours and no motion; one wider than the column shrinks to 80% at most, then scrolls inside its box. Callouts are 12px boxes in their tone (`peri` for a note, `syntax-string` for a tip, `syntax-number` for a warning): the tone at 9% over `night` as the ground, a 1px edge of it at 32%, and a 20px stroke icon (1.8) and a 650 title in it (10.4:1 or more), over `ink-2` text (8.9:1). Admin screenshots (`adminShot`, pictures from the `Aronia.Admin.Demo` package) sit in a browser window a step lighter than `night` (`#2a2650`, a 34px bar with three dots and an `example.com/admin` address, a 6px edge, 14px radius), so the admin's dark sidebar doesn't run into the page; the picture inside rounds to 8px. Their pins are 24px `pin` discs with white numerals (5.13:1), ringed in white on the picture, and the list under them is numbered with the same discs. Pointing at a pin, its area or its line lights up all three: the area gets a 2px `pin` ring and the rest of the picture dims under `night` at 66%. "Expand" in the window's bar, or a click on the picture, opens it in the same window as a dialog over a dimmed page, up to 1280px wide, with the list beside it; there a click keeps a pin lit. On a phone the dialog is the whole screen, the picture scrolls sideways, and a tap on a line scrolls to its area. The pins are wine rather than `peri` because they must stand out both on the admin's light lavender and on the site's night violet, where periwinkle and night discs disappeared. Lists, tables and the changelog are hairline rows. Prose tables with four or more columns and a long-text column are rebuilt as record rows by `scripts/tables.js` (a column is long-text when its cells average 40 or more characters across the body rows; the longest column after the first is the text column): the first column is the key in a `14.5rem` left rail (inline code as in the text; plain text in `ink`), the long-text column keeps the reading measure (`15.5px` `ink-2`, max 46ch), and the remaining columns are labelled meta beneath it (`12.5px` `ink-3` labels, `14px` `ink-2` values, inline code as in the text), between a `rule` top line and a `line` bottom rule per row (18px 0 20px padding). Below 1000px the rail stacks over the text. Preview pages leave the tables as tables so the admin's edit marks stay; compact tables, tables of three columns or fewer, and every table without scripts keep the table shape (`15.5px`, 10px 24px 10px 0 cell padding, `line` bottom borders under a `rule` header; single paragraphs in a cell carry no margin, several keep 10px between them).

"At a glance" is an optional box between a docs page's summary and its text: `night-2`, the inset edge, 12px radius, 24px side padding (18px at 560px), 36px below. Its title row (700 at 19px, `ink`, `peri` on hover, 56px tall) folds it, with a chevron at the end that turns in `.2s`. Its text is prose at body size, with 12px between paragraphs. It is open until the reader closes it, and then stays closed on every page; in preview it always starts open.

Diagnostic codes and links to other docs pages open a peek card. An inline code that is an Aronia diagnostic (`ARN0021`) keeps its code text and gets an 18px `info-mark` button after it: a 13px stroke info icon in `ink-2` inside a `rule` ring, turning `ink` on hover. A link to another docs page gets the same mark inside the link, 16px in `peri` at 70% opacity, full opacity on hover. Pointing at or focusing either opens a `night-2` card, 392px wide, 12px radius, with the `rule` inset edge and a `0 18px 44px -18px` shadow, above or below the trigger and clamped to the viewport. Its kicker is 12.5px: for a diagnostic, the code in a 12% periwinkle chip and its severity dot (`ink` filled for Error, a ring for Warning and Info); for a page, its kind in `peri` and its path in 11.5px mono `ink-3`. The title is 16.5px 650 `ink`; the body is 14.5px `ink-2`, with the excerpt clamped to four lines. A 12px `ink-3` label reads "Build message" or "Opening excerpt"; the message sits in a `code-bg` 12px mono block with a hairline edge. A hairline separates the footer's `peri` 650 13.5px action link and inline arrow. The card enters with a 4px rise in `.16s` on the house ease; reduced motion turns it off. Preview pages render no marks. Without scripts the marks stay hidden. The card closes on Escape or a click outside; Tab moves from the trigger into its action and back out; a touch opens a link's card on the first tap.

The search results page filters by kind with facets under the result count: pill checkboxes for each kind with results (Tutorial, Topic guides, How-to guides, Reference, Release notes, Blog, Docs), each with its count for the query before filtering. The fieldset's legend names the group for screen readers only; the pills alone show on the page. A checked pill fills with `ink` and `night` text, as a pressed tile; the form submits on its own without scripts, and with scripts a change submits at once. A filtered count names the kinds, and a clear link drops the filter.

The docs' front page has no navigation column: its topics are the navigation. They are a 240px list (600 at 19px, `ink-2`, `ink` when open, with the nav's left rule turning `peri`) beside the open topic's guides, two columns of hairline rows with summaries. All topics' guides share one grid cell, so opening another never moves the page. The first topic, the quickstart, is open on arrival: prose at 46rem with a tab per front end (Razor first for new readers) and a `peri` Copy button in the command block, then two screenshots side by side in the admin screenshots' browser window, each with a 15px caption (stacked at 560px). The tutorial after it is its text and a pill beside its numbered parts. At 860px the topics become an accordion, one open at a time. The open topic is in the URL hash. In preview every topic is open, because a click there edits. Below the topics, "Recently updated" takes the topics' left rail for its heading and a one-line note, beside four guides in a two-column list between hairlines: kind and date (13px, `peri` and `ink-3`), an 18px 650 title and a two-line summary; below 860px the heading sits over the list, and below 560px the list is one column. A 15px row below it links each kind's own page. A docs page ends with a hairline footer: a 14px `ink-3` "Last updated on …" line from its `updatedAt` (or `publishedAt` when never revised), then the previous/next pager below it (or the line alone when the page has no pager).

### Comparison pages
- **Identity facts:** on desktop, a `night-2` hairline table with a `9.5rem` fact-name rail and one column each for Aronia and the other CMS. On phones (at 720px and below) the fact name spans both equal columns, the header becomes an aligned two-column row instead of stacked names, and each cell shows its system name as a 12px `ink-3` label above 14.5px text. A `line` hairline divides the columns. The header's status line remains under the other CMS's name. Links inside the facts and differences use the docs prose style: `ink` text with a 1.5px `peri` underline, turning `peri` on hover.
- **Differences that decide:** each numbered difference pairs Aronia and the other CMS in two columns on desktop and stacks to one column on phones, with `Aronia.` and the other CMS's name in bold starting each side and an `ink-3` line for what it matters for.

### Footer
Wrap row, gap 16px by 32px, padding 28px by the gutter, 14px `ink-3`, hairline above: the wordmark at 26px in `ink`, the licence note, then the footer links with 6px block padding. Stacks at 720px.

### Focus and Accessibility
- Every focusable element gets a 2px `peri` outline at 3px offset (4px radius); wheel options use a 6px offset and radius, chevrons 1px. On the paper card the toggle's ring is the admin blue.
- The tablist uses roving tabindex; a skip link goes to `main`; the product `h2` is visually hidden.
- `prefers-reduced-motion: reduce` turns off smooth scrolling, view-transition animation, the copy and demo entrances, the wheel's transitions, the demo timelines and caret.

### Adding a Component
1. Build it from the `:root` tokens (`--night`, `--night-2`, `--ink`, `--ink-2`, `--ink-3`, `--line`, `--rule`, `--peri`, `--gutter`, `--max`, `--ease`). A new colour, radius or shadow is a system change: add it here first, with its measured contrast.
2. Cap it at the content measure with gutter padding and the section spacing above, opened by an `h2`. No eyebrow.
3. Prefer hairlines to boxes; give it a container only if it shows the product or holds something to copy ("At a glance" and callouts are the exceptions).
4. If it shows the product, prefer the real admin; otherwise draw it in the admin's colours or the code scheme, with `role="img"` or a `figure` and a "Demonstration content" caption, responding with container queries.
5. Give every interactive part the focus ring, a target of about 44px, hover in `.2s` on the house ease, and a reduced-motion path with no movement.
6. Check it at 1000, 720, 460, 360 and 320px with no sideways scroll, and add it to this file and the sidecar.

## Do's and Don'ts

### Do:
- **Do** keep the page dark only, on the flat `night` ground, with `color-scheme: dark`.
- **Do** use periwinkle as the only accent, and wine only for selection, a state label or the admin screenshots' pins.
- **Do** set a section's heading and text beside the evidence (points, commands, a demo) and stack at 1000px.
- **Do** separate rows, points and numbers with 1px hairlines (`line` or `rule`) and reserve containers for the product, for code and keys, for "At a glance" and for callouts.
- **Do** give role-switched elements of a similar height a shared grid cell so the page does not move; take taller, different panels out of layout so they cannot stretch or show through.
- **Do** use the house ease (`cubic-bezier(.16, 1, .3, 1)`) and gate every entrance on reduced motion.
- **Do** show real commands, real tool names and measured numbers with their source, and label demo content as demonstration.
- **Do** keep the berry the live logo in the header only, mounted on the dark-ground preset.

### Don't:
- **Don't** add eyebrows, kickers or uppercase tracked labels above headings.
- **Don't** add a gradient, glow or coloured light to any section.
- **Don't** use the berry as illustration, mascot, pattern or metaphor, or write berry, health or botanical wordplay.
- **Don't** change the role on scroll or block vertical panning on the picker.
- **Don't** use glyph icons or icon fonts; icons are inline SVG strokes.
- **Don't** invent customers, testimonials, pricing or download counts.
