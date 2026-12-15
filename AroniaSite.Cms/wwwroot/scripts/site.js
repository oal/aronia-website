(function () {
  // The logo in the header is the live 3D berry; it drifts and leans toward the pointer.
  const canvas = document.getElementById('berry');
  const berry = canvas && window.AroniaBerry && AroniaBerry.mount(canvas, { motion: 'float', drag: false, ground: 'dark', persist: 'aronia-berry' });
  if (canvas && !berry) { canvas.hidden = true; document.querySelector('.berry-fallback').hidden = false; }

  // The docs' admin screenshots (Components/Docs/AdminShotView.razor): "Try it live" opens the admin demo at the same
  // place in a dialog over the page, as large as the screen allows (the whole screen on a phone), at its real size rather
  // than scaled down, so the admin lays itself out for it. Each opening starts the demo afresh; closing it (the button,
  // Esc or a click outside) unloads it.
  const shots = document.querySelectorAll('.admin-shot[data-scene]');
  if (shots.length) {
    const dialog = document.createElement('dialog');
    dialog.className = 'admin-demo-dialog';
    dialog.innerHTML = '<div class="admin-shot-window"><div class="admin-shot-bar"><span class="admin-shot-dots" aria-hidden="true"><i></i><i></i><i></i></span>' +
      '<span class="admin-shot-url" aria-hidden="true">example.com/admin</span><button type="button" class="admin-demo-close" aria-label="Close the demo">×</button></div>' +
      '<div class="admin-demo-frame"></div></div>';
    document.body.append(dialog);
    const holder = dialog.querySelector('.admin-demo-frame');
    dialog.querySelector('.admin-demo-close').addEventListener('click', () => dialog.close());
    dialog.addEventListener('click', (e) => { if (e.target === dialog) dialog.close(); });
    dialog.addEventListener('close', () => holder.replaceChildren());
    const open = (figure, href) => {
      const iframe = document.createElement('iframe');
      const what = figure.querySelector('img').alt || figure.dataset.scene;
      iframe.title = 'Aronia admin, demonstration: ' + what;
      iframe.referrerPolicy = 'no-referrer';
      iframe.src = href;
      // Esc in the demo is the demo's (its dialogs and menus close on it and say so); one it leaves alone closes this.
      // The demo is on this site's origin, so its keys can be heard.
      iframe.addEventListener('load', () => {
        try {
          iframe.contentWindow.addEventListener('keydown', (e) => { if (e.key === 'Escape' && !e.defaultPrevented) dialog.close(); });
        } catch { /* another origin: the close button and a click outside still work */ }
      });
      dialog.setAttribute('aria-label', 'Aronia admin demo: ' + what);
      holder.replaceChildren(iframe);
      dialog.showModal();
      iframe.focus();
    };
    shots.forEach((figure) => {
      const stage = figure.querySelector('.admin-shot-stage'), link = figure.querySelector('.admin-shot-live');
      const play = document.createElement('button');
      play.type = 'button'; play.className = 'admin-shot-play'; play.textContent = 'Try it live';
      // A Ctrl-, Cmd-, Shift- or middle-click on the link still opens a tab, as a link's would.
      const go = (e) => { if (e.ctrlKey || e.metaKey || e.shiftKey || e.button > 0) return; e.preventDefault(); open(figure, link.getAttribute('href')); };
      play.addEventListener('click', go);
      link.addEventListener('click', go);
      stage.append(play);
    });
  }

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

  // The docs' front-end variants (Components/Docs/VariantView.razor). App.razor names the reader's front end before the
  // page paints: a link's ?frontend=, else the one they picked before. A link's choice is kept for the pages after this one
  // and then taken out of the address, so going back to this page later can't undo a choice made since. A tab switches
  // every variant on the page and is remembered; the tabs stay where they were under the pointer, though the text above
  // them changes. A page shown again from the back/forward cache, a prerendered one and one open in another tab catch up.
  const html = document.documentElement;
  const KEY = 'aronia-frontend';
  const variants = [...document.querySelectorAll('.variant')];
  if (variants.length) {
    // The sets: variants side by side. Each set's tabs offer only the front ends it has text for.
    const setOf = new Map();
    let set = null;
    variants.forEach((variant) => {
      if (!set || variant.previousElementSibling !== set[set.length - 1]) { set = []; }
      set.push(variant);
      setOf.set(variant, set);
    });
    const covers = (variant, frontEnd) => variant.classList.contains(`for-${frontEnd}`);
    new Set(setOf.values()).forEach((members) => members.forEach((variant) =>
      variant.querySelectorAll('.variant-tabs button').forEach((tab) => {
        tab.hidden = !members.some((member) => covers(member, tab.dataset.frontend));
      })));

    const tabs = document.querySelectorAll('.variant-tabs button');
    const valid = (frontEnd) => [...tabs].some((tab) => tab.dataset.frontend === frontEnd);
    const showFrontEnd = (frontEnd) => {
      html.dataset.frontend = frontEnd;
      tabs.forEach((tab) => tab.setAttribute('aria-pressed', String(tab.dataset.frontend === frontEnd)));
    };
    const stored = () => { try { return localStorage.getItem(KEY); } catch (e) { return null; } };
    const store = (frontEnd) => { try { localStorage.setItem(KEY, frontEnd); } catch (e) {} };

    const url = new URL(location.href);
    if (url.searchParams.has('frontend')) {
      if ((url.searchParams.get('frontend') || '').trim().toLowerCase() === html.dataset.frontend) store(html.dataset.frontend);
      url.searchParams.delete('frontend');
      history.replaceState(history.state, '', url);
    }
    showFrontEnd(html.dataset.frontend);

    const catchUp = () => { const frontEnd = stored(); if (valid(frontEnd) && frontEnd !== html.dataset.frontend) showFrontEnd(frontEnd); };
    window.addEventListener('pageshow', (e) => { if (e.persisted) catchUp(); });
    document.addEventListener('prerenderingchange', catchUp);
    window.addEventListener('storage', (e) => { if (e.key === KEY) catchUp(); });

    tabs.forEach((tab) => tab.addEventListener('click', () => {
      const frontEnd = tab.dataset.frontend;
      if (frontEnd === html.dataset.frontend) return;
      const members = setOf.get(tab.closest('.variant'));
      const before = tab.closest('.variant').getBoundingClientRect().top;
      showFrontEnd(frontEnd);
      store(frontEnd);
      // The set's variant for the new front end now holds the tabs; keep them, and the focus, where the old ones were.
      const shown = members.find((member) => covers(member, frontEnd));
      if (shown) {
        window.scrollBy(0, shown.getBoundingClientRect().top - before);
        shown.querySelector(`.variant-tabs [data-frontend="${frontEnd}"]`).focus({ preventScroll: true });
      }
    }));
  }

  // A release highlight's code window (Components/Docs/CodeWindow.razor): its file names are tabs, with the arrow keys,
  // Home and End moving between them as in any tab list.
  document.querySelectorAll('[data-code-window] [role="tablist"]').forEach((list) => {
    const tabs = [...list.querySelectorAll('[role="tab"]')];
    const select = (tab) => tabs.forEach((t) => {
      const on = t === tab;
      t.setAttribute('aria-selected', String(on));
      t.tabIndex = on ? 0 : -1;
      document.getElementById(t.getAttribute('aria-controls')).toggleAttribute('data-on', on);
    });
    list.addEventListener('click', (e) => { const tab = e.target.closest('[role="tab"]'); if (tab) select(tab); });
    list.addEventListener('keydown', (e) => {
      const i = tabs.indexOf(document.activeElement);
      const next = { ArrowRight: i + 1, ArrowLeft: i - 1, Home: 0, End: tabs.length - 1 }[e.key];
      if (i < 0 || next === undefined) return;
      e.preventDefault();
      const tab = tabs[(next + tabs.length) % tabs.length];
      select(tab); tab.focus();
    });
  });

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
