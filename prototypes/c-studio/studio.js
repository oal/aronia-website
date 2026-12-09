(function () {
  // The logo in the header is the live 3D berry; it drifts and leans toward the pointer.
  const canvas = document.getElementById('berry');
  const berry = window.AroniaBerry && AroniaBerry.mount(canvas, { motion: 'float', drag: false });
  if (!berry) { canvas.hidden = true; document.querySelector('.berry-fallback').hidden = false; }

  const root = document.querySelector('[data-switcher]');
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
  const go = (d) => switcher.select(AroniaSwitcher.ROLES[(current + d + n) % n]);
  root.querySelectorAll('.step').forEach((b) => b.addEventListener('click', () => go(+b.dataset.step)));

  // Scroll the wheel: one role per notch, with a short rest so a trackpad fling moves one step at a time.
  let acc = 0, rest = 0;
  wheel.addEventListener('wheel', (e) => {
    e.preventDefault();
    const now = performance.now();
    acc += Math.abs(e.deltaY) > Math.abs(e.deltaX) ? e.deltaY : e.deltaX;
    if (now < rest) { acc = 0; return; }
    if (Math.abs(acc) > 30) { go(acc > 0 ? 1 : -1); acc = 0; rest = now + 260; }
  }, { passive: false });

  // Drag it like a picker: every ~0.8 em of travel is one role.
  let startY = null, moved = false;
  wheel.addEventListener('pointerdown', (e) => { startY = e.clientY; moved = false; });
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
