(function () {
  const still = new URLSearchParams(location.search).has('still') || matchMedia('(prefers-reduced-motion: reduce)').matches;
  const berry = AroniaWheel.logo('berry');
  AroniaWheel.init(document.querySelector('[data-switcher]'), {
    onChange(role, i, step) { if (berry && step) berry.nudge(step * 0.35, 0); }
  });

  const win = document.querySelector('[data-window]');
  const panes = win.querySelector('.panes');
  const site = win.querySelector('.pane.site');
  const nowEl = win.querySelector('[data-now]');
  const toastText = win.querySelector('[data-toast]');
  const cur = (k) => win.querySelector(`[data-cursor="${k}"]`);
  const q = (s) => site.querySelector(s);
  const NB = { journal: 'Journal', guides: 'Guider', events: 'Arrangementer', title: 'En helg i Bergen', summary: 'Tre dager, to fjell og fisketorget, uansett vær.', upcoming: 'Kommende arrangementer', e1: 'Fisketorget i soloppgang', e2: 'Soloppgangstur på Fløyen', e3: 'Bryggen etter mørkets frembrudd' };
  const EN = {}; site.querySelectorAll('[data-t]').forEach((e) => { EN[e.dataset.t] = e.textContent; });

  // Point a cursor at an element inside the window (works at any size: positions come from the layout, not from fixed coordinates).
  function point(k, target, fx, fy) {
    const c = cur(k), p = panes.getBoundingClientRect(), r = (typeof target === 'string' ? q(target) : target).getBoundingClientRect();
    const x = r.left - p.left + r.width * (fx ?? .5);
    c.style.transform = `translate(${x}px, ${r.top - p.top + r.height * (fy ?? .6)}px)`;
    c.classList.toggle('flip', x > p.width - 150);
    c.classList.add('on');
  }
  function park(k, fx, fy) { const c = cur(k), p = panes.getBoundingClientRect(); c.style.transform = `translate(${p.width * fx}px, ${p.height * fy}px)`; c.classList.add('on'); }
  const click = (k) => { const c = cur(k); c.classList.remove('click'); void c.offsetWidth; c.classList.add('click'); };
  const say = (t) => { nowEl.textContent = t; };
  function lang(l) { site.dataset.lang = l; site.querySelectorAll('[data-t]').forEach((e) => { e.textContent = (l === 'nb' ? NB : EN)[e.dataset.t]; }); }

  function reset() {
    site.classList.remove('has-nav', 'has-events', 'has-toast', 'published'); lang('en');
    toastText.textContent = '14 changes ready for review';
    park('dev', .18, .9); park('tr', .55, .95); park('me', .92, .35);
  }
  const SCRIPT = [
    [600, () => { say('agent · developer is adding an Events section'); point('dev', '.s-nav [data-new="nav"]', .5, .9); }],
    [900, () => { click('dev'); site.classList.add('has-nav'); }],
    [1100, () => { point('dev', '.s-events', .3, .5); }],
    [700, () => { click('dev'); site.classList.add('has-events'); }],
    [1600, () => { say('agent · translator is translating the page into Norwegian'); point('tr', '[data-target="lang"]', .78, .7); }],
    [900, () => { click('tr'); lang('nb'); }],
    [1800, () => { say('Ingrid is reviewing the changeset'); site.classList.add('has-toast'); point('me', '[data-target="publish"]', .45, .65); }],
    [1300, () => { click('me'); site.classList.add('published'); toastText.textContent = 'Published, 14 changes'; say('Ingrid published it: the site has an Events section, in English and Norwegian.'); }],
    [3600, () => { reset(); }]
  ];
  let i = 0, timer = 0, playing = true;
  function run() {
    clearTimeout(timer);
    if (!playing || win.dataset.view !== 'site') return;
    const [wait, fn] = SCRIPT[i];
    timer = setTimeout(() => { fn(); i = (i + 1) % SCRIPT.length; run(); }, wait);
  }
  reset();
  if (still) {
    // the finished state, for screenshots and reduced motion
    site.classList.add('has-nav', 'has-events', 'has-toast'); lang('nb');
    win.classList.add('is-still');
    const settle = () => { point('dev', '.s-events', .3, .5); point('tr', '[data-target="lang"]', .78, .7); point('me', '[data-target="publish"]', .45, .65); };
    settle(); setTimeout(settle, 700); document.fonts?.ready.then(settle); addEventListener('load', settle);
    say('Two agents added an Events section and translated it; Ingrid reviews before it goes live.');
  } else run();
  if ('IntersectionObserver' in window) new IntersectionObserver((e) => { playing = e[0].isIntersecting; run(); }).observe(win);
  addEventListener('resize', () => { if (still) setTimeout(() => dispatchEvent(new Event('load')), 50); });

  // Site / Under the hood: the same work, as the visitor sees it or as operations.
  const tabs = [...win.querySelectorAll('[data-v]')];
  function view(v, focus) {
    win.dataset.view = v;
    tabs.forEach((t) => { const on = t.dataset.v === v; t.setAttribute('aria-selected', on); t.tabIndex = on ? 0 : -1; if (on && focus) t.focus(); });
    win.querySelector('#pane-site').hidden = v !== 'site';
    win.querySelector('#pane-hood').hidden = v !== 'hood';
    win.querySelectorAll('.cursor').forEach((c) => { c.hidden = v !== 'site'; });
    say(v === 'hood' ? 'The same work as operations: the CLI, MCP tools and the admin all go through one catalog.' : 'Two agents and an editor working on a demonstration site.');
    run();
  }
  tabs.forEach((t) => {
    t.addEventListener('click', () => view(t.dataset.v));
    t.addEventListener('keydown', (e) => { if (e.key === 'ArrowRight' || e.key === 'ArrowLeft') { e.preventDefault(); view(t.dataset.v === 'site' ? 'hood' : 'site', true); } });
  });
})();
