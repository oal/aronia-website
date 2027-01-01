(function () {
  // The performance page's charts (Components/Sections/BenchmarksView.razor): one a section, which shows the benchmark chosen in the
  // list beside it, with notes at the releases that changed it. The storage is the one choice that counts for every section. A chart
  // answers only to its own pointer: nothing else on the page moves with it.
  const sections = [...document.querySelectorAll('.bench')];
  if (!sections.length) return;
  const FORMAT = {
    // As ReleaseResults.Time and Measure.Show write them.
    time: (v) => v >= 9950 ? `${Math.round(v / 1000)} s` : v >= 999.5 ? `${(v / 1000).toFixed(1)} s` : v >= 9.95 ? `${Math.round(v)} ms` : `${v.toFixed(1)} ms`,
    count: (v) => `${Math.round(v)}`,
    megabytes: (v) => `${Math.round(v)} MB`,
  };
  const NS = 'http://www.w3.org/2000/svg';
  const draw = (parent, name, attributes, text) => {
    const el = document.createElementNS(NS, name);
    for (const [key, value] of Object.entries(attributes)) el.setAttribute(key, value);
    if (text !== undefined) el.textContent = text;
    parent.append(el);
    return el;
  };
  const add = (parent, name, className, text) => {
    const el = document.createElement(name);
    if (className) el.className = className;
    if (text !== undefined) el.textContent = text;
    parent.append(el);
    return el;
  };
  /** The round number an axis of four steps ends at. */
  const axisEnd = (top) => { const p = 10 ** Math.floor(Math.log10(top)); return [1, 1.2, 1.6, 2, 2.4, 3.2, 4, 6, 8, 10].find((s) => s * p >= top) * p; };
  const AXIS = 58, FOOT = 34, EDGE = 10;

  let storage = 'postgres';
  const all = [];
  const buttons = document.querySelectorAll('[data-storage-choice]');
  buttons.forEach((button) => button.addEventListener('click', () => {
    storage = button.dataset.storageChoice;
    buttons.forEach((b) => b.setAttribute('aria-pressed', String(b.dataset.storageChoice === storage)));
    sections.forEach((s) => { s.dataset.storage = storage; });
    all.forEach((show) => show());
  }));

  /**
   * Places notes over their releases: each beside the line down to its point, to the right or left of it, in as few rows as it takes
   * for no text to meet another text or another note's line. Null when there is no room.
   */
  function place(notes, left, right, most) {
    let best = null;
    const tried = notes.length ? 2 * most : 1;
    for (let n = 0; n < tried ** notes.length; n++) {
      let rest = n;
      const spots = notes.map(({ x, w }) => {
        const at = rest % tried; rest = Math.floor(rest / tried);
        const flip = at % 2 === 1;
        return { x, row: at >> 1, flip, from: flip ? x - w : x, to: flip ? x : x + w };
      });
      if (spots.some((s) => s.from < left || s.to > right)) continue;
      if (spots.some((a, i) => spots.some((b, j) => i !== j && ((a.row === b.row && a.from < b.to + 8 && b.from < a.to + 8) || (b.row <= a.row && b.x > a.from - 6 && b.x < a.to + 6))))) continue;
      const cost = Math.max(...spots.map((s) => s.row), 0) * 100 + spots.reduce((sum, s) => sum + s.row * 10 + s.flip, 0);
      if (!best || cost < best.cost) best = { cost, spots };
    }
    return best?.spots ?? null;
  }

  for (const section of sections) {
    const { releases, measures, database, changes } = JSON.parse(section.querySelector('[data-bench]').textContent);
    const host = section.querySelector('.bench-chart');
    const last = releases.length - 1;
    let measure = measures[0];

    const show = () => {
      const width = host.clientWidth, height = host.clientHeight;
      if (!width) return;
      const values = measure.values[storage], first = values.findIndex((v) => v !== null), format = FORMAT[measure.unit];
      host.replaceChildren();
      section.querySelector('.bench-numbered')?.remove();
      host.onpointermove = host.onpointerdown = host.onpointerleave = null;
      if (first < 0) { add(host, 'p', 'bench-none', 'Not measured with this storage.'); return; }

      const notes = changes.filter((c) => c.measure === measure.key && (!c.storage || c.storage === storage))
        .map((c) => ({ ...c, at: releases.indexOf(c.release) })).filter((c) => c.at > first && values[c.at] !== null).sort((a, b) => a.at - b.at);
      const limit = database ? (storage === 'postgres' ? 1024 : 384) : 0;
      const step = (width - AXIS - EDGE) / (last - first + (database ? 1 : 0));
      const x = (i) => AXIS + (i - first + (database ? .5 : 0)) * step;

      // The notes first: how much room they take decides where the chart starts.
      const texts = notes.map((note) => {
        const p = add(host, 'p', 'bench-change', note.text);
        add(p, 'span', '', note.release);
        return p;
      });
      const sizes = texts.map((p) => p.getBoundingClientRect());
      const row = Math.max(0, ...sizes.map((s) => s.height)) + 12;
      const spots = width < 480 ? null : place(notes.map((n, i) => ({ x: x(n.at), w: sizes[i].width })), 0, width, database ? 1 : 3);
      const rows = spots && notes.length ? Math.max(...spots.map((s) => s.row)) + 1 : 0;
      const top = database ? 30 : rows ? rows * row + 6 : notes.length ? 30 : 14;
      if (!spots) texts.forEach((p) => p.remove());

      const end = limit || axisEnd(Math.max(...values.filter((v) => v !== null)) * 1.02);
      const y = (v) => top + (1 - v / end) * (height - top - FOOT);
      const from = values[first], svg = draw(host, 'svg', { width, height, role: 'img', 'aria-label': `${measure.name}: ${format(from)} in ${releases[first]}, ${format(values[last])} in ${releases[last]}` });
      if (spots) host.append(...texts);

      for (const tick of limit ? [0, .25, .5, .75].map((s) => s * (storage === 'postgres' ? 1024 : 512)).filter((t) => t < limit) : [0, .25, .5, .75, 1].map((s) => s * end)) {
        draw(svg, 'path', { class: 'bench-grid', d: `M${AXIS} ${y(tick)}H${width - EDGE}` });
        draw(svg, 'text', { x: AXIS - 12, y: y(tick) + 4, 'text-anchor': 'end' }, tick ? format(tick).replace('.0 ', ' ') : '0');
      }
      const every = [1, 2, 3, 4, 6, 8].find((n) => n * step > 78) ?? 8;
      for (let i = last; i >= first; i -= every) {
        if (i === last || (x(i) > AXIS + 20 && width - EDGE - x(i) > 108)) draw(svg, 'text', { x: i === last ? width - EDGE : x(i), y: height - 9, 'text-anchor': i === last ? 'end' : 'middle' }, releases[i]);
      }

      const tall = (i) => values[i] + (limit && storage === 'postgres' ? database[i] : 0);
      let mark;
      if (limit) {
        draw(svg, 'path', { class: 'bench-limit', d: `M${AXIS} ${top}H${width - EDGE}` });
        draw(svg, 'text', { x: width - EDGE, y: top - 10, 'text-anchor': 'end' }, storage === 'postgres' ? 'Limit: 1 GB combined' : 'Limit: 384 MB');
        const band = draw(svg, 'rect', { class: 'bench-band', width: step, y: top, height: height - top - FOOT, visibility: 'hidden' });
        const thick = Math.min(24, step - 3);
        for (let i = first; i <= last; i++) {
          draw(svg, 'rect', { class: 'bench-aronia', x: x(i) - thick / 2, y: y(values[i]), width: thick, height: y(0) - y(values[i]) });
          if (tall(i) > values[i]) draw(svg, 'rect', { class: 'bench-postgres', x: x(i) - thick / 2, y: y(tall(i)), width: thick, height: y(values[i]) - y(tall(i)) - 2, rx: 2 });
        }
        mark = (i) => { band.setAttribute('visibility', i === null ? 'hidden' : 'visible'); if (i !== null) band.setAttribute('x', x(i) - step / 2); };
      } else {
        const line = 'M' + values.map((v, i) => v === null ? null : `${x(i).toFixed(1)} ${y(v).toFixed(1)}`).filter(Boolean).join('L');
        draw(svg, 'path', { class: 'bench-area', d: `${line}L${x(last)} ${y(0)}L${x(first)} ${y(0)}Z` });
        draw(svg, 'path', { class: 'bench-line', d: line });
        const cross = draw(svg, 'path', { class: 'bench-cross', d: `M0 ${top}V${y(0)}`, visibility: 'hidden' });
        const dot = draw(svg, 'circle', { class: 'bench-dot', r: 6, cx: x(last), cy: y(values[last]) });
        mark = (i) => {
          const j = i ?? last;
          dot.setAttribute('cx', x(j)); dot.setAttribute('cy', y(values[j]));
          cross.setAttribute('visibility', i === null ? 'hidden' : 'visible');
          if (i !== null) cross.setAttribute('transform', `translate(${x(i)} 0)`);
        };
      }

      notes.forEach((note, i) => {
        const point = y(tall(note.at)), spot = spots?.[i];
        if (spot) {
          const start = (database ? top + 10 : 2) + spot.row * row;
          svg.prepend(draw(svg, 'path', { class: 'bench-lead', d: `M${spot.x} ${start}V${point - (limit ? 4 : 9)}` }));
          texts[i].classList.toggle('flip', spot.flip);
          texts[i].style.transform = `translate(${spot.from}px, ${start}px)`;
        } else {
          // Beside the line, which most often comes down to the release from the left.
          const [dx, dy] = limit ? [0, -8] : note.at === last ? [0, 23] : [13, -9];
          draw(svg, 'text', { class: 'bench-number', x: x(note.at) + dx, y: point + dy, 'text-anchor': 'middle' }, String(i + 1));
        }
        if (!limit) draw(svg, 'circle', { class: 'bench-mark', r: 6, cx: x(note.at), cy: point });
      });
      // The latest release's dot and the pointer's stay over the notes' circles.
      if (!limit) svg.append(svg.querySelector('.bench-dot'));
      if (!spots && notes.length) {
        const list = document.createElement('ol');
        list.className = 'bench-numbered';
        for (const note of notes) add(add(list, 'li', '', `${note.text} `), 'span', '', note.release);
        host.after(list);
      }

      const tip = add(host, 'div', 'bench-tip');
      tip.setAttribute('aria-hidden', 'true');
      const hide = () => { tip.classList.remove('on'); mark(null); };
      host.onpointermove = host.onpointerdown = (e) => {
        const i = Math.max(first, Math.min(last, Math.round((e.clientX - host.getBoundingClientRect().left - x(first)) / step) + first));
        tip.replaceChildren();
        add(tip, 'b', '', format(values[i]));
        if (limit) {
          add(tip, 'span', '', 'Aronia');
          if (tall(i) > values[i]) { add(tip, 'b', '', format(database[i])); add(tip, 'span', '', 'PostgreSQL'); }
        }
        add(tip, 'span', limit ? 'bench-tip-release' : '', releases[i]);
        mark(i);
        tip.classList.add('on');
        const beside = x(i) + 14, over = beside + tip.offsetWidth > width;
        tip.style.transform = `translate(${over ? Math.max(0, x(i) - 14 - tip.offsetWidth) : beside}px, ${Math.max(0, y(tall(i)) - tip.offsetHeight - 10)}px)`;
      };
      // A finger leaves as soon as it lifts: its label stays until the next touch elsewhere.
      host.onpointerleave = (e) => { if (e.pointerType !== 'touch') hide(); };
      host.hideTip = hide;

      const now = section.querySelector('.bench-now');
      if (now) {
        now.querySelector('b').textContent = format(values[last]);
        now.querySelector('strong').textContent = measure.name;
        now.querySelector('span > span').textContent = `${format(from)} in ${releases[first]}`;
        section.querySelector('.bench-about').textContent = measure.about;
      }
    };

    const choices = section.querySelectorAll('[data-measure]');
    choices.forEach((button) => button.addEventListener('click', () => {
      measure = measures.find((m) => m.key === button.dataset.measure);
      choices.forEach((b) => b.setAttribute('aria-pressed', String(b === button)));
      show();
    }));
    all.push(show);
    let drawn = 0;
    new ResizeObserver(() => { if (host.clientWidth !== drawn) { drawn = host.clientWidth; show(); } }).observe(host);
    document.addEventListener('pointerdown', (e) => { if (!host.contains(e.target)) host.hideTip?.(); });
  }
  // The notes' sizes are only known in the page's own font.
  document.fonts?.ready.then(() => all.forEach((show) => show()));
})();
