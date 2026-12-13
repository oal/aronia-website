/*
 * The "I am [role]" picker wheel (from prototype C), shared by the Midnight prototypes D-F.
 *   AroniaWheel.init(root, { onStep(step) })   root is the [data-switcher] element holding .wheel and .step buttons
 * Click, chevrons, arrow keys, mouse/pen drag on the wheel, and a swipe on the demo; never the scroll wheel.
 * Styling contract: each tab gets --o (-1 above the line, 0 on it, +1 below); [data-wrap] while it jumps round the back.
 */
(function () {
  function init(root, opts) {
    opts = opts || {};
    const wheel = root.querySelector('.wheel');
    const items = [...wheel.querySelectorAll('[role="tab"]')];
    const n = items.length;
    const prev = new Map();
    let current = 0;

    function layout(i) {
      items.forEach((el, k) => {
        let o = k - i;
        if (o > n / 2) o -= n; if (o < -n / 2) o += n;
        const was = prev.get(el);
        if (was !== undefined && Math.abs(o - was) > 1) {
          el.setAttribute('data-wrap', '');
          requestAnimationFrame(() => requestAnimationFrame(() => el.removeAttribute('data-wrap')));
        }
        el.style.setProperty('--o', o);
        prev.set(el, o);
      });
    }

    const switcher = AroniaSwitcher.init(root, {
      onChange(role, i, dir) {
        const step = ((i - current + n + 1) % n) - 1;
        current = i;
        layout(i);
        opts.onChange && opts.onChange(role, i, step);
      }
    });
    const go = (d) => switcher.select(AroniaSwitcher.ROLES[(current + d + n) % n]);
    root.querySelectorAll('.step').forEach((b) => b.addEventListener('click', () => go(+b.dataset.step)));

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
    wheel.addEventListener('click', (e) => { if (moved) { e.stopPropagation(); e.preventDefault(); moved = false; } }, true);
    return switcher;
  }

  // The header logo: the live berry, or the still image when WebGL is unavailable.
  function logo(id, opts) {
    const canvas = document.getElementById(id || 'berry');
    if (!canvas) return null;
    const berry = window.AroniaBerry && AroniaBerry.mount(canvas, Object.assign({ motion: 'float', drag: false, ground: 'dark' }, opts || {}));
    if (!berry) { canvas.hidden = true; const f = canvas.parentElement.querySelector('.berry-fallback'); if (f) f.hidden = false; }
    return berry;
  }
  window.AroniaWheel = { init, logo };
})();
