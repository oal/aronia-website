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

The page is the berry's own night: a black-violet ground (`night`), type in cool near-white, and one periwinkle accent taken from where the berry catches the light. A wine undertone, the berry's juice, shows in small moments (text selection, a changeset's "In review" state). The front page, the performance page and the release notes use both as full grounds: periwinkle for what editors read, wine for what developers read, and night for agents and everything else. It opens with a headline over two videos, one for each of them, edge to edge. Then come the real admin on demonstration content, a C# record and what comes from it, an agent at work and the operations it shares with the admin, one measured number, statistics and DevTools side by side, an index of the other features, and a form that writes the commands for a new project. The earlier hero, agent request and picker are still section types, but no page uses them.

The world is dark only, by decision (`color-scheme: dark`; no light theme, no theme switch). It is flat: there is no gradient, glow or key light anywhere on the page. Density is calm: a 1320px content measure, generous section spacing, hairline rules instead of cards, and two-column sections that set a heading and its text beside the thing it explains. Figtree carries everything, including the wordmark; JetBrains Mono appears only in code and commands.

The berry is the logo and nothing more: the live WebGL berry (the "Midnight" preset, with a stronger rim light on dark grounds) sits in the header beside the wordmark. Copy markets the CMS in glossary words; there are no berry, health or botanical metaphors.

**Key Characteristics:**
- One flat black-violet ground (`night`) with a single raised step (`night-2`) for containers. On the front page, the performance page and the release notes, periwinkle and wine grounds too, one per reader.
- Figtree throughout, heavy (700-750) and tightly tracked at display sizes; one accent, periwinkle.
- White pill buttons that turn periwinkle on hover; a ghost pill as the secondary action.
- A front page with demos the visitor works: two videos, the real admin, a record's fields and who may read them, a project form.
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
**The One Accent Rule.** Periwinkle is the only accent on the site's own surfaces. Wine is an undertone, not a second accent: selection, one state label, and the numbered pins on the docs' admin screenshots. Two exceptions. A tip or warning callout (in the docs, release notes and blog posts) is tinted in the code scheme's green (`syntax-string`) or amber (`syntax-number`) so its kind shows at a glance, and so is a refusal or approval in the agent demo; use those colours nowhere else outside code. The grounds of the front page, the performance page and the release notes follow the next rule.

**The Three Grounds Rule.** On the front page, the performance page and the release notes only, a ground says who a section is for: `.on-peri` (#c3c9f2) for editors, `.on-wine` (#8a1a4e) for developers, night for visitors, agents and the rest. The classes (`site.css`) turn the tokens over, so text, hairlines and focus rings follow: night ink on periwinkle, white on wine. What shows the product (code windows, commands) keeps its own night on both. Never use a ground as decoration, or for a second meaning.

**The Flat Night Rule.** No gradient, glow or coloured light on any section. Depth is the step from `night` to `night-2`, inset hairlines, and one long soft shadow under the objects that show the product. Nothing on the front page has a shadow.

**The Demos in Admin Tokens Rule.** The editor demo is the Aronia admin's own build (the `Aronia.Admin.Demo` package, at `/admin-demo/`), so it brings its Enamel tokens (violet actions `#4a40b4`, light surfaces). Any drawing of an admin control on the site uses those colours (the hero card's "Open preview" button is that violet); code is drawn in the code scheme above.

## Typography

**Display Font:** Figtree (with system-ui, sans-serif), variable 400-800
**Body Font:** Figtree (with system-ui, sans-serif)
**Label/Mono Font:** JetBrains Mono 400 (with ui-monospace, monospace)

**Character:** one modern grotesque, the admin's own face, set heavy and tight at the top and plain at reading size; mono marks only what a visitor would type or read as code.

### Hierarchy
- **Display** (750, clamp 44-84px, 0.98, -0.04em): a page's headline, max 14em, balanced; the accent line in `peri`. Beside a demo it is clamp 44-76px. On the front page it is 780 at clamp 42-96px, all in `peri`, at the content's full width.
- **Statement** (780, clamp 38-88px, 0.98, -0.04em): one `h2` on the front page, the measured number. Nothing else between the headline and the footer is this large.
- **Headline** (750, clamp 34-56px on the front page and 32-56px elsewhere, 1.02, -0.035em): every section's `h2` except the feature halves' (28-42px), with the text 18px under it.
- **Subheading** (720, clamp 24-32px, 1.1, -0.03em): a second heading inside a section, and the feature index's.
- **Picker** (700, clamp 32-52px, 1.1, -0.03em): the "I am" sentence; clamp(26px, 8vw, 32px) at 360px and below.
- **Request** (600, clamp 22-30px, 1.25, -0.02em): the agent request quoted in the hero, in `peri`.
- **Numeral** (700, clamp 56-96px, 1, -0.045em, tabular figures): measured numbers; the unit is clamp 20-34px in `peri`.
- **Title** (700, 19px, 1.25): point titles; the changeset title 700 at 21px.
- **Lead** (400, clamp 17-19px): the hero sub, max 36em (33em beside a demo).
- **Body** (400, 17px/1.55): default text, antialiased.
- **Label** (15px): nav links 500, pills 650.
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
- **Two columns, copy beside evidence:** the hero with a demo is `1.05fr | 1fr` (gap `clamp(40px, 6vw, 96px)`); steps are `.8fr | 1fr`, the heading and text beside a 2 x 2 grid of points; start is `1fr | 1.1fr`, the copy beside the commands; the selector is `auto | 1fr`, the picker beside role copy; the content type demo is `1fr | 1.35fr`, the heading and the record beside what the record gives; the agent demo and the project builder are `.8fr | 1.2fr`. Numbers are 3 equal columns. The admin tour and the operations table take the whole width. All tracks `minmax(0, 1fr)`.
- **The front page's sections** are full-width bands with `clamp(72px, 8.4vw, 128px)` above and below. Each opens in its own way: the admin under its heading, the record under its own, the agent beside a text. Don't give them one shared opening.
- **Equal space per role:** role copy and demos each share one grid cell; hidden panels stay `visibility: hidden`, so switching never moves the page. Inside a container under 760px, hidden demos are removed instead, because their heights differ too much.
- **Breakpoints:**
  - **1000px:** steps, start, selector, groups and numbers stack to one column.
  - **1000px:** the hero with a demo stacks too, gap 48px.
  - **720px:** the header keeps the logo, Get started and the menu button on one row, with the links and the search in the menu; points go to one column; the demo frame drops its padding, fill and shadow; the footer stacks.
  - **520px:** the changeset card tightens and drops the type column.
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

Round where you press, soft where you look. Actions and state labels are full pills (999px); the demo frame is 14px; the changeset card, code windows, command block and docs code 12px; the drawn admin button 8px; the step chevrons and wheel focus rings 6px; the global focus ring 4px; the picker band .36em so it scales with the type. The front page keeps to three: 8px on controls, 12px on what shows the product, and the pill on actions. A switch between views is a square control like the admin's (`#2b2560`, the chosen part white), not a pair of pills. Icons are inline SVG strokes (2.2 on the chevrons, 1.8 in demos), never glyphs or icon fonts.

## Components

### Header
- **Structure:** flex row, space-between, gap 24px, padding 18px by the gutter, capped at the content measure. Brand on the left: the 40px live berry canvas (drawn at 48px, inset -4px; a static WebP fallback without WebGL) and the Figtree wordmark, 10px apart, labelled "Aronia, home". The header and berry hold still across page navigations (view transitions, .16s crossfade).
- **Nav:** 15px weight 500, gap `clamp(12px, 2vw, 28px)`; links `ink-2`, `ink` on hover, 6px block padding; ends in a regular pill. Collapses as listed under Layout.
- **Menu:** at 720px and below, a 44px button of two 1.8 strokes that turn into a cross (`.2s`). It opens a `night` panel under the header, over the page, between `rule` lines: the search, the main menu's links, then the footer's others, in 52px hairline rows (600 at 18px, the search 500 in `ink-2`). The link to the page, or to the closest page above it, is `peri` with an 8px dot. The page behind is dimmed under `night` at 72%, and a tap there closes the menu. The panel drops 8px in `.2s`, and with reduced motion it is simply there. It is a `details`, so it works without scripts.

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

### Video Hero (signature)
The front page's opening: the headline, then two halves edge to edge, editors on periwinkle and developers on wine. Each has a heading, a pill with the video's length and a line of text over a 16:9 screen. Before Play a screen shows a still, then a silent preview of about ten seconds. The two take turns, the one under the pointer plays, and a 44px button pauses them. On Play the video plays in its half with the browser's own controls, which grows to 2.3 times the other (`.6s`), and the pill becomes "Close video". The narrow half stacks its heading, text and pill. At 720px the halves stack. With reduced motion or Save-Data the stills stay. The files come from the CMS's media. Without scripts Play is a link to the file, and to YouTube when the CMS has none.

### Admin Tour (signature)
On periwinkle: a heading and a line of text, then the jobs as a row of text tabs (600 at 16px, a 3px underline on the open one) that scrolls sideways when it doesn't fit, the open job's text with a "Read more" link, and the admin at the content's full width. The admin is 1280 x 800, scaled to its frame (12px radius, no window chrome): the scene's screenshot at once, then the live admin over it when it has drawn (`.25s` fade). The live admin loads when most of its frame is on screen, because it takes focus and the browser scrolls to it. Choosing a job leaves focus on its button. Below 720px only the screenshot shows, and "Open it full screen" opens the admin at the phone's own width. Without scripts every job's text shows, over the first job's picture.

### Content Type Demo (signature)
A C# record in the code scheme, its fields as buttons (periwinkle at 16% when chosen, 7% on hover), with what each rule means under it. Beside it, what comes from the record: the editor's form on `paper`, the TypeScript type, the query and the MCP call. The chosen field lights up in all of them at once (`.25s`). Every sample is what Aronia really generates or accepts; check them against the package when its output changes. At 1000px the record is over its results; at 720px they are one column.

Under the bench, each access or privacy rule with a heading gets a row: a subheading and text beside a code window and what comes of it. For `[Visibility("members")]` that is a switch (Public reader / Member) over the Query API's response, in panels that share one grid cell, so switching never moves the page. Without scripts the switch hides and both responses stack. The `[PersonalData]` row shows when its heading is filled in; the front page leaves it out and links to the docs.

### Agent Demo and Operations Table
A heading and text, which stay in view beside an agent translating an article, in the code scheme with an MCP tools / CLI switch. The request is the largest thing in it (700, clamp 21-30px, on periwinkle), and the refused publish is outlined in amber. Under both, a line of text and a real table at full width: what a person does (650 at 19px), the MCP tool and the CLI command in mono, in hairline rows under a `rule`. On a phone each row stacks.

### Speed
One measured number as the page's only Statement, with how it was measured and a link to every release. The numbers are filled in from `Performance/releases.json`, so the sentence follows the releases.

### Project Builder
Heading and text beside a form: on wine: a name field (`#6f123d`, 8px radius, a white ring at 60%), and choices as radio tiles (8px radius, the same ring; periwinkle with night text when chosen). The tiles are boxed because they are pressed. Under them, at full width, the command block beside a code window with a post's template in the chosen front end. The changing command wraps between options, unlike other command blocks, so nothing chosen is out of sight. What the project needs and a Copy pill sit under the commands. The templates share one grid cell, so no choice moves the page. Without scripts the form is hidden and the commands are the first choices'.

### Feature Halves
Two features in halves edge to edge, editors on periwinkle and developers on wine, above the feature index. Each has an `h2` (750, clamp 28-42px), a line of text that ends in a link, and a 16:10 picture of the product with 12px corners. The headings, texts and pictures share rows, so the pictures line up. "Expand" under a picture, or a click on it, opens it larger over the page, as in the docs. On a phone the larger picture is twice the screen's width and scrolls inside it. Below 1000px the halves stack.

### Feature Groups
An index, in a table: the group's name (500, `ink-2`) in the first column, then each feature (650 at 16.5px, a link to its guide) and a line about it in `ink-2`. A `rule` line over each group, none between rows. On a phone the group's name sits over its features, and each feature over its line.

### Start
Two columns: the heading, an `ink-2` paragraph (max 32em), the big pill pair and a 15px `ink-3` status line, beside the command block (`night-2`, inset edge, 12px radius, 24px 28px padding, mono 15px, one command per line, scrolls sideways rather than wrapping, a `peri` `$` that is not selectable).

### Benchmarks (the performance page)
- **Opening:** a page with sections but no hero opens with its `h1` and summary at the content measure (`.page-open`), so the text starts where the sections do.
- **Sections:** one for each kind of reader, on that reader's ground: visitors, editors, developers, and the server's memory on night. The heading, a line of text and the list of benchmarks stand beside the chart of the chosen benchmark (`.8fr 1.2fr`, one column from 1000px down).
- **Choices:** a ring-edged pill (`.seg`) holds the two storages, and the choice counts for every section. The list's chosen row is filled with `ink` and has `night` text, as the pill's. Choosing a benchmark changes only its own section, and the chart's height is fixed, so the page doesn't move where the notes stand on the chart. Without scripts the choices do nothing or are hidden, and the page shows Postgres and each section's first benchmark.
- **Charts:** one `peri` line 3px wide from zero, with an `ink` dot at the latest release. One measure and one storage a chart, never two lines or two scales. Memory is a column a release, Aronia in `peri` under Postgres in `#6d6fb0`, with the container's limit as a dashed line.
- **Notes on the charts:** the reason a number changed (15px, 600) stands over the plot, with a thin line down to a ring at the release that changed it. No note covers the line, another note, or another note's line. Where they don't fit, and on phones, the rings are numbered and the notes are a list under the chart. Notes are content (`changes`), and only for a reason that is known.
- **Pointer:** a small `ink` label with the value and the release follows the pointer on the chart it is over. Nothing else on the page changes with it.
- **Table:** every release and every number, folded, at the end of the server's section.

### Release notes
- **List:** the latest release in two halves edge to edge, editors on periwinkle and developers on wine, each with its first picture or code. Below, a hairline row per older release with a column for editors, developers and operations, up to four titles each. Below 1000px the columns stack.
- **Release:** a band for each reader on that reader's ground, operations on night. A change with a picture or code stands beside it (`.75fr 1.25fr`), its first paragraph shown and the rest under "Details". The other changes are hairline rows: the title (650) and its first sentence (`ink-2`), which open in place.
- **Pictures:** the admin in that release, 12px corners, no window around it, with its caption and "Expand" under it. Where the release before is worth comparing, an outlined pill (Before, This release) switches between the two, without scripts.
- **Upgrade and the rest:** on night, the heading beside the text (`.8fr 1.2fr`). Breaking changes are the same rows under "Does it affect you?". The upgrade heading stays in view.

### Docs
Three columns (240px nav, a 46rem text column, 200px contents), collapsing to a disclosure at 860px. Above the nav a 30px switch of square parts picks the reader's front end (`night-2` and `ink` when chosen), which every tab set follows. Inside a kind, guides fold by subject (16px, `ink-2`, `ink` when open, with a 5px chevron), and only the current page's is open. Nav links carry a 1px `line` left rule that turns `peri` on the current page. Prose is `ink-2` with `ink` headings and links underlined in `peri`; code blocks are 12px, inset edge, mono 14.5px in the code scheme. Inline code in the docs, release notes and blog posts is `ink` on `peri` at 13% (13.8:1; 5px radius, padding .14em .36em, repeated on each line it wraps to), because `peri` text is only 1.17:1 against the `ink-2` around it. In headings and table headers it has no fill and takes their colour. A keyboard shortcut is an outlined label per key, as on the search field: Figtree 500 at .8em in `ink`, a 1px `rule` edge, 5px radius, no fill, so a key is not taken for code. Diagrams (Mermaid) sit in the same container: `code-bar` boxes with `ink-3` edges and lines, 15px Figtree, `ink` in the boxes and `ink-2` (9.8:1) on the lines, no other colours and no motion; one wider than the column shrinks to 80% at most, then scrolls inside its box. Callouts are 12px boxes in their tone (`peri` for a note, `syntax-string` for a tip, `syntax-number` for a warning): the tone at 9% over `night` as the ground, a 1px edge of it at 32%, and a 20px stroke icon (1.8) and a 650 title in it (10.4:1 or more), over `ink-2` text (8.9:1). Admin screenshots (`adminShot`, pictures from the `Aronia.Admin.Demo` package) sit in a browser window a step lighter than `night` (`#2a2650`, a 34px bar with three dots and an `example.com/admin` address, a 6px edge, 14px radius), so the admin's dark sidebar doesn't run into the page; the picture inside rounds to 8px. Their pins are 24px `pin` discs with white numerals (5.13:1), ringed in white on the picture, and the list under them is numbered with the same discs. Pointing at a pin, its area or its line lights up all three: the area gets a 2px `pin` ring and the rest of the picture dims under `night` at 66%. "Expand" in the window's bar, or a click on the picture, opens it in the same window as a dialog over a dimmed page, up to 1280px wide, with the list beside it; there a click keeps a pin lit. On a phone the dialog is the whole screen, the picture scrolls sideways, and a tap on a line scrolls to its area. The pins are wine rather than `peri` because they must stand out both on the admin's light lavender and on the site's night violet, where periwinkle and night discs disappeared. Lists and tables are hairline rows. Prose tables with four or more columns and a long-text column are rebuilt as record rows by `scripts/tables.js` (a column is long-text when its cells average 40 or more characters across the body rows; the longest column after the first is the text column): the first column is the key in a `14.5rem` left rail (inline code as in the text; plain text in `ink`), the long-text column keeps the reading measure (`15.5px` `ink-2`, max 46ch), and the remaining columns are labelled meta beneath it (`12.5px` `ink-3` labels, `14px` `ink-2` values, inline code as in the text), between a `rule` top line and a `line` bottom rule per row (18px 0 20px padding). Below 1000px the rail stacks over the text. Preview pages leave the tables as tables so the admin's edit marks stay; compact tables, tables of three columns or fewer, and every table without scripts keep the table shape (`15.5px`, 10px 24px 10px 0 cell padding, `line` bottom borders under a `rule` header; single paragraphs in a cell carry no margin, several keep 10px between them).

"At a glance" is an optional box between a docs page's summary and its text: `night-2`, the inset edge, 12px radius, 24px side padding (18px at 560px), 36px below. Its title row (700 at 19px, `ink`, `peri` on hover, 56px tall) folds it, with a chevron at the end that turns in `.2s`. Its text is prose at body size, with 12px between paragraphs. It is open until the reader closes it, and then stays closed on every page; in preview it always starts open.

Diagnostic codes and links to other docs pages open a peek card. An inline code that is an Aronia diagnostic (`ARN0021`) keeps its code text and gets an 18px `info-mark` button after it: a 13px stroke info icon in `ink-2` inside a `rule` ring, turning `ink` on hover. A link to another docs page gets the same mark inside the link, 16px in `peri` at 70% opacity, full opacity on hover. Pointing at or focusing either opens a `night-2` card, 392px wide, 12px radius, with the `rule` inset edge and a `0 18px 44px -18px` shadow, above or below the trigger and clamped to the viewport. Its kicker is 12.5px: for a diagnostic, the code in a 12% periwinkle chip and its severity dot (`ink` filled for Error, a ring for Warning and Info); for a page, its kind in `peri` and its path in 11.5px mono `ink-3`. The title is 16.5px 650 `ink`; the body is 14.5px `ink-2`, with the excerpt clamped to four lines. A 12px `ink-3` label reads "Build message" or "Opening excerpt"; the message sits in a `code-bg` 12px mono block with a hairline edge. A hairline separates the footer's `peri` 650 13.5px action link and inline arrow. The card enters with a 4px rise in `.16s` on the house ease; reduced motion turns it off. Preview pages render no marks. Without scripts the marks stay hidden. The card closes on Escape or a click outside; Tab moves from the trigger into its action and back out; a touch opens a link's card on the first tap.

The search results page filters by kind with facets under the result count: pill checkboxes for each kind with results (Tutorial, Topic guides, How-to guides, Reference, Release notes, Blog, Docs), each with its count for the query before filtering. Under them a second group filters by tag the same way, with the eight tags most results have. Each has its name above it (14.5px `ink-3`). A checked pill fills with `ink` and `night` text, as a pressed tile; the form submits on its own without scripts, and with scripts a change submits at once. A filtered count names the kinds, and a clear link drops the filter.

The docs' front page has no navigation column: its topics are the navigation. They are a 240px list (600 at 19px, `ink-2`, `ink` when open, with the nav's left rule turning `peri`) beside the open topic's guides, two columns of hairline rows with summaries. All topics' guides share one grid cell, so opening another never moves the page. The first topic, the quickstart, is open on arrival: prose at 46rem with a tab per front end (Razor first for new readers) and a `peri` Copy button in the command block, then two screenshots side by side in the admin screenshots' browser window, each with a 15px caption (stacked at 560px). The tutorial after it is its text and a pill beside its numbered parts. At 860px the topics become an accordion, one open at a time. The open topic is in the URL hash. In preview every topic is open, because a click there edits. Below the topics, "Recently updated" takes the topics' left rail for its heading and a one-line note, beside four guides in a two-column list between hairlines: kind and date (13px, `peri` and `ink-3`), an 18px 650 title and a two-line summary; below 860px the heading sits over the list, and below 560px the list is one column. A 15px row below it links each kind's own page. A docs page's tags are pills under its text (600 at 14.5px, `ink-2`, a `line` edge), each to the list of pages that share it. A docs page ends with a hairline footer: a 14px `ink-3` "Last updated on …" line from its `updatedAt` (or `publishedAt` when never revised), then the previous/next pager below it (or the line alone when the page has no pager).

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
- **Do** keep the page dark only, on the flat `night` ground, with `color-scheme: dark`. The front page's periwinkle and wine bands are the exception.
- **Do** use periwinkle as the only accent, and wine only for selection, a state label, the admin screenshots' pins or the front page's developer ground.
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
