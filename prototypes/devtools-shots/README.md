# DevTools screenshots prototype

A standalone prototype of expandable screenshots on the Aronia DevTools page (`seed/docs/topics/devtools.md`). The page is styled with the site's own CSS and fonts, and uses the real DevTools screenshots from `seed/files/`. Direction A (framed lightbox) is implemented for inline docs images in `Components/Docs/InlineImageView.razor`, `frontend/scripts/site.js` and `frontend/styles/docs.css`.

Run a local server from the repository root and open `http://127.0.0.1:8765/prototypes/devtools-shots/`:

```sh
python3 -m http.server 8765
```

The buttons in the top bar (or `#a`, `#b`, `#c` in the URL) switch between three directions. In each, click a picture or its **Expand** button.

- **A. Framed lightbox.** A dialog with just the picture, rounded and shadowed on the dimmed page. Its caption sits under it, and a round close button floats over the top right corner. Escape, the close button, or a click outside closes it.
- **B. Full-screen viewer.** The picture fills the screen at its largest size. A slim bar above it holds the caption and **Close**. There is no window chrome.
- **C. Inline zoom.** No overlay. The figure breaks out of the docs column to the full window width, centered, and **Expand** becomes **Collapse**.

The screenshots are in `shots/`: `page-inline.png` shows the page state, and `option-a-framed-lightbox.png`, `option-b-full-screen-viewer.png` and `option-c-inline-zoom.png` show the expanded state of each direction.

The production version follows direction A. `InlineImageView.razor` renders the caption span and the preview flag, `frontend/scripts/site.js` adds the Expand button and the shared dialog, and `frontend/styles/docs.css` styles the lightbox. It keeps the picture's existing `srcset` and `sizes` on the page and sets `sizes` for the larger dialog picture. It leaves out the `.admin-shot-window` browser frame, its dots and its address field, because DevTools is a desktop app, not a web page.
