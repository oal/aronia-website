/* The front page's sections that do something: the admin tour, the content type demo and the project builder. */
(function () {
  const $ = (s, r) => r.querySelector(s), $$ = (s, r) => [...r.querySelectorAll(s)];

  // The admin tour (Components/Sections/AdminTourView.razor). A job shows its scene's screenshot at once, and the live admin
  // over it when that has drawn itself. Below 720px the scaled admin is too small to use, so the screenshot stays and the link
  // opens the admin at the phone's own width.
  document.querySelectorAll('[data-tour]').forEach((tour) => {
    const frame = $('[data-frame]', tour), buttons = $$('[data-scene]', tour);
    let poster = $('[data-poster]', tour);
    const caption = $('[data-caption]', tour), open = $('[data-open]', tour);
    if (!frame || !buttons.length) return;
    const fit = () => frame.style.setProperty('--s', String(frame.clientWidth / 1280));
    fit(); new ResizeObserver(fit).observe(frame);
    const wide = matchMedia('(min-width: 720px)');
    let timer, reveal, target = 0, seen = false;

    // Each scene's screenshot, decoded before it is shown. Without that, switching scenes faded in the old frame's
    // empty background while the new image loaded. A job's shot starts loading as soon as the pointer or focus is on it.
    const shots = new Map();
    const shotOf = ({ shot: url, srcset }) => {
      if (!shots.has(url)) {
        const img = new Image();
        // Before src, or the full picture is fetched as well.
        if (srcset) { img.sizes = frame.dataset.sizes; img.srcset = srcset; }
        img.src = url;
        shots.set(url, (img.decode ? img.decode() : Promise.resolve()).then(() => img, () => img));
      }
      return shots.get(url);
    };

    const drop = () => { clearInterval(timer); clearTimeout(reveal); frame.classList.remove('live'); $('iframe', frame)?.remove(); };
    // A scene scrolls to a field in the admin and focuses it, and the browser would scroll this page to it as well, even when
    // the reader has moved on. So the admin's scripts scroll only the admin, and until someone uses it the focus stays here.
    const contain = (admin) => {
      const inner = admin.contentWindow;
      if (!inner || inner.location.href === 'about:blank' || inner.contained) return;
      inner.contained = true;
      let used = false;
      for (const type of ['pointerdown', 'keydown']) inner.addEventListener(type, () => { used = true; }, { capture: true, once: true });
      for (const [proto, name] of [[inner.Element.prototype, 'scrollIntoView'], [inner.HTMLElement.prototype, 'focus']]) {
        const own = proto[name];
        proto[name] = function (...args) {
          const left = scrollX, top = scrollY, before = document.activeElement;
          own.apply(this, args);
          scrollTo({ left, top, behavior: 'instant' }); // This also stops a smooth scroll that has just begun.
          if (!used && before !== admin && document.activeElement === admin) { admin.blur(); if (before !== document.body) before?.focus({ preventScroll: true }); }
        };
      }
    };
    const live = (button, token) => {
      drop();
      if (!seen || !wide.matches || navigator.connection?.saveData) return;
      const admin = document.createElement('iframe');
      admin.title = 'Aronia admin, demonstration: ' + button.textContent;
      admin.width = '1280'; admin.height = '800'; admin.referrerPolicy = 'no-referrer';
      admin.src = open.href;
      frame.append(admin);
      // The admin is drawn when its page has loaded and has a heading (it shows "Loading…" until then).
      let tries = 0;
      timer = setInterval(() => {
        let drawn = false;
        try {
          contain(admin);
          const doc = admin.contentDocument;
          drawn = doc?.readyState === 'complete' && !!doc.querySelector('main h1, h1');
        } catch { drawn = tries > 50; }
        if (drawn) {
          clearInterval(timer);
          reveal = setTimeout(() => { if (token === target && admin.isConnected) frame.classList.add('live'); }, 250);
        } else if (++tries > 500) {
          if (token === target) drop(); else { clearInterval(timer); admin.remove(); }
        }
      }, 30);
    };
    const choose = async (button) => {
      const token = ++target;
      buttons.forEach((b) => b.setAttribute('aria-expanded', String(b === button)));
      open.href = open.href.replace(/scene=.*/, 'scene=' + button.dataset.scene);
      caption.replaceChildren(...$('.tour-more p', button.closest('li')).cloneNode(true).childNodes);
      if (button.dataset.shot) {
        const next = await shotOf(button.dataset);
        if (token !== target) return;
        if (poster !== next) {
          next.alt = button.dataset.alt || '';
          next.width = 1280; next.height = 800;
          next.dataset.poster = '';
          frame.insertBefore(next, $('iframe', frame));
          poster?.remove();
          poster = next;
        }
      }
      // The old frame stays up while the new screenshot decoded, so the switch is opaque either way.
      live(button, token);
    };
    const chosen = () => buttons.find((b) => b.getAttribute('aria-expanded') === 'true') || buttons[0];
    buttons.forEach((b) => {
      b.addEventListener('click', () => { if (b !== chosen()) choose(b); });
      const warm = () => { if (b.dataset.shot) shotOf(b.dataset); };
      b.addEventListener('pointerenter', warm);
      b.addEventListener('pointerdown', warm);
      b.addEventListener('focus', warm);
    });
    wide.addEventListener('change', () => live(chosen(), target));
    // The admin takes focus when it has drawn, and the browser scrolls to what has focus. So it loads when most of its frame is
    // on screen, or the frame fills most of the screen, and never while the visitor is reading something above it.
    const watch = new IntersectionObserver(([entry]) => {
      if (entry.intersectionRatio < .75 && entry.intersectionRect.height < innerHeight * .75) return;
      watch.disconnect(); seen = true; live(chosen(), target);
    }, { threshold: [.25, .4, .5, .6, .75, .9] });
    watch.observe(frame);
  });

  // The agent demo in the operations section (AgentDemo.razor): the MCP tools / CLI switch. The inactive
  // pane is out of layout (home.css), so the open one sets the height under its caption.
  document.querySelectorAll('[data-agent-demo]').forEach((demo) => {
    const tabs = $$('[data-agent-tab]', demo);
    const show = (name) => {
      demo.setAttribute('data-agent-demo', name);
      tabs.forEach((tab) => {
        const on = tab.getAttribute('data-agent-tab') === name;
        tab.setAttribute('aria-selected', String(on));
        tab.tabIndex = on ? 0 : -1;
      });
    };
    tabs.forEach((tab, i) => {
      tab.addEventListener('click', () => show(tab.getAttribute('data-agent-tab')));
      tab.addEventListener('keydown', (e) => {
        const step = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[e.key];
        if (!step) return;
        e.preventDefault();
        const next = tabs[(i + step + tabs.length) % tabs.length];
        show(next.getAttribute('data-agent-tab'));
        next.focus();
      });
    });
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

  // The model's privacy and access rules under the content type demo: reader tabs switch the Query API response, and
  // the code windows get Copy buttons once the clipboard is available.
  $$('[data-record] [data-tabs]', document).forEach((root) => {
    const tabs = $$('[role="tab"][data-tab]', root);
    if (!tabs.length) return;
    const panels = tabs.map((tab) => document.getElementById(tab.getAttribute('aria-controls')));
    const select = (index, focus) => {
      tabs.forEach((tab, i) => {
        const on = i === index;
        tab.setAttribute('aria-selected', String(on));
        tab.tabIndex = on ? 0 : -1;
        if (panels[i]) panels[i].hidden = !on;
      });
      if (focus) tabs[index].focus();
    };
    tabs.forEach((tab, i) => {
      tab.addEventListener('click', () => select(i, false));
      tab.addEventListener('keydown', (e) => {
        let next = null;
        if (e.key === 'ArrowRight' || e.key === 'ArrowDown') next = (i + 1) % tabs.length;
        else if (e.key === 'ArrowLeft' || e.key === 'ArrowUp') next = (i - 1 + tabs.length) % tabs.length;
        else if (e.key === 'Home') next = 0;
        else if (e.key === 'End') next = tabs.length - 1;
        if (next === null) return;
        e.preventDefault();
        e.stopPropagation();
        select(next, true);
      });
    });
  });
  $$('.record-rules .rule-copy', document).forEach((button) => {
    if (!navigator.clipboard) return;
    button.hidden = false;
    const label = button.textContent;
    button.addEventListener('click', async () => {
      const code = button.closest('.rule-codewin')?.querySelector('pre code');
      if (!code) return;
      try { await navigator.clipboard.writeText(code.textContent || ''); button.textContent = 'Copied'; }
      catch { button.textContent = 'Couldn’t copy'; }
      setTimeout(() => { button.textContent = label; }, 2000);
    });
  });

  // The project builder (ProjectBuilderView.razor): writes the template's command, and what the project needs.
  document.querySelectorAll('[data-builder]').forEach((builder) => {
    const form = $('form', builder), copy = $('[data-copy]', builder), hint = $('[data-name-hint]', builder);
    // What works as a folder, a project and a C# namespace: letters, digits, _ and . between parts, not starting with a digit.
    // C#'s own words get a capital, because the name is a namespace too.
    const words = new Set(('abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else ' +
      'enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null ' +
      'object operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct ' +
      'switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while').split(' '));
    const nameOf = (typed) => typed.trim().replace(/[^A-Za-z0-9_.]+/g, '').replace(/^[^A-Za-z]+/, '').replace(/\.(?=\.|$|\d)/g, '')
      .split('.').map((part) => words.has(part) ? part[0].toUpperCase() + part.slice(1) : part).join('.');
    const list = (items) => new Intl.ListFormat('en', { type: 'conjunction' }).format(items);
    const update = () => {
      const chosen = Object.fromEntries(new FormData(form)), typed = (chosen.name || '').trim(), name = nameOf(typed) || 'MySite';
      hint.textContent = typed && name !== typed ? (typed.split('.').some((part) => words.has(part)) ? 'C# keywords can’t be names.' : 'Project names have letters, digits, dots, and underscores.') + ' Using ' + name + '.' : '';
      // Each option is a span, which the line doesn't break inside.
      const options = ['--frontend ' + chosen.frontend, '--storage ' + chosen.storage, '--starter ' + chosen.starter, ...(chosen.skill ? [] : ['--skill false']), '--yes'];
      const command = $('[data-new]', builder);
      command.replaceChildren('dnx Aronia.Cli@' + command.dataset.version + ' -y -- new ' + name, ...options.flatMap((option) => {
        const span = document.createElement('span');
        span.textContent = option;
        return [' ', span];
      }));
      $('[data-dir]', builder).textContent = name;
      const needs = ['the .NET 10 SDK'], razor = chosen.frontend === 'razor';
      if (!razor) needs.push('Node.js 22 or later');
      if (chosen.storage === 'postgres') needs.push('Podman or Docker for PostgreSQL');
      const needed = $('[data-needs]', builder), text = (needs.length === 1 ? 'Requires only ' + needs[0] : 'Requires ' + list(needs)) +
        '. The site opens at localhost:' + (razor ? '5180' : '5181') + ' and the admin at localhost:5180/admin.';
      if (needed.textContent !== text) needed.textContent = text; // A screen reader reads it out when it is written.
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
