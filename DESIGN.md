---
name: Aronia
description: The marketing site for Aronia, the open-source agent-first headless CMS. A plum studio under one key light, with the product as proof.
colors:
  sweep: "#12071b"
  sweep-2: "#1c0c29"
  ink: "#f5f0fb"
  ink-2: "#c5b8d6"
  ink-3: "#9d8fb1"
  line: "rgb(245 240 251 / .12)"
  rule: "rgb(245 240 251 / .3)"
  pink: "#ff9edb"
  hot: "#e01b84"
  key-light: "rgb(76 13 130 / .42)"
  scrollbar: "#4a3560"
typography:
  display:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "clamp(44px, 4.7vw, 68px)"
    fontWeight: 700
    lineHeight: 1
    letterSpacing: "-0.035em"
  headline:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "clamp(32px, 3.8vw, 56px)"
    fontWeight: 700
    lineHeight: 1.02
    letterSpacing: "-0.035em"
  picker:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "clamp(32px, 3.6vw, 52px)"
    fontWeight: 650
    lineHeight: 1.1
    letterSpacing: "-0.03em"
  numeral:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "clamp(56px, 6.2vw, 96px)"
    fontWeight: 650
    lineHeight: 1
    letterSpacing: "-0.045em"
    fontFeature: "tnum"
  title:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "20px"
    fontWeight: 650
    lineHeight: 1.2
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
    fontSize: "13px"
    fontWeight: 400
  mono:
    fontFamily: "JetBrains Mono, ui-monospace, monospace"
    fontSize: "15px"
    fontWeight: 400
rounded:
  focus: "4px"
  step: "6px"
  panel: "12px"
  frame: "16px"
  band: ".36em"
  pill: "999px"
spacing:
  gutter: "clamp(16px, 3.4vw, 48px)"
  actions-gap: "12px"
  head-gap: "24px"
  heading-below: "32px"
  section-top: "clamp(72px, 9vw, 130px)"
  start-block: "clamp(80px, 10vw, 150px)"
  content-max: "1320px"
components:
  button-pill:
    backgroundColor: "{colors.ink}"
    textColor: "{colors.sweep}"
    typography: "{typography.label}"
    rounded: "{rounded.pill}"
    padding: "9px 18px"
  button-pill-hover:
    backgroundColor: "{colors.pink}"
    textColor: "{colors.sweep}"
  button-pill-big:
    backgroundColor: "{colors.ink}"
    textColor: "{colors.sweep}"
    rounded: "{rounded.pill}"
    padding: "14px 24px"
  button-pill-ghost:
    backgroundColor: "transparent"
    textColor: "{colors.ink}"
    rounded: "{rounded.pill}"
    padding: "14px 24px"
  picker-band:
    backgroundColor: "rgb(245 240 251 / .07)"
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
    backgroundColor: "rgb(245 240 251 / .05)"
    rounded: "{rounded.frame}"
    padding: "10px"
  command-block:
    backgroundColor: "rgb(0 0 0 / .3)"
    textColor: "{colors.ink}"
    typography: "{typography.mono}"
    rounded: "{rounded.panel}"
    padding: "18px 24px"
---

# Design System: Aronia

## Overview

**Creative North Star: "The Product Studio"**

The site is a photographer's seamless sweep in deep plum, lit by one soft key light, with the product set on it at product scale. Everything on the page either says what Aronia does in one plain sentence or shows it: the headline names the mechanism ("Agents draft. People publish."), and a picker sentence, "I am an editor / a developer / an agent", heads the demo it controls. The editor demo is the real admin, running live on a fake host with demonstration content; the developer and agent demos are the real C# model and CLI and a real MCP transcript, drawn in the admin's colours so they read as the product rather than as page decoration.

The world is dark only, by decision (`color-scheme: dark`; there is no light theme and no theme switch). Density is calm: one column of centred hero, then a wide 1320px content measure with generous section spacing, hairline rules instead of cards, and white type with a single pink accent. Figtree carries everything, the same face as the admin; JetBrains Mono appears only in code and commands.

The berry is the logo and nothing more: the live WebGL berry sits in the header beside the Organic Flare wordmark, and the same plum its shadows are made of becomes the hero's key light. Copy markets the CMS in glossary words; there are no berry, health or botanical metaphors.

Prototypes A ("framed") and B ("console") were explored and not chosen; nothing here derives from them.

