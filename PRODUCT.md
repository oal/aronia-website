# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Stack

A site running on Aronia itself (C# model, an Aronia host that renders it with `Aronia.Razor`; it began as
`dotnet new aronia --frontend astro`). Hosted at getaronia.com: the host and Postgres on one
small server, with no CDN in front: the host keeps finished pages in memory (`Aronia:PageCache`). `docker-compose.yml` and `deploy/cms.Dockerfile` are an example setup the docs link to.

## Users

Primary: decision makers choosing a content platform for their organisation or their clients (agencies, product teams,
digital leads), and the editors who will live in it. They need to see quickly that editing is calm and safe, and that the
platform is modern. Secondary: developers and tech leads who install and model it (.NET + any JS front end), and teams
wiring AI agents into content work (CLI, MCP).

## Product Purpose

Aronia is an open-source CMS where agents are first-class, supporting both in-process Razor rendering and headless front ends: everything an editor or developer can do is one
operation in one catalog, reachable from the admin, the Authoring API, the CLI and MCP, with the same rules and
permissions everywhere. Success for the site: a visitor understands within seconds that Aronia is a modern, agent-first
CMS, sees what it is like for their role (editor, developer, agent), and goes to the docs or GitHub.

## Positioning

The lead idea (user, 2026-12-13): a CMS for 2027 and beyond, where agents take a central role in building and running
websites, from development (modelling content, building pages) to managing content (writing, translating, tidying) and
operations, with people overseeing what goes live. Human review is how that is made safe, not the headline: don't lead
with "nothing publishes without a person". The site invites all three visitors (editors and stakeholders, developers,
agent builders); the first viewport stays plain-language, and code is one step away for developers, not in the hero.

Agent-first by construction, not by plugin: one operation catalog generates the HTTP routes, CLI verbs and MCP tools;
rules live in the domain core, so an agent can't do what the editor's rules forbid. Agents work in their own changesets
(per-client), go through review and approval (step-up, four-eyes) before anything publishes. Content types are C# records
(typed end to end into generated TypeScript). Changesets with field-level merge, scheduling, preview stacks.

## Operating Context

Editors work in the admin at `/admin`: entry editor with autosave, live preview pane, rich text, media library, the
content tree, changesets and review. Developers model content in C# (`[Page("article")]`, `RichText`, `Ref<T>`,
`Components<T>`), run `aronia dev`, `aronia codegen`, and front ends via `@aronia-cms/*` (React, TanStack Start, Astro).
Agents use the `aronia` CLI (acts as an agent under Claude Code: agent token, own changeset) or MCP (stdio or remote with
OAuth): tools like `find_entries`, `get_entry`, `update_entry`, `create_changeset`, `validate_changeset`,
`request_review`.

## Capabilities and Constraints

- Stack: ASP.NET Core (.NET 10) + Postgres 18, or (for small sites in one process) a SQLite file; in-process Razor (`Aronia.Razor`) or headless with any JS framework; GraphQL read-only and REST Query API.
- Licence: MPL-2.0 (template content MIT-0). Repository: github.com/oal/aronia.
- Packages: npm `@aronia-cms/*` and `aronia-cms`, NuGet `Aronia.*` (names decided; publication status: preview).
- Localisation (e.g. en + nb), approvals, passkeys, OIDC providers, webhooks, S3/Azure blobs, vector search.
- Out of scope (don't claim): commerce, GraphQL mutations, an AI chat for visitors (the admin's assistant is real), unique visitors or sessions in the statistics (it keeps daily totals only), multi-tenant isolation.

## Brand Commitments

- The logo: a 3D aronia berry with a five-point star calyx, rendered in WebGL (from the logo studio), and the wordmark.
  Since 2026-12-13 the berry is the "Midnight" preset (natural black-violet, chosen by the user), lit with a stronger
  rim light on dark grounds (`ground: 'dark'` in berry.js, chosen by the user). The wordmark is on trial in Figtree;
  the "Organic Flare" outlines (SVG, Optima-inspired, petal dot on the i) remain until the user decides. The berry may
  live on the site as a live WebGL element. Source files: `assets/brand/` (copied from the logo studio).
- Berry colours (preset "midnight"): shadow #030209, mid #0e0b24, lit #221d48, highlight #c3c9f2, rim #4c5fc4,
  wine undertone #8a1a4e; on dark grounds rim #7d92f4, highlight #d4d9fb.
- Tone: the site markets the CMS. No berry, health or antioxidant puns and no jokey framing (the user rejected "A CMS
  high in antioxidants" and botanical/magazine metaphors, 2026-12-09). The berry is the logo, nothing more.
- Voice: plain, precise, confident; glossary words (entry, variant, changeset, component, reference).

## Evidence on Hand

- Measured quality bars (docs/perf/v1.md in the Aronia repo, AMD Ryzen 9 9950X, Postgres 18): cache-miss route resolve
  on 100 000 entries p95 1.98 ms; a 500-change changeset publishes in 0.31 s (edits) / 0.42 s (500 new pages),
  atomically; startup to ready 0.58 s.
- Everyday work, measured for every release on a small old machine (docs/perf/releases.md in the Aronia repo; 2 cores of an Intel
  i5-6500T from 2015, 2 GB): the numbers on `/performance`, from `AroniaSite.Cms/Performance/releases.json`. Don't mix them with the
  quality bars above, which are from a fast desktop, and show what got slower as well.
- Real admin UI (violet "Enamel" tokens in `packages/admin/src/styles.css`); old teal screenshots in
  `artifacts/admin-shots` are outdated and must not be used.
- No customers, testimonials, pricing or download counts exist: never invent them.

## Product Principles

1. One operation, every surface: show the same action as admin click, CLI verb and MCP tool.
2. Safe by default for agents: changesets, review, rules in the core.
3. Typed end to end: C# model to TypeScript without `any`.
4. Prove, don't claim: real code, real commands, real numbers.

## Accessibility & Inclusion

WCAG 2.2 AA (the admin meets it; the site should too), reduced-motion respected for the WebGL berry and transitions.
