# aronia-website

The website for [Aronia](https://github.com/oal/aronia), the agent-first headless CMS, running on Aronia itself: an
Aronia host with an Astro front end, started from the published template (`Aronia.Templates` 0.1.0-preview.1, now on 0.1.0-preview.4). It
replaces `../podots-site`.

## Run it

You need the .NET 10 SDK, Node.js with pnpm, and Podman or Docker.

```sh
dotnet tool restore
(cd web && pnpm install)
dotnet aronia dev --pg-port 55532   # Postgres, the host on :5280 (admin at /admin), the seed, codegen and the front end on :5281
```

The first run applies `seed/plan.yaml`; `dotnet aronia login` then `dotnet aronia seed` applies it again later (it
changes only what drifted). Under a coding agent, prefix CLI commands with `ARONIA_AGENT=0` to act as yourself.

## Layout

- `AroniaSite.Model/SiteModel.cs`: the content model. A `page` is a heading, a text and a list of sections (`hero`,
  `roleSwitcher`, `steps`, `figures`, `featureGroups`, `getStarted`); `siteSettings` holds the header button and the
  footer note; the header and footer links are the built-in `menu` singletons `main` and `footer`. The build rewrites
  `aronia.schema.json` and `aronia.graphql`: commit them with a model change, and run `dotnet aronia codegen` for
  `web/src/aronia.gen.ts`.
- `AroniaSite.Cms`: the host. `AroniaSite.Tests`: integration tests (`dotnet test`, Testcontainers). `AroniaSite.AppHost`:
  Aspire, if you prefer `aspire run`.
- `AroniaSite.Model/Docs.cs`: the docs and the changelog. A `docsIndex` at /docs holds groups of links picked by hand;
  `docPage`s nest under it (first level: the kind of page, Tutorial, Topic guides or Reference; then the guides; then
  their parts), and their text may embed `callout`s. Releases (`release`) are mounted under the `changelogPage` the site
  settings point to, and listed by date.
- `seed/plan.yaml`: the site's content, the source of truth until the site is deployed. The docs' and release notes'
  texts are Markdown files beside it, in `seed/docs/` and `seed/changelog/`; `dotnet aronia export --into
  seed/plan.yaml` writes edits made in the CMS back into them. `seed/docs/ref/cli.md` is generated:
  `scripts/import-cli-reference.sh [path to the Aronia repo]` copies the CLI reference from there.
- `web/`: the Astro front end. `src/components/sections/` has one component per section type (`Sections.astro` fails
  to typecheck until a new type has one); `src/layouts/Layout.astro` is the shell; `src/scripts/` holds the berry logo
  (WebGL), the role demos and the picker, as classic scripts (hashed through `?url`). `public/admin-demo/` is the editor demo, the real Aronia
  admin on a fake host (`packages/admin/demo` in the Aronia repo), built and copied by `scripts/update-admin-demo.sh
  [path to the Aronia repo, default ../podots]`; commit what it copies.
- Markdown for agents: every page also answers at its path plus `.md` (`/docs/topics/routes.md`, the front page at
  `/index.md`, without its sections), linked from its head as `rel="alternate"`; `/llms.txt` lists the docs and `/llms-full.txt` joins them.
  `web/src/lib/markdown.ts` writes them from the same content as the HTML, through the request's client, so a publish
  purges them too.
- `prototypes/`, `shared/`: the static prototypes the design came from (C, "studio", was chosen). `DESIGN.md` is the
  design system as built, `PRODUCT.md` the product facts the site may use (no invented customers or numbers;
  performance figures come from `docs/perf/v1.md` in the Aronia repo).

Checks: `dotnet build AroniaSite.slnx`, `dotnet test AroniaSite.Tests`, and in `web/` `pnpm typecheck` and `pnpm build`.
