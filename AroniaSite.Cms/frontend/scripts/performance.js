(function () {
  // The performance page's choices (Components/Sections/Benchmark*.razor): the storage, for every section at once, the
  // moment of the memory drawing, the release of the tasks, and a chart's value under the pointer. Bars run at real speed.
  const sections = [...document.querySelectorAll('.bench')];
  if (!sections.length) return;
  const read = (root, selector) => JSON.parse(root.querySelector(selector)?.textContent ?? 'null');
  const still = window.matchMedia('(prefers-reduced-motion: reduce)');

  let storage = 'postgres';
  const onStorage = [];
  const storages = document.querySelectorAll('[data-storage-choice]');
  storages.forEach((button) => button.addEventListener('click', () => {
    storage = button.dataset.storageChoice;
    const top = button.getBoundingClientRect().top;
    sections.forEach((s) => { s.dataset.storage = storage; });
    storages.forEach((b) => b.setAttribute('aria-pressed', String(b.dataset.storageChoice === storage)));
    onStorage.forEach((show) => show());
    // The sections above change height with it: keep the pressed button where it was.
    window.scrollBy({ top: button.getBoundingClientRect().top - top, behavior: 'instant' });
  }));

  for (const section of sections) {
    const moments = section.querySelectorAll('[data-moment-choice]');
    moments.forEach((button) => button.addEventListener('click', () => {
      section.dataset.moment = button.dataset.momentChoice;
      moments.forEach((b) => b.setAttribute('aria-pressed', String(b === button)));
    }));
    const data = read(section, '[data-bench-times]');
    if (data) tasksOf(section, data);
  }

  function tasksOf(section, data) {
    const tasks = [...section.querySelectorAll('.bench-task')];
    const fills = new Map(tasks.map((task) => [task, task.querySelector('.bench-fill')]));
    const range = section.querySelector('.bench-release input');
    const output = section.querySelector('.bench-release output');
    const timeOf = (task) => data.times[storage][task.dataset.task][range.value];
    const show = () => {
      range.min = data.releases.findIndex((_, i) => Object.values(data.times[storage]).some((times) => times[i]));
      output.textContent = data.releases[range.value];
      range.setAttribute('aria-valuetext', output.textContent);
      for (const task of tasks) {
        const time = timeOf(task);
        task.toggleAttribute('data-none', !time);
        fills.get(task).style.width = `${Math.min(100, ((time?.[0] ?? 0) / task.dataset.scale) * 100)}%`;
        task.querySelector('.bench-value').textContent = time?.[1] ?? '–';
        // A bar under way was going at the time it had before.
        fills.get(task).getAnimations().forEach((a) => a.cancel());
      }
    };
    onStorage.push(show);
    range.addEventListener('input', show);
    // Fills the bar in the task's time, or shows it whole after it where motion is reduced. False when it was cut short.
    const run = (task) => {
      const time = timeOf(task);
      if (!time) return Promise.resolve(true);
      const frames = still.matches ? [{ opacity: 0 }, { opacity: 0 }] : [{ transform: 'scaleX(0)' }, { transform: 'scaleX(1)' }];
      return fills.get(task).animate(frames, { duration: time[0], easing: 'linear' }).finished.then(() => true, () => false);
    };
    tasks.forEach((task) => task.addEventListener('click', () => run(task)));
    let running = false;
    section.querySelector('[data-run-all]').addEventListener('click', async () => {
      if (running) return;
      running = true;
      fills.forEach((fill) => { fill.style.opacity = 0; });
      for (const task of tasks) {
        fills.get(task).style.opacity = '';
        while (!(await run(task)));
      }
      running = false;
    });
  }

  // The same release in every chart, as the pointer moves over one.
  const releases = read(document, '[data-bench-releases]') ?? [];
  const charts = [...document.querySelectorAll('.bench-chart')].map((chart) => {
    const svg = chart.querySelector('svg');
    const points = JSON.parse(svg.dataset.points);
    const [value, note] = chart.querySelector('.bench-now').children;
    return { svg, points, value, note, since: note.textContent, last: points.findLast(Boolean), dot: svg.querySelector('circle'), cross: svg.querySelector('.bench-cross') };
  });
  const point = (at) => {
    for (const c of charts) {
      const p = at === null ? c.last : c.points[at];
      c.value.textContent = p?.[2] ?? '–';
      c.note.textContent = at === null ? c.since : p ? `in ${releases[at]}` : `not in ${releases[at]}`;
      c.dot.setAttribute('visibility', p ? 'visible' : 'hidden');
      c.cross.setAttribute('visibility', p && at !== null ? 'visible' : 'hidden');
      if (!p) continue;
      c.dot.setAttribute('cx', p[0]);
      c.dot.setAttribute('cy', p[1]);
      c.cross.setAttribute('transform', `translate(${p[0]} 0)`);
    }
  };
  for (const { svg } of charts) {
    const move = (e) => {
      const box = svg.getBoundingClientRect();
      point(Math.max(0, Math.min(releases.length - 1, Math.round(((e.clientX - box.left) / box.width) * (releases.length - 1)))));
    };
    svg.addEventListener('pointermove', move);
    svg.addEventListener('pointerdown', move);
    svg.addEventListener('pointerleave', () => point(null));
  }
})();
