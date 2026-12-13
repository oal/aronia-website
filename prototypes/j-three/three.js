(function () {
  const berry = AroniaWheel.logo('berry');
  const sw = document.querySelector('[data-switcher]');
  AroniaWheel.init(sw, {
    onChange(role, i, step) { if (berry && step) berry.nudge(step * 0.35, 0); }
  });
  // Each way's link opens the role section on that role.
  document.querySelectorAll('[data-role-link]').forEach((a) => a.addEventListener('click', () => {
    const tab = sw.querySelector(`[data-role="${a.dataset.roleLink}"]`);
    if (tab && tab.getAttribute('aria-selected') !== 'true') tab.click();
  }));
})();
