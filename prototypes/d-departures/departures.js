(function () {
  // ?still settles every flap at once (for screenshots); reduced motion does the same.
  const reduce = matchMedia('(prefers-reduced-motion: reduce)').matches || new URLSearchParams(location.search).has('still');
  const berry = AroniaWheel.logo('berry');
  AroniaWheel.init(document.querySelector('[data-switcher]'), {
    onChange(role, i, step) { if (berry && step) berry.nudge(step * 0.35, 0); }
  });

  // ---- Split flaps: every character is its own cell; a change riffles through a few letters and lands. ----
  const RIFFLE = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789';
  function cells(el, width) {
    el.innerHTML = '';
    for (let i = 0; i < width; i++) { const c = document.createElement('span'); c.className = 'flap'; c.innerHTML = '<b> </b>'; el.appendChild(c); }
    return [...el.children];
  }
  function show(cell, ch) {
    const b = cell.firstChild;
    b.textContent = ch === ' ' ? ' ' : ch;
    if (reduce) return;
    cell.classList.remove('flip'); void cell.offsetWidth; cell.classList.add('flip');
  }
  function set(run, text, opts) {
    opts = opts || {};
    const t = text.padEnd(run.length).slice(0, run.length);
    run.forEach((cell, i) => {
      const target = t[i];
      if (cell.dataset.ch === target) return;
      cell.dataset.ch = target;
      if (reduce) { show(cell, target); return; }
      // a short riffle, staggered left to right like a real board
      const n = opts.riffle ?? 3 + (i % 3);
      let k = 0;
      setTimeout(function tick() {
        if (cell.dataset.ch !== target) return; // a newer change took over
        if (k++ < n && target !== ' ') { show(cell, RIFFLE[(Math.random() * RIFFLE.length) | 0]); setTimeout(tick, 62); }
        else show(cell, target);
      }, i * 28);
    });
  }

  // ---- The board: five changesets on a demonstration site, advancing one status at a time. ----
  const COLS = [['time', 5], ['name', 19], ['by', 15], ['n', 3], ['status', 9]];
  const START = [
    { time: '08:52', name: 'Spring issue', by: 'Ingrid B.', n: '14', status: 'Published' },
    { time: '09:12', name: 'Price corrections', by: 'agent catalog', n: '212', status: 'Scheduled' },
    { time: '09:30', name: 'Bergen guide (nb)', by: 'agent translate', n: '9', status: 'In review' },
    { time: '09:38', name: 'Summer menu', by: 'Marius L.', n: '6', status: 'Draft' },
    { time: '09:41', name: 'Broken links', by: 'agent linkcheck', n: '31', status: 'Draft' }
  ];
  // [row, status] in order; each step stamps the current minute on the row, so every change is acknowledged with its time.
  const SCRIPT = [[2, 'Approved'], [2, 'Published'], [4, 'In review'], [3, 'In review'], [1, 'Published'], [4, 'Approved'], [3, 'Approved'], [4, 'Published'], [3, 'Published']];
  const KIND = { 'In review': 'review', 'Published': 'live' };

  const rowsEl = document.querySelector('[data-rows]');
  const clockEl = document.querySelector('[data-clock]');
  const rows = START.map(() => {
    const r = document.createElement('div'); r.className = 'board-row'; r.setAttribute('role', 'row');
    const out = { el: r, runs: {}, text: {} };
    COLS.forEach(([key, w]) => {
      const cellEl = document.createElement('span'); cellEl.className = 'c-' + key; cellEl.setAttribute('role', 'cell');
      const label = document.createElement('span'); label.className = 'vh';
      const run = document.createElement('span'); run.className = 'run'; run.setAttribute('aria-hidden', 'true');
      cellEl.append(label, run); r.appendChild(cellEl);
      out.runs[key] = cells(run, w); out.text[key] = label;
    });
    rowsEl.appendChild(r);
    return out;
  });
  function put(row, data, opts) {
    Object.keys(data).forEach((k) => { set(row.runs[k], data[k], opts); row.text[k].textContent = data[k]; });
    if (data.status !== undefined) row.el.dataset.kind = KIND[data.status] || '';
  }

  let minute = 9 * 60 + 41, step = 0, timer = 0, visible = true;
  const hhmm = (m) => String(Math.floor(m / 60) % 24).padStart(2, '0') + ':' + String(m % 60).padStart(2, '0');
  function reset() {
    minute = 9 * 60 + 41; step = 0;
    rows.forEach((r, i) => setTimeout(() => put(r, START[i], { riffle: 6 }), i * 160));
    clockEl.textContent = hhmm(minute);
  }
  function advance() {
    if (step >= SCRIPT.length) { reset(); return; }
    const [i, status] = SCRIPT[step++];
    minute += 1 + (step % 3);
    clockEl.textContent = hhmm(minute);
    put(rows[i], { time: hhmm(minute), status });
  }
  function loop() { clearTimeout(timer); if (!visible || document.hidden) return; timer = setTimeout(() => { advance(); loop(); }, 2600); }
  reset();
  if ('IntersectionObserver' in window) {
    new IntersectionObserver((e) => { visible = e[0].isIntersecting; loop(); }).observe(document.querySelector('.board'));
  }
  document.addEventListener('visibilitychange', loop);
  loop();

  // ---- The measured numbers land on flaps once, when they come into view. ----
  const nums = [...document.querySelectorAll('.flapnum')];
  nums.forEach((el) => { el._run = cells(el, el.dataset.num.length); set(el._run, el.dataset.num.replace(/\d/g, '0'), { riffle: 0 }); });
  const land = (el) => { if (el._done) return; el._done = true; set(el._run, el.dataset.num, { riffle: 8 }); };
  if ('IntersectionObserver' in window && !reduce) {
    const io = new IntersectionObserver((es) => es.forEach((e) => { if (e.isIntersecting) { land(e.target); io.unobserve(e.target); } }), { threshold: 0.6 });
    nums.forEach((el) => io.observe(el));
  } else nums.forEach(land);
})();
