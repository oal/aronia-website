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

For a production version:

- Give `InlineImageView.razor` an expand button, a clickable picture, and the dialog markup. The admin screenshots (`AdminShotView.razor`, the `.admin-shot` block in `frontend/scripts/site.js`, and the `.admin-shot-dialog` rules in `frontend/styles/docs.css`) already have the open, close, Escape, backdrop, and focus behavior to reuse.
- Keep the picture's existing `srcset` and `sizes` on the page. In the dialog, set `sizes` for the large picture so the browser picks the largest source, as the admin's dialog does.
- Leave out the `.admin-shot-window` browser frame, its dots, and its address field: DevTools is a desktop app, not a web page. The dialog should hold only the picture, its caption, and the close control.