**Key Characteristics:**
- Dark plum sweep (`sweep`) as the only ground; depth from one radial key light and inset hairlines, not from cards.
- Figtree throughout, heavy and tightly tracked at display sizes; one accent, pink.
- White pill buttons that turn pink on hover; a ghost pill as the secondary action.
- A picker-wheel tablist as the signature interaction, controlling a framed product demo.
- Every role reserves the same space, so switching never moves the page.

## Colors

A near-black plum ground, three steps of lilac-white ink, and one pink accent taken from the berry's highlight.

### Primary
- **Berry Highlight Pink** (`pink`): the one accent. The second line of the headline, the picker's focus rings and every `:focus-visible` outline, inline `code`, the flow's dots, the group headings, the unit after a number, the `$` prompt in commands, and the pill hover. Measured 10.42:1 on the sweep.

### Secondary
- **Berry Lit Magenta** (`hot`): used once, as the `::selection` background under white text (4.51:1). Not a surface or text colour.

### Neutral
- **Plum Sweep** (`sweep`): the page ground, the pill's text colour, and the halo ring (`box-shadow: 0 0 0 4px`) that cuts the flow line around each dot.
- **Plum Sweep Raised** (`sweep-2`): defined as the lighter sweep step; reserved for a raised ground.
- **Lilac White** (`ink`): headings, strong text, the selected picker option, pill backgrounds. 17.48:1.
- **Muted Lilac** (`ink-2`): body copy, the sub, role copy, nav links at rest, descriptions under titles, unselected picker options. 10.45:1.
- **Dim Lilac** (`ink-3`): footnotes only: the demo credit, the numbers' source, the start status line, the footer. 6.53:1 on the sweep, 5.96:1 on the demo frame.
- **Hairline** (`line`, ink at 12%): dividers between list rows, the numbers' top rule, the footer's top rule, the inset edge of the demo frame and command block.
- **Rule** (`rule`, ink at 30%): the stronger structural line: the flow's track and the line under each group heading. Also the picker band's inset edge.
- **Key Light** (`key-light`): the plum of the berry's mid tone, used only in the hero's radial.
- **Scrollbar** (`scrollbar`): the scrollbar thumb on the sweep.

### Named Rules
**The One Key Light Rule.** The page has exactly one light source: the hero's plum radial (`radial-gradient(closest-side, rgb(76 13 130 / .42), rgb(76 13 130 / .12) 55%, rgb(18 7 27 / 0))`, 1000px wide by 640px tall, starting 120px above the hero). It is the world's key light and is deliberately kept. No other section adds a glow, gradient or second colour of light.

**The One Accent Rule.** Pink is the only accent on the site's own surfaces. The admin's violet, teal and agent pink appear only inside the demos.

**The Demos in Admin Tokens Rule.** The admin itself is shown, not drawn: the editor demo is the Aronia admin's own build (`AroniaSite.Cms/wwwroot/admin-demo/`, from `scripts/update-admin-demo.sh`), so it brings its Enamel tokens (violet actions `#5a3fb0`, plum rail `#17121f`, teal changesets `#0f6b66`, agent pink `#a43e72`, light surfaces). Anything else that depicts the product uses those colours, and code windows neutral plum-dark (`--code-*` in `demos.css`). Page tokens never leak into a demo, and admin tokens never leak onto the page.

## Typography

**Display Font:** Figtree (with system-ui, sans-serif), variable 400–800
**Body Font:** Figtree (with system-ui, sans-serif)
**Label/Mono Font:** JetBrains Mono 400 (with ui-monospace, monospace)

**Character:** one modern grotesque, the admin's own face, set heavy and tight at the top and plain at reading size; mono marks only what a visitor would type or read as code.

### Hierarchy
- **Display** (700, clamp 44–68px, line-height 1, -0.035em): the hero headline only, max 12em, balanced; second line in pink. At 720px and below, clamp(32px, 9.4vw, 44px).
- **Headline** (700, clamp 32–56px, 1.02, -0.035em): every section's `h2`, 32px below it.
- **Picker** (650, clamp 32–52px, 1.1, -0.03em): the "I am" sentence and its options; clamp(26px, 8vw, 32px) at 360px and below.
- **Numeral** (650, clamp 56–96px, 1, -0.045em, tabular figures): the measured numbers; the unit is `small` at .38em in pink.
- **Title** (650, 20px, 1.2): flow step names; group item names are 650 at 18px.
- **Lead** (400, clamp 17–19px): the hero sub, max 40em. Role copy is clamp(16px, 1.2vw, 18px), max 36em.
- **Body** (400, 17px/1.55): default text, `-webkit-font-smoothing: antialiased`.
- **Label** (15px): nav links 500, pills and group headings 650.
- **Small** (13px): the demo credit; footnotes are 14–15px in `ink-3`.
- **Mono** (400): inline `code` at .86em in pink; the command block at 15px in `ink`.

