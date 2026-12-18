(function () {
  // The docs search box (Layouts/MainLayout.razor): results as you type from /search.json (Docs/DocsSearchEndpoints.cs),
  // each linked to the heading its match is under. It opens from the header's Search link, the docs' search field, Ctrl/⌘ K
  // and /. Without this script those are a link and a form to the results page, /search, which the box's last row and
  // Enter (with no row chosen) still open.
  const dialog = document.querySelector('[data-search]');
  if (!dialog || typeof dialog.showModal !== 'function') return;
  const form = dialog.querySelector('form');
  const input = dialog.querySelector('input[name="q"]');
  const list = dialog.querySelector('[role="listbox"]');
  const status = dialog.querySelector('[role="status"]');
  const WAIT = 300;
  const answers = new Map();
  let timer = 0, request = null, shown = '', active = -1;

  const mac = /Mac|iPhone|iPad/.test(navigator.platform || navigator.userAgent);
  document.querySelectorAll('.search-key').forEach((key) => { key.textContent = mac ? '⌘K' : 'Ctrl K'; key.hidden = false; });

  const options = () => [...list.querySelectorAll('[role="option"]')];
  const resultsUrl = (q) => `/search?q=${encodeURIComponent(q.trim())}`;

  function open(text) {
    if (!dialog.open) dialog.showModal();
    if (typeof text === 'string') input.value = text;
    input.focus();
    input.select();
    if (input.value.trim()) search(input.value, true); else clear();
  }

  function close() { if (dialog.open) dialog.close(); }

  function setLoading(on) {
    dialog.classList.toggle('is-loading', on);
    if (on) {
      status.classList.remove('is-error');
      if (status.textContent !== 'Searching…') status.textContent = 'Searching…';
    }
  }

  function clear() {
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
    if (!q.trim()) { clear(); return; }
    if (answers.has(q)) { if (request) request.abort(); render(q, answers.get(q)); return; }
    stale();
    setLoading(true);
    timer = setTimeout(() => fetchResults(q), now ? 0 : WAIT);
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
      if (input.value === q) render(q, answer.results || []);
    } catch (error) {
      if (mine.signal.aborted || input.value !== q) return;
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

  function render(q, results) {
    setLoading(false);
    shown = q;
    list.classList.remove('is-stale');
    status.classList.remove('is-error');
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

  function resultRow(result, i) {
    const li = row(i, result.url);
    const link = li.firstChild;
    const title = element('span', 'sr-title', result.title);
    if (result.section) title.append(element('span', 'sr-section', result.section));
    link.append(element('span', 'sr-kind', result.kind), title);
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

  function go(option) {
    const link = option && option.querySelector('a');
    if (!link) return false;
    close();
    location.assign(link.href);
    return true;
  }

  input.addEventListener('input', () => search(input.value, false));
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
  list.addEventListener('click', (event) => { if (event.target.closest('a')) close(); });
  dialog.querySelector('[data-search-close]').addEventListener('click', close);
  // A click on the backdrop (the dialog itself, outside its box) closes it.
  dialog.addEventListener('click', (event) => { if (event.target === dialog) close(); });
  // The close event comes a moment after the box closes: if it was opened again meanwhile, the search is the new one's.
  dialog.addEventListener('close', () => { if (dialog.open) return; if (request) request.abort(); clearTimeout(timer); setLoading(false); });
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
})();
