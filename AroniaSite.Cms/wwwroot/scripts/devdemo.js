/*
 * The developer demo: a small sample project (a file tree, an editor, the generated types, the schema plan, the page
 * and the aronia dev log) and three changes a visitor can make to it: add a field, rename one, remove one. Each change
 * runs through the build's manifest, the host's schema plan, codegen and the page. Fixes are buttons. Everything is
 * drawn from one state object, so the files, the plan and the log always agree.
 *
 * What it shows is meant to be what Aronia does, checked against its source: the step kinds and descriptions are the
 * planner's (SchemaPlan.cs), a destructive plan holds the host in schemaPending with the warning AroniaInitializer logs,
 * the generated module is shaped like aronia codegen's output, the log lines are aronia dev's notes (the host's
 * ILogger lines without their category line), and the template uses @aronia-cms/tanstack-start as the project
 * template does. Keep it that way when the product changes. Content is synthetic demo content.
 *
 * Styled by demos.css (classes prefixed dv-) with the code-window tokens.
 *
 *   AroniaDevDemo.mount(el, icon)   // renders into el; icon(name) draws demos.js's icons
 */
(function () {
  const esc = (s) => s.replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
  const KW = new Set(('public static sealed partial record required string get init new return if export interface import from type ' +
    'const function null true false as').split(' '));
  const SYMS = { Article: 'Article.cs', Author: 'Author.cs', Tag: 'Tag.cs', Quote: 'Quote.cs', SiteSettings: 'SiteSettings.cs' };

  // A small tokenizer for C#, TS and TSX: comments, strings, tags, numbers, keywords, PascalCase types (which become
  // links when they name a file in the project). Line markers: + added, - removed, ! error, ~ warning. "§name" marks a
  // deprecated member.
  const RE = /(\/\/.*$|\/\*\*.*?\*\/)|("(?:[^"\\]|\\.)*")|(^|[\s(>{])(<\/?[A-Za-z][\w.]*)|\b(\d+)\b|\b([a-z]+)\b|\b([A-Z][A-Za-z0-9]*)\b/g;
  const MARKS = { '+': 'dv-add', '-': 'dv-del', '!': 'dv-err', '~': 'dv-wrn' };
  function hl(src, self, links) {
    return src.split('\n').map((raw) => {
      const cls = MARKS[raw[0]] || '';
      if (cls) raw = raw.slice(1);
      let out = '', i = 0, m;
      RE.lastIndex = 0;
      while ((m = RE.exec(raw))) {
        out += esc(raw.slice(i, m.index));
        const t = esc(m[0]);
        if (m[1]) out += `<span class="c-c">${t}</span>`;
        else if (m[2]) out += `<span class="c-s">${t}</span>`;
        else if (m[4]) out += esc(m[3]) + `<span class="c-k">${esc(m[4])}</span>`;
        else if (m[5]) out += `<span class="c-n">${t}</span>`;
        else if (m[6]) out += KW.has(m[6]) ? `<span class="c-k">${t}</span>` : t;
        else if (m[7]) out += links && SYMS[m[7]] && m[7] !== self
          ? `<button type="button" class="dv-sym" data-go="${SYMS[m[7]]}">${t}</button>` : `<span class="c-t">${t}</span>`;
        i = m.index + m[0].length;
      }
      out = (out + esc(raw.slice(i))).replace(/§(\w+)/, '<span class="dv-dep">$1</span>');
      return cls ? `<span class="${cls}">${out}</span>` : out;
    }).join('\n');
  }

  /* ---------- The project, as a function of its state ----------
     tags: 0 none, 1 in the model, 2 used in the template
     name: 0 Summary, 1 renamed to Excerpt without [RenamedFrom] (plan held), 2 with it, 3 the template reads excerpt
     kick: 0 Kicker present, 1 removed from the model (plan held), 2 prune applied;  kTpl: the template no longer reads it
     hot:  the change to show as a diff */
  const mark = (on, c, line) => (on ? c : '') + line;
  function articleCs(s) {
    const L = ['[Page("article"), Localized]', 'public sealed partial record Article : IPage<Article>', '{',
      '    public static RoutePattern<Article> Route { get; } =', '        RoutePattern.For<Article>()',
      '        .MountedAt<SiteSettings>(s => s.Journal)', '        .Segment(a => a.PublishedOn, "yyyy")', '        .Slug();', ''];
    if (s.kick === 0) L.push('    [MaxLength(40)]', '    public string? Kicker { get; init; }', '');
    else if (s.hot === 'kick') L.push('-    [MaxLength(40)]', '-    public string? Kicker { get; init; }', '');
    L.push('    [Title, MaxLength(120)]', '    public required string Heading { get; init; }', '');
    if (s.name === 0) L.push('    [MaxLength(300), MultiLine]', '    public string? Summary { get; init; }');
    else if (s.name === 1) L.push('    [MaxLength(300), MultiLine]', '~    public string? Excerpt { get; init; }');
    else L.push(mark(s.hot === 'name', '+', '    [MaxLength(300), MultiLine, RenamedFrom("summary")]'), '    public string? Excerpt { get; init; }');
    L.push('', '    [Invariant]', '    public required DateOnly PublishedOn { get; init; }', '',
      '    public RichText<Quote> Body { get; init; } = RichText<Quote>.Empty;', '', '    [Invariant]', '    public Ref<Author>? Author { get; init; }');
    if (s.tags) {
      const h = s.hot === 'tags';
      L.push(mark(h, '+', ''), mark(h, '+', '    [Invariant, MaxItems(5), Filterable]'), mark(h, '+', '    public Refs<Tag> Tags { get; init; } = [];'));
    }
    L.push('}');
    return L.join('\n');
  }
  // Shaped like aronia codegen's output: a doc comment per field from the manifest, and a renamed field's old key
  // served as a deprecated alias right after it.
  function genTs(s) {
    const L = ['/** The page type `article` (C# `Article`). */', 'export type Article = Aronia.Entry<"article", ArticleFields>;', '',
      '/** The fields of {@link Article}. */', 'export interface ArticleFields {',
      '  /** Built in: the page\'s URL segment. Required. Localized. */', '  slug: string;'];
    const kicker = ['  /** At most 40 characters. Localized. */', '  kicker: string | null;'];
    if (s.kick === 0) L.push(...kicker); else if (s.hot === 'kick') L.push(...kicker.map((l) => '-' + l));
    L.push('  /** The title field. Required. At most 120 characters. Localized. */', '  heading: string;');
    const h = s.hot === 'name';
    if (s.name === 0) L.push('  /** At most 300 characters. Localized. */', '  summary: string | null;');
    else if (s.name === 1) L.push('-  /** At most 300 characters. Localized. */', '-  summary: string | null;', '+  /** At most 300 characters. Localized. */', '+  excerpt: string | null;');
    else L.push('  /** At most 300 characters. Localized. */', '  excerpt: string | null;',
      mark(h, '+', '  /** @deprecated Renamed to `excerpt`; this alias is served until `[RenamedFrom]` is removed. */'), mark(h, '+', '  summary: string | null;'));
    L.push('  /** Required. */', '  publishedOn: Aronia.IsoDate;', '  /** Localized. */', '  body: AroniaRichText.RichText<Quote>;',
      '  author: Aronia.RefStub<"author"> | null;');
    if (s.tags) L.push(mark(s.hot === 'tags', '+', '  /** At most 5 items. */'), mark(s.hot === 'tags', '+', '  tags: Aronia.RefStub<"tag">[];'));
    L.push('}');
    return L.join('\n');
  }
  function templateTsx(s) {
    const L = ['import { RichText, useEditable, type TemplateProps } from "@aronia-cms/tanstack-start";',
      'import type { Schema } from "../aronia.gen";', 'import { QuoteBlock } from "./QuoteBlock";', '',
      'export function ArticleTemplate({ entry }: TemplateProps<Schema, "article">) {', '  const f = entry.fields;',
      '  const editable = useEditable();', '  return (', '    <article>'];
    if (!s.kTpl) L.push((s.kick ? '!' : '') + '      <p className="kicker">{f.kicker}</p>');
    else if (s.hot === 'kick') L.push('-      <p className="kicker">{f.kicker}</p>');
    L.push('      <h1 {...editable(entry, "heading")}>{f.heading}</h1>');
    if (s.name === 0) L.push('      <p className="lede">{f.summary}</p>');
    else if (s.name === 1) L.push('!      <p className="lede">{f.summary}</p>');
    else if (s.name === 2) L.push('~      <p className="lede">{f.§summary}</p>');
    else L.push(mark(s.hot === 'name', '+', '      <p className="lede">{f.excerpt}</p>'));
    L.push('      <p className="by">By {f.author?.sys.title}</p>', '      <RichText value={f.body} components={{ quote: QuoteBlock }} />');
    if (s.tags === 2) {
      const h = s.hot === 'tags';
      L.push(mark(h, '+', '      <ul className="tags">'), mark(h, '+', '        {f.tags.map((t) => <li key={t.id}>{t.sys.title}</li>)}'), mark(h, '+', '      </ul>'));
    }
    L.push('    </article>', '  );', '}');
    return L.join('\n');
  }
  const STATIC = {
    'Author.cs': ['Author', 'A plain <b>entry</b>, with no URL of its own. <b>[PersonalData]</b> fields are replaced when you pull production with <b>aronia sync pull --scrub</b>.',
      '[Entry("author"), Display("Author")]\npublic sealed partial record Author : IEntry\n{\n    [Title, MaxLength(80)]\n    public required string Name { get; init; }\n\n' +
      '    [MaxLength(200), MultiLine]\n    public string? Bio { get; init; }\n\n    public Asset<Image>? Photo { get; init; }\n\n' +
      '    [Format(TextFormats.Email), PersonalData]\n    public string? Email { get; init; }\n}'],
    'Tag.cs': ['Tag', 'A <b>taxonomy term</b>: <b>ITerm&lt;Tag&gt;</b> adds a built-in parent, so tags can nest.',
      '[Entry("tag")]\npublic sealed partial record Tag : ITerm<Tag>\n{\n    [Title, MaxLength(40), Unique]\n    public required string Name { get; init; }\n}'],
    'Quote.cs': ['Quote', 'A <b>component</b>. <b>RichText&lt;Quote&gt;</b> lets editors put quotes between paragraphs, and the template says how to render them.',
      '[Component("quote")]\npublic sealed partial record Quote : IComponent\n{\n    [MaxLength(400), MultiLine]\n    public required string Text { get; init; }\n\n' +
      '    public string? Attribution { get; init; }\n}'],
    'SiteSettings.cs': ['SiteSettings', 'A <b>singleton</b>: one per site. Point the journal at another page and every article URL moves, with redirects from the old URLs recorded.',
      '[Entry("siteSettings"), Singleton]\npublic sealed partial record SiteSettings : IEntry\n{\n    public Ref<Page>? Journal { get; init; }\n\n' +
      '    [MaxLength(160)]\n    public string? DefaultDescription { get; init; }\n}']
  };
  const HINTS = {
    'Article.cs': 'A <b>page</b>: its route mounts it under the journal page that <b>SiteSettings</b> points to. Click a type to open it.',
    'ArticleTemplate.tsx': '<b>entry.fields</b> is typed by the generated <b>ArticleFields</b>, so a model change shows up here as a type error.',
    'aronia.gen.ts': 'Written by <b>aronia codegen --watch</b> whenever the build writes a new manifest. Not edited by hand.'
  };
  const TREE = [['Model', ['Article.cs', 'Author.cs', 'Tag.cs', 'Quote.cs', 'SiteSettings.cs']], ['web/src/templates', ['ArticleTemplate.tsx']], ['web/src', ['aronia.gen.ts']]];
  function fileHtml(name, s) {
    if (name === 'Article.cs') return hl(articleCs(s), 'Article', true);
    if (name === 'ArticleTemplate.tsx') return hl(templateTsx(s));
    if (name === 'aronia.gen.ts') return hl(genTs(s));
    return hl(STATIC[name][2], STATIC[name][0], true);
  }

  // What the editor's TypeScript service reports in a state: [file, kind (e, w, i), code, text, fix label, fix action].
  // Type errors show in the editor and in typecheck; the dev server still serves the page.
  function problems(s) {
    const P = [];
    if (s.name === 1) P.push(['ArticleTemplate.tsx', 'e', 'TS2339', "Property 'summary' does not exist on type 'ArticleFields'."]);
    if (s.name === 2) P.push(['ArticleTemplate.tsx', 'w', 'TS6385', "'summary' is deprecated. Renamed to `excerpt`; this alias is served until `[RenamedFrom]` is removed.", 'Use excerpt', 'name3']);
    if (s.kick && !s.kTpl) P.push(['ArticleTemplate.tsx', 'e', 'TS2339', "Property 'kicker' does not exist on type 'ArticleFields'.", 'Remove it from the template', 'kTpl']);
    if (s.tags === 1) P.push(['ArticleTemplate.tsx', 'i', 'new', 'ArticleFields has tags now: Aronia.RefStub<"tag">[].', 'Use it in the template', 'tags2']);
    return P;
  }

  // The planner's steps (kind, target, description, consumer-safe, destructive), word for word.
  const PRUNE = (f) => [`prune`, `article.${f}`, `Remove field 'article.${f}' (mark it [Retired] first to keep serving it until consumers move off it, or [RenamedFrom] on its replacement)`, false, true];
  const STEPS = {
    tags: [['addField', 'article.tags', "Add refs field 'article.tags'", true]],
    rename1: [['addField', 'article.excerpt', "Add text field 'article.excerpt'", true], PRUNE('summary')],
    rename2: [['rename', 'article.excerpt', "Rename 'article.summary' to 'excerpt' (stored values are read through the rename, and documents are projected again under the new key; 'summary' is served as a deprecated alias while [RenamedFrom] stays)", true]],
    kick: [PRUNE('kicker')]
  };
  const stepsHtml = (k) => STEPS[k].map(([kind, target, text, safe, destructive]) => `<div class="dv-stp"><span class="dv-op${destructive ? ' x' : ''}">${kind}</span><code>${target}</code>` +
    `<span class="dv-pills"><span class="dv-pill${safe ? '' : ' hot'}">${safe ? 'consumer-safe' : 'breaking'}</span>${destructive ? '<span class="dv-pill hot">destructive</span>' : ''}</span>` +
    `<p class="dv-desc">${esc(text)}</p></div>`).join('');

  const dim = (t) => `<span class="t-dim">${t}</span>`;
  const host = (t) => `${dim('[host]')} ${t}`;
  const hash = (h) => `sha256:${h}…`;
  const BOOT = [dim('$') + ' aronia dev', 'Postgres: container aronia-dev-example (volume aronia-dev-example-pgdata) on 127.0.0.1:55432',
    'Host: dotnet watch in Example.Cms at http://localhost:5180', host('info: Schema sha256:5d0e… is already applied'), 'Host: ready',
    'Seed: seed/plan.yaml applied (0 step(s) changed)', 'Front end: npm run dev at http://localhost:5181', 'Running. Press Ctrl+C to stop.'].join('\n');
  const wrote = (h, n) => `Wrote web/src/aronia.gen.ts (${n} types, manifest ${hash(h)} from Example.Model/aronia.schema.json)`;
  const pending = (step) => host(`<span class="t-warn">warn:</span> The schema plan waits for approval, so writes are refused until it is applied: The schema plan has destructive steps: ${esc(step)}. Review them, then apply with allowDestructive: true (aronia schema apply --allow-destructive).`);
  const ACTS = [['tags', 'Add a field', 'Article.Tags'], ['rename', 'Rename a field', 'Summary → Excerpt'], ['kick', 'Remove a field', 'Article.Kicker']];
  const fresh = () => ({ tags: 0, name: 0, kick: 0, kTpl: false, hot: null, rev: 40, revs: [], blocked: false, pending: false, log: [] });

  function mount(el, icon) {
    let s = fresh();
    const ui = { cur: 'Article.cs', open: ['Article.cs', 'ArticleTemplate.tsx'], side: 'plan', news: 0 };
    el.innerHTML = `<div class="dv">
      <div class="dv-acts"><span class="dv-lbl">Try a change:</span><span class="dv-act-list"></span></div>
      <div class="dv-ide">
        <nav class="win dv-tree" aria-label="Project files"></nav>
        <section class="win dv-ed" aria-label="Editor"><header class="win-bar dv-tabs"></header><pre class="dv-code"></pre><div class="dv-foot"></div></section>
        <div class="dv-side">
          <section class="win" aria-label="Types, schema plan and page"><header class="win-bar dv-stabs"></header><div class="dv-pane"></div></section>
          <section class="win term" aria-label="Terminal"><header class="win-bar">${icon('terminal')}<span class="tab on">aronia dev</span></header><pre class="dv-log"></pre></section>
        </div>
      </div>
      <p class="vh" aria-live="polite"></p>
    </div>`;
    const q = (c) => el.querySelector(c);
    const say = (...ls) => s.log.push(...ls);
    const announce = (t) => { q('[aria-live]').textContent = t; };
    const applied = (title, k, h) => {
      s.rev++; s.revs.unshift({ rev: s.rev, title, k });
      say(host(`info: Applied schema revision ${s.rev} (${hash(h)}) with ${STEPS[k].length} step(s)`));
    };

    function plan() {
      let h = '';
      const held = (k, fix) => `<div class="dv-rev pend"><div class="dv-rev-h"><b>Not applied</b><span class="dv-st">schemaPending</span></div>${stepsHtml(k)}` +
        '<p>A step removes data, so the host starts with the plan pending: the site keeps serving the applied schema and writes are refused. ' +
        'In development, <b>aronia schema apply --allow-destructive</b> applies it. Outside development a person approves the plan in the admin first.</p>' + fix + '</div>';
      if (s.blocked) h += held('rename1', '<button type="button" class="dv-fix go" data-fix="name2">Add [RenamedFrom("summary")] to Excerpt</button>');
      if (s.pending) h += held('kick', '<button type="button" class="dv-fix go" data-fix="applyKick">aronia schema apply --allow-destructive</button>');
      h += s.revs.map((r, i) => `<div class="dv-rev${i < ui.news ? ' new' : ''}"><div class="dv-rev-h"><b>Revision ${r.rev}</b><code>${r.title}</code><span class="dv-st">applied</span></div>${stepsHtml(r.k)}</div>`).join('');
      return h + '<div class="dv-rev old"><div class="dv-rev-h"><b>Revision 40</b><span class="dv-st">applied</span></div><p>Make a change above, and the plan the host makes from it shows up here.</p></div>';
    }
    // The page as the dev server renders it from the Query API. Type errors don't stop it, and while a plan is pending
    // the API serves the applied schema, so a removed field's values are still there.
    function page() {
      const kicker = !s.kTpl && s.kick < 2;
      return '<div class="dv-browser"><div class="dv-url"><span>localhost:5181/journal/2026/a-weekend-in-bergen</span></div><div class="dv-page">' +
        (kicker ? '<p class="dv-kicker">Travel notes</p>' : '') + '<p class="dv-h">A weekend in Bergen</p>' +
        '<p class="dv-lede">Three days, two mountains and more rain than the forecast promised.</p><p class="dv-by">By Mari Vik</p>' +
        '<p>Start at the fish market before the boats unload, then take the funicular up Fløyen while the cloud is still lifting.</p>' +
        '<blockquote>Bring a raincoat, not an umbrella.</blockquote>' +
        (s.tags === 2 ? '<ul class="dv-chips"><li>Travel</li><li>Norway</li><li>Weekends</li></ul>' : '') + '</div></div>';
    }

    function draw() {
      const P = problems(s);
      // One plan at a time: while one is held, the host has a single pending plan, so the other changes wait.
      const held = s.blocked || s.pending;
      const started = { tags: held || s.tags > 0, rename: held || s.name > 0, kick: held || s.kick > 0 };
      const done = { tags: s.tags === 2, rename: s.name === 3, kick: s.kick === 2 && s.kTpl };
      q('.dv-act-list').innerHTML = ACTS.map(([k, l, sub]) => `<button type="button" class="dv-act${done[k] ? ' done' : ''}" data-act="${k}"${started[k] ? ' disabled' : ''}>${l} <small>${sub}</small></button>`).join('') +
        (s.hot ? '<button type="button" class="dv-act reset" data-act="reset">Start over</button>' : '');
      const changed = (n) => s.hot && (n === 'Article.cs' || n === 'aronia.gen.ts' || (n === 'ArticleTemplate.tsx' && (s.tags === 2 || s.name === 3 || s.kTpl)));
      const markOf = (n) => { const ps = P.filter((p) => p[0] === n); return ps.some((p) => p[1] === 'e') ? 'e' : ps.some((p) => p[1] === 'w') ? 'w' : ps.length ? 'i' : changed(n) ? 'c' : ''; };
      q('.dv-tree').innerHTML = TREE.map(([d, ns]) => `<h5>${d}/</h5>` + ns.map((n) => {
        const m = markOf(n);
        return `<button type="button" data-go="${n}"${n === ui.cur ? ' class="on" aria-current="true"' : ''}>${icon('file')}${n}${m ? `<span class="dv-m ${m}"></span>` : ''}</button>`;
      }).join('')).join('');
      q('.dv-tabs').innerHTML = '<span class="dots"><i></i><i></i><i></i></span>' + ui.open.map((n) => `<button type="button" class="tab${n === ui.cur ? ' on' : ''}" data-go="${n}" aria-pressed="${n === ui.cur}">${n === ui.cur ? icon('file') : ''}${n}</button>`).join('');
      q('.dv-code').innerHTML = fileHtml(ui.cur, s);
      const mine = P.filter((p) => p[0] === ui.cur);
      // Problems in other files get a link, so the next step is never hidden behind a tab.
      const elsewhere = [...new Set(P.filter((p) => p[0] !== ui.cur).map((p) => p[0]))].map((n) => {
        const k = P.filter((p) => p[0] === n);
        return `<div class="dv-prob"><span class="dv-k ${markOf(n) || 'i'}">${k.length}</span><p>${k.length === 1 ? 'note' : 'notes'} in ${n}</p><button type="button" class="dv-fix" data-go="${n}">Open ${n}</button></div>`;
      }).join('');
      q('.dv-foot').innerHTML = (mine.length
        ? mine.map(([, k, c, t, fl, fa]) => `<div class="dv-prob"><span class="dv-k ${k}">${c}</span><p>${esc(t)}</p>${fl ? `<button type="button" class="dv-fix" data-fix="${fa}">${esc(fl)}</button>` : ''}</div>`).join('')
        : `<p class="dv-hint">${STATIC[ui.cur] ? STATIC[ui.cur][1] : HINTS[ui.cur]}</p>`) + elsewhere;
      const errs = P.filter((p) => p[1] === 'e').length;
      const waiting = (s.blocked ? 1 : 0) + (s.pending ? 1 : 0);
      q('.dv-stabs').innerHTML = [['types', 'Types'], ['plan', 'Schema plan'], ['page', 'Page']].map(([k, l]) =>
        `<button type="button" class="tab${ui.side === k ? ' on' : ''}" data-side="${k}" aria-pressed="${ui.side === k}">${l}` +
        (k === 'plan' && waiting ? `<span class="dv-n w" aria-label="${waiting} waiting">${waiting}</span>` : '') + '</button>').join('') +
        (errs ? `<span class="gen-badge bad">${errs} type error${errs > 1 ? 's' : ''}</span>` : waiting ? '<span class="gen-badge warn">schemaPending</span>' : '');
      q('.dv-pane').innerHTML = ui.side === 'types' ? `<pre>${hl(genTs(s))}</pre>` : ui.side === 'plan' ? `<div class="dv-plan">${plan()}</div>` : page();
      const log = q('.dv-log');
      log.innerHTML = BOOT + (s.log.length ? '\n' + s.log.join('\n') : '');
      log.scrollTop = log.scrollHeight;
      ui.news = 0;
    }
    function go(n) {
      if (!ui.open.includes(n)) { ui.open.push(n); if (ui.open.length > 3) ui.open.splice(0, ui.open.length - 3); }
      ui.cur = n;
    }

    const ACTIONS = {
      reset() { s = fresh(); ui.open = ['Article.cs', 'ArticleTemplate.tsx']; go('Article.cs'); ui.side = 'plan'; announce('Back to the start.'); },
      tags() {
        s.tags = 1; s.hot = 'tags';
        say(wrote('7a41c09e', 7));
        applied('add Article.Tags', 'tags', '7a41c09e');
        go('Article.cs'); ui.side = 'plan'; ui.news = 1;
        announce('Tags added. The plan adds one field, so the host applied it by itself. ArticleFields has tags now.');
      },
      tags2() { s.tags = 2; s.hot = 'tags'; go('ArticleTemplate.tsx'); ui.side = 'page'; announce('The page shows the tags.'); },
      rename() {
        s.name = 1; s.hot = 'name'; s.blocked = true;
        say(wrote('c2d8e413', 6), pending(STEPS.rename1[1][2]));
        go('Article.cs'); ui.side = 'plan';
        announce('Without RenamedFrom, the plan adds excerpt and removes summary with its values, so the host holds it as schemaPending.');
      },
      name2() {
        s.name = 2; s.hot = 'name'; s.blocked = false;
        say(wrote('e90b5f27', 6));
        applied('rename Summary → Excerpt', 'rename2', 'e90b5f27');
        ui.side = 'plan'; ui.news = 1;
        announce('Now the plan is a rename, and the host applied it. Nothing is removed, and summary is served as a deprecated alias.');
      },
      name3() { s.name = 3; s.hot = 'name'; announce('The template reads excerpt.'); },
      kick() {
        s.kick = 1; s.hot = 'kick'; s.pending = true;
        say(wrote('41f6aa30', 6), pending(STEPS.kick[0][2]));
        go('Article.cs'); ui.side = 'plan';
        announce('The plan removes kicker and its values, so the host holds it as schemaPending. The template has a type error.');
      },
      kTpl() { s.kTpl = true; s.hot = 'kick'; ui.side = s.pending ? 'plan' : 'page'; announce('The template no longer reads kicker.'); },
      applyKick() {
        s.kick = 2; s.pending = false; s.hot = 'kick';
        say(dim('$') + ' aronia schema apply --allow-destructive');
        applied('remove Article.Kicker', 'kick', '41f6aa30');
        say('Applied (sha256:41f6aa30…).', '- prune article.kicker (destructive) (breaking)');
        ui.news = 1;
        announce('Applied. The kicker values are removed from drafts and documents; earlier versions keep their history.');
      }
    };

    el.addEventListener('click', (e) => {
      const t = e.target.closest('[data-go],[data-side],[data-act],[data-fix]');
      if (!t || t.disabled || !el.contains(t)) return;
      const again = t.dataset.go ? `[data-go="${t.dataset.go}"]` : t.dataset.side ? `[data-side="${t.dataset.side}"]` : null;
      if (t.dataset.go) go(t.dataset.go);
      else if (t.dataset.side) ui.side = t.dataset.side;
      else ACTIONS[t.dataset.act || t.dataset.fix]();
      draw();
      // The pressed control was redrawn: keep keyboard focus on its replacement, or after a change or a fix (whose
      // button is gone or disabled now), on the next thing to do: a fix, else the first change still open.
      const next = (again && el.querySelector(again)) || el.querySelector('.dv-fix') || el.querySelector('.dv-act:not(:disabled)');
      if (next) next.focus({ preventScroll: true });
    });
    draw();
  }

  window.AroniaDevDemo = { mount };
})();
