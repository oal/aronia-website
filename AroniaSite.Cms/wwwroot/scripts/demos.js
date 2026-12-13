/*
 * The three role demos the start page switches between: the admin (editor), a sample project (developer) and an MCP
 * session (agent). The editor demo is the real Aronia admin on a fake host (/admin-demo/, built from the Aronia repo by
 * scripts/update-admin-demo.sh) in an iframe, rendered at a desktop width and scaled to fit; it loads the first time it
 * is both chosen and on screen. The developer demo is interactive, drawn by devdemo.js. The agent demo is markup that
 * demos.css styles with the admin's own tokens. Content is synthetic demo content.
 *
 *   AroniaDemos.mount(container)          // renders all three into [data-demo="editor|developer|agent"] children
 *   AroniaDemos.play(container, role)     // restarts that demo's timeline (the editor's: loads it if on screen)
 */
(function () {
  const I = {
    spark: '<path d="M12 3c.6 4.6 2.4 6.4 7 7-4.6.6-6.4 2.4-7 7-.6-4.6-2.4-6.4-7-7 4.6-.6 6.4-2.4 7-7z"/>',
    terminal: '<rect x="3" y="4" width="18" height="16" rx="2"/><path d="m7 9 3 3-3 3M13 15h4"/>',
    file: '<path d="M7 3h7l5 5v12a1 1 0 0 1-1 1H7a1 1 0 0 1-1-1V4a1 1 0 0 1 1-1z"/><path d="M14 3v5h5"/>'
  };
  const icon = (n, cls) => `<svg class="ico ${cls || ''}" viewBox="0 0 24 24" aria-hidden="true">${I[n]}</svg>`;

  const agent = `
  <div class="agt">
    <section class="win chat">
      <header class="win-bar">${icon('spark', 'agent')}<span class="tab on">Claude · aronia</span><span class="gen-badge">changeset: Norwegian edition</span></header>
      <ol class="turns">
        <li class="t user"><span class="who">You</span><p>Translate “A weekend in Bergen” into Norwegian and send it to Ingrid for review.</p></li>
        <li class="t tool"><span class="tn">find_entries</span><code>{ "type": "article", "q": "weekend in bergen" }</code><span class="res">1 entry · art_7f3k</span></li>
        <li class="t tool"><span class="tn">create_changeset</span><code>{ "title": "Norwegian edition" }</code><span class="res">cs_n0rsk · yours, not shared</span></li>
        <li class="t tool"><span class="tn">add_locale</span><code>{ "entry": "art_7f3k", "locale": "nb" }</code><span class="res">nb variant drafted</span></li>
        <li class="t tool"><span class="tn">update_entry</span><code>{ "heading": "En helg i Bergen", "summary": "Tre dager, to fjell…" }</code><span class="res">2 fields · rules checked</span></li>
        <li class="t tool"><span class="tn">validate_changeset</span><code>{ "changeset": "cs_n0rsk" }</code><span class="res ok">no problems</span></li>
        <li class="t tool"><span class="tn">request_review</span><code>{ "changeset": "cs_n0rsk", "note": "Ready for a look" }</code><span class="res ok">waiting for Ingrid</span></li>
        <li class="t ai"><span class="who">Claude</span><p>Done. The Norwegian version is in its own changeset and waiting for Ingrid. Nothing is live until she publishes it.</p></li>
      </ol>
      <div class="ask">Reply to Claude…<kbd>↵</kbd></div>
    </section>
    <section class="win same">
      <header class="win-bar"><span class="tab on">entries.update</span><span class="gen-badge">one definition</span></header>
      <p class="same-lead">One operation in the catalog. Every surface is generated from it, so the same checks run however the change arrives.</p>
      <dl>
        <div><dt>Admin</dt><dd>typing in a field <span>(autosaved as a patch)</span></dd></div>
        <div><dt>CLI</dt><dd><code>aronia set art_7f3k heading="…" -l nb</code></dd></div>
        <div><dt>MCP</dt><dd><code>update_entry</code></dd></div>
        <div><dt>HTTP</dt><dd><code>PATCH /entries/{entry}</code></dd></div>
      </dl>
      <ul class="checks">
        <li><span>✓</span>scope <code>content:write</code> on the token</li>
        <li><span>✓</span>heading at most 120 characters</li>
        <li><span>✓</span>written to <b>Norwegian edition</b>, not the live site</li>
      </ul>
      <div class="refused"><span class="rk">refused · 403</span><span><code>publish_changeset</code> without <code>content:publish</code></span><span class="rr">reason: <code>missingScope</code></span></div>
    </section>
  </div>`;

  // The agent demo is a picture of the product for people who can see it; assistive tech gets one sentence instead.
  // The editor demo is the product itself, an iframe with its own title, and the developer demo is made of real controls.
  const labels = {
    agent: 'Claude working over MCP: it finds the article, creates a changeset of its own, drafts a Norwegian version, validates it and asks Ingrid to review. Beside it, the one operation behind every surface: the admin, the CLI, MCP and HTTP.'
  };

  // The admin renders at this size (wide enough for the editor's side-by-side layout) and is scaled to the frame.
  const ADMIN_W = 1280, ADMIN_H = 800, ADMIN_SRC = '/admin-demo/index.html';
  const editor = {};

  function mountEditor(el) {
    // On a phone the scaled admin is a picture; the link opens it at the phone's own width (the admin's phone layout).
    el.innerHTML = '<div class="adm-frame"><iframe title="Aronia admin, demonstration" width="' + ADMIN_W + '" height="' + ADMIN_H + '" loading="lazy" referrerpolicy="no-referrer"></iframe></div>' +
      '<a class="adm-open" href="' + ADMIN_SRC + '" target="_blank" rel="noopener">Open the admin demo full screen</a>';
    const frame = el.querySelector('.adm-frame');
    const iframe = el.querySelector('iframe');
    const fit = () => {
      const w = frame.clientWidth;
      if (w > 0) frame.style.setProperty('--s', String(w / ADMIN_W));
    };
    fit();
    if (window.ResizeObserver) new ResizeObserver(fit).observe(frame);
    else window.addEventListener('resize', fit);
    editor.el = el; editor.iframe = iframe; editor.onScreen = false;
    // Loaded the first time it is both the chosen demo and near the viewport (a hidden panel keeps its space, so the
    // observer alone can't tell).
    if (window.IntersectionObserver) {
      new IntersectionObserver((entries) => {
        editor.onScreen = entries.some((e) => e.isIntersecting);
        loadEditor();
      }, { rootMargin: '200px 0px' }).observe(el);
    } else {
      editor.onScreen = true;
    }
  }
  function loadEditor() {
    if (!editor.iframe || editor.iframe.getAttribute('src') || editor.el.hidden || !editor.onScreen) return;
    editor.iframe.setAttribute('src', ADMIN_SRC);
  }

  function mount(root) {
    const set = (role, html) => {
      const el = root.querySelector(`[data-demo="${role}"]`); if (!el) return;
      el.setAttribute('role', 'img'); el.setAttribute('aria-label', labels[role]);
      el.innerHTML = html;
    };
    const ed = root.querySelector('[data-demo="editor"]');
    if (ed) mountEditor(ed);
    const dev = root.querySelector('[data-demo="developer"]');
    if (dev && window.AroniaDevDemo) {
      dev.setAttribute('role', 'group'); dev.setAttribute('aria-label', 'Developer demo: a sample project to explore and change');
      AroniaDevDemo.mount(dev, icon);
    }
    set('agent', agent);
  }
  function play(root, role) {
    const el = root.querySelector(`[data-demo="${role}"]`);
    if (!el) return;
    if (role === 'editor') { loadEditor(); return; }
    if (role === 'developer') return; // interactive: it keeps the visitor's changes
    el.classList.remove('play'); void el.offsetWidth; el.classList.add('play');
  }
  window.AroniaDemos = { mount, play, icon };
})();
