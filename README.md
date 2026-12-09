# aronia-website

The website for [Aronia](https://github.com/oal/aronia), the agent-first headless CMS. It will run on Aronia itself
(an Aronia host with an Astro front end) and replaces `../podots-site`.

## Now: prototypes

Static HTML, no build step. Open `prototypes/index.html` in a browser (or serve the folder:
`python3 -m http.server -d . 8080` and go to http://localhost:8080/prototypes/).

- `prototypes/a-framed`, `b-console`, `c-studio`: three directions for the start page.
- `shared/berry.js`: the berry as a live WebGL element. Shaders, mesh and lighting are copied verbatim from the logo
  studio (`assets/brand/aronia-logo-studio.html`, preset "default"); only the mounting, drag and poses are new.
- `shared/wordmark.js`: the Organic Flare wordmark outlines.
- `shared/demos.js` and `demos.css`: the editor, developer and agent demos (the admin mock uses the admin's own tokens).
- `shared/switcher.js`: the "I am an [editor | developer | agent]" tabs with swipe and arrow keys.
- `assets/brand/`: the logo files.

`PRODUCT.md` holds the product facts the site may use (no invented customers or numbers; performance figures come from
`docs/perf/v1.md` in the Aronia repo).

## Next

Pick a direction, then build it as an Aronia site: a C# model for the pages (start page sections, docs, changelog),
the Astro front end, and the content as a seed.
