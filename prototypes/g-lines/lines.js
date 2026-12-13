(function () {
  const still = new URLSearchParams(location.search).has('still') || matchMedia('(prefers-reduced-motion: reduce)').matches;
  const berry = AroniaWheel.logo('berry');
  const stage = document.querySelector('[data-map]');
  const svg = stage.querySelector('svg');
  const now = stage.querySelector('[data-now]');
  const NS = 'http://www.w3.org/2000/svg';
  const el = (name, attrs, parent) => { const e = document.createElementNS(NS, name); for (const k in attrs) e.setAttribute(k, attrs[k]); (parent || svg).appendChild(e); return e; };

  const LINES = {
    build: { name: 'Build', stations: ['Model content', 'Plan the schema', 'Generate types', 'Build pages'] },
    write: { name: 'Write', stations: ['Draft', 'Translate', 'Add images', 'Fix links'] },
    run: { name: 'Run', stations: ['Schedule', 'Redirect old URLs', 'Optimise media', 'Sync environments'] }
  };
  // One request, followed through the system: each step is an agent (or a person) at a station.
  const STEPS = [
    ['build', 0, 'agent · developer', 'Adds an Event content type'],
    ['build', 1, 'agent · developer', 'Plans the schema change'],
    ['write', 0, 'agent · writer', 'Drafts three event pages'],
    ['build', 3, 'agent · developer', 'Builds the events page'],
    ['write', 1, 'agent · translator', 'Translates them into Norwegian'],
    ['run', 1, 'agent · operations', 'Redirects /whats-on to /events'],
    ['review', 0, 'Ingrid, editor', 'Reviews the changeset: 14 changes'],
    ['live', 0, 'Live site', 'Published at 09:42']
  ];

  // Two drawings of the same map: wide (lines run left to right and meet) and tall (three tracks run down to review).
  function geometry(tall, mid) {
    if (!tall) {
      const g = {
        vb: [1200, 730], r: 28,
        lines: {
          build: { pts: [[0, 450], [744, 450], [848, 554], [960, 554]], xs: [170, 340, 510, 680], label: 'below', nameY: 430 },
          write: { pts: [[0, 570], [960, 570]], xs: [220, 390, 560, 730], label: 'above', nameY: 550 },
          run: { pts: [[0, 690], [744, 690], [848, 586], [960, 586]], xs: [170, 340, 510, 680], label: 'below', nameY: 670 }
        },
        publish: [[960, 570], [1040, 570], [1160, 450], [1160, 130]],
        hub: { x: 960, y: 570, w: 30, h: 66, label: [990, 630, 'start'], text: 'Review' },
        end: { x: 1160, y: 122, label: [1140, 127, 'end'], text: 'Live site' }
      };
      // between desktop and phone the copy sits above the map, so the map loses its empty top and the publish line is short
      if (mid) { g.publish = [[960, 570], [1040, 570], [1160, 450], [1160, 404]]; g.end = { x: 1160, y: 396, label: [1140, 401, 'end'], text: 'Live site' }; g.vbY = 370; g.vb = [1200, 360]; }
      return g;
    }
    // tall: stations interleaved down the page, labels to the right
    const order = [['build', 0], ['build', 1], ['write', 0], ['build', 2], ['write', 1], ['build', 3], ['write', 2], ['run', 0], ['write', 3], ['run', 1], ['run', 2], ['run', 3]];
    const ys = { build: [], write: [], run: [] };
    order.forEach(([l, i], k) => { ys[l][i] = 34 + k * 50; });
    return {
      vb: [360, 790], r: 0, tall: true,
      lines: {
        build: { pts: [[28, 0], [28, 690]], ys: ys.build, x: 28 },
        write: { pts: [[50, 0], [50, 690]], ys: ys.write, x: 50 },
        run: { pts: [[72, 0], [72, 690]], ys: ys.run, x: 72 }
      },
      publish: [[50, 690], [50, 772]],
      hub: { x: 50, y: 690, w: 72, h: 28, label: [104, 695, 'start'], text: 'Review' },
      end: { x: 50, y: 772, label: [104, 777, 'start'], text: 'Live site' }
    };
  }

  // A path through points, every bend on the same radius.
  function pathD(pts, r) {
    let d = `M${pts[0][0]} ${pts[0][1]}`;
    for (let i = 1; i < pts.length; i++) {
      const [x, y] = pts[i];
      if (r && i < pts.length - 1) {
        const [px, py] = pts[i - 1], [nx, ny] = pts[i + 1];
        const l1 = Math.hypot(x - px, y - py), l2 = Math.hypot(nx - x, ny - y);
        const a = [x - (x - px) / l1 * r, y - (y - py) / l1 * r], b = [x + (nx - x) / l2 * r, y + (ny - y) / l2 * r];
        d += ` L${a[0]} ${a[1]} Q${x} ${y} ${b[0]} ${b[1]}`;
      } else d += ` L${x} ${y}`;
    }
    return d;
  }
  // distance along a path to the point nearest (x, y)
  function along(path, x, y) {
    const len = path.getTotalLength(); let best = 0, bd = Infinity;
    for (let s = 0; s <= len; s += 2) { const p = path.getPointAtLength(s); const d = (p.x - x) ** 2 + (p.y - y) ** 2; if (d < bd) { bd = d; best = s; } }
    return best;
  }

  let G, paths = {}, trains = {}, labels = {}, stops = {}, pulse, hubEl, endEl;
  function draw() {
    const tall = matchMedia('(max-width: 760px)').matches, mid = !tall && matchMedia('(max-width: 1120px)').matches;
    G = geometry(tall, mid);
    svg.innerHTML = '';
    svg.setAttribute('viewBox', `0 ${G.vbY || 0} ${G.vb[0]} ${G.vb[1]}`);
    stage.style.aspectRatio = `${G.vb[0]} / ${G.vb[1]}`;
    stage.classList.toggle('tall', !!tall); stage.classList.toggle('mid', !!mid);
    paths = {}; trains = {}; labels = {}; stops = {};
    const pub = el('path', { d: pathD(G.publish, G.r), class: 'track publish' });
    for (const key in LINES) {
      const g = el('g', { class: 'line l-' + key });
      const L = G.lines[key];
      paths[key] = el('path', { d: pathD(L.pts, G.r), class: 'track' }, g);
      labels[key] = []; stops[key] = [];
      LINES[key].stations.forEach((name, i) => {
        let x, y, tx, ty, anchor = 'middle';
        if (tall) { x = L.x; y = L.ys[i]; tx = 104; ty = y + 5; anchor = 'start'; el('path', { d: `M${x} ${y} H${x + 9}`, class: 'tick' }, g); el('circle', { cx: 92, cy: y, r: 4, class: 'dot' }, g); }
        else { x = L.xs[i]; y = L.pts[0][1]; const up = L.label === 'above'; tx = x; ty = up ? y - 20 : y + 32; el('path', { d: `M${x} ${y} V${y + (up ? -9 : 9)}`, class: 'tick' }, g); }
        const t = el('text', { x: tx, y: ty, 'text-anchor': anchor, class: 'stn' }, g); t.textContent = name;
        labels[key].push(t); stops[key].push(along(paths[key], x, y));
      });
      if (!tall) { const n = el('text', { x: 0, y: L.nameY, class: 'name' }, g); n.textContent = LINES[key].name; }
      const tr = el('g', { class: 'train' }, g);
      el('rect', { x: -15, y: -8, width: 30, height: 16, rx: 8 }, tr);
      trains[key] = { g: tr, at: 0 };
      place(key, 0);
    }
    hubEl = el('g', { class: 'hub' });
    el('rect', { x: G.hub.x - G.hub.w / 2, y: G.hub.y - G.hub.h / 2, width: G.hub.w, height: G.hub.h, rx: Math.min(G.hub.w, G.hub.h) / 2 }, hubEl);
    const ht = el('text', { x: G.hub.label[0], y: G.hub.label[1], 'text-anchor': G.hub.label[2], class: 'stn big' }, hubEl); ht.textContent = G.hub.text;
    endEl = el('g', { class: 'end' });
    el('circle', { cx: G.end.x, cy: G.end.y, r: 12 }, endEl);
    const et = el('text', { x: G.end.label[0], y: G.end.label[1], 'text-anchor': G.end.label[2], class: 'stn big' }, endEl); et.textContent = G.end.text;
    pulse = { path: pub, dot: el('circle', { r: 7, class: 'pulse' }) };
    pulse.dot.style.opacity = 0;
  }
  function place(key, s) {
    const p = paths[key].getPointAtLength(s);
    trains[key].g.setAttribute('transform', `translate(${p.x} ${p.y})${G.tall ? ' rotate(90)' : ''}`);
    trains[key].at = s;
  }
  function travel(key, to, ms) {
    const from = trains[key].at;
    if (still || from === to) { place(key, to); return; }
    const t0 = performance.now();
    (function f(t) { const k = Math.min(1, (t - t0) / ms), e = 1 - Math.pow(1 - k, 3); place(key, from + (to - from) * e); if (k < 1) requestAnimationFrame(f); })(t0);
  }

  let step = -1, timer = 0;
  function show(i) {
    const [line, idx, who, what] = STEPS[i];
    stage.dataset.active = line;
    svg.querySelectorAll('.stn.on').forEach((t) => t.classList.remove('on'));
    if (LINES[line]) { travel(line, stops[line][idx], 900); labels[line][idx].classList.add('on'); }
    if (line === 'live' && !still) {
      const len = pulse.path.getTotalLength(), t0 = performance.now(); pulse.dot.style.opacity = 1;
      (function f(t) { const k = Math.min(1, (t - t0) / 1100), p = pulse.path.getPointAtLength(len * (1 - Math.pow(1 - k, 2))); pulse.dot.setAttribute('cx', p.x); pulse.dot.setAttribute('cy', p.y); if (k < 1) requestAnimationFrame(f); else pulse.dot.style.opacity = 0; })(t0);
    }
    now.dataset.line = line;
    now.querySelector('[data-who]').textContent = who;
    now.querySelector('[data-what]').textContent = what;
    now.classList.remove('in'); void now.offsetWidth; now.classList.add('in');
  }
  function next() {
    step = (step + 1) % STEPS.length;
    if (step === 0) for (const k in trains) place(k, 0);
    show(step);
    clearTimeout(timer);
    if (!still) timer = setTimeout(next, step === STEPS.length - 1 ? 3600 : 2600);
  }
  draw();
  if (still) { step = 3; for (const k in trains) place(k, stops[k][k === 'build' ? 3 : 1] || 0); show(4); }
  else next();
  ['(max-width: 760px)', '(max-width: 1120px)'].forEach((q) => matchMedia(q).addEventListener('change', () => { draw(); if (step >= 0) show(step); }));

  // The role picker lights that role's line: developers build, editors write, agents ride all three.
  const FOCUS = { editor: 'write', developer: 'build', agent: 'all' };
  AroniaWheel.init(document.querySelector('[data-switcher]'), {
    onChange(role, i, step) { if (!step) return; stage.dataset.focus = FOCUS[role]; if (berry) berry.nudge(step * 0.35, 0); }
  });
})();
