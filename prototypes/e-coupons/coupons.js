(function () {
  const still = new URLSearchParams(location.search).has('still');
  const berry = AroniaWheel.logo('berry');
  AroniaWheel.init(document.querySelector('[data-switcher]'), {
    onChange(role, i, step) { if (berry && step) berry.nudge(step * 0.35, 0); }
  });

  // The coupon: a person approves it (stamped and validated) or rejects it (stamped VOID, kept, never deleted).
  const coupon = document.querySelector('.coupon.front');
  const note = coupon.querySelector('[data-note]');
  const stamp = coupon.querySelector('[data-stamp]');
  const by = coupon.querySelector('[data-stamp-by]');
  const btn = (a) => coupon.querySelector(`[data-act="${a}"]`);
  const NOTES = {
    review: 'Waiting for a person to review.',
    approved: 'Approved by Ingrid B. It publishes with the changeset.',
    void: 'Rejected. The changeset stays in the history; nothing reached the live site.'
  };
  let auto = 0;
  function set(state, who) {
    clearTimeout(auto);
    coupon.dataset.state = state;
    note.textContent = NOTES[state];
    stamp.textContent = state === 'void' ? 'Void' : 'Approved';
    by.textContent = (who || 'Ingrid B.') + ' · 09:42';
    btn('approve').hidden = btn('reject').hidden = state !== 'review';
    btn('reset').hidden = state === 'review';
    if (state !== 'review' && document.activeElement && document.activeElement.closest('.stub-actions')) btn('reset').focus();
  }
  btn('approve').addEventListener('click', () => set('approved'));
  btn('reject').addEventListener('click', () => set('void'));
  btn('reset').addEventListener('click', () => { set('review'); btn('approve').focus(); });
  // The stamp lands once by itself, a moment after the page opens; the buttons let a visitor do it again either way.
  if (still) set('approved'); else auto = setTimeout(() => set('approved'), 2200);
})();
