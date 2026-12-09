(function () {
  const canvas = document.getElementById('berry');
  const berry = window.AroniaBerry && AroniaBerry.mount(canvas, { motion: 'float' });
  if (!berry) { canvas.hidden = true; document.querySelector('.berry-fallback').hidden = false; }

  // Each figure is a different view of the one specimen: the berry turns to it on hover.
  const POSES = { editor: [0.5, -0.36], developer: [-0.55, -0.1], agent: [1.35, 0.35] };
  document.querySelectorAll('[data-pick]').forEach((a) => {
    a.addEventListener('mouseenter', () => berry && berry.setPose(...POSES[a.dataset.pick]));
    a.addEventListener('mouseleave', () => berry && berry.setPose(...POSES.editor));
    a.addEventListener('click', () => switcher.select(a.dataset.pick));
  });

  // Leader lines from the berry's edge to each figure label, like a plate's reference lines.
  const spec = document.querySelector('.specimen'), svg = document.querySelector('.leaders'), wrap = document.querySelector('.berry-wrap');
  function drawLeaders() {
    const s = spec.getBoundingClientRect(), b = wrap.getBoundingClientRect();
    svg.setAttribute('viewBox', `0 0 ${s.width} ${s.height}`);
    const cx = b.left - s.left + b.width / 2, cy = b.top - s.top + b.height * 0.47, r = b.width * 0.36;
    svg.innerHTML = [...document.querySelectorAll('.figs a')].map((a) => {
      const l = a.getBoundingClientRect(); const tx = l.left - s.left - 10, ty = l.top - s.top + l.height / 2;
      const ang = Math.atan2(ty - cy, tx - cx); const sx = cx + Math.cos(ang) * r * 0.92, sy = cy + Math.sin(ang) * r * 0.92;
      const mx = sx + (tx - sx) * 0.55;
      return `<circle cx="${sx.toFixed(1)}" cy="${sy.toFixed(1)}" r="2.5"/><path d="M${sx.toFixed(1)} ${sy.toFixed(1)} C ${mx.toFixed(1)} ${sy.toFixed(1)}, ${mx.toFixed(1)} ${ty.toFixed(1)}, ${tx.toFixed(1)} ${ty.toFixed(1)}"/>`;
    }).join('');
  }
  drawLeaders(); addEventListener('resize', drawLeaders); document.fonts && document.fonts.ready.then(drawLeaders);

  const root = document.querySelector('[data-switcher]');
  const words = [...root.querySelectorAll('[data-word]')];
  const caps = [...root.querySelectorAll('[data-cap]')];
  const switcher = AroniaSwitcher.init(root, {
    onChange(role) {
      words.forEach((w) => w.setAttribute('aria-hidden', w.dataset.word !== role));
      caps.forEach((c) => { c.hidden = c.dataset.cap !== role; });
    }
  });
})();
