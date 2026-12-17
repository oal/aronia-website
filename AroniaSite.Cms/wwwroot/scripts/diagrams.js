// The docs' diagrams (Components/Docs/MermaidView.razor): each figure's Mermaid source is replaced with its drawing, in the
// site's colours. Mermaid (scripts/mermaid/) is large, so it is fetched only on a page that has a diagram. A diagram that
// can't be drawn keeps its source.
(function () {
  const figures = [...document.querySelectorAll('[data-diagram]')];
  if (!figures.length) return;

  const load = (src) => new Promise((resolve, reject) => {
    const script = document.createElement('script');
    script.src = src;
    script.onload = resolve;
    script.onerror = () => reject(new Error(`${src} didn't load`));
    document.head.append(script);
  });
  // Mermaid sizes its boxes by their text, so the font must be there first; without it after three seconds, the fallback's.
  const fonts = () => Promise.race([
    Promise.allSettled(['400 15px Figtree', '650 15px Figtree'].map((font) => document.fonts.load(font))),
    new Promise((resolve) => setTimeout(resolve, 3000)),
  ]);

  function configure() {
    const style = getComputedStyle(figures[0]);
    const token = (name) => style.getPropertyValue(name).trim();
    const [night, ink, ink2, ink3, peri] = ['--night', '--ink', '--ink-2', '--ink-3', '--peri'].map(token);
    const [panel, box, edge] = ['--code-bg', '--code-bar', '--code-line'].map(token);
    const font = token('--text');
    mermaid.initialize({
      startOnLoad: false,
      securityLevel: 'strict',
      suppressErrorRendering: true,
      look: 'classic',
      theme: 'base',
      fontFamily: font,
      fontSize: 15,
      // Tighter than Mermaid's own spacing, so more of a diagram fits a phone.
      flowchart: { useMaxWidth: false, minNodeWidth: 60, nodeSpacing: 28, rankSpacing: 48, padding: 14, subGraphTitleMargin: { top: 6, bottom: 24 } },
      state: { useMaxWidth: false, minNodeWidth: 64, nodeSpacing: 28, rankSpacing: 40 },
      sequence: { useMaxWidth: false, width: 104, height: 42, actorMargin: 32, diagramMarginX: 4, diagramMarginY: 4, actorFontFamily: font, noteFontFamily: font, messageFontFamily: font, actorFontSize: 15, noteFontSize: 15, messageFontSize: 15, actorFontWeight: 650 },
      themeVariables: {
        darkMode: true, fontFamily: font, fontSize: '15px', background: panel,
        primaryColor: box, primaryTextColor: ink, primaryBorderColor: ink3,
        secondaryColor: edge, secondaryTextColor: ink, secondaryBorderColor: ink3,
        tertiaryColor: night, tertiaryTextColor: ink, tertiaryBorderColor: edge,
        textColor: ink2, titleColor: ink, lineColor: ink3,
        edgeLabelBackground: panel, clusterBkg: panel, clusterBorder: ink3,
        noteBkgColor: edge, noteTextColor: ink, noteBorderColor: edge,
        actorBkg: box, actorBorder: ink3, actorTextColor: ink, actorLineColor: ink3,
        signalColor: ink3, signalTextColor: ink2, sequenceNumberColor: night,
        labelBoxBkgColor: edge, labelBoxBorderColor: ink3, labelTextColor: ink, loopTextColor: ink2,
        activationBkgColor: edge, activationBorderColor: ink3,
        transitionColor: ink3, transitionLabelColor: ink2, stateLabelColor: ink, specialStateColor: peri,
        compositeBackground: panel, compositeTitleBackground: box, altBackground: panel,
      },
    });
  }

  async function draw(figure, i) {
    const draft = document.createElement('div');
    draft.className = 'diagram-draft';
    document.body.append(draft);
    try {
      // The id marks this drawing's styles, arrowheads, title and description, so it is one of its own.
      const { svg } = await mermaid.render(`mermaid-drawing-${i + 1}`, figure.querySelector('pre').textContent, draft);
      const box = document.createElement('div');
      box.className = 'diagram-drawing';
      box.innerHTML = svg;
      const drawing = box.firstElementChild;
      // A subgraph's title goes to its corner, in the space subGraphTitleMargin keeps for it, and over the arrows, which
      // would otherwise run through it.
      drawing.querySelectorAll('.cluster > .cluster-label').forEach((title) => {
        const cluster = title.parentNode, edge = cluster.querySelector(':scope > rect');
        if (!edge) return;
        title.setAttribute('transform', `translate(${edge.x.baseVal.value + 10}, ${edge.y.baseVal.value + 6})`);
        cluster.parentNode.parentNode.append(title);
      });
      drawing.style.setProperty('--w', `${Math.ceil(drawing.viewBox.baseVal.width)}px`);
      figure.replaceChildren(box);
      // Where it scrolls, the keyboard can reach it, under the diagram's title.
      new ResizeObserver(() => {
        if (box.scrollWidth > box.clientWidth) {
          box.tabIndex = 0;
          box.setAttribute('role', 'group');
          box.setAttribute('aria-label', drawing.querySelector('title')?.textContent || 'Diagram');
        } else {
          ['tabindex', 'role', 'aria-label'].forEach((name) => box.removeAttribute(name));
        }
      }).observe(box);
    } catch (error) {
      figure.toggleAttribute('data-failed', true);
      console.warn('A diagram could not be drawn, so its source is shown.', error);
    } finally {
      draft.remove();
    }
  }

  (async () => {
    try {
      await Promise.all([load(figures[0].dataset.mermaid), fonts()]);
      configure();
    } catch (error) {
      figures.forEach((figure) => figure.toggleAttribute('data-failed', true));
      console.warn('The diagrams could not be drawn, so their source is shown.', error);
      return;
    }
    for (const [i, figure] of figures.entries()) await draw(figure, i);
  })();
})();
