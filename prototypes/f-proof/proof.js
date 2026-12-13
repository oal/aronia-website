(function () {
  const still = new URLSearchParams(location.search).has('still') || matchMedia('(prefers-reduced-motion: reduce)').matches;
  const berry = AroniaWheel.logo('berry');
  AroniaWheel.init(document.querySelector('[data-switcher]'), {
    onChange(role, i, step) { if (berry && step) berry.nudge(step * 0.35, 0); }
  });
  // The proof marks itself up once: the agent's deletions and insertions, the margin notes, then the person's signature.
  const proof = document.querySelector('.proof');
  if (still) proof.classList.add('done');
  else setTimeout(() => proof.classList.add('go'), 500);
})();