### Named Rules
**The No Eyebrows Rule.** No kicker, eyebrow or uppercase tracked label above a heading. A section opens with its `h2`. Group headings ("For editing") are real `h3`s in sentence case naming the list below them, not decoration.

**The Plain Voice Rule.** Headings state what the product does, in glossary words (entry, changeset, review, operation). Market the CMS; no wordplay on the berry.

## Layout

- **Gutter:** `clamp(16px, 3.4vw, 48px)` on every full-bleed block (header, hero, sections, footer), so a phone keeps a 16px side margin.
- **Measure:** content sections (product, flow, numbers, groups) are capped at 1320px and centred. The hero and start are centred text.
- **Rhythm:** sections start `clamp(72px, 9vw, 130px)` below the previous; the start block has `clamp(80px, 10vw, 150px)` above and below; the hero top is `clamp(32px, 5svh, 60px)` and the product block's `clamp(28px, 4svh, 56px)`, so the picker and the demo's top edge reach the first viewport.
- **Grids:** the selector is `auto | 1fr` (picker beside role copy, gap 24px by `clamp(32px, 5vw, 80px)`); flow is 4 equal columns; numbers and groups 3; all `minmax(0, 1fr)`.
- **Equal space per role:** role copy and demos are each a one-cell grid; every panel sits in `grid-area: 1 / 1`, and a hidden panel stays `display: block; visibility: hidden`. The cell is as tall as the tallest role, so switching never moves anything below.
- **Breakpoints:**
  - **1000px:** selector stacks (row gap 4px); flow goes to 2 columns (row gap 36px); groups to 1 column (row gap 40px).
  - **720px:** nav links marked `.wide` (Product, Performance, Changelog) hide, leaving Docs and GitHub; hero top 40px; display shrinks; selector gap 0 and picker padding 1.3em/1.45em; numbers and flow 1 column; the demo frame drops its padding, background and shadow; the footer stacks.
  - **460px:** the header's Get started pill hides (the hero's remains).
  - **360px:** the picker type shrinks to clamp(26px, 8vw, 32px).
  - The demos respond to their own width with container queries (760px in `demos.css`), not the viewport. The editor demo doesn't reflow: the admin renders at 1280 × 800 in its iframe and is scaled to the frame's width (`--s`, set by `demos.js`), down to 320px; below 760px a link opens it full screen, where the admin's own phone layout applies.
- **No sideways scroll:** the hero clips its key light (`overflow-x: clip`); measured scroll widths equal the viewport at 1440, 1024, 390 and 320px.

## Elevation & Depth

Flat surfaces on a lit ground. Depth comes from the single key light, translucent ink fills (5–10%) and inset hairlines; there are no cards with drop shadows on the page. The two exceptions are long, soft, low-opacity shadows that seat an object on the sweep.

### Shadow Vocabulary
- **Seat** (`box-shadow: inset 0 0 0 1px var(--line), 0 50px 100px -40px rgb(0 0 0 / .8)`): the demo frame only, so the product sits on the floor of the studio.
- **Band** (`box-shadow: inset 0 0 0 1px rgb(245 240 251 / .3), 0 10px 30px -12px rgb(0 0 0 / .6)`): the picker's lit band.
- **Inset edge** (`box-shadow: inset 0 0 0 1px var(--line)`): the command block.
- **Ghost ring** (`box-shadow: inset 0 0 0 1.5px rgb(245 240 251 / .45)`, full ink on hover): the ghost pill's border (4.13:1).
- **Halo** (`box-shadow: 0 0 0 4px var(--sweep)`): cuts the flow line around each pink dot.

### Named Rules
**The Hairline Not Card Rule.** Lists, steps and numbers are separated by 1px rules (`line` or `rule`), never boxed. Only the product demo and the command block get a container.

## Shapes

Round where you press, soft where you look. Actions are full pills (999px); the demo frame is 16px; panels inside it and the command block 12px; the step chevrons and focus outlines on the wheel 6px; the global focus ring 4px; the picker band .36em so it scales with the type. The flow's markers are 11px circles. Icons are inline SVG strokes (2.2 on the chevrons), never glyphs or icon fonts.

