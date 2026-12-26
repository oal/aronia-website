// The docs' name peeks (Components/Docs/InlineMarks.cs): inline diagnostic codes keep their code and get an info button,
// and links to other docs pages get the same mark. Pointing at or focusing either opens a card with the diagnostic's build
// message and meaning, or the linked page's opening excerpt; the card's action opens the reference or the page. The
// diagnostic's words come from the embedded Docs/diagnostics.json, and its action goes to the diagnostics table. A page's
// words come from /docs-index.json (Docs/DocsSearchEndpoints.cs), fetched once when this script sees such a link. On touch,
// tapping a link opens its card first, and tapping the card's "Open page" opens it. Without scripts the marks are hidden
// by docs.css, and the links still work.
(function () {
  // Preview marks editable text with invisible stega characters; there the page's text belongs to the admin, so leave
  // the marks out rather than leave inert buttons among the text the editor measures.
  if (document.body.textContent.includes('\u2064')) {
    document.querySelectorAll('.diag-peek .info-mark, .doc-peek .info-mark').forEach((mark) => mark.remove());
    return;
  }

  const diagnostics = [...document.querySelectorAll('.diag-peek')];
  const links = [...document.querySelectorAll('a.doc-peek')];
  if (!diagnostics.length && !links.length) return;

  const hoverNone = window.matchMedia('(hover: none)');
  let pageIndex = null;
  let indexPromise = null;

  const normalize = (url) => {
    try {
      const path = new URL(url, location.href).pathname.replace(/\/+$/, '');
      return path || '/';
    } catch (e) {
      return null;
    }
  };

  function loadIndex() {
    if (indexPromise) return indexPromise;
    indexPromise = fetch('/docs-index.json', { headers: { Accept: 'application/json' } })
      .then((response) => {
        if (!response.ok) throw new Error(String(response.status));
        return response.json();
      })
      .then((data) => {
        pageIndex = new Map();
        (Array.isArray(data.pages) ? data.pages : []).forEach((page) => {
          const path = normalize(page.url || '');
          if (path) pageIndex.set(path, page);
        });
        return pageIndex;
      })
      .catch(() => {
        indexPromise = null;
        return null;
      });
    return indexPromise;
  }

  function pageFor(link) {
    if (!pageIndex) return null;
    const path = normalize(link.href || '');
    return path ? pageIndex.get(path) || null : null;
  }

  function kindName(kind) {
    const label = (kind || 'Docs').trim();
    return label.endsWith('guides') ? label.slice(0, -1) : label;
  }

  function element(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined) node.textContent = text;
    return node;
  }

  const SVG = 'http://www.w3.org/2000/svg';
  function svg(tag, attributes) {
    const node = document.createElementNS(SVG, tag);
    Object.entries(attributes || {}).forEach(([name, value]) => node.setAttribute(name, value));
    return node;
  }

  function arrowIcon() {
    const icon = svg('svg', { viewBox: '0 0 16 16', width: '13', height: '13', 'aria-hidden': 'true' });
    icon.append(svg('path', {
      d: 'M3 8h9.5M9 4.5 12.5 8 9 11.5',
      fill: 'none',
      stroke: 'currentColor',
      'stroke-width': '1.6',
      'stroke-linecap': 'round',
      'stroke-linejoin': 'round',
    }));
    return icon;
  }

  function action(href, label) {
    const link = element('a', 'peek-action');
    link.href = href;
    link.append(document.createTextNode(`${label} `), arrowIcon());
    return link;
  }

  function severityClass(value) {
    const severity = (value || 'Error').toLowerCase();
    return severity === 'warning' || severity === 'info' ? severity : 'error';
  }

  const popover = element('div', 'peek-card');
  popover.id = 'docs-peek';
  popover.setAttribute('role', 'dialog');
  popover.setAttribute('aria-label', 'Preview');
  popover.hidden = true;
  document.body.append(popover);

  let activeTrigger = null;
  let pinned = false;
  let wanted = null;
  let pendingPin = false;
  let showTimer = 0;
  let hideTimer = 0;
  let lastPointerType = 'mouse';
  let suppressFocusShow = false;

  function infoFor(trigger) {
    if (trigger.classList.contains('diag-peek')) {
      const d = trigger.dataset;
      if (!d.peekCode) return null;
      return {
        kind: 'diagnostic',
        data: {
          code: d.peekCode,
          severity: d.peekSeverity || 'Error',
          title: d.peekTitle || '',
          meaning: d.peekMeaning || '',
          message: d.peekMessage || '',
          href: d.peekHref || '',
          action: d.peekAction || 'Diagnostics',
        },
      };
    }
    const page = pageFor(trigger);
    if (!page) return null;
    return {
      kind: 'page',
      data: {
        kind: kindName(page.kind),
        url: page.url || '',
        title: page.title || '',
        excerpt: page.excerpt || '',
        summary: page.summary || '',
        href: trigger.getAttribute('href') || page.url || '',
      },
    };
  }

  function renderPopover(info) {
    const d = info.data;
    popover.replaceChildren();
    const kicker = element('p', 'peek-kicker');
    let title;
    let body;
    let label;
    let actionHref;
    let actionLabel;

    if (info.kind === 'diagnostic') {
      kicker.append(element('span', 'peek-code', d.code));
      const severity = element('span', `sev sev-${severityClass(d.severity)}`);
      severity.append(element('i', 'sev-dot'), document.createTextNode(d.severity));
      kicker.append(severity);
      title = d.title;
      body = d.meaning;
      label = 'Build message';
      actionHref = d.href;
      actionLabel = d.action;
      popover.setAttribute('aria-label', `Diagnostic ${d.code}`);
    } else {
      kicker.append(element('span', 'peek-kind', d.kind));
      const dot = element('span', '', '·');
      dot.setAttribute('aria-hidden', 'true');
      kicker.append(dot, element('span', 'peek-path', d.url));
      title = d.title;
      body = d.excerpt || d.summary;
      label = d.excerpt ? 'Opening excerpt' : 'Summary';
      actionHref = d.href;
      actionLabel = 'Open page';
      popover.setAttribute('aria-label', `Preview of ${d.title}`);
    }

    const heading = element('p', 'peek-title', title);
    const meaning = element('p', 'peek-body', body);
    const detailLabel = element('p', 'peek-label', label);
    const actionLink = action(actionHref, actionLabel);
    if (info.kind === 'diagnostic') {
      popover.append(kicker, heading, meaning, detailLabel, element('code', 'peek-message', d.message), actionLink);
    } else {
      meaning.className = 'peek-excerpt';
      popover.append(kicker, heading, detailLabel, meaning, actionLink);
    }
  }

  function positionPopover() {
    if (popover.hidden || !activeTrigger) return;
    const box = activeTrigger.getBoundingClientRect();
    const card = popover.getBoundingClientRect();
    const margin = 12;
    const gap = 10;
    const above = box.top - card.height - gap;
    const below = box.bottom + gap;
    let top;
    if (above >= margin) {
      top = above;
    } else if (below + card.height <= window.innerHeight - margin) {
      top = below;
    } else {
      const spaceAbove = box.top - margin;
      const spaceBelow = window.innerHeight - margin - box.bottom;
      top = spaceAbove >= spaceBelow
        ? Math.max(margin, above)
        : Math.min(window.innerHeight - card.height - margin, below);
    }
    let left = box.left + box.width / 2 - card.width / 2;
    left = Math.max(margin, Math.min(left, window.innerWidth - card.width - margin));
    popover.style.left = `${Math.round(left)}px`;
    popover.style.top = `${Math.round(top)}px`;
  }

  function focusTarget(trigger) {
    return trigger.classList.contains('diag-peek') ? trigger.querySelector('.info-mark') : trigger;
  }

  function setDescribed(trigger, on) {
    if (!trigger) return;
    if (trigger.classList.contains('diag-peek')) {
      const button = trigger.querySelector('.info-mark');
      if (!button) return;
      if (on) {
        button.setAttribute('aria-describedby', popover.id);
        button.setAttribute('aria-expanded', 'true');
      } else {
        button.removeAttribute('aria-describedby');
        button.setAttribute('aria-expanded', 'false');
      }
    } else if (on) {
      trigger.setAttribute('aria-describedby', popover.id);
    } else {
      trigger.removeAttribute('aria-describedby');
    }
  }

  function focusTrigger(trigger) {
    const target = trigger && focusTarget(trigger);
    if (!target) return;
    suppressFocusShow = true;
    try {
      target.focus({ preventScroll: true });
    } finally {
      suppressFocusShow = false;
    }
  }

  function cancelShow() {
    clearTimeout(showTimer);
    showTimer = 0;
  }

  function cancelHide() {
    clearTimeout(hideTimer);
    hideTimer = 0;
  }

  function closePopover(returnFocus) {
    cancelShow();
    cancelHide();
    const previous = activeTrigger;
    if (previous) setDescribed(previous, false);
    const focusWasInside = popover.contains(document.activeElement);
    popover.hidden = true;
    popover.replaceChildren();
    pinned = false;
    wanted = null;
    pendingPin = false;
    activeTrigger = null;
    if (returnFocus && focusWasInside && previous) focusTrigger(previous);
  }

  function showPopover(trigger, pin) {
    cancelShow();
    cancelHide();
    const info = infoFor(trigger);
    if (!info) {
      if (pageIndex) return;
      wanted = trigger;
      pendingPin = !!pin;
      loadIndex().then((index) => {
        if (index && wanted === trigger) {
          const shouldPin = pendingPin;
          showPopover(trigger, shouldPin);
        }
      });
      return;
    }
    if (activeTrigger && activeTrigger !== trigger) setDescribed(activeTrigger, false);
    activeTrigger = trigger;
    pinned = !!pin;
    wanted = trigger;
    pendingPin = false;
    setDescribed(trigger, true);
    renderPopover(info);
    popover.hidden = false;
    positionPopover();
  }

  function scheduleShow(trigger) {
    cancelShow();
    cancelHide();
    if (!popover.hidden && pinned) return;
    wanted = trigger;
    showTimer = window.setTimeout(() => {
      if (!pinned) showPopover(trigger, false);
    }, 90);
  }

  function scheduleHide(delay) {
    if (pinned) return;
    cancelHide();
    hideTimer = window.setTimeout(() => {
      if (!pinned) closePopover(false);
    }, delay == null ? 140 : delay);
  }

  function nextFocusableAfter(target) {
    const focusables = [...document.querySelectorAll('a[href], button, input, [tabindex]')].filter((node) => {
      if (node.tabIndex < 0 || node.disabled || node.hidden || node.closest('[hidden]')) return false;
      const style = window.getComputedStyle(node);
      return style.visibility !== 'hidden' && style.display !== 'none';
    });
    const at = focusables.indexOf(target);
    return at >= 0 ? focusables[at + 1] || null : null;
  }

  function handleTab(event) {
    if (popover.hidden || !activeTrigger) return false;
    const focusables = [...popover.querySelectorAll('a[href], button, [tabindex]:not([tabindex="-1"])')];
    if (!focusables.length) return false;
    const triggerTarget = focusTarget(activeTrigger);
    const current = document.activeElement;
    if (triggerTarget && (current === triggerTarget || activeTrigger.contains(current))) {
      if (event.shiftKey) return false;
      event.preventDefault();
      focusables[0].focus({ preventScroll: true });
      return true;
    }
    if (!popover.contains(current)) return false;
    const at = focusables.indexOf(current);
    if (event.shiftKey) {
      event.preventDefault();
      (at > 0 ? focusables[at - 1] : triggerTarget).focus({ preventScroll: true });
      return true;
    }
    if (at === focusables.length - 1) {
      event.preventDefault();
      const next = nextFocusableAfter(triggerTarget);
      closePopover(false);
      if (next) next.focus({ preventScroll: true });
      else if (triggerTarget) triggerTarget.focus({ preventScroll: true });
      return true;
    }
    return false;
  }

  diagnostics.forEach((trigger) => {
    const button = trigger.querySelector('.info-mark');
    trigger.addEventListener('mouseenter', () => {
      if (hoverNone.matches) return;
      scheduleShow(trigger);
    });
    trigger.addEventListener('mouseleave', () => {
      cancelShow();
      if (wanted === trigger) wanted = null;
      scheduleHide(140);
    });
    trigger.addEventListener('focusin', () => {
      if (suppressFocusShow) return;
      if (!popover.hidden && activeTrigger === trigger && pinned) return;
      wanted = trigger;
      showPopover(trigger, false);
    });
    trigger.addEventListener('focusout', (event) => {
      if (!trigger.contains(event.relatedTarget) && !popover.contains(event.relatedTarget)) {
        if (wanted === trigger) wanted = null;
        scheduleHide(80);
      }
    });
    if (!button) return;
    button.addEventListener('click', (event) => {
      event.preventDefault();
      if (!popover.hidden && activeTrigger === trigger && pinned) closePopover(true);
      else {
        wanted = trigger;
        showPopover(trigger, true);
      }
    });
  });

  links.forEach((link) => {
    link.addEventListener('mouseenter', () => {
      if (hoverNone.matches) return;
      scheduleShow(link);
    });
    link.addEventListener('mouseleave', () => {
      cancelShow();
      if (wanted === link) wanted = null;
      scheduleHide(140);
    });
    link.addEventListener('focusin', () => {
      if (suppressFocusShow) return;
      if (!popover.hidden && activeTrigger === link && pinned) return;
      wanted = link;
      showPopover(link, false);
    });
    link.addEventListener('focusout', (event) => {
      if (!popover.contains(event.relatedTarget)) {
        if (wanted === link) wanted = null;
        scheduleHide(80);
      }
    });
    link.addEventListener('click', (event) => {
      if (event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
      const touch = lastPointerType === 'touch';
      if (!touch) return;
      if (pinned && activeTrigger === link) return;
      event.preventDefault();
      wanted = link;
      showPopover(link, true);
    });
  });

  popover.addEventListener('mouseenter', cancelHide);
  popover.addEventListener('mouseleave', () => scheduleHide(140));
  popover.addEventListener('focusin', cancelHide);
  popover.addEventListener('focusout', (event) => {
    if (!popover.contains(event.relatedTarget) && !(activeTrigger && activeTrigger.contains(event.relatedTarget))) {
      scheduleHide(80);
    }
  });

  document.addEventListener('pointerdown', (event) => {
    lastPointerType = event.pointerType || 'mouse';
  }, true);

  document.addEventListener('click', (event) => {
    if (event.target.closest('#docs-peek, .diag-peek, .doc-peek')) return;
    closePopover(false);
  });

  document.addEventListener('keydown', (event) => {
    if (event.key === 'Tab' && handleTab(event)) return;
    if (event.key !== 'Escape' || popover.hidden) return;
    event.preventDefault();
    closePopover(true);
  });

  window.addEventListener('resize', () => {
    if (!popover.hidden) positionPopover();
  });
  window.addEventListener('scroll', () => {
    if (!popover.hidden) positionPopover();
  }, { passive: true });

  if (links.length) loadIndex();
})();
