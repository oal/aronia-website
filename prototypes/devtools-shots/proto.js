(function () {
  'use strict';

  const NOTES = {
    a: 'A dialog with just the picture, its caption under it, and a round close button on the corner. Click the picture or Expand.',
    b: 'A full-screen viewer: the picture as large as the screen allows, with the caption in a slim bar above it and Close at the right. No window chrome.',
    c: 'No overlay. The picture breaks out of the docs column to the full window width and the Expand button turns into Collapse.'
  };

  const dialog = document.getElementById('shot-dialog');
  const stage = document.getElementById('shot-stage');
  const image = document.getElementById('shot-image');
  const caption = document.getElementById('shot-caption');
  const viewerCaption = document.getElementById('shot-viewer-caption');
  const note = document.getElementById('proto-note');
  const figures = [...document.querySelectorAll('.shot-figure')];
  const buttons = [...document.querySelectorAll('.proto-switch button')];

  const EXPAND = '<svg width="13" height="13" viewBox="0 0 14 14" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M8.5 1H13v4.5M13 1 8.5 5.5M5.5 13H1V8.5M1 13l4.5-4.5"/></svg>Expand';
  const COLLAPSE = '<svg width="13" height="13" viewBox="0 0 14 14" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M13 1 8.5 5.5M13 1H8.5M1 13l4.5-4.5M1 13h4.5"/></svg>Collapse';

  let direction = new URLSearchParams(location.search).get('direction') || location.hash.slice(1) || 'a';
  if (!NOTES[direction]) direction = 'a';

  function setDirection(next) {
    direction = NOTES[next] ? next : 'a';
    document.body.dataset.direction = direction;
    buttons.forEach((button) => button.setAttribute('aria-pressed', String(button.dataset.direction === direction)));
    note.textContent = NOTES[direction];
    if (dialog.open) dialog.close();
    figures.forEach((figure) => figure.classList.remove('is-expanded'));
    setFigureButtons();
    history.replaceState(null, '', '#' + direction);
  }

  function setFigureButtons() {
    figures.forEach((figure) => {
      const button = figure.querySelector('.shot-expand');
      const expanded = figure.classList.contains('is-expanded');
      button.innerHTML = expanded ? COLLAPSE : EXPAND;
      button.setAttribute('aria-label', expanded ? 'Collapse the screenshot' : 'Expand the screenshot');
      button.setAttribute('aria-expanded', String(expanded));
    });
  }

  function openDialog(figure) {
    const source = figure.querySelector('.shot-picture');
    const text = figure.dataset.caption || '';
    image.src = figure.dataset.full || source.currentSrc || source.src;
    image.alt = source.alt;
    caption.textContent = text;
    viewerCaption.textContent = text;
    dialog.setAttribute('aria-label', source.alt || 'Screenshot');
    dialog.showModal();
  }

  figures.forEach((figure) => {
    const picture = figure.querySelector('.shot-picture');
    const button = figure.querySelector('.shot-expand');
    const expand = () => {
      if (direction === 'c') {
        figure.classList.toggle('is-expanded');
        if (figure.classList.contains('is-expanded')) {
          figure.style.left = '0px';
          const rect = figure.getBoundingClientRect();
          figure.style.left = `${(window.innerWidth - rect.width) / 2 - rect.left}px`;
          figure.scrollIntoView({ block: 'center', behavior: 'instant' });
        } else {
          figure.style.left = '';
        }
        setFigureButtons();
      } else {
        openDialog(figure);
      }
    };
    button.addEventListener('click', expand);
    picture.addEventListener('click', expand);
    picture.tabIndex = 0;
    picture.setAttribute('role', 'button');
    picture.setAttribute('aria-label', 'Expand the screenshot');
    picture.addEventListener('keydown', (e) => {
      if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); expand(); }
    });
  });

  dialog.addEventListener('click', (e) => {
    if (e.target === dialog) dialog.close();
  });
  dialog.querySelectorAll('.shot-close').forEach((button) => button.addEventListener('click', () => dialog.close()));

  buttons.forEach((button) => button.addEventListener('click', () => setDirection(button.dataset.direction)));
  setDirection(direction);

  // Prototype only: links elsewhere on the page do nothing.
  document.querySelectorAll('[data-toast]').forEach((link) => link.addEventListener('click', (e) => e.preventDefault()));
})();