## Components

### Header
- **Structure:** flex row, space-between, gap 24px, padding 18px by the gutter. Brand on the left: the 40px live berry canvas (drawn at 48px, inset -4px; a static WebP fallback when WebGL is unavailable) and the wordmark at 24px tall, 10px apart, labelled "Aronia, home".
- **Nav:** 15px weight 500, gap `clamp(12px, 2vw, 28px)`; links `ink-2` without underline, `ink` on hover, 6px block padding for target size; ends in a regular pill "Get started". Collapses as listed under Layout; there is no menu button.

### Pill Buttons
- **Shape:** full pill (999px).
- **Primary:** `ink` background, `sweep` text, 650 at 15px, padding 9px 18px. **Big:** 16.5px, padding 14px 24px (hero and start).
- **Hover:** background turns pink and the pill lifts 1px; `.2s` on the house ease.
- **Ghost:** transparent with the ghost ring and `ink` text; hover fills ink at 10% and the ring goes to full ink.
- **Pairs:** primary then ghost, in an `actions` row (wrap, gap 12px), centred in the hero and start.

### Picker Wheel (signature)
The sentence "I am [an editor | a developer | an agent]" in picker type, `ink-2` lead, `ink` selection.
- **Structure:** a `role="tablist"` with `aria-orientation="vertical"` and label "I am"; three tab buttons stacked in one grid cell and placed on a drum by `--o` (-1 above, 0 on the line, +1 below, wrapping): `translateY(o * 1.1em) rotateX(o * -34deg) scale(1 - |o| * .34)`, opacity `1 - |o| * .42`, `perspective: 600px`. Unselected options are `ink-2` (4.11:1 at large size). An option that wraps round the back jumps without animating (`data-wrap`).
- **Band:** a lit band 1.5em tall behind the chosen row (picker-band, Band shadow), ink at 10% on hover.
- **Steps:** two chevron buttons (30 by 26px, 6px radius) at the band's end, "Previous role" and "Next role", with invisible hit areas extended to about 44px tall; hover fills ink at 12%.
- **Interaction contract:** the role changes by click on an option, the chevrons, arrow keys, Home and End, a mouse or pen drag on the wheel (one role per 0.8em of travel, with pointer capture, and the click after a drag suppressed), and a horizontal swipe of more than 60px on the demo. It never changes on scroll: wheel events scroll the page and `touch-action: pan-y` lets a finger pan. A choice the user makes is written to the URL hash (`#editor`); the hash is read on load and on `hashchange`, and is never rewritten when it points elsewhere. Changing role nudges the header berry's spin.
- **Motion:** options move `.55s` (opacity `.45s`) on the house ease.

### Role Copy
One `role="tabpanel"` per role in a polite live region, all in one grid cell; a bold `ink` lead sentence followed by `ink-2` explanation, clamp 16–18px, max 36em. Enters with `copyIn` (8px rise and fade, `.5s`).

