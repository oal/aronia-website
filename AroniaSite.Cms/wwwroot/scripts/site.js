(function () {
  // The logo in the header is the live 3D berry; it drifts and leans toward the pointer.
  const canvas = document.getElementById('berry');
  const berry = canvas && window.AroniaBerry && AroniaBerry.mount(canvas, { motion: 'float', drag: false, ground: 'dark', persist: 'aronia-berry' });
  if (canvas && !berry) { canvas.hidden = true; document.querySelector('.berry-fallback').hidden = false; }

  // The hero's demo (Components/Sections/AgentRequestDemo.razor): the reply and the changeset arrive once when it comes
  // into view, and the commands the agent ran open on request.
  const request = document.querySelector('[data-request]');
  if (request) {
    if ('IntersectionObserver' in window && !matchMedia('(prefers-reduced-motion: reduce)').matches) {
      request.classList.add('anim');
      new IntersectionObserver((entries, o) => {
        if (entries[0].isIntersecting) { requestAnimationFrame(() => request.classList.add('go')); o.disconnect(); }
      }).observe(request);
    }
    const toggle = request.querySelector('[data-cmds-toggle]'), cmds = request.querySelector('#rq-cmds');
    toggle.addEventListener('click', () => {
      const open = cmds.hidden;
      cmds.hidden = !open;
      toggle.setAttribute('aria-expanded', String(open));
      toggle.textContent = open ? 'Hide the commands' : 'Show the commands it ran';
    });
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
