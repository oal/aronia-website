/*
 * "I am an [editor | developer | agent]": a tablist that also swipes. Markup contract:
 *   <div data-switcher>                          root (swipe area defaults to the root)
 *     <button role="tab" data-role="editor">     one per role, inside an element with role="tablist"
 *     <div role="tabpanel" data-panel="editor">  one per role
 *     <div class="demo-root"> [data-demo=…] </div>
 * Options: onChange(role, index, direction). Sets data-role on the root and --i (index) for CSS.
 */
(function () {
  function init(root, opts) {
    opts = opts || {};
    const tabs = [...root.querySelectorAll('[role="tab"][data-role]')];
    // The roles, in the order the content lists them.
    const ROLES = tabs.map((t) => t.dataset.role);
    const panels = [...root.querySelectorAll('[data-panel]')];
    const demos = root.querySelector('.demo-root') || document.querySelector('.demo-root');
    if (demos && window.AroniaDemos) AroniaDemos.mount(demos);
    if (!tabs.length) return null;
    let current = -1;

    function select(i, focus, user = true) {
      i = (i + ROLES.length) % ROLES.length;
      if (i === current) return;
      const dir = current < 0 ? 0 : (i > current ? 1 : -1);
      current = i;
      const role = ROLES[i];
      root.dataset.role = role; root.dataset.dir = dir > 0 ? 'next' : dir < 0 ? 'prev' : 'none';
      root.style.setProperty('--i', i);
      tabs.forEach((t) => {
        const on = t.dataset.role === role;
        t.setAttribute('aria-selected', on); t.tabIndex = on ? 0 : -1;
        if (on && focus) t.focus();
      });
      panels.forEach((p) => { p.hidden = p.inert = p.dataset.panel !== role; });
      if (demos) {
        demos.querySelectorAll('[data-demo]').forEach((d) => { d.hidden = d.inert = d.dataset.demo !== role; });
        if (window.AroniaDemos) AroniaDemos.play(demos, role);
      }
      // Remember the choice in the URL, but only when the user made it and the hash isn't pointing somewhere else.
      const h = (location.hash || '').slice(1);
      if (user && (!h || ROLES.includes(h))) { try { history.replaceState(null, '', '#' + role); } catch (e) { /* file:// */ } }
      opts.onChange && opts.onChange(role, i, dir);
    }

    tabs.forEach((t, i) => {
      t.addEventListener('click', () => select(ROLES.indexOf(t.dataset.role)));
      t.addEventListener('keydown', (e) => {
        const k = e.key;
        if (k === 'ArrowRight' || k === 'ArrowDown') { e.preventDefault(); select(current + 1, true); }
        if (k === 'ArrowLeft' || k === 'ArrowUp') { e.preventDefault(); select(current - 1, true); }
        if (k === 'Home') { e.preventDefault(); select(0, true); }
        if (k === 'End') { e.preventDefault(); select(ROLES.length - 1, true); }
      });
    });

    // Swipe: horizontal drag on the swipe area (touch and pen; mouse with a real drag)
    const area = opts.swipeArea || root.querySelector('[data-swipe]') || root;
    let sx = 0, sy = 0, tracking = false;
    area.addEventListener('pointerdown', (e) => {
      if (e.target.closest('canvas, a, button, input')) return;
      tracking = true; sx = e.clientX; sy = e.clientY;
    });
    area.addEventListener('pointerup', (e) => {
      if (!tracking) return; tracking = false;
      const dx = e.clientX - sx, dy = e.clientY - sy;
      if (Math.abs(dx) > 60 && Math.abs(dx) > Math.abs(dy) * 1.5) select(current + (dx < 0 ? 1 : -1));
    });
    area.addEventListener('pointercancel', () => { tracking = false; });

    const fromHash = () => ROLES.indexOf((location.hash || '').slice(1));
    select(fromHash() >= 0 ? fromHash() : Math.max(0, ROLES.indexOf(opts.initial || 'editor')), false, false);
    window.addEventListener('hashchange', () => { if (fromHash() >= 0) select(fromHash(), false, false); });
    return { select: (role) => select(ROLES.indexOf(role)), roles: ROLES, get role() { return ROLES[current]; } };
  }
  window.AroniaSwitcher = { init };
})();
