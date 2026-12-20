// The docs' prose tables: a table with four or more columns and a long-text column is rebuilt as record rows (see
// DESIGN.md): the first column is the key in a left rail, the long-text column keeps the reading measure, and the rest
// are labelled meta beneath it. A column is long-text when its cells average 40 or more characters across the body
// rows; the longest column after the first is the text column. Compact tables and tables of three columns or fewer stay
// tables, and so does every table without scripts.
(function () {
  // Preview marks editable text with invisible stega characters; leave tables as they are there so the admin's overlay
  // and the table block's edit mark keep working.
  if (document.body.textContent.includes('\u2064')) return;

  const tables = [...document.querySelectorAll('.prose table')];
  if (!tables.length) return;

  const clean = (value) => value.replace(/[\u2064\u200b\u200c\u200d\u2060]/g, '');
  const text = (node) => clean(node.textContent || '').replace(/\s+/g, ' ').trim();

  // Move a cell's content without its wrapping paragraph, so the record's own spacing applies. A cell with several
  // blocks keeps them; nodes move rather than clone, so scripts that already wired them stay attached.
  function moveContent(target, cell) {
    const nodes = [...cell.childNodes];
    const meaningful = nodes.filter((node) => node.nodeType !== 3 || node.textContent.trim());
    if (meaningful.length === 1 && meaningful[0].nodeType === 1 && meaningful[0].tagName === 'P') {
      target.append(...meaningful[0].childNodes);
    } else {
      target.append(...nodes);
    }
  }

  // A long PascalCase name may break between its words, never mid-word.
  function breakCode(root) {
    root.querySelectorAll('code').forEach((code) => {
      const name = code.textContent;
      if (name.length > 12 && /^([A-Z][a-z0-9]+)+$/.test(name)) {
        const parts = name.split(/(?=[A-Z])/);
        code.replaceChildren(...parts.flatMap((part, i) => (i ? [document.createElement('wbr'), part] : [part])));
      }
    });
  }

  // The nearest heading before the table names it for assistive technology.
  function previousHeading(table) {
    const prose = table.closest('.prose');
    if (!prose) return '';
    let label = '';
    for (const heading of prose.querySelectorAll('h2, h3, h4, h5, h6')) {
      if (!(heading.compareDocumentPosition(table) & Node.DOCUMENT_POSITION_FOLLOWING)) break;
      label = text(heading);
    }
    return label;
  }

  for (const table of tables) {
    const rows = [...table.rows];
    if (rows.length < 2) continue;
    const headerCells = [...rows[0].cells];
    if (!headerCells.length || !headerCells.every((cell) => cell.tagName === 'TH')) continue;
    const columns = headerCells.length;
    if (columns < 4) continue;
    const bodyRows = rows.slice(1);
    if (bodyRows.some((row) => row.cells.length !== columns)) continue;
    if (rows.some((row) => [...row.cells].some((cell) => cell.colSpan > 1 || cell.rowSpan > 1))) continue;

    const lengths = Array.from({ length: columns }, (_, i) =>
      bodyRows.reduce((sum, row) => sum + text(row.cells[i]).length, 0) / bodyRows.length);
    let body = -1;
    for (let i = 1; i < columns; i++) {
      if (body < 0 || lengths[i] > lengths[body]) body = i;
    }
    if (lengths[body] < 40) continue;

    const labels = headerCells.map(text);
    const meta = labels.map((_, i) => i).filter((i) => i !== 0 && i !== body);
    const records = document.createElement('div');
    records.className = 'prose-records';
    records.setAttribute('role', 'table');
    const name = previousHeading(table);
    if (name) records.setAttribute('aria-label', name);

    for (const row of bodyRows) {
      const record = document.createElement('div');
      record.className = 'prose-record';
      record.setAttribute('role', 'row');

      const key = document.createElement('div');
      key.className = 'prose-record-key';
      key.setAttribute('role', 'rowheader');
      moveContent(key, row.cells[0]);

      const bodyCell = document.createElement('div');
      bodyCell.className = 'prose-record-body';
      bodyCell.setAttribute('role', 'cell');

      const desc = document.createElement('div');
      desc.className = 'prose-record-desc';
      moveContent(desc, row.cells[body]);
      bodyCell.append(desc);

      const details = document.createElement('dl');
      details.className = 'prose-record-meta';
      for (const i of meta) {
        const item = document.createElement('div');
        item.className = 'm';
        const label = document.createElement('dt');
        label.className = 'ml';
        label.textContent = labels[i];
        const value = document.createElement('dd');
        value.className = 'mv';
        if (text(row.cells[i])) {
          moveContent(value, row.cells[i]);
          breakCode(value);
        } else {
          value.classList.add('mv-empty');
          value.textContent = '—';
        }
        item.append(label, value);
        details.append(item);
      }
      bodyCell.append(details);

      record.append(key, bodyCell);
      records.append(record);
    }

    table.replaceWith(records);
  }
})();
