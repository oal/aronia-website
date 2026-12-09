/*
 * The three role demos the start page switches between: the admin (editor), the model and CLI (developer) and an MCP
 * session (agent). Markup only; demos.css styles them with the admin's own tokens. Content is synthetic demo content.
 *
 *   AroniaDemos.mount(container)          // renders all three into [data-demo="editor|developer|agent"] children
 *   AroniaDemos.play(container, role)     // restarts that demo's timeline
 */
(function () {
  const I = {
    home: '<path d="M3 10.5 12 4l9 6.5V20a1 1 0 0 1-1 1h-5v-6H9v6H4a1 1 0 0 1-1-1z"/>',
    doc: '<path d="M7 3h7l5 5v12a1 1 0 0 1-1 1H7a1 1 0 0 1-1-1V4a1 1 0 0 1 1-1z"/><path d="M14 3v5h5M9 13h6M9 17h6"/>',
    image: '<rect x="3" y="4" width="18" height="16" rx="2"/><circle cx="9" cy="10" r="2"/><path d="m21 16-5-5-9 9"/>',
    layers: '<path d="m12 3 9 5-9 5-9-5z"/><path d="m3 13 9 5 9-5"/>',
    people: '<circle cx="9" cy="8" r="3.5"/><path d="M2.5 20a6.5 6.5 0 0 1 13 0M16 4.5a3.5 3.5 0 0 1 0 7M18 14a6 6 0 0 1 3.5 6"/>',
    sliders: '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    check: '<path d="m5 12.5 4.5 4.5L19 7.5"/>',
    history: '<path d="M3 12a9 9 0 1 0 3-6.7L3 8"/><path d="M3 3v5h5M12 7v5l3 2"/>',
    search: '<circle cx="11" cy="11" r="7"/><path d="m20 20-3.5-3.5"/>',
    chevron: '<path d="m6 9 6 6 6-6"/>',
    spark: '<path d="M12 3c.6 4.6 2.4 6.4 7 7-4.6.6-6.4 2.4-7 7-.6-4.6-2.4-6.4-7-7 4.6-.6 6.4-2.4 7-7z"/>',
    globe: '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18"/>',
    terminal: '<rect x="3" y="4" width="18" height="16" rx="2"/><path d="m7 9 3 3-3 3M13 15h4"/>',
    file: '<path d="M7 3h7l5 5v12a1 1 0 0 1-1 1H7a1 1 0 0 1-1-1V4a1 1 0 0 1 1-1z"/><path d="M14 3v5h5"/>'
  };
  const icon = (n, cls) => `<svg class="ico ${cls || ''}" viewBox="0 0 24 24" aria-hidden="true">${I[n]}</svg>`;

  const editor = `
  <div class="adm">
    <nav class="adm-rail" aria-hidden="true">
      <span class="adm-mark"><img src="../../assets/brand/aronia-berry-icon.webp" alt=""></span>
      ${icon('home')}${icon('doc', 'on')}${icon('image')}${icon('layers')}${icon('people')}${icon('sliders')}
      <span class="adm-me">IB</span>
    </nav>
    <div class="adm-main">
      <header class="adm-top">
        <span class="adm-crumbs">Content <b>/</b> Articles <b>/</b> <strong>A weekend in Bergen</strong></span>
        <span class="adm-target"><i></i>Edits go to <strong>Spring issue</strong>${icon('chevron')}</span>
        <span class="adm-search">${icon('search')}Search<kbd>Ctrl K</kbd></span>
      </header>
      <div class="adm-title">
        <div>
          <div class="adm-h">A weekend in Bergen</div>
          <div class="adm-meta"><span class="chip cs">Spring issue</span><span>Article</span><span class="dot">·</span><span class="lang">English${icon('chevron')}</span><span class="lang">${icon('globe')}Translation mode</span></div>
        </div>
        <div class="adm-actions">
          <span class="adm-saved"><span class="saving">Saving…</span><span class="saved">${icon('check')}Saved</span></span>
          <span class="adm-ghost">${icon('history')}History</span>
          <span class="adm-primary">${icon('check')}Publish…</span>
        </div>
      </div>
      <div class="adm-body">
        <section class="adm-preview">
          <div class="adm-pvbar"><strong>Preview</strong><span class="chip">Spring issue</span><code>/journal/2026/a-weekend-in-bergen</code></div>
          <article class="adm-page">
            <p class="pg-crumb">Journal · Travel</p>
            <div class="pg-h">A weekend in <span class="typed">Bergen</span></div>
            <p class="pg-s">Three days, two mountains and the fish market, in any weather.</p>
            <figure class="pg-fig">
              <svg viewBox="0 0 320 120" aria-hidden="true"><rect width="320" height="120" fill="#dfe6ef"/><path d="M0 78 60 30l34 26 46-40 70 54 38-22 72 36v36H0z" fill="#5d6f86"/><path d="M140 16l18 14-12-2-6 8-6-8-11 2z" fill="#f4f6f9"/><rect y="86" width="320" height="34" fill="#2f4f6e"/><g fill="#c0392b"><rect x="22" y="70" width="16" height="18"/><rect x="40" y="66" width="14" height="22" fill="#e7c15a"/><rect x="56" y="70" width="16" height="18" fill="#f4f1ea"/><rect x="74" y="64" width="15" height="24"/><rect x="91" y="69" width="15" height="19" fill="#e7c15a"/></g><g fill="#1d2a38"><path d="M22 70l8-7 8 7zM40 66l7-7 7 7zM56 70l8-7 8 7zM74 64l7.5-7 7.5 7zM91 69l7.5-7 7.5 7z"/></g><path d="M0 98h320M30 106h90M180 104h110" stroke="#4d6f90" stroke-width="2"/></svg>
            </figure>
            <p class="pg-by">4 March 2027 · Ingrid Berg</p>
            <div class="pg-lines"><i></i><i></i><i class="short"></i></div>
          </article>
        </section>
        <section class="adm-fields">
          <div class="adm-tabs"><span class="on">Fields</span><span>Problems</span><span>Details</span></div>
          <div class="f focus"><span class="fl">Heading</span><span class="fh">Shown at the top of the article and in listings.</span>
            <span class="input"><span class="txt">A weekend in <span class="typed">Bergen</span></span><span class="caret"></span></span></div>
          <div class="f"><span class="fl">Summary <em>Optional</em></span>
            <span class="input tall">Three days, two mountains and the fish market, in any weather.</span></div>
          <div class="f"><span class="fl">Author</span><span class="ref"><span class="av">IB</span>Ingrid Berg<small>Author</small></span></div>
          <div class="f"><span class="fl">Tags</span><span class="tags"><span>Travel</span><span>Norway</span><span class="add">+ Add</span></span></div>
        </section>
      </div>
      <aside class="adm-review">
        <header>${icon('spark', 'agent')}<div><strong>Claude</strong> asked you to review <strong>Norwegian edition</strong><small>2 changes · 1 entry · checks passed</small></div></header>
        <ol class="diff">
          <li><span class="k">Heading · Norwegian <em>new</em></span><ins>En helg i Bergen</ins></li>
          <li><span class="k">Summary · Norwegian <em>new</em></span><ins>Tre dager, to fjell og Fisketorget, i all slags vær.</ins></li>
        </ol>
        <footer><span class="adm-ghost sm">View diff</span><span class="adm-primary sm">${icon('check')}Approve</span></footer>
      </aside>
    </div>
  </div>`;

  const developer = `
  <div class="dev">
    <section class="win code">
      <header class="win-bar"><span class="dots"><i></i><i></i><i></i></span><span class="tab on">${icon('file')}Article.cs</span><span class="tab">Author.cs</span></header>
<pre><code>[<span class="c-t">Page</span>(<span class="c-s">"article"</span>), <span class="c-t">Localized</span>]
<span class="c-k">public sealed partial record</span> <span class="c-t">Article</span> : <span class="c-t">IPage</span>&lt;<span class="c-t">Article</span>&gt;
{
    <span class="c-k">public static</span> <span class="c-t">RoutePattern</span>&lt;<span class="c-t">Article</span>&gt; Route { <span class="c-k">get</span>; } = <span class="c-t">RoutePattern</span>.For&lt;<span class="c-t">Article</span>&gt;()
        .MountedAt&lt;<span class="c-t">SiteSettings</span>&gt;(s =&gt; s.Journal)
        .Segment(a =&gt; a.PublishedOn, <span class="c-s">"yyyy"</span>)
        .Slug();

    [<span class="c-t">Title</span>, <span class="c-t">MaxLength</span>(<span class="c-n">120</span>)]
    <span class="c-k">public required string</span> Heading { <span class="c-k">get</span>; <span class="c-k">init</span>; }

    [<span class="c-t">MaxLength</span>(<span class="c-n">300</span>), <span class="c-t">MultiLine</span>]
    <span class="c-k">public string</span>? Summary { <span class="c-k">get</span>; <span class="c-k">init</span>; }

    [<span class="c-t">Invariant</span>]
    <span class="c-k">public required</span> <span class="c-t">DateOnly</span> PublishedOn { <span class="c-k">get</span>; <span class="c-k">init</span>; }

    <span class="c-k">public</span> <span class="c-t">RichText</span>&lt;<span class="c-t">Quote</span>&gt; Body { <span class="c-k">get</span>; <span class="c-k">init</span>; } = <span class="c-t">RichText</span>&lt;<span class="c-t">Quote</span>&gt;.Empty;

    [<span class="c-t">Invariant</span>]
    <span class="c-k">public</span> <span class="c-t">Ref</span>&lt;<span class="c-t">Author</span>&gt;? Author { <span class="c-k">get</span>; <span class="c-k">init</span>; }
<span class="new-line">
    [<span class="c-t">Invariant</span>, <span class="c-t">MaxItems</span>(<span class="c-n">5</span>), <span class="c-t">Filterable</span>]
    <span class="c-k">public</span> <span class="c-t">Refs</span>&lt;<span class="c-t">Tag</span>&gt; Tags { <span class="c-k">get</span>; <span class="c-k">init</span>; } = [];</span>
}</code></pre>
    </section>
    <div class="dev-side">
      <section class="win gen">
        <header class="win-bar"><span class="tab on">${icon('file')}aronia.gen.ts</span><span class="gen-badge">generated</span></header>
<pre><code><span class="c-k">export interface</span> <span class="c-t">ArticleFields</span> {
  heading: <span class="c-t">string</span>;
  publishedOn: <span class="c-t">string</span>;
  summary: <span class="c-t">string</span> | <span class="c-k">null</span>;
  body: <span class="c-t">RichText</span>&lt;<span class="c-t">Quote</span>&gt;;
  author: <span class="c-t">RefStub</span>&lt;<span class="c-s">"author"</span>&gt; | <span class="c-k">null</span>;
<span class="new-line">  tags: <span class="c-t">RefStub</span>&lt;<span class="c-s">"tag"</span>&gt;[];</span>
}</code></pre>
      </section>
      <section class="win term">
        <header class="win-bar">${icon('terminal')}<span class="tab on">aronia dev</span></header>
<pre><code><span class="t-p">$</span> aronia dev
<span class="t-ok">✓</span> postgres     127.0.0.1:55432
<span class="t-ok">✓</span> host ready   http://localhost:5180 <span class="t-dim">0.58 s</span>
<span class="t-ok">✓</span> seed applied <span class="t-dim">no changes</span>
<span class="t-ok">✓</span> web          http://localhost:3000
<span class="later"><span class="t-dim">  model changed: Article</span>
<span class="t-ok">✓</span> schema plan  add field <b>tags</b>
<span class="t-ok">✓</span> codegen      aronia.gen.ts
<span class="t-ok">✓</span> web          reloaded <span class="t-dim">2 pages</span></span><span class="caret"></span></code></pre>
      </section>
    </div>
  </div>`;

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
        <li><span>✓</span>permission <code>content:write</code> on articles</li>
        <li><span>✓</span>heading at most 120 characters</li>
        <li><span>✓</span>written to <b>Norwegian edition</b>, not the live site</li>
      </ul>
    </section>
  </div>`;

  // Each demo is a picture of the product for people who can see it; assistive tech gets one sentence instead.
  const labels = {
    editor: 'The Aronia admin: the article “A weekend in Bergen” open in the editor with its live preview, and a card where Claude asks you to review a Norwegian edition of it.',
    developer: 'A content type written as a C# record, the TypeScript interface generated from it, and aronia dev applying a new field.',
    agent: 'Claude working over MCP: it finds the article, creates a changeset of its own, drafts a Norwegian version, validates it and asks Ingrid to review. Beside it, the one operation behind every surface: the admin, the CLI, MCP and HTTP.'
  };
  function mount(root) {
    const set = (role, html) => {
      const el = root.querySelector(`[data-demo="${role}"]`); if (!el) return;
      el.setAttribute('role', 'img'); el.setAttribute('aria-label', labels[role]);
      el.innerHTML = html;
    };
    set('editor', editor); set('developer', developer); set('agent', agent);
  }
  function play(root, role) {
    const el = root.querySelector(`[data-demo="${role}"]`);
    if (!el) return;
    el.classList.remove('play'); void el.offsetWidth; el.classList.add('play');
  }
  window.AroniaDemos = { mount, play, icon };
})();
