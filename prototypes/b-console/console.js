(function () {
  const canvas = document.getElementById('berry');
  const berry = window.AroniaBerry && AroniaBerry.mount(canvas, { motion: 'float' });
  if (!berry) { canvas.hidden = true; document.querySelector('.berry-fallback').hidden = false; }

  // The berry turns to a new face for each role, spinning the way the switch went.
  const POSES = { editor: [0.5, -0.36], developer: [-0.6, -0.15], agent: [1.45, 0.3] };
  const root = document.querySelector('[data-switcher]');
  const words = [...root.querySelectorAll('[data-word]')];
  AroniaSwitcher.init(root, {
    onChange(role, i, dir) {
      words.forEach((w) => w.setAttribute('aria-hidden', w.dataset.word !== role));
      if (berry && dir) { berry.setPose(POSES[role][0], POSES[role][1], 4, dir); }
    }
  });
})();
