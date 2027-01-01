(function () {
  // The docs search box (Layouts/MainLayout.razor): instant client-side quick jump over /docs-index.json (title, summary,
  // group, kind), with on-demand full-text search from /search.json (Docs/DocsSearchEndpoints.cs). It opens from the
  // header's Search link, the docs' search field, Ctrl/⌘ K and /. Without this script those are a link and a form to the
  // results page, /search, which the box's last row and Enter (with no row chosen) still open.
  const dialog = document.querySelector('[data-search]');
  if (!dialog || typeof dialog.showModal !== 'function') return;
  const form = dialog.querySelector('form');
  const input = dialog.querySelector('input[name="q"]');
  const list = dialog.querySelector('[role="listbox"]');
  const status = dialog.querySelector('[role="status"]');
  const note = dialog.querySelector('[data-search-note]');
  const scopeButtons = [...dialog.querySelectorAll('[data-search-scope]')];
  const WAIT = 300;
  const MAX_QUICK = 8;
  const answers = new Map();
  // A full-text search counts for the statistics when its results have been shown this long, or when one is opened.
  const SETTLE = 2000;
  let settling = 0, counter = null;
  let timer = 0, request = null, shown = '', active = -1;
  let scope = 'quick'; // 'quick' | 'full'
  let indexPages = null, indexPromise = null, indexFailed = false;

  const mac = /Mac|iPhone|iPad/.test(navigator.platform || navigator.userAgent);
  document.querySelectorAll('.search-key').forEach((key) => { key.textContent = mac ? '⌘K' : 'Ctrl K'; key.hidden = false; });

  // A result whose match is in one front end's variant asks for it (?frontend=), unless the reader's own one shows it too.
  const names = { tanstack: 'TanStack Start', astro: 'Astro', razor: 'Razor' };
  function keepFrontEnd(link, frontEnds) {
    let own = null;
    try { own = localStorage.getItem('aronia-frontend'); } catch (e) {}
    if (!frontEnds.includes(own)) return;
    const url = new URL(link.href);
    url.searchParams.delete('frontend');
    link.href = url.pathname + url.search + url.hash;
  }
  document.querySelectorAll('.search-results a[data-front-ends]').forEach((link) => keepFrontEnd(link, link.dataset.frontEnds.split(' ')));

  const options = () => [...list.querySelectorAll('[role="option"]')];
  const resultsUrl = (q) => `/search?q=${encodeURIComponent(q.trim())}`;

  function setScope(next) {
    scope = next;
    scopeButtons.forEach((btn) => btn.setAttribute('aria-pressed', String(btn.dataset.searchScope === scope)));
    input.placeholder = scope === 'quick' ? 'Jump to a page or search the docs' : 'Search full docs text and release notes';
    if (note) note.textContent = scope === 'quick' ? 'Title & summary' : 'Server full text';
  }

  function loadIndex() {
    if (indexPages) return Promise.resolve(indexPages);
    if (indexPromise) return indexPromise;
    indexFailed = false;
    indexPromise = fetch('/docs-index.json', { headers: { Accept: 'application/json' } })
      .then((response) => {
        if (!response.ok) throw new Error(String(response.status));
        return response.json();
      })
      .then((data) => {
        indexPages = Array.isArray(data.pages) ? data.pages : [];
        indexFailed = false;
        return indexPages;
      })
      .catch(() => {
        indexFailed = true;
        indexPromise = null;
        return null;
      });
    return indexPromise;
  }

  // Peek cards for docs links use the same index and promise instead of fetching it a second time.
  window.AroniaDocsIndex = loadIndex;

  function open(text) {
    // From the header's open menu, the box gives the focus back to the menu's button: a link in the closed menu can't have it.
    const menu = document.querySelector('[data-menu][open]');
    if (menu) {
      menu.querySelector('summary').focus();
      menu.open = false;
    }
    if (!dialog.open) dialog.showModal();
    if (typeof text === 'string') input.value = text;
    setScope('quick');
    input.focus();
    input.select();
    if (input.value.trim()) search(input.value, true); else { loadIndex(); clear(); }
  }

  function close() { if (dialog.open) dialog.close(); }

  function setLoading(on) {
    dialog.classList.toggle('is-loading', on);
    if (on) {
      status.classList.remove('is-error');
      if (status.textContent !== 'Searching…') status.textContent = 'Searching…';
    }
  }

  // Counts the search shown, once per term. <aronia-search> is defined by the statistics' script, which the page loads where
  // the host counts (App.razor); elsewhere, in a preview for one, it is an unknown element and nothing happens. Quick jump
  // isn't counted: it looks through the menu's titles in the browser, and "See every result" is counted by the page it opens.
  function count(q, results, opened) {
    clearTimeout(settling);
    if (counter) counter.remove();
    counter = element('aronia-search');
    counter.hidden = true;
    counter.setAttribute('term', q.trim());
    counter.setAttribute('locale', document.documentElement.lang);
    counter.setAttribute('results', String(results.length));
    const result = element('a');
    result.href = '#';
    counter.append(result);
    dialog.append(counter);
    if (!opened) return;
    result.dataset.aroniaEntry = opened;
    result.addEventListener('click', (event) => event.preventDefault());
    result.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true }));
  }

  function clear() {
    clearTimeout(settling);
    if (request) request.abort();
    clearTimeout(timer);
    setLoading(false);
    shown = '';
    list.replaceChildren();
    list.classList.remove('is-stale');
    status.textContent = '';
    status.classList.remove('is-error');
    input.setAttribute('aria-expanded', 'false');
    input.removeAttribute('aria-activedescendant');
    active = -1;
  }

  function search(q, now) {
    clearTimeout(timer);
    clearTimeout(settling);
    if (!q.trim()) { clear(); return; }
    if (scope === 'quick' && !indexFailed) {
      if (request) { request.abort(); request = null; }
      if (indexPages) {
        renderQuick(q, matchLocal(q));
        return;
      }
      // Index is still loading for the very first keystroke: wait briefly without hitting /search.json.
      setLoading(true);
      loadIndex().then((pages) => {
        if (!dialog.open || input.value !== q || scope !== 'quick') return;
        if (pages) renderQuick(q, matchLocal(q));
        else { setScope('full'); fetchResults(q); }
      });
      return;
    }
    if (answers.has(q)) { if (request) request.abort(); renderFull(q, answers.get(q)); return; }
    stale();
    setLoading(true);
    timer = setTimeout(() => fetchResults(q), now ? 0 : WAIT);
  }

  function runFullText(q) {
    if (!q.trim()) return;
    setScope('full');
    search(q, true);
  }

  function matchLocal(q) {
    const tokens = q.trim().toLowerCase().split(/\s+/).filter(Boolean);
    if (!tokens.length || !indexPages) return [];
    const ranked = [];
    for (const page of indexPages) {
      const title = (page.title || '').toLowerCase();
      const summary = (page.summary || '').toLowerCase();
      const group = (page.group || '').toLowerCase();
      const kind = (page.kind || '').toLowerCase();
      let score = 0;
      let ok = true;
      for (const tok of tokens) {
        let hit = false;
        if (title === tok) { score += 100; hit = true; }
        else if (title.startsWith(tok)) { score += 60; hit = true; }
        else if (title.includes(tok)) { score += 35; hit = true; }
        if (summary.includes(tok)) { score += 12; hit = true; }
        if (group.includes(tok)) { score += 8; hit = true; }
        if (kind.includes(tok)) { score += 4; hit = true; }
        if (!hit) { ok = false; break; }
      }
      if (ok) ranked.push({ page, score });
    }
    ranked.sort((a, b) => b.score - a.score || (a.page.title || '').localeCompare(b.page.title || ''));
    return ranked.slice(0, MAX_QUICK).map((r) => r.page);
  }

  // The list shown is for what the box held before: it stays in sight, but nothing in it is chosen, so Enter opens the
  // results page for what is typed now rather than a result of the old words.
  function stale() {
    if (!list.childElementCount) return;
    list.classList.add('is-stale');
    options().forEach((option) => option.setAttribute('aria-selected', 'false'));
    input.removeAttribute('aria-activedescendant');
    active = -1;
  }

  async function fetchResults(q) {
    if (request) request.abort();
    const mine = request = new AbortController();
    try {
      const response = await fetch(`/search.json?q=${encodeURIComponent(q)}`, { signal: mine.signal, headers: { Accept: 'application/json' } });
      if (!response.ok) throw new Error(String(response.status));
      const answer = await response.json();
      answers.set(q, answer.results || []);
      if (input.value === q && scope === 'full') renderFull(q, answer.results || []);
    } catch (error) {
      if (mine.signal.aborted || input.value !== q || scope !== 'full') return;
      setLoading(false);
      shown = q;
      list.replaceChildren(allResultsRow(q, 0));
      list.classList.remove('is-stale');
      input.setAttribute('aria-expanded', 'true');
      status.textContent = 'The search box couldn’t reach the server. Press Enter to search on a page.';
      status.classList.add('is-error');
      select(0);
    } finally {
      if (request === mine) request = null;
    }
  }

  function renderQuick(q, results) {
    setLoading(false);
    shown = q;
    list.classList.remove('is-stale');
    status.classList.remove('is-error');
    const rows = results.map((page, i) => quickRow(page, q, i));
    rows.push(escalateRow(q, rows.length));
    list.replaceChildren(...rows);
    input.setAttribute('aria-expanded', 'true');
    status.textContent = results.length
      ? `${results.length === 1 ? '1 quick match' : `${results.length} quick matches`} for “${q.trim()}”`
      : `No title or summary match for “${q.trim()}”. Press Enter to search full text.`;
    select(0);
  }

  function renderFull(q, results) {
    setLoading(false);
    shown = q;
    list.classList.remove('is-stale');
    status.classList.remove('is-error');
    clearTimeout(settling);
    settling = setTimeout(() => count(q, results), SETTLE);
    const rows = results.map((result, i) => resultRow(result, i));
    rows.push(allResultsRow(q, rows.length));
    list.replaceChildren(...rows);
    input.setAttribute('aria-expanded', 'true');
    status.textContent = results.length
      ? `${results.length === 1 ? '1 result' : `${results.length} results`} for “${q.trim()}”`
      : `Nothing matches “${q.trim()}”. Try fewer or other words.`;
    select(0);
  }

  function element(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text) node.textContent = text;
    return node;
  }

  function appendHighlighted(target, text, q) {
    const value = text || '';
    const terms = q.trim().split(/\s+/).filter(Boolean).map((t) => t.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'));
    if (!terms.length) { target.append(document.createTextNode(value)); return; }
    const re = new RegExp(`(${terms.join('|')})`, 'ig');
    let last = 0, match;
    while ((match = re.exec(value)) !== null) {
      if (match.index > last) target.append(document.createTextNode(value.slice(last, match.index)));
      target.append(element('mark', '', match[0]));
      last = match.index + match[0].length;
    }
    if (last < value.length) target.append(document.createTextNode(value.slice(last)));
  }

  function row(i, href) {
    const li = element('li');
    li.id = `search-box-result-${i}`;
    li.setAttribute('role', 'option');
    li.setAttribute('aria-selected', 'false');
    const link = element('a');
    link.href = href;
    link.tabIndex = -1;
    li.append(link);
    return li;
  }

  function quickRow(page, q, i) {
    const li = row(i, page.url);
    const link = li.firstChild;
    const place = page.group ? `${page.kind} › ${page.group}` : page.kind;
    const title = element('span', 'sr-title');
    appendHighlighted(title, page.title, q);
    link.append(element('span', 'sr-kind', place), title);
    if (page.summary) {
      const snippet = element('span', 'sr-snippet');
      appendHighlighted(snippet, page.summary, q);
      link.append(snippet);
    }
    return li;
  }

  function escalateRow(q, i) {
    const li = row(i, resultsUrl(q));
    li.classList.add('sr-escalate');
    li.dataset.escalate = 'true';
    const link = li.firstChild;
    link.append(
      element('span', '', `Search full text for “${q.trim()}”`),
      element('span', 'sr-escalate-hint', 'Shift+↵'),
    );
    return li;
  }

  function resultRow(result, i) {
    const li = row(i, result.url);
    li.dataset.entry = result.id;
    const link = li.firstChild;
    const title = element('span', 'sr-title', result.title);
    if (result.section) title.append(element('span', 'sr-section', result.section));
    const frontEnds = result.frontEnds || [];
    keepFrontEnd(link, frontEnds);
    link.append(element('span', 'sr-kind', frontEnds.length ? `${result.kind} › ${frontEnds.map((key) => names[key]).join(' and ')}` : result.kind), title);
    if (result.snippet && result.snippet.length) {
      const snippet = element('span', 'sr-snippet');
      // The excerpt is text, never markup: the matches go in <mark> as text nodes.
      result.snippet.forEach(([text, match]) => snippet.append(match ? element('mark', '', text) : document.createTextNode(text)));
      link.append(snippet);
    }
    return li;
  }

  function allResultsRow(q, i) {
    const li = row(i, resultsUrl(q));
    li.classList.add('sr-all');
    li.firstChild.textContent = `See every result for “${q.trim()}”`;
    return li;
  }

  function select(i) {
    const all = options();
    if (!all.length) { active = -1; input.removeAttribute('aria-activedescendant'); return; }
    active = (i + all.length) % all.length;
    all.forEach((option, n) => option.setAttribute('aria-selected', String(n === active)));
    input.setAttribute('aria-activedescendant', all[active].id);
    all[active].scrollIntoView({ block: 'nearest' });
  }

  // A full-text result is being opened: the search counts with it.
  function opened(option) {
    if (option && option.dataset.entry && answers.has(shown)) count(shown, answers.get(shown), option.dataset.entry);
  }

  function go(option) {
    if (option && option.dataset.escalate === 'true') {
      runFullText(input.value);
      return true;
    }
    const link = option && option.querySelector('a');
    if (!link) return false;
    opened(option);
    close();
    location.assign(link.href);
    return true;
  }

  scopeButtons.forEach((btn) => btn.addEventListener('click', () => {
    const next = btn.dataset.searchScope;
    if (next === scope) { input.focus(); return; }
    setScope(next);
    if (input.value.trim()) search(input.value, true);
    input.focus();
  }));

  input.addEventListener('input', () => {
    if (scope === 'full' && !input.value.trim()) setScope('quick');
    search(input.value, false);
  });
  const current = () => shown === input.value && !list.classList.contains('is-stale');
  input.addEventListener('keydown', (event) => {
    if (event.isComposing) return;
    if (event.key === 'Escape') {
      // One press closes the box (a search field's first Esc would only empty it).
      event.preventDefault();
      close();
    } else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      if (current()) select(active + (event.key === 'ArrowDown' ? 1 : -1));
    } else if (event.key === 'Enter' && event.shiftKey && input.value.trim()) {
      event.preventDefault();
      runFullText(input.value);
    } else if (event.key === 'Enter' && input.value.trim() && current() && options()[active]) {
      event.preventDefault();
      go(options()[active]);
    }
  });
  // Enter with no result chosen, or before the results for what is typed came: the results page.
  form.addEventListener('submit', (event) => {
    if (!input.value.trim()) { event.preventDefault(); return; }
    event.preventDefault();
    close();
    location.assign(resultsUrl(input.value));
  });
  list.addEventListener('pointermove', (event) => {
    const option = event.target.closest('[role="option"]');
    if (option) { const i = options().indexOf(option); if (i !== active) select(i); }
  });
  // A result on this page only moves to its heading: the box closes as the link is followed.
  list.addEventListener('click', (event) => {
    const option = event.target.closest('[role="option"]');
    if (option && option.dataset.escalate === 'true') {
      event.preventDefault();
      runFullText(input.value);
      return;
    }
    if (event.target.closest('a')) { opened(option); close(); }
  });
  dialog.querySelector('[data-search-close]').addEventListener('click', close);
  // A click on the backdrop (the dialog itself, outside its box) closes it.
  dialog.addEventListener('click', (event) => { if (event.target === dialog) close(); });
  // The close event comes a moment after the box closes: if it was opened again meanwhile, the search is the new one's.
  dialog.addEventListener('close', () => { if (dialog.open) return; if (request) request.abort(); clearTimeout(timer); clearTimeout(settling); setLoading(false); });
  window.addEventListener('pagehide', close);

  // The header's link opens the box; a click meant for a new tab keeps going to the results page.
  document.querySelectorAll('[data-search-open]').forEach((link) => link.addEventListener('click', (event) => {
    if (event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
    event.preventDefault();
    open();
  }));
  // The docs' search field: clicking it, or typing a character in it, opens the box with what it holds. Other keys (Tab,
  // Enter to the results page, Esc, F5) do what they do; a word being composed with an input method is finished in the
  // field and then moved to the box.
  document.querySelectorAll('[data-search-field]').forEach((field) => {
    const moveToBox = () => { open(field.value); input.setSelectionRange(input.value.length, input.value.length); };
    field.addEventListener('focus', loadIndex);
    field.addEventListener('click', () => open(field.value));
    field.addEventListener('compositionend', moveToBox);
    field.addEventListener('keydown', (event) => {
      if (event.isComposing || event.key.length !== 1 || event.metaKey || event.ctrlKey || event.altKey) return;
      event.preventDefault();
      field.value += event.key;
      moveToBox();
    });
  });
  document.addEventListener('keydown', (event) => {
    if ((event.metaKey || event.ctrlKey) && !event.altKey && event.key.toLowerCase() === 'k') {
      event.preventDefault();
      if (dialog.open) close(); else open();
    } else if (event.key === '/' && !dialog.open && !event.metaKey && !event.ctrlKey && !event.altKey) {
      const target = event.target;
      if (target.isContentEditable || (target.closest && target.closest('input, textarea, select'))) return;
      event.preventDefault();
      open();
    }
  });

  // The results page's facets: with scripts a change submits at once, so the Apply button is not needed.
  const facets = document.querySelector('[data-search-facets]');
  if (facets) {
    const apply = facets.querySelector('.search-facets-apply');
    if (apply) apply.hidden = true;
    facets.addEventListener('change', () => facets.submit());
  }
})();
