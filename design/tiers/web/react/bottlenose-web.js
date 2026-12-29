/* Bottlenose Labs UI/UX: web tier reference components (React 18). Generated from the design system. */
(function () {
  'use strict';
  var React = window.React;
  var h = React.createElement;
  var uid = 0;
  function cx() {
    var out = [];
    for (var i = 0; i < arguments.length; i++) if (arguments[i]) out.push(arguments[i]);
    return out.join(' ');
  }

  /* ==== WEB:START ====================================================
     Web tier: components for websites and web apps. Roomier than Studio:
     16px text, 36px controls, pages that scroll. In Blazor each one maps to a MudBlazor component.
     ==================================================================== */
  function WebPage(p) { return h('div', { className: cx('wb-page', p.className), style: p.style }, p.children); }
  function WebButton(p) {
    var cls = cx('wb-btn', p.variant && p.variant !== 'default' && 'wb-btn--' + p.variant, p.className);
    if (p.href && !p.disabled) return h('a', { className: cls, href: p.href, onClick: p.onClick, 'aria-label': p['aria-label'] }, p.children);
    return h('button', { type: p.type || 'button', className: cls, disabled: p.disabled, onClick: p.onClick, 'aria-label': p['aria-label'] }, p.children);
  }
  function WebAppBar(p) {
    return h('header', { className: cx('wb-appbar', p.className) },
      h('a', { className: 'wb-appbar__brand', href: p.href || '#' }, p.logo, h('span', null, p.brand)),
      p.links ? h('nav', { className: 'wb-appbar__nav', 'aria-label': p.navLabel || 'Main' }, p.links.map(function (l) {
        return h('a', { key: l.id || l.label, href: l.href || '#', 'aria-current': l.current ? 'page' : undefined, onClick: function (e) { if (p.onNavigate) { e.preventDefault(); p.onNavigate(l.id || l.label); } } }, l.label);
      })) : null,
      h('span', { className: 'wb-grow' }),
      p.actions ? h('div', { className: 'wb-appbar__actions' }, p.actions) : null);
  }
  function WebHero(p) {
    return h('section', { className: cx('wb-hero', p.art && 'wb-hero--art', p.className) },
      h('div', null,
        p.kicker ? h('p', { className: 'wb-over' }, p.kicker) : null,
        h('h1', { className: 'wb-hero__title' }, p.title),
        p.lead ? h('p', { className: 'wb-hero__lead' }, p.lead) : null,
        p.actions ? h('div', { className: 'wb-actions' }, p.actions) : null,
        p.children),
      p.art ? h('div', { className: 'wb-hero__art' }, p.art) : null);
  }
  function WebSection(p) {
    return h('section', { className: cx('wb-section', p.className) },
      p.title ? h('div', { className: 'wb-section__head' }, h('h2', { className: 'wb-section__title' }, p.title), p.action || null) : null,
      p.children);
  }
  function WebCard(p) {
    return h('article', { className: cx('wb-card', p.className) },
      p.title ? h('h3', { className: 'wb-card__title' }, p.title) : null,
      p.children ? h('div', { className: 'wb-card__body' }, p.children) : null,
      p.action ? h('div', { className: 'wb-card__action' }, p.action) : null);
  }
  WebCard.Grid = function (p) { return h('div', { className: 'wb-cards', style: p.columns ? { gridTemplateColumns: 'repeat(' + p.columns + ', minmax(0, 1fr))' } : undefined }, p.children); };
  function WebChip(p) { return h('button', { type: 'button', className: cx('wb-chip', p.className), 'aria-pressed': !!p.pressed, onClick: p.onClick }, p.children); }
  WebChip.Group = function (p) { return h('div', { className: 'wb-chips', role: 'group', 'aria-label': p.label }, p.children); };
  function WebStatus(p) { return h('span', { className: cx('wb-status', 'wb-status--' + (p.status || 'neutral')) }, h('i', { 'aria-hidden': true }), p.children); }
  function WebTable(p) {
    var cols = p.columns || [];
    return h('div', { className: cx('wb-tablewrap', p.className) }, h('table', { className: cx('wb-table', p.dense && 'wb-table--dense'), 'aria-label': p.label },
      h('thead', null, h('tr', null, cols.map(function (c) { return h('th', { key: c.id, scope: 'col', style: { textAlign: c.align || 'left', width: c.width } }, c.label); }))),
      h('tbody', null, (p.rows || []).length ? p.rows.map(function (r, i) {
        return h('tr', { key: r.id != null ? r.id : i }, cols.map(function (c, k) {
          return h('td', { key: c.id, className: cx(c.mono && 'wb-mono', k > 0 && !c.strong && !c.render && 'wb-muted'), style: { textAlign: c.align || 'left' } }, c.render ? c.render(r) : r[c.id]);
        }));
      }) : h('tr', null, h('td', { colSpan: cols.length, className: 'wb-muted' }, p.emptyText || 'Nothing to show.')))));
  }
  var WEB_ALERT = { success: '\u2713', warning: '!', error: '\u00D7', info: 'i' };
  function WebAlert(p) {
    var st = p.status || 'info';
    return h('div', { className: cx('wb-alert', 'wb-alert--' + st, p.className), role: st === 'error' ? 'alert' : 'status' },
      h('span', { className: 'wb-alert__icon', 'aria-hidden': true }, WEB_ALERT[st]),
      h('div', { className: 'wb-alert__text' }, p.title ? h('strong', null, p.title) : null, p.children ? h('span', null, p.children) : null),
      p.action || null);
  }
  function WebCode(p) { return h('div', { className: cx('wb-code', p.className) }, p.prompt === false ? null : h('span', { className: 'wb-code__prompt', 'aria-hidden': true }, p.prompt || '$'), h('code', null, p.children)); }
  function WebTextField(p) {
    var id = React.useRef('wb-f-' + (++uid)).current;
    return h('div', { className: cx('wb-field', p.error && 'is-error', p.className), style: p.style },
      h('label', { htmlFor: id }, p.label),
      h(p.multiline ? 'textarea' : 'input', { id: id, type: p.multiline ? undefined : (p.type || 'text'), rows: p.multiline ? (p.rows || 4) : undefined, value: p.value, defaultValue: p.defaultValue, placeholder: p.placeholder, disabled: p.disabled, required: p.required,
        'aria-invalid': p.error ? true : undefined, 'aria-describedby': p.error || p.hint ? id + '-h' : undefined, onChange: function (e) { if (p.onChange) p.onChange(e.target.value); } }),
      p.error || p.hint ? h('div', { id: id + '-h', className: 'wb-field__hint' }, p.error || p.hint) : null);
  }
  function WebFooter(p) {
    return h('footer', { className: cx('wb-footer', p.className) },
      h('span', null, p.children),
      p.links ? h('nav', { 'aria-label': 'Footer' }, p.links.map(function (l) { return h('a', { key: l.label, href: l.href || '#' }, l.label); })) : null);
  }
  /* ==== WEB:END ==== */

  window.Bottlenose = Object.assign(window.Bottlenose || {}, { WebPage: WebPage, WebAppBar: WebAppBar, WebHero: WebHero, WebSection: WebSection, WebCard: WebCard, WebButton: WebButton, WebChip: WebChip, WebStatus: WebStatus, WebTable: WebTable, WebAlert: WebAlert, WebCode: WebCode, WebTextField: WebTextField, WebFooter: WebFooter });
})();
