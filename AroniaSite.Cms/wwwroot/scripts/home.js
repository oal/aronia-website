/* The front page's sections that do something: the admin tour, the content type demo and the project builder. */
(function () {
  const $ = (s, r) => r.querySelector(s), $$ = (s, r) => [...r.querySelectorAll(s)];

  // The admin tour (Components/Sections/AdminTourView.razor). A job shows its scene's screenshot at once, and the live admin
  // over it when that has drawn itself. Below 720px the scaled admin is too small to use, so the screenshot stays and the link
  // opens the admin at the phone's own width.
  document.querySelectorAll('[data-tour]').forEach((tour) => {
    const frame = $('[data-frame]', tour), poster = $('[data-poster]', tour), buttons = $$('[data-scene]', tour);
    const caption = $('[data-caption]', tour), open = $('[data-open]', tour);
    if (!frame || !buttons.length) return;
    const fit = () => frame.style.setProperty('--s', String(frame.clientWidth / 1280));
    fit(); new ResizeObserver(fit).observe(frame);
    const wide = matchMedia('(min-width: 720px)');
    let timer;

    const drop = () => { clearInterval(timer); frame.classList.remove('live'); $('iframe', frame)?.remove(); };
    const live = (button) => {
      drop();
      if (!wide.matches || navigator.connection?.saveData) return;
      const admin = document.createElement('iframe');
      admin.title = 'Aronia admin, demonstration: ' + button.textContent;
      admin.width = '1280'; admin.height = '800'; admin.referrerPolicy = 'no-referrer';
      admin.src = open.href;
      frame.append(admin);
      // The admin is drawn when its page has a heading (it shows "Loading…" until then).
      let tries = 0;
      timer = setInterval(() => {
        let drawn = false;
        try { drawn = !!admin.contentDocument?.querySelector('main h1, h1'); } catch { drawn = tries > 10; }
        if (drawn) { clearInterval(timer); setTimeout(() => { if (admin.isConnected) frame.classList.add('live'); }, 250); }
        else if (++tries > 100) drop();
      }, 150);
    };
    const choose = (button) => {
      buttons.forEach((b) => b.setAttribute('aria-expanded', String(b === button)));
      open.href = open.href.replace(/scene=.*/, 'scene=' + button.dataset.scene);
      if (poster && button.dataset.shot) { poster.src = button.dataset.shot; poster.alt = button.dataset.alt || ''; }
      caption.textContent = button.closest('li').querySelector('.tour-more p').firstChild.textContent.trim();
      live(button);
    };
    const chosen = () => buttons.find((b) => b.getAttribute('aria-expanded') === 'true') || buttons[0];
    buttons.forEach((b) => b.addEventListener('click', () => { if (b !== chosen()) choose(b); }));
    wide.addEventListener('change', () => live(chosen()));

    // The first one loads after the page has, so it never holds up the headline and the picture.
    const start = () => (window.requestIdleCallback || setTimeout)(() => { if (!$('iframe', frame)) live(chosen()); });
    if (document.readyState === 'complete') start(); else addEventListener('load', start, { once: true });
  });

  // The content type demo (RecordDemoView.razor): the chosen field lights up in everything that comes from it.
  document.querySelectorAll('[data-record]').forEach((record) => {
    const buttons = $$('[data-field]', record), why = $('[data-why-text]', record);
    buttons.forEach((button) => button.addEventListener('click', () => {
      buttons.forEach((b) => b.setAttribute('aria-pressed', String(b === button)));
      $$('[data-for]', record).forEach((el) => el.classList.toggle('on', el.dataset.for === button.dataset.field));
      why.textContent = button.dataset.why;
    }));
  });

  // The project builder (ProjectBuilderView.razor): writes the template's command, and what the project needs.
  document.querySelectorAll('[data-builder]').forEach((builder) => {
    const form = $('form', builder), copy = $('[data-copy]', builder), hint = $('[data-name-hint]', builder);
    // What works as a folder, a project and a C# namespace: letters, digits, _ and . between parts, not starting with a digit.
    const nameOf = (typed) => typed.trim().replace(/[^A-Za-z0-9_.]+/g, '').replace(/^[^A-Za-z]+/, '').replace(/\.(?=\.|$|\d)/g, '');
    const list = (items) => new Intl.ListFormat('en', { type: 'conjunction' }).format(items);
    const update = () => {
      const chosen = Object.fromEntries(new FormData(form)), typed = (chosen.name || '').trim(), name = nameOf(typed) || 'MySite';
      hint.textContent = typed && name !== typed ? 'Project names have letters, digits, dots, and underscores. Using ' + name + '.' : '';
      // Each option is a span, which the line doesn't break inside.
      const options = ['--frontend ' + chosen.frontend, '--starter ' + chosen.starter, '--storage ' + chosen.storage, ...(chosen.skill ? ['--skill'] : [])];
      $('[data-new]', builder).replaceChildren('dotnet new aronia -n ' + name, ...options.flatMap((option) => {
        const span = document.createElement('span');
        span.textContent = option;
        return [' ', span];
      }));
      $('[data-dir]', builder).textContent = name;
      const needs = ['the .NET 10 SDK'], razor = chosen.frontend === 'razor';
      if (!razor) needs.push('Node.js 22 or later');
      if (chosen.storage === 'postgres') needs.push('Podman or Docker for PostgreSQL');
      $('[data-needs]', builder).textContent = 'You need ' + (needs.length === 1 ? needs[0] + ', and nothing else' : list(needs)) +
        '. The site opens at localhost:' + (razor ? '5180' : '5181') + ', and the admin at localhost:5180/admin.';
    };
    form.addEventListener('input', update);
    form.addEventListener('submit', (e) => e.preventDefault());
    update(); // A browser may have kept what was chosen before a reload.
    if (navigator.clipboard) {
      const label = copy.textContent;
      copy.hidden = false;
      copy.addEventListener('click', async () => {
        const lines = $$('[data-commands] code', builder).map((line) => line.textContent.replace(/^\$\s*/, '').trim());
        try { await navigator.clipboard.writeText(lines.join('\n')); copy.textContent = 'Copied'; } catch { copy.textContent = 'Couldn’t copy'; }
        setTimeout(() => { copy.textContent = label; }, 2000);
      });
    }
  });
})();
