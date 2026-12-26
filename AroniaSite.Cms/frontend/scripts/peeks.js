// The docs' name peeks (Components/Docs/InlineMarkView.razor): inline diagnostic codes keep their code and get an info
// button, and links to other docs pages get the same mark. Pointing at or focusing either opens a card with the
// diagnostic's build message and meaning, or the linked page's opening excerpt; the card's action opens the reference or
// the page. The diagnostic's words come from the embedded Docs/diagnostics.json, and its action goes to the diagnostics
// table. A page's words come from /docs-index.json (Docs/DocsSearchEndpoints.cs), fetched on first use and shared with the
// search box when it has loaded it. On touch, tapping a link opens its card first, and tapping the card's "Open page"
// opens it; if the page isn't in the index, the tap goes on to the link. Without this script the marks stay hidden by
// docs.css, and the links still work.
(function () {
  const diagnostics = [...document.querySelectorAll('.diag-peek')];
  const links = [...document.querySelectorAll('a.doc-peek')];
  if (!diagnostics.length && !links.length) return;

  // A link label with inline code or several marks is a run of adjacent anchors to the same page; keep one info mark, at
  // the end of the run, so the label doesn't show one mark per text node.
  links.forEach((link) => {
    const next = link.nextElementSibling;
    const href = link.getAttribute('href');
    if (next && next.matches?.('a.doc-peek') && next.getAttribute('href') === href) {
      link.querySelector('.info-mark')?.remove();
    }
  });

  const hoverNone = window.matchMedia('(hover: none)');
  let pageIndex = null;
  let indexPromise = null;
  let fallbackIndexPromise = null;

  const normalize = (url) => {
    try {
      const path = new URL(url, location.href).pathname.replace(/\/+$/, '');
      return path || '/';
    } catch (e) {
      return null;
    }
  };

  function fetchFallback() {
    if (!fallbackIndexPromise) {
      fallbackIndexPromise = fetch('/docs-index.json', { headers: { Accept: 'application/json' } })
        .then((response) => {
          if (!response.ok) throw new Error(String(response.status));
          return response.json();
        })
        .then((data) => Array.isArray(data.pages) ? data.pages : [])
        .catch(() => {
          fallbackIndexPromise = null;
          return null;
        });
    }
    return fallbackIndexPromise;
  }

  function loadIndex() {
    if (pageIndex) return Promise.resolve(pageIndex);
    if (indexPromise) return indexPromise;
    const shared = window.AroniaDocsIndex;
    indexPromise = Promise.resolve()
      .then(() => typeof shared === 'function' ? shared() : fetchFallback())
      .then((pages) => {
        if (!pages) {
          indexPromise = null;
          return null;
        }
        const map = new Map();
        pages.forEach((page) => {
          const path = normalize(page.url || '');
          if (path) map.set(path, page);
        });
        pageIndex = map;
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
  let touchTicket = 0;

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

  function viewportHeight() {
    return (window.visualViewport && window.visualViewport.height) || window.innerHeight;
  }

  function positionPopover() {
    if (popover.hidden || !activeTrigger) return;
    const box = activeTrigger.getBoundingClientRect();
    const card = popover.getBoundingClientRect();
    const margin = 12;
    const gap = 10;
    const height = viewportHeight();
    const above = box.top - card.height - gap;
    const below = box.bottom + gap;
    let top;
    if (above >= margin) {
      top = above;
    } else if (below + card.height <= height - margin) {
      top = below;
    } else {
      const spaceAbove = box.top - margin;
      const spaceBelow = height - margin - box.bottom;
      top = spaceAbove >= spaceBelow
        ? Math.max(margin, above)
        : Math.min(height - card.height - margin, below);
    }
    top = Math.max(margin, Math.min(top, height - card.height - margin));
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
    if (!pin && !popover.hidden && activeTrigger === trigger && popover.contains(document.activeElement)) return;
    const info = infoFor(trigger);
    if (!info) {
      closePopover(false);
      if (pageIndex) return;
      wanted = trigger;
      pendingPin = !!pin;
      loadIndex().then((index) => {
        if (!index || wanted !== trigger) return;
        if (pageFor(trigger)) showPopover(trigger, pendingPin);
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
    if (!popover.hidden && (pinned || popover.contains(document.activeElement))) return;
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

  function isRendered(node) {
    if (!node.isConnected || node.hidden || node.closest('[hidden]') || node.closest('#docs-peek')) return false;
    if (typeof node.checkVisibility === 'function' && !node.checkVisibility({ checkVisibilityCSS: true, visibilityProperty: true })) return false;
    const style = window.getComputedStyle(node);
    if (style.display === 'none' || style.visibility === 'hidden') return false;
    const details = node.closest('details');
    return !(details && !details.open && !node.closest('summary'));
  }

  function nextFocusableAfter(target) {
    const focusables = [...document.querySelectorAll('a[href], button, input, select, textarea, summary, [tabindex]')].filter((node) =>
      isRendered(node) && node.tabIndex >= 0 && !node.disabled);
    const at = focusables.indexOf(target);
    return at >= 0 ? focusables[at + 1] || null : null;
  }

  function focusInPopover(node) {
    node.focus({ preventScroll: true });
    node.scrollIntoView({ block: 'nearest' });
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
      focusInPopover(focusables[0]);
      return true;
    }
    if (!popover.contains(current)) return false;
    const at = focusables.indexOf(current);
    if (event.shiftKey) {
      event.preventDefault();
      if (at > 0) focusInPopover(focusables[at - 1]);
      else focusTrigger(activeTrigger);
      return true;
    }
    if (at === focusables.length - 1) {
      event.preventDefault();
      const next = nextFocusableAfter(triggerTarget);
      closePopover(false);
      if (next) next.focus();
      else if (triggerTarget) {
        suppressFocusShow = true;
        try { triggerTarget.focus({ preventScroll: true }); }
        finally { suppressFocusShow = false; }
      }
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
      touchTicket++;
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
      if (pageIndex === null) loadIndex();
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
      if (pageIndex === null) loadIndex();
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
      if (event.detail === 0 || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
      if (lastPointerType !== 'touch') return;
      if (pinned && activeTrigger === link) {
        touchTicket++;
        return;
      }
      const href = link.href;
      if (pageFor(link)) {
        event.preventDefault();
        touchTicket++;
        wanted = link;
        showPopover(link, true);
        return;
      }
      // The index is loaded without this page, or no load is in progress: the tap goes straight to the link.
      if (pageIndex || !indexPromise) {
        touchTicket++;
        return;
      }
      // The index is still loading: wait for it, then show the card or go on to the page.
      event.preventDefault();
      const ticket = ++touchTicket;
      const pending = indexPromise;
      pending.then((index) => {
        if (ticket !== touchTicket) return;
        if (index && pageFor(link)) {
          wanted = link;
          showPopover(link, true);
        } else {
          location.assign(href);
        }
      }).catch(() => {
        if (ticket === touchTicket) location.assign(href);
      });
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
    if (lastPointerType === 'touch' && pageIndex === null && event.target.closest('a.doc-peek')) loadIndex();
  }, true);

  document.addEventListener('click', (event) => {
    if (event.target.closest('#docs-peek, .diag-peek, .doc-peek')) return;
    touchTicket++;
    closePopover(false);
  });

  document.addEventListener('keydown', (event) => {
    if (event.key === 'Tab' && handleTab(event)) return;
    if (event.key !== 'Escape' || popover.hidden) return;
    event.preventDefault();
    touchTicket++;
    closePopover(true);
  });

  window.addEventListener('resize', () => {
    if (!popover.hidden) positionPopover();
  });
  window.addEventListener('scroll', () => {
    if (!popover.hidden) positionPopover();
  }, { passive: true });
  window.addEventListener('pagehide', () => {
    touchTicket++;
    closePopover(false);
  });
  window.addEventListener('pageshow', (event) => {
    if (event.persisted) closePopover(false);
  });

  document.documentElement.classList.add('peeks-ready');
})();