### Demo Frame
The product, framed: 16px radius, 10px padding, ink at 5% fill, the Seat shadow; `clamp(20px, 2.6vw, 36px)` below the selector. The developer and agent demos are `role="img"` with a one-sentence `aria-label` describing what it shows; their markup inside is presentation. The editor demo is an iframe titled "Aronia admin, demonstration" that visitors use (type, see the preview redraw, approve Claude's changes); its `src` is set the first time it is both the chosen role and near the viewport, so the page never loads the admin for someone who doesn't look at it. Enters with `demoIn` (`.6s`: 32px from the side the user moved toward, scale .99, 3px blur clearing). Timelines inside replay with `.play` and are visible by default. Below it, a 13px `ink-3` "Demonstration content" credit. At 720px and below the frame dissolves and the demo runs edge to the gutter.

### Flow
An ordered list of four steps on one line: 1px `rule` top border per step, an 11px pink dot centred on the line with the halo, title 650 at 20px, then a 16px `ink-2` description; 26px above, 24px to the right.

### Numbers
A `dl` in three columns under a hairline: the numeral first visually (`column-reverse`), unit in pink, then the `dt` description in `ink-2`, max 22em. A 15px `ink-3` source line with a link to the method follows. Only measured figures with a named source.

### Groups
Three columns, gap `clamp(24px, 3vw, 48px)`: a pink 650 15px `h3` over a `rule` line, then a list whose rows are separated by hairlines (16px block padding): name 650 at 18px in `ink`, description 15.5px in `ink-2`.

### Start
Centred: headline, `ink-2` paragraph (max 32em), the command block (inline grid, `rgb(0 0 0 / .3)` fill, inset edge, 12px radius, 18px 24px padding, mono 15px, scrolls sideways rather than wrapping; a pink `$` that is not selectable), a 15px `ink-3` status line naming the release state and licence, then a big primary and ghost pill pair.

### Footer
Wrap row, gap 16px by 32px, padding 28px by the gutter, 14px `ink-3`, hairline above: wordmark at 22px in `ink`, the licence line (flexing, balanced, licence names kept unbroken), then Docs, GitHub and Changelog with 6px block padding. Stacks at 720px.

### Focus and Accessibility
- Every focusable element gets a 2px pink outline at 3px offset (4px radius); wheel options use a 6px offset and 6px radius, chevrons 1px offset. The keyboard order is linear and every stop shows a ring (19 stops verified).
- The tablist uses roving tabindex: only the selected option is in the tab order (0), the others -1; arrows move and focus.
- A skip link goes to `main`; the product `h2` is visually hidden ("Aronia for your role") so the heading never names the controls.
- `prefers-reduced-motion: reduce` turns off smooth scrolling, the copy and demo entrances, the wheel's transitions, the demo timelines and caret, and holds the berry still.
- Contrast is measured on the sweep: `ink` 17.48, `ink-2` 10.45, `ink-3` 6.53, pink 10.42, unselected picker options 4.11 (large text), ghost ring 4.13, pill text 17.48 on ink and 10.42 on pink.

### Adding a Component
1. Build it from the tokens in the frontmatter only (as custom properties on `:root`, named as there: `--sweep`, `--ink`, `--ink-2`, `--ink-3`, `--line`, `--pink`, `--gutter`, `--ease`). A new colour, radius or shadow is a system change: add the token here first, with its measured contrast.
2. Place it in a section capped at 1320px with gutter padding and `clamp(72px, 9vw, 130px)` above, opened by an `h2`. No eyebrow above it.
3. Prefer hairlines to boxes; give it a container only if it depicts the product or holds something to copy.
4. If it shows the product, prefer the real thing (the admin demo, rebuilt with `scripts/update-admin-demo.sh`); otherwise draw it in the demo tokens (`--code-*`, the admin's colours) inside `.demo-root`, give it `role="img"` and one sentence of `aria-label`, and make it respond with container queries.
5. If it switches with the role, put its panels in one grid cell with hidden panels kept `visibility: hidden`.
6. Give every interactive part the pink focus ring, a target of about 44px (extend with a pseudo-element if the visual is smaller), hover in `.2s` on the house ease, and a `prefers-reduced-motion: reduce` path with no movement.
7. Check it at 1000, 720, 460, 360 and 320px with no sideways scroll, and add it to this file and the sidecar.

## Do's and Don'ts

### Do:
- **Do** keep the page dark only, on the plum sweep, with `color-scheme: dark`.
- **Do** keep the hero's plum radial as the single key light (The One Key Light Rule).
- **Do** use pink as the only accent on the site's surfaces, and draw product depictions in the admin's Enamel tokens.
- **Do** open sections with an `h2` in headline type, 32px above the content.
- **Do** separate rows and steps with 1px hairlines (`line` or `rule`) and reserve containers for the demo and the command block.
- **Do** give every role-switched element a shared grid cell and keep hidden panels `visibility: hidden`, so the page never moves.
- **Do** use the house ease (`cubic-bezier(.16, 1, .3, 1)`) for movement and gate every entrance on reduced motion.
- **Do** show real commands, real tool names and measured numbers with their source.
- **Do** keep the berry the live logo in the header only, with its lighting and the wordmark exactly as exported.

### Don't:
- **Don't** add eyebrows, kickers or uppercase tracked labels above headings.
- **Don't** add a second glow, gradient or coloured light to any section.
- **Don't** use the berry as illustration, mascot, pattern or metaphor, or write berry, health or botanical wordplay.
- **Don't** change the role on scroll or block vertical page panning on the picker.
- **Don't** let switching roles change the height of the page.
- **Don't** put page tokens inside a demo or admin tokens on the page.
- **Don't** use glyph icons or icon fonts; icons are inline SVG strokes.
- **Don't** invent customers, testimonials, pricing or download counts.
