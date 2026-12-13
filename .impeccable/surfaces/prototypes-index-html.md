---
version: 1
slug: "prototypes-index-html"
primary_target: "prototypes/index.html"
related_targets: ["prototypes/d-departures/index.html","prototypes/e-coupons/index.html","prototypes/f-proof/index.html","prototypes/g-lines/index.html","prototypes/h-team/index.html"]
---

# Start page (prototypes)

Scope: the aronia.dev start page. Mode: Persuade. Visitor: decision makers and editors first, developers and agent
builders second. Action: get started (docs) / view on GitHub. Proof: the admin at work, real C# model and CLI, a real
MCP transcript, measured perf numbers (docs/perf/v1.md). Constraints (user, 2026-12-13): the Midnight berry (live
WebGL) and the Organic Flare wordmark, the "I am [role]" picker wheel driving the demos, and Figtree stay; everything
else (palette, composition, section order) is open. The user asks for built prototypes rather than a decision page;
the finish review and DESIGN.md follow once one is chosen.

## Direction contract

Revised 2026-12-13: the logo moved to the Midnight berry (black-violet body, cool periwinkle highlights, a wine
undertone), so the plum-and-pink Studio world (prototype C, the current site) is replaced. Three new prototypes, D-F.
Standing from 2026-12-09: the page markets the CMS; no berry/health puns, no botanical-plate or magazine framing.

Prototype D, assigned (Departures, prototypes/d-departures):
THESIS: publishing as a departures board: every changeset has a time, an author (person or agent) and a status, and the board shows it moving from draft to review to published. Refuses the dark dev-tool hero with a neon glow: a matte board, no light effects.
OWN-WORLD: black-violet board (#0b0a1a) of flap cells with a hinge line, set in Figtree tabular figures; white flap type, two inks only: wine (#8a1a4e) for "In review", periwinkle (#c3c9f2) for "Published". Hall around it in deep midnight with hairline frames.
STORY: visitor reads "Agents draft. People publish.", watches an agent's changeset flip to In review and then Published after a named person approves it, picks a role on the wheel, sees that view of the product, gets started.
FIRST VIEWPORT: header (berry + wordmark + nav); headline and actions left-aligned above a full-width board of five changeset rows with a clock readout; the board's top status row flips every few seconds.
FORM: candidate 4 of 7 (assigned). seed:7eea33cd4e43ad1f
Raises: from the risograph system, spot-ink discipline (exactly two inks besides white); from the azulejo hall, every board dimension snaps to whole flap cells; from the drum machine, one moving "now" line (the clock) always says where now is; from the starship terminal, every status change is acknowledged with its time.

Prototype E, challenger, competitive (Coupons, prototypes/e-coupons; catalog vernacular-ephemera-jet-age-ticket-wallet):
THESIS: a changeset is a ticket wallet: each change is a coupon, review validates it, publishing uses it, a rejected change is stamped VOID and never disappears.
OWN-WORLD: carrier navy (the berry's #0e0b24) and wine (#8a1a4e) over cool white coupon stock, carbon blue-violet (#4c5fc4) for every filled figure, hairline-ruled fields, tabbed coupon heads in Figtree caps, perforated edges.
STORY: visitor reads the headline printed on the wallet, sees one changeset's coupons (agent draft, review, publish) stamped in turn, picks a role, sees the product, gets started.
FIRST VIEWPORT: the navy wallet sleeve fills the viewport with nav, headline and actions printed on it; the changeset's coupon book stands out of the sleeve at the right, its validation stamp landing once.
FORM: dealt challenger 4 of 6, competitive on product clarity. seed:7eea33cd4e43ad1f

Prototype F, Impeccable's pick (Proof desk, prototypes/f-proof):
THESIS: the night desk where proofs are signed off: an agent's changeset is a proof with its corrections marked in the margin, and a person signs the release. Risk: the most familiar of the three, and close to editorial framing the user declined on 2026-12-09.
OWN-WORLD: midnight desk ground (#0e0b24), cool white proof sheets, wine correction ink for insertions and deletions with margin marks, periwinkle for the signature line; Figtree for everything, JetBrains Mono only in code.
STORY: visitor reads the headline, sees a proof of an entry with an agent's edits marked and a person's sign-off, picks a role, sees the product, gets started.
FIRST VIEWPORT: headline and actions left on the desk; a proof sheet at product scale to the right, slightly turned, corrections drawn in as you watch, the sign-off box at its foot.
FORM: candidate 1 of 7 (pick). seed:7eea33cd4e43ad1f

Round 1 (D-F) was declined by the user on 2026-12-13: all three heroes led with review ("nothing gets published without a human"), which reads rigid. Reframed per PRODUCT.md Positioning: agents build and run the site, people oversee; plain-language first viewport for all three visitors, code one step away.

Declined challengers (round 1): drum-machine step row, risograph system, starship terminal, azulejo hall, Lowicz papercut (each lost on audience identification and product clarity; their disciplines are the raises on D).

Round 2 (re-roll 1, 2026-12-13), the reframe:

Prototype G, assigned (Lines, prototypes/g-lines):
THESIS: the website's work as a transit map: three lines, Build, Write and Run, carry agents through real stations (model content, generate types, translate, schedule) and meet at one interchange where a person reviews before the line runs on to the live site. Refuses the headline-over-product-screenshot hero and the code-first hero.
OWN-WORLD: midnight ground; Beck-style lines at 45 degrees in periwinkle (Build), bright wine (Write) and rim blue (Run), white for the publish line; white station ticks and interchange rings; Figtree labels; agents as small capsules riding the lines.
STORY: visitor reads "The CMS for websites agents build", sees agents at work on all three lines in plain words, sees a person at the interchange, picks a role (which lights that role's line), sees the product, gets started.
FIRST VIEWPORT: headline, sub and actions in the map's empty upper-left; the three lines enter low from the left, converge at the Review interchange right of centre, and the publish line rises to the Live site terminus top right; one agent at a time is captioned at its station.
FORM: candidate 7 of 7 (assigned). seed:7eea33cd4e43ad1f
Raises: from the particle event display, one request held at a time, everything else dimmed; from the shader portal, the map is the whole first viewport with no second hero device; from the ikebana arrangement, the empty field is active and holds the headline; from the curved-crease shell, every line bends on one constant radius.

Prototype H, Impeccable's pick (Team, prototypes/h-team):
THESIS: a website being worked on live by a mixed team: named cursors for agents and a person move over a real page, adding an Events section, translating, and approving. Risk: multiplayer cursors are a familiar device (design tools), so the page's distinction rests on the honesty of the demo.
OWN-WORLD: midnight ground, the demo site in its own neutral light design inside a plain window; cursors with name flags in periwinkle, rim blue and wine for agents, white for the person; Figtree.
STORY: visitor reads "Content management, with agents on the team", watches agents change the page and a person publish, flips the window to Under the hood to see the same work as operations (developers), picks a role, sees the product, gets started.
FIRST VIEWPORT: headline and sub centred above a wide window holding the live demo page, its Site / Under the hood switch at the window's top right; actions under the sub.
FORM: candidate 1 of 7 (pick). seed:7eea33cd4e43ad1f

Declined challengers (round 2): particle event display, WebGL shader portal, ikebana alcove, curved-crease shell, lowbrow panel, tropicalia sleeve (each lost on audience identification and product clarity; their disciplines are G's raises).

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance
