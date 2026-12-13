(function () {
  const still = new URLSearchParams(location.search).has('still') || matchMedia('(prefers-reduced-motion: reduce)').matches;
  const berry = AroniaWheel.logo('berry');
  AroniaWheel.init(document.querySelector('[data-switcher]'), {
    onChange(role, i, step) { if (berry && step) berry.nudge(step * 0.35, 0); }
  });

  const ask = document.querySelector('[data-ask]');
  if (!still) {
    ask.classList.add('anim');
    new IntersectionObserver((e, o) => { if (e[0].isIntersecting) { requestAnimationFrame(() => ask.classList.add('go')); o.disconnect(); } }).observe(ask);
  }
  const t = ask.querySelector('[data-cmds-toggle]'), cmds = ask.querySelector('#cmds');
  t.addEventListener('click', () => {
    const open = cmds.hidden; cmds.hidden = !open;
    t.setAttribute('aria-expanded', open); t.textContent = open ? 'Hide the commands' : 'Show the commands it ran';
  });
  if (new URLSearchParams(location.search).has('cmds')) t.click();
})();
