(function () {
  const berry = AroniaWheel.logo('berry');
  const big = AroniaWheel.logo('big-berry', { drag: true });
  AroniaWheel.init(document.querySelector('[data-switcher]'), {
    // the big berry turns a little each time the role changes
    onChange(role, i, step) { if (step) { if (big) big.nudge(step * 0.6, 0); if (berry) berry.nudge(step * 0.35, 0); } }
  });
})();
