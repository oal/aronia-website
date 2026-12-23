(function () {
  // The performance page's choices (Components/Sections/Benchmark*.razor): the storage, for every section at once, the
  // moment of the memory drawing, the release of the tasks, and a chart's value under the pointer. Bars run at real speed.
  const sections = [...document.querySelectorAll('.bench')];
  if (!sections.length) return;
  const read = (selector) => JSON.parse(document.querySelector(selector)?.textContent ?? 'null');
  const press = (buttons, chosen) => buttons.forEach((b) => b.setAttribute('aria-pressed', String(b === chosen || b.dataset.storageChoice === chosen)));

  const storages = document.querySelectorAll('[data-storage-choice]');
  let storage = 'postgres';
  let showTasks = () => {};
  storages.forEach((button) => button.addEventListener('click', () => {
    storage = button.dataset.storageChoice;
    const top = button.getBoundingClientRect().top;
    sections.forEach((s) => { s.dataset.storage = storage; });
    press(storages, storage);
    showTasks();
    // The sections above change height with it: keep the pressed button where it was.
    window.scrollBy({ top: button.getBoundingClientRect().top - top, behavior: 'instant' });
  }));

  document.querySelectorAll('[data-moment-choice]').forEach((button, _, all) => button.addEventListener('click', () => {
    button.closest('.bench').dataset.moment = button.dataset.momentChoice;
    press(all, button);
  }));

  const data = read('[data-bench-times]');
  if (data) {
    const tasks = [...document.querySelectorAll('.bench-task')];
    const range = document.querySelector('.bench-release input');
    const output = document.querySelector('.bench-release output');
    const timeOf = (task) => data.times[storage][task.dataset.task][range.value];
    showTasks = () => {
      const first = data.releases.findIndex((_, i) => Object.values(data.times[storage]).some((times) => times[i]));
      range.min = first;
      output.textContent = data.releases[range.value];
      range.setAttribute('aria-valuetext', output.textContent);
      for (const task of tasks) {
        const time = timeOf(task);
        task.toggleAttribute('data-none', !time);
        task.querySelector('.bench-fill').style.width = `${Math.min(100, ((time?.[0] ?? 0) / task.dataset.scale) * 100)}%`;
        task.querySelector('.bench-value').textContent = time?.[1] ?? '–';
      }
    };
    const run = (task) => {
      const time = timeOf(task);
      return time ? task.querySelector('.bench-fill').animate([{ transform: 'scaleX(0)' }, { transform: 'scaleX(1)' }], { duration: time[0], easing: 'linear' }).finished : null;
    };
    range.addEventListener('input', showTasks);
    tasks.forEach((task) => task.addEventListener('click', () => run(task)));
    let running = false;
    document.querySelector('[data-run-all]').addEventListener('click', async () => {
      if (running) return;
      running = true;
      const fills = tasks.map((task) => task.querySelector('.bench-fill'));
      fills.forEach((fill) => { fill.style.opacity = 0; });
      for (const [i, task] of tasks.entries()) {
        fills[i].style.opacity = '';
        await run(task);
      }
      running = false;
    });
  }

  // The same release in every chart, as the pointer moves over one.
  const releases = read('[data-bench-releases]') ?? [];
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
