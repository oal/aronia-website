# aronia-website

The website for [Aronia](https://github.com/oal/aronia), the agent-first CMS for .NET, running on Aronia itself: one
Aronia host that also renders the site with `Aronia.Razor`. It started from the published template (`Aronia.Templates`
0.1.0-preview.1, with an Astro front end until 0.1.0-preview.4).

## Run it

You need the .NET 10 SDK and Podman or Docker.

```sh
dotnet tool restore
dotnet aronia dev --pg-port 55532   # Postgres, the host on :5280 (the site, and the admin at /admin), and the seed
```

The first run applies `seed/plan.yaml` to the empty database; later starts skip it when the database has content. `dotnet aronia login` then `dotnet aronia seed` applies it again later (it
changes only what drifted). Under a coding agent, prefix CLI commands with `ARONIA_AGENT=0` to act as yourself.

## Layout

- `AroniaSite.Model/SiteModel.cs`: the content model.
  - A `page` is a heading, a text and a list of sections.
  - The front page has `videoHero`, `adminTour`, `recordDemo`, `operations`, `speed`, `featureHalves`, `featureGroups` and `projectBuilder`.
  - `videoHero` has the headline and the two videos (`frontend/scripts/front.js`).
    - The video files and their silent previews are media in the CMS, in the singleton `frontVideos`. They are too large for git and the seed, so
      `scripts/front-videos.sh` encodes them from the renders (`../aronia-video/renders`) and applies `seed/videos/plan.yaml`. Run it once per
      environment (`-e production` for the live site) and again when a video changes.
    - Until then the page shows the stills (`wwwroot/video/*.webp`, cut from the videos), and Play leads to YouTube.
  - `speed` fills `{time}`, `{cached}` and `{release}` in from the latest release in `releases.json`.
  - `featureHalves` shows two features large. A half's picture is an admin screenshot by name (`shot`), which follows `AroniaVersion`, or an
    image from the CMS (`picture`).
  - `recordDemo` also carries optional privacy and access rules (`rulesHeading`, and the `[PersonalData]` / `[Visibility("members")]` headings, texts and notes), drawn below the record's code sample. Each shows when its heading is filled in; the front page uses the members one.
  - The performance page (`/performance`) has a `benchmarks` section for visitors, editors, developers and the server, and `steps`. Its numbers are
    `AroniaSite.Cms/Performance/releases.json`: after a release, run `scripts/import-performance.py [path to the Aronia repo]` and commit what it
    writes: the numbers, and the latest release's name in the seed's text, so that a CDN, if there is one, drops the page.
    - The benchmarks of each section are in `AroniaSite.Cms/Performance/Measures.cs`. A new one also needs a value in the model's `BenchmarkMeasure`.
    - The notes on the charts are content (`changes` in the seed). Add one when a release changes a number and you know why.
    - Texts can have numbers in them: `{openArticle}` is the latest release's, and `{openArticle:preview.9}` that release's.
  - `hero`, `roleSwitcher`, `figures` and `getStarted` are from the earlier front page, and no page uses them.
  - What the demos draw is in the front end, and their headings and texts are content:
    - The project builder's options are those of `dotnet new aronia`.
    - Its template version is the field `templateVersion`, so change that with each release.
    - `siteSettings` holds the header button and the footer note.
    - The header and footer links are the built-in `menu` singletons `main` and `footer`.
  - The build rewrites `aronia.schema.json` and `aronia.graphql`: commit them with a model change.
- `AroniaSite.Cms`: the host. `AroniaSite.Tests`: integration tests (`dotnet test`, Testcontainers). `AroniaSite.AppHost`:
  Aspire, if you prefer `aspire run`.
- `AroniaSite.Model/Docs.cs`: the docs and the release notes. A `docsIndex` at /docs holds the quickstart
  (`seed/docs/quickstart.md` and its screenshots in `seed/files/`) and topics (the tutorial, a topic per subject, and groups of links picked by hand), shown one at a time; below them "Recently updated" lists the four guides or parts revised last, without the kind hubs. `docPage`s nest under it (first level: the kind of page, Tutorial,
  Topic guides, How-to guides or Reference, and beside them the editor guide and the comparisons; then the guides; then their parts). Inside a
  kind, the navigation, the kind's page and /docs group guides by their `subject` (`DocSubject`, named in `Docs/DocSubjects.cs`), and a guide's `tags` lead to
  a page per tag (`docTag`, mounted under the `docTagsPage` at /docs/tags) with its pages by kind. `scripts/check-docs-structure.py`
  checks that guides have a subject and that no tag is nearly empty. Sections that moved to another page are in
  `Docs/moved-sections.json`: the old page carries them in a `<template>`, and `frontend/scripts/site.js` follows an old `#anchor`. In the text, guides may embed `callout`s, front-end `variant`s, and `adminShot`s: a screenshot of the admin
  with numbered pins, from the `Aronia.Admin.Demo` package (`Docs/AdminShots.cs` reads its `shots/shots.json`), written
  `:::adminShot{shot=media pins="upload view"}` over a numbered list that says what each pin is. The shot and pin names
  are the package's (`scripts/admin-demo-shots.mjs` in the Aronia repo); pointing at a pin or its line lights up
  its element, and "Expand" opens the picture in a dialog. The package has each shot at several widths (`sources` in
  `shots.json`), which become the picture's `srcset` here and on the front page: a new shot or width needs no change here.
  A `docPage` with text in `atAGlance` shows it in a box above its text (`Components/Docs/AtAGlanceView.razor`), open until
  the reader closes one; `seed/docs/AGENTS.md` says what to write there.
  Releases (`release`) are mounted under the release notes page
  (`changelogPage`, at /release-notes) the site settings point to, and listed by date. A release has a headline, an optional line on what
  to do before upgrading (`upgradeNote`) and its notes, with the headings Upgrade, Breaking changes, New and Fixed (others, such as
  Faster, are set as they come). Under New, each `###` heading is followed by `:::change{for=editors}` and `:::`, which says who it is
  for: `editors`, `developers` or `operations`. The page sets the changes by reader, and the list of releases names them by reader too
  (computed values on `Release`, from `AroniaSite.Model/ReleaseNotes.cs`). Two or three changes a release should show something large:
  a picture of the admin (`picture=<id> caption="…"`, and `earlier=<id>` for the release before; `scripts/release-picture.py` takes one
  from the demo package) or code, written inside the directive as code blocks, each under a line with its file name as code. The other
  changes are one line, their first sentence, which opens. Start a breaking change with "**Affects you if** …", which is its line.
  `seed/changelog/0.1.0-preview.12.md` shows the form. What a release measured differently comes from `releases.json`.
- `book/`: the docs as a book. `uv run book/build.py` writes the PDF; [book/README.md](book/README.md) says how it works, and how the
  deployed site gets it.
- `seed/plan.yaml`: the site's content, the source of truth until the site is deployed. The docs' and release notes'
  texts are Markdown files beside it, in `seed/docs/` and `seed/changelog/`; `dotnet aronia export --into
  seed/plan.yaml` writes edits made in the CMS back into them. The docs follow [Diátaxis](https://diataxis.fr/):
  `seed/docs/AGENTS.md` says how. `seed/docs/ref/cli.md` is generated:
  `scripts/import-cli-reference.sh [path to the Aronia repo]` copies the CLI reference from there.
- `AroniaSite.Cms` renders the site with Razor components. `App.razor` is the document, `Layouts/MainLayout.razor` the
  shell (header, footer, scripts); `Templates/` has one template per page type (`SitePageTemplate`, the docs, the
  release notes and releases, the 404 and the error page); `Components/Sections/` has one view per section type, found by
  type, so a new section type needs one; `Components/Docs/` has the docs' shell, prose, callouts and code windows. `frontend/`
  holds the CSS and the classic scripts (the berry logo in WebGL, the front page's demos in `home.js`); `dotnet build` minifies
  them with esbuild (`ESBuild.MSBuild` in `AroniaSite.Cms.csproj`, so no Node or npm is needed) into `wwwroot/scripts/` and
  `wwwroot/styles/`, beside the `wwwroot/` brand assets and the self-hosted fonts (`wwwroot/fonts/`, with their licences), served
  fingerprinted through `MapStaticAssets`. The generated files in `wwwroot/scripts/` and `wwwroot/styles/` are not committed
  (the vendored Mermaid under `wwwroot/scripts/mermaid/` is). The editor demo at `/admin-demo/` is the real Aronia
  admin on a fake host (`packages/admin/demo` in the Aronia repo), from the `Aronia.Admin.Demo` package at
  `$(AroniaVersion)`: its static web assets, so bumping `AroniaVersion` in `Directory.Packages.props` moves it with the rest and nothing built is committed.
  `Docs/AdminDemoCaching.cs` marks its scripts and styles immutable, as their names hold a hash.
- The docs search is Aronia's full-text search (`SiteReader.Search`, as you type, with each snippet's section): the
  docs index, docs pages and releases (`IDocsText`) are searched by heading, then summary, then text. `Docs/DocsSearch.cs`
  links each result to the heading its match is under; `/search?q=` is the results page (`Templates/SearchPage.razor`)
  and `/search.json?q=` what the search box (`frontend/scripts/search.js`, Ctrl/⌘ K or `/`) asks as you type. The results
  page filters by kind with facets (`?kind=how-to-guides`, repeatable), counted before filtering, from the docs tree's
  first level plus release notes, blog and docs, and by tag (`?tag=sqlite`, a result has every one chosen). A result whose match is only
  in one front end's variant (`Docs/VariantText.cs`) links with `?frontend=`, so the match is on the page it opens. Both are
  never in the host's page cache. A CDN may keep them, for at most five minutes, because the search index trails a publish
  by a few seconds. They are rate-limited like pages. `scripts/check-links.py` crawls a few results pages, so their anchors are checked.
- Page cache: getaronia.com has no CDN in front. In production the host keeps finished pages in 32 MB of its memory
  (`Aronia:PageCache` in `appsettings.Production.json`) and drops what a publish changed; `X-Aronia-Cache` says `hit` or `miss`. A template
  must not show anything of the visitor's own, or the time, unless it sends `no-store`.
  `deploy/cloudflare/purge-worker.js` is an example the docs link to.
- Statistics: `AddStatistics()` in `Program.cs` counts views, searches, missing pages and what bots fetch, for the admin's
  Statistics section. `<SiteStatistics />` in `App.razor` counts pages and the 404, `<SearchStatistics>` in `SearchPage.razor` the
  results page, and `count` in `frontend/scripts/search.js` the search box's full-text searches (quick jump isn't counted). It is off
  in development unless `Aronia:Statistics:Enabled` is `true`. Bots are counted when the page comes from the page cache too.
- Code blocks in the docs are highlighted on the server by `Highlighting/CodeHighlighter.cs`:
  - TextMateSharp with the TextMate grammars Shiki uses (`Highlighting/Grammars/`, see the README there) and the site's `aronia-code` theme.
  - Its regular expressions hold some 200 MB of native memory that is never given back, so the host never loads it.
  - Pages read highlighted blocks from files (`HighlightedCode.cs`; `Highlighting:Directory`, `/data/highlight` in the image, a volume of its own), one per block's language and text, in a folder named for the grammars and theme.
  - A block without its file is shown as plain text on a page sent with `no-store`, so neither the page cache nor a CDN keeps it.
  - `HighlightWorker.cs` runs the host's own program (`AroniaSite.Cms highlight <batch> <folder>`) as a child process for the blocks requests asked for, one language at a time; the next request shows them highlighted.
  - A block the child couldn't write stays plain, and cacheable, until a restart.
  - `Highlighting:Enabled=false` shows every block plain.
  - Folders of other versions are removed at startup.
  - The files are derived, so losing the volume costs a minute of plain blocks.
- A ```` ```mermaid ```` fence in the docs, on its own or in a variant, is a diagram: the page holds its source
  (`Components/Docs/MermaidView.razor`), and `frontend/scripts/diagrams.js` replaces it with the drawing, in the site's
  colours. Without JavaScript, or when it can't be drawn, the source stays. Mermaid itself is committed in
  `wwwroot/scripts/mermaid/` (where `LICENSE.txt` says how to update it), and only pages with a diagram load it. The
  Markdown views keep the fence.
- Inline diagnostic codes and links to other docs pages get info marks and a peek card (`Components/Docs/InlineMarks.cs`,
  `InlineMarkView.razor`, `frontend/scripts/peeks.js`): a diagnostic code uses `Docs/Diagnostics.cs` and its embedded
  `Docs/diagnostics.json` (from `scripts/import-diagnostics.py [Aronia repo]`), while a page link uses its entry in
  `/docs-index.json`, which carries the opening excerpt from `DocsReading.ExcerptsAsync` in `Docs/DocsTree.cs`. Preview
  pages render no marks, and without scripts the marks hide. See `DESIGN.md`.
- Prose tables with four or more columns and a long-text column (the longest column after the first averages 40 or more
  characters across the body rows) are rebuilt as record rows by `frontend/scripts/tables.js` (key in a left rail, the
  long column at the reading measure, other fields as labelled meta); compact tables, tables of three columns or fewer,
  preview pages, and every table without scripts keep the table shape. See `DESIGN.md`.
- Markdown for agents: every page also answers at its path plus `.md` (`/docs/topics/routes.md`, the front page at
  `/index.md`, without its sections), linked from its head as `rel="alternate"`; `/llms.txt` lists the docs.
  `AroniaSite.Cms/Markdown/MarkdownViews.cs` writes them from the same content as the HTML. Each carries the cache tags
  of what it shows and of the page tree, so a docs page's view, which has no navigation, isn't purged when an unrelated
  docs page's text or summary changes, only when a page is added, removed or moved.
- Structured data: Aronia writes a schema.org graph of the site, the page and its breadcrumbs into every page's head. Each template adds
  what its page is about in `JsonLd`, with the nodes in `AroniaSite.Cms/StructuredData.cs`: Aronia and its videos on the front page, a
  `Dataset` on the performance page (its file is `/performance/releases.json`), an article for each guide, comparison, release and blog
  post, and a list for each page that lists others. Add a page type's nodes there, and only what the page shows.
  `StructuredDataTests` checks each type.
- Link previews: templates use `Components/PageMeta.razor` in place of `PageHead`, for the Open Graph tags. A page without a picture
  of its own shows `wwwroot/brand/aronia-share.png`, drawn from `assets/brand/aronia-share.html`. `wwwroot/brand/aronia-logo-512.png` is the
  logo for search engines.
- `DESIGN.md` is the design system as built, `PRODUCT.md` the product facts the site may use (no invented customers
  or numbers; performance figures come from `docs/perf/v1.md` and `docs/perf/releases.md` in the Aronia repo).

- Internal links: in the docs' Markdown, link to a page by its plan key, `[Routes](aronia:$routes)`, never by its path.
  The seed refuses an unknown key, and the link follows the page when it moves. Link fields (the buttons, the front
  page's features) take `{ kind: internal, ref: { $key: … }, anchor: … }`. Section anchors can't be checked at seed time
  (key links don't take `#` yet, and a heading's anchor is made from its text), so `scripts/check-links.py` crawls the
  running site and checks every internal link and `#anchor`, and the links in the Markdown views: run it after
  rewording a heading.

Checks: `dotnet build AroniaSite.slnx`, `dotnet test AroniaSite.Tests`, and with the site running,
`scripts/check-links.py [base URL, default http://localhost:5280]`.

## License

The code is [MPL-2.0](LICENSE), like Aronia itself. The docs and release notes (`seed/docs/`, `seed/changelog/`) are
[CC BY-SA 4.0](LICENSE-docs): you may copy and adapt them, crediting Aronia and sharing your version under the same
license.
