(function () {
  // The logo in the header is the live 3D berry. The static picture shows first; berry.js is fetched after the page has
  // loaded and mounted only when it can animate (not with reduced motion or data saver). It drifts toward the pointer.
  const canvas = document.getElementById('berry');
  const fallback = canvas?.parentElement?.querySelector('.berry-fallback');
  const BERRY_KEY = 'aronia-berry';
  let berry = null;
  function sawBerry() {
    try { return !!sessionStorage.getItem(BERRY_KEY); } catch { return false; }
  }
  function mountBerry() {
    if (!canvas || !canvas.dataset.src || window.AroniaBerry) return;
    if (window.matchMedia?.('(prefers-reduced-motion: reduce)').matches || navigator.connection?.saveData) return;
    const script = document.createElement('script');
    script.src = canvas.dataset.src;
    script.async = true;
    script.onload = () => {
      if (!window.AroniaBerry) return;
      berry = AroniaBerry.mount(canvas, { motion: 'float', drag: false, ground: 'dark', persist: BERRY_KEY, detail: 'low', fps: 30 });
      if (berry) {
        canvas.hidden = false;
        if (fallback) fallback.hidden = true;
      }
    };
    document.head.append(script);
  }
  function whenBerryWanted() {
    // A desktop pointer moving, a touch or a key asks for the live logo; someone just reading gets it after a rest.
    let started = false;
    const start = () => {
      if (started) return;
      started = true;
      mountBerry();
    };
    for (const type of ['pointermove', 'pointerdown', 'touchstart', 'keydown', 'scroll']) {
      window.addEventListener(type, start, { once: true, passive: true });
    }
    setTimeout(start, 6000);
  }
  function scheduleBerry() {
    if (document.prerendering) {
      document.addEventListener('prerenderingchange', scheduleBerry, { once: true });
      return;
    }
    // A visitor who has already seen the live berry (its pose is in sessionStorage) gets it straight away on the next
    // page, so it carries through navigations; berry.js is cached by then.
    if (sawBerry()) { mountBerry(); return; }
    if (document.readyState === 'complete') whenBerryWanted(); else window.addEventListener('load', whenBerryWanted, { once: true });
  }
  scheduleBerry();

  // The header's menu on narrow screens (Layouts/MainLayout.razor), which opens and closes without this: here it also closes on
  // Escape, when the focus leaves it, and when a link in it is chosen, so that going back doesn't show it open.
  const menu = document.querySelector('[data-menu]');
  if (menu) {
    const button = menu.querySelector('summary');
    document.addEventListener('keydown', (e) => {
      if (e.key !== 'Escape' || !menu.open) return;
      menu.open = false;
      button.focus();
    });
    menu.addEventListener('focusout', (e) => { if (e.relatedTarget && !menu.contains(e.relatedTarget)) menu.open = false; });
    menu.addEventListener('click', (e) => { if (e.target.closest('a')) menu.open = false; });
  }

  // The docs' admin screenshots (Components/Docs/AdminShotView.razor): the pointer on a pin, its area or its line in the
  // list lights all three up and dims the rest of the picture. "Expand", or a click on the picture, opens it larger in a
  // dialog with the list beside it, where a click (or the arrow keys) keeps a pin lit. The button, Esc and a click outside
  // close it. In the admin's preview a click on the picture edits, so there only the button expands it.
  const shots = document.querySelectorAll('.admin-shot');
  if (shots.length) {
    const light = (root, pin) => {
      root.querySelector('.admin-shot-stage').classList.toggle('lit', pin !== null);
      root.querySelectorAll('[data-pin]').forEach((el) => el.classList.toggle('on', el.dataset.pin === pin));
    };
    const pinAt = (e) => e.target.closest('[data-pin]')?.dataset.pin ?? null;
    // What's lit while the pointer is on nothing: none on the page, the one kept in the dialog.
    const follow = (root, kept) => {
      root.addEventListener('pointerover', (e) => { if (e.pointerType === 'mouse') light(root, pinAt(e) ?? kept()); });
      root.addEventListener('pointerleave', () => light(root, kept()));
    };

    const dialog = document.createElement('dialog');
    dialog.className = 'admin-shot-dialog';
    dialog.innerHTML = '<div class="admin-shot-window"><div class="admin-shot-bar"><span class="admin-shot-dots" aria-hidden="true"><i></i><i></i><i></i></span>' +
      '<span class="admin-shot-url" aria-hidden="true">example.com/admin</span><button type="button" class="admin-shot-button">Close</button></div>' +
      '<div class="admin-shot-body"><div class="admin-shot-scroll"></div><div class="admin-shot-side prose"></div></div></div>';
    document.body.append(dialog);
    const body = dialog.querySelector('.admin-shot-body'), scroll = dialog.querySelector('.admin-shot-scroll'), side = dialog.querySelector('.admin-shot-side');
    let kept = null;
    const keep = (pin) => {
      kept = pin;
      light(body, pin);
      // On a phone the picture is wider than the screen: bring the pin's area into it.
      const area = pin && scroll.querySelector(`.admin-shot-areas [data-pin="${pin}"]`);
      if (area && scroll.scrollWidth > scroll.clientWidth) {
        const left = area.offsetLeft + Math.min(area.offsetWidth, scroll.clientWidth) / 2 - scroll.clientWidth / 2;
        scroll.scrollTo({ left, behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' });
      }
    };
    follow(body, () => kept);
    body.addEventListener('click', (e) => {
      if (e.target.closest('a')) return;
      const pin = pinAt(e);
      keep(pin === kept ? null : pin);
    });
    dialog.querySelector('.admin-shot-button').addEventListener('click', () => dialog.close());
    dialog.addEventListener('click', (e) => { if (e.target === dialog) dialog.close(); });
    dialog.addEventListener('keydown', (e) => {
      const step = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[e.key];
      const pins = [...scroll.querySelectorAll('.admin-shot-pin')].map((el) => el.dataset.pin);
      if (!step || !pins.length) return;
      e.preventDefault();
      const at = pins.indexOf(kept);
      keep(pins[at < 0 ? (step > 0 ? 0 : pins.length - 1) : (at + step + pins.length) % pins.length]);
    });

    shots.forEach((figure) => {
      const stage = figure.querySelector('.admin-shot-stage'), list = figure.querySelector('.admin-shot-list');
      // Item n of the list is pin n's; an item whose pin the package doesn't have lights nothing.
      list?.querySelectorAll(':scope > ol > li').forEach((li, i) => { if (stage.querySelector(`[data-pin="${i + 1}"]`)) li.dataset.pin = i + 1; });
      const open = (pin) => {
        light(figure, null);
        const large = stage.cloneNode(true), picture = large.querySelector('img');
        if (picture.srcset) {
          // At most the dialog's --picture (docs.css), so a larger file is picked; the page's own shows until it is here.
          picture.style.background = `url("${stage.querySelector('img').currentSrc}") 0 0 / 100% 100%`;
          picture.loading = 'eager';
          picture.sizes = `(max-width: 820px) ${list ? '170vw' : 'calc(100vw - 12px)'}, 1280px`;
        }
        scroll.replaceChildren(large);
        const notes = list?.cloneNode(true);
        if (notes) {
          // The expanded list is a clone, so the peek marks wired on the page don't answer there; leave plain links.
          notes.querySelectorAll('.info-mark').forEach((mark) => mark.remove());
          notes.querySelectorAll('a.doc-peek').forEach((link) => link.classList.remove('doc-peek'));
        }
        side.replaceChildren(...(notes ? [notes] : []));
        side.hidden = !notes;
        dialog.classList.toggle('no-side', !notes);
        dialog.setAttribute('aria-label', stage.querySelector('img').alt || 'Screenshot of the admin');
        dialog.showModal();
        scroll.scrollLeft = 0;
        keep(pin);
      };
      const expand = document.createElement('button');
      expand.type = 'button'; expand.className = 'admin-shot-button';
      expand.innerHTML = '<svg width="13" height="13" viewBox="0 0 14 14" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M8.5 1H13v4.5M13 1 8.5 5.5M5.5 13H1V8.5M1 13l4.5-4.5"/></svg>Expand';
      expand.setAttribute('aria-label', 'Expand the screenshot');
      expand.addEventListener('click', () => open(null));
      figure.querySelector('.admin-shot-bar').append(expand);
      follow(figure, () => null);
      if (!figure.hasAttribute('data-preview')) {
        stage.classList.add('expands');
        // A number opens with its area lit; anywhere else on the picture just opens it.
        stage.addEventListener('click', (e) => open(e.target.closest('.admin-shot-pin')?.dataset.pin ?? null));
      }
    });
  }

  // The docs' inline screenshots (Components/Docs/InlineImageView.razor) and the front page's (Sections/FeatureHalvesView.razor): a click on the picture, or its Expand
  // button, opens it larger in a dialog with its caption under it and a close button on the corner. No browser
  // window: these are screenshots of an app, not of a web page. In the admin's preview a click may edit the picture,
  // so there only the button expands it.
  const pictures = document.querySelectorAll('.blog-inline-figure');
  if (pictures.length) {
    const sizes = '(min-width: 1320px) 1200px, (min-width: 721px) 94vw, 188vw';
    const dialog = document.createElement('dialog');
    dialog.className = 'blog-inline-dialog';
    dialog.innerHTML = '<div class="blog-inline-shot"><div class="blog-inline-stage"></div>' +
      '<button type="button" class="blog-inline-close" autofocus aria-label="Close the screenshot">' +
      '<svg width="14" height="14" viewBox="0 0 14 14" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" aria-hidden="true"><path d="M2.5 2.5l9 9M11.5 2.5l-9 9"/></svg></button></div>' +
      '<p class="blog-inline-dialog-caption"></p>';
    document.body.append(dialog);
    const stage = dialog.querySelector('.blog-inline-stage');
    const caption = dialog.querySelector('.blog-inline-dialog-caption');
    dialog.querySelector('.blog-inline-close').addEventListener('click', () => dialog.close());
    dialog.addEventListener('click', (e) => { if (e.target === dialog) dialog.close(); });

    pictures.forEach((figure) => {
      const frame = figure.querySelector('.blog-media-frame'), img = figure.querySelector('img');
      if (!frame || !img) return;
      const text = figure.querySelector('.blog-inline-caption')?.textContent?.trim() ?? '';
      const open = () => {
        const source = img.closest('picture') ? img.closest('picture').cloneNode(true) : img.cloneNode(true);
        source.querySelectorAll('source').forEach((s) => s.setAttribute('sizes', sizes));
        const large = source.matches('img') ? source : source.querySelector('img');
        if (!large) return;
        large.setAttribute('sizes', sizes);
        large.setAttribute('loading', 'eager');
        // The page's picture shows until the larger file is here.
        large.style.background = `url("${img.currentSrc}") 0 0 / 100% 100%`;
        stage.replaceChildren(source);
        caption.textContent = text;
        caption.hidden = !text;
        dialog.setAttribute('aria-label', img.alt || 'Screenshot');
        dialog.showModal();
        // On a phone the picture is wider than the stage: the arrow keys scroll it once it has focus.
        const scrolls = stage.scrollWidth > stage.clientWidth;
        for (const [name, value] of [['tabindex', '0'], ['role', 'region'], ['aria-label', 'Larger screenshot']]) {
          if (scrolls) stage.setAttribute(name, value); else stage.removeAttribute(name);
        }
        stage.scrollTo(0, 0);
      };
      const expand = document.createElement('button');
      expand.type = 'button';
      expand.className = 'admin-shot-button blog-inline-expand';
      expand.innerHTML = '<svg width="13" height="13" viewBox="0 0 14 14" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M8.5 1H13v4.5M13 1 8.5 5.5M5.5 13H1V8.5M1 13l4.5-4.5"/></svg>Expand';
      expand.setAttribute('aria-label', figure.dataset.name ? `Expand the screenshot: ${figure.dataset.name}` : 'Expand the screenshot');
      expand.addEventListener('click', open);
      let notes = figure.querySelector('figcaption');
      if (!notes) {
        notes = document.createElement('figcaption');
        figure.append(notes);
      }
      notes.append(expand);
      if (!figure.hasAttribute('data-preview')) {
        frame.classList.add('expands');
        frame.addEventListener('click', open);
      }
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
  const picker = document.querySelector('.docs-frontend');
  if (variants.length || picker) {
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

    const tabs = document.querySelectorAll('.variant-tabs button, .docs-frontend button');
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
      // Kept even when it's already on view: the docs' front page and the guides have different defaults.
      store(frontEnd);
      if (frontEnd === html.dataset.frontend) return;
      if (tab.closest('.docs-frontend')) {
        // The navigation's picker: the line being read stays where it is, though the text above it changes.
        const reading = [...document.querySelectorAll('.docs-main .prose > :not(.variant)')].find((block) => block.getBoundingClientRect().bottom > 0);
        const top = reading?.getBoundingClientRect().top;
        showFrontEnd(frontEnd);
        if (reading && scrollY > 0) window.scrollBy({ top: reading.getBoundingClientRect().top - top, behavior: 'instant' });
        return;
      }
      const members = setOf.get(tab.closest('.variant'));
      const before = tab.closest('.variant').getBoundingClientRect().top;
      showFrontEnd(frontEnd);
      // The set's variant for the new front end now holds the tabs; keep them, and the focus, where the old ones were.
      const shown = members.find((member) => covers(member, frontEnd));
      if (shown) {
        window.scrollBy(0, shown.getBoundingClientRect().top - before);
        shown.querySelector(`.variant-tabs [data-frontend="${frontEnd}"]`).focus({ preventScroll: true });
      }
    }));
  }

  // A link to a section that is on another page now (Components/Docs/MovedSectionsView.razor): follow it there. A redirect
  // can't, since the browser doesn't send the part after the #.
  const movedSections = document.querySelector('template[data-moved-sections]');
  if (movedSections) {
    const follow = () => {
      let anchor = location.hash.slice(1);
      try { anchor = decodeURIComponent(anchor); } catch (e) {}
      if (!anchor || document.getElementById(anchor)) return;
      const moved = [...movedSections.content.querySelectorAll('a')].find((link) => link.dataset.from === anchor);
      if (moved) location.replace(moved.getAttribute('href'));
    };
    follow();
    window.addEventListener('hashchange', follow);
  }

  // The quickstart's commands (Templates/DocsIndexTemplate.razor) get a button that copies them, where the browser allows
  // it. The button is in the markup hidden, so its space is already reserved and showing it doesn't move the page.
  if (navigator.clipboard) {
    document.querySelectorAll('.code-block .code-copy').forEach((copy) => {
      const block = copy.closest('.code-block');
      copy.hidden = false;
      copy.setAttribute('aria-live', 'polite');
      copy.addEventListener('click', async () => {
        try { await navigator.clipboard.writeText(block.querySelector('pre').textContent.trim()); copy.textContent = 'Copied'; }
        catch (e) { copy.textContent = 'Not copied'; }
        setTimeout(() => { copy.textContent = 'Copy'; }, 1600);
      });
    });
  }

  // A code window (Components/Docs/CodeWindow.razor): its file names are tabs, with the arrow keys,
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
