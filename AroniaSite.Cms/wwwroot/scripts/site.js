(function () {
  // The logo in the header is the live 3D berry; it drifts and leans toward the pointer.
  const canvas = document.getElementById('berry');
  const berry = canvas && window.AroniaBerry && AroniaBerry.mount(canvas, { motion: 'float', drag: false, ground: 'dark', persist: 'aronia-berry' });
  if (canvas && !berry) { canvas.hidden = true; document.querySelector('.berry-fallback').hidden = false; }

  // The hero's demo (Components/Sections/AgentRequestDemo.razor): the reply and the changeset arrive once when it comes
  // into view (site.css hides them from the first paint, under html.js), and the commands the agent ran open on request.
  document.querySelectorAll('[data-request]').forEach((request) => {
    new IntersectionObserver((entries, o) => {
      if (entries[0].isIntersecting) { requestAnimationFrame(() => request.classList.add('go')); o.disconnect(); }
    }).observe(request);
    const toggle = request.querySelector('[data-cmds-toggle]'), cmds = request.querySelector('[data-cmds]');
    toggle.addEventListener('click', () => {
      const open = cmds.toggleAttribute('data-open');
      toggle.setAttribute('aria-expanded', String(open));
      toggle.textContent = open ? 'Hide the commands' : 'Show the commands it ran';
    });
  });

  // The docs' front-end variants (Components/Docs/VariantView.razor): App.razor names the reader's front end before the
  // page paints; a tab switches every variant on the page, remembers the choice for the next page and puts it in the
  // address, so a link shared from here opens on the same front end. The tabs stay where they were under the pointer,
  // though the text above them changes.
  const html = document.documentElement;
  const tabs = document.querySelectorAll('.variant-tabs button');
  const showFrontEnd = (frontEnd) => {
    html.dataset.frontend = frontEnd;
    tabs.forEach((tab) => tab.setAttribute('aria-pressed', String(tab.dataset.frontend === frontEnd)));
  };
  // A link that names a front end (?frontend=) is a choice too, for the pages after this one.
  if (new URLSearchParams(location.search).get('frontend') === html.dataset.frontend) {
    try { localStorage.setItem('aronia-frontend', html.dataset.frontend); } catch (e) {}
  }
  if (tabs.length) {
    showFrontEnd(html.dataset.frontend);
    tabs.forEach((tab) => tab.addEventListener('click', () => {
      const frontEnd = tab.dataset.frontend;
      if (frontEnd === html.dataset.frontend) return;
      const group = tab.closest('.variant');
      const before = group.getBoundingClientRect().top;
      showFrontEnd(frontEnd);
      try { localStorage.setItem('aronia-frontend', frontEnd); } catch (e) {}
      const url = new URL(location.href);
      url.searchParams.set('frontend', frontEnd);
      history.replaceState(history.state, '', url);
      // The set's variant for the new front end now holds the tabs; keep them, and the focus, where the old ones were.
      const visible = [...document.querySelectorAll(`.variant.for-${frontEnd} .variant-tabs`)]
        .find((row) => isSameSet(row.closest('.variant'), group));
      if (visible) {
        window.scrollBy(0, visible.closest('.variant').getBoundingClientRect().top - before);
        visible.querySelector(`[data-frontend="${frontEnd}"]`).focus({ preventScroll: true });
      }
    }));
  }
  // Whether two variants are in one set: side by side, with nothing but variants between them.
  function isSameSet(a, b) {
    if (a === b) return true;
    const [first, last] = a.compareDocumentPosition(b) & Node.DOCUMENT_POSITION_FOLLOWING ? [a, b] : [b, a];
    for (let el = first.nextElementSibling; el; el = el.nextElementSibling) {
      if (el === last) return true;
      if (!el.classList.contains('variant')) return false;
    }
    return false;
  }

  const root = document.querySelector('[data-switcher]');
  if (!root) return;
  const wheel = root.querySelector('.wheel');
  const items = [...wheel.querySelectorAll('[role="tab"]')];
  const n = items.length;
  const prev = new Map();
  let current = 0;

  // Place each role on the drum relative to the chosen one: -1 above, 0 on the line, +1 below (wrapping round).
  function layout(i) {
    items.forEach((el, k) => {
      let o = k - i;
      if (o > n / 2) o -= n; if (o < -n / 2) o += n;
      const was = prev.get(el);
      if (was !== undefined && Math.abs(o - was) > 1) {
        // it went round the back of the drum: jump without animating through the line
        el.setAttribute('data-wrap', '');
        requestAnimationFrame(() => requestAnimationFrame(() => el.removeAttribute('data-wrap')));
      }
      el.style.setProperty('--o', o);
      prev.set(el, o);
    });
  }

  const switcher = AroniaSwitcher.init(root, {
    onChange(role, i) {
      const step = ((i - current + n + 1) % n) - 1; // -1, 0 or +1 the short way round
      current = i;
      layout(i);
      if (berry && step) berry.nudge(step * 0.35, 0);
    }
  });
  const go = (d) => switcher.select(switcher.roles[(current + d + n) % n]);
  root.querySelectorAll('.step').forEach((b) => b.addEventListener('click', () => go(+b.dataset.step)));

  // Drag it like a picker with a mouse or pen: every ~0.8 em of travel is one role. (Scrolling over it scrolls the
  // page, and a finger on it pans the page too: on touch, tap a role, the chevrons, or swipe the demo.)
  let startY = null, moved = false;
  wheel.addEventListener('pointerdown', (e) => { if (e.pointerType === 'touch') return; startY = e.clientY; moved = false; });
  wheel.addEventListener('pointermove', (e) => {
    if (startY === null) return;
    const step = parseFloat(getComputedStyle(wheel).fontSize) * 0.8, dy = e.clientY - startY;
    if (Math.abs(dy) > 4 && !wheel.hasPointerCapture(e.pointerId)) wheel.setPointerCapture(e.pointerId);
    if (Math.abs(dy) > step) { go(dy < 0 ? 1 : -1); startY = e.clientY; moved = true; }
  });
  const end = () => { startY = null; };
  wheel.addEventListener('pointerup', end); wheel.addEventListener('pointercancel', end);
  // A drag shouldn't also count as a click on whichever role ends up under the pointer.
  wheel.addEventListener('click', (e) => { if (moved) { e.stopPropagation(); e.preventDefault(); moved = false; } }, true);
})();
