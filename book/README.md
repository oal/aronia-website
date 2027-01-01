# The Aronia book

A PDF of the website's docs, typeset with [Typst](https://github.com/typst/typst). Build it with [uv](https://docs.astral.sh/uv/):

```sh
uv run book/build.py
```

It writes `book/dist/aronia-book.pdf`, which git ignores. uv installs Python and the packages listed at the top of `build.py`, Typst
included. The first build needs the network, for those packages and for the Typst package that draws the diagrams.

## On the website

A build of the site with `-p:BuildBook=true` writes the PDF to `AroniaSite.Cms/wwwroot/aronia-book.pdf` and serves it at
`/aronia-book.pdf`. The docs' front page links to it when the file is there, with its page count and size. The deploy and CI build with it, always with `--strict`.
Other builds don't have the book, unless an earlier one left the file there. Git ignores it.

## What is in it

- The quickstart and the tutorial, then the topic guides, the how-to guides, the reference and the editor guide, in the order and subjects of the
  website's navigation. A docs page added to `seed/plan.yaml` under one of these is in the next build.
- The text of the index pages of the topic guides, how-to guides and reference is left out: a part's first page lists its chapters.
- The comparisons, the release notes and the blog are left out. Links to them go to the website.
- The version on the cover is `AroniaVersion` in `Directory.Packages.props`. The date is that of the last commit to the docs, so
  the same commit gives the same PDF. In a shallow clone it is the date of the commit checked out.
- Every front end's variant of a step is shown, under the front end's name.
- The admin screenshots are those of the `Aronia.Admin.Demo` package at the site's version, from the NuGet cache or nuget.org.

Edits made in the CMS are only in the book after `dotnet aronia export --into seed/plan.yaml`.

## Files

- `build.py` reads the plan and the Markdown and writes Typst to `.build/`. It prints a warning for a link to a missing heading, or
  for Markdown it can't convert. `--strict` makes a warning an error, for CI.
- `book.typ` is the design: colors, type, page size, and a function for each kind of block.
- `code.tmTheme` has the colors of code.
- `fonts/` has Figtree, Source Serif 4 and JetBrains Mono, under the SIL Open Font License.

Text that is only true on the website, such as "use the tabs", is replaced in `REWRITES` in `build.py`. The build stops when a text
listed there has changed.
