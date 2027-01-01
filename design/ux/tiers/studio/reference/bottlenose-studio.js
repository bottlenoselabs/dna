/* Bottlenose Labs UI/UX: studio tier reference (React 18). Behaviour reference only; the engine draws the real thing. */
(function () {
  'use strict';
  var React = window.React;
  var h = React.createElement;

  function cx() {
    var out = [];
    for (var i = 0; i < arguments.length; i++) if (arguments[i]) out.push(arguments[i]);
    return out.join(' ');
  }

  /* 16px canvas, 1.25px round strokes, about 1.5px of padding. Each entry: [stroked path, filled path]. */
  var ICONS = {"select":["M3.5 2.5l9 4.2-3.9 1.4-1.4 3.9z",""],"move":["M8 2v12M2 8h12M6 4l2-2 2 2M6 12l2 2 2-2M4 6L2 8l2 2M12 6l2 2-2 2",""],"rotate":["M13.4 8A5.4 5.4 0 1 1 12.5 5M12.5 2v3h-3",""],"scale":["M2.5 9.5h4v4h-4zM9 7l4.5-4.5M10 2.5h3.5V6",""],"play":["M5 3l8 5-8 5z",""],"pause":["M4.5 3h2v10h-2zM9.5 3h2v10h-2z",""],"step":["M4 3l7 5-7 5zM12.5 3v10",""],"stop":["M4 4h8v8H4z",""],"mesh":["M8 1.8l5.5 3v6.4l-5.5 3-5.5-3V4.8zM2.5 4.8L8 7.8l5.5-3M8 7.8v6.4",""],"light":["M8 5.5a2.5 2.5 0 1 0 0 5 2.5 2.5 0 0 0 0-5zM8 1.5V3M8 13v1.5M1.5 8H3M13 8h1.5M3.4 3.4l1.1 1.1M11.5 11.5l1.1 1.1M3.4 12.6l1.1-1.1M11.5 4.5l1.1-1.1",""],"camera":["M2 5h7.5v6H2zM9.5 7L14 4.5v7L9.5 9",""],"volume":["M2.5 5.5v-3h3M10.5 2.5h3v3M13.5 10.5v3h-3M5.5 13.5h-3v-3",""],"point":["M8 2v12M2 8h12M8 6a2 2 0 1 0 0 4 2 2 0 0 0 0-4z",""],"audio":["M2.5 6.2H5l3.5-3v9.6L5 9.8H2.5zM11 5.8a3.2 3.2 0 0 1 0 4.4M12.6 4.2a5.6 5.6 0 0 1 0 7.6",""],"particles":["M5 2.5v5M2.5 5h5M11.5 6.5v4M9.5 8.5h4M6 10.5v3M4.5 12h3",""],"script":["M5.5 3.5L2 8l3.5 4.5M10.5 3.5L14 8l-3.5 4.5",""],"material":["M8 2.5a5.5 5.5 0 1 0 0 11 5.5 5.5 0 0 0 0-11zM5 8a3 3 0 0 1 3-3",""],"texture":["M2.5 3h11v10h-11zM2.5 11L6 7.5 8.5 10l2-2 3 3","M10.5 5.1a.9.9 0 1 0 0 1.8.9.9 0 0 0 0-1.8z"],"scene":["M8 2l6 3-6 3-6-3zM2 8l6 3 6-3M2 11l6 3 6-3",""],"folder":["M2 4h4l1.5 1.5H14V13H2z",""],"file":["M4 2h5.5l3 3v9H4zM9.5 2v3h3",""],"add":["M8 3v10M3 8h10",""],"close":["M4 4l8 8M12 4l-8 8",""],"delete":["M3 4.5h10M6.5 4.5v-2h3v2M4.5 4.5l.5 9h6l.5-9M6.8 7v4M9.2 7v4",""],"search":["M7 2.5a4.5 4.5 0 1 0 0 9 4.5 4.5 0 0 0 0-9zM10.3 10.3l3.2 3.2",""],"filter":["M2.5 4.5h11M4.5 8h7M6.5 11.5h3",""],"more":["","M3.5 6.9a1.1 1.1 0 1 0 0 2.2 1.1 1.1 0 0 0 0-2.2zM8 6.9a1.1 1.1 0 1 0 0 2.2A1.1 1.1 0 0 0 8 6.9zM12.5 6.9a1.1 1.1 0 1 0 0 2.2 1.1 1.1 0 0 0 0-2.2z"],"settings":["M2 5h7M12 5h2M2 11h2M7 11h7M9 5a1.5 1.5 0 1 0 3 0 1.5 1.5 0 0 0-3 0zM4 11a1.5 1.5 0 1 0 3 0 1.5 1.5 0 0 0-3 0z",""],"undo":["M5.5 2.5l-3 3 3 3M2.5 5.5h7a3.75 3.75 0 0 1 0 7.5H6",""],"redo":["M10.5 2.5l3 3-3 3M13.5 5.5h-7a3.75 3.75 0 0 0 0 7.5H10",""],"check":["M3 8.5L6.5 12 13 4.5",""],"duplicate":["M5.5 5.5h8v8h-8zM10.5 5.5v-3h-8v8h3M9.5 7.5v4M7.5 9.5h4",""],"refresh":["M13 6.5A5.2 5.2 0 0 0 3.6 5.5M3 2.5v3h3M3 9.5a5.2 5.2 0 0 0 9.4 1M13 13.5v-3h-3",""],"visible":["M1.5 8S4 3.5 8 3.5 14.5 8 14.5 8 12 12.5 8 12.5 1.5 8 1.5 8zM8 6a2 2 0 1 0 0 4 2 2 0 0 0 0-4z",""],"hidden":["M1.5 8S4 3.5 8 3.5 14.5 8 14.5 8 12 12.5 8 12.5 1.5 8 1.5 8zM3 2.5l10 11",""],"lock":["M4 7.5h8v6H4zM5.5 7.5V5a2.5 2.5 0 0 1 5 0v2.5",""],"unlock":["M4 7.5h8v6H4zM5.5 7.5V5a2.5 2.5 0 0 1 4.8-1",""],"warning":["M8 2.2L14 13H2zM8 6.5v3","M8 10.5a.75.75 0 1 0 0 1.5.75.75 0 0 0 0-1.5z"],"error":["M8 2a6 6 0 1 0 0 12A6 6 0 0 0 8 2zM5.8 5.8l4.4 4.4M10.2 5.8l-4.4 4.4",""],"info":["M8 2a6 6 0 1 0 0 12A6 6 0 0 0 8 2zM8 7.5V11","M8 4.5A.75.75 0 1 0 8 6a.75.75 0 0 0 0-1.5z"],"success":["M8 2a6 6 0 1 0 0 12A6 6 0 0 0 8 2zM5.2 8.2l2 2 3.6-4",""],"chevron-right":["M6 3.5L10.5 8 6 12.5",""],"chevron-down":["M3.5 6L8 10.5 12.5 6",""],"grid":["M2.5 2.5h11v11h-11zM6.2 2.5v11M9.8 2.5v11M2.5 6.2h11M2.5 9.8h11",""],"sidebar":["M2 3h12v10H2zM6 3v10",""],"keyframe":["M8 2.5L13.5 8 8 13.5 2.5 8z",""],"chevron-up":["M3.5 10L8 5.5l4.5 4.5",""],"assistant":["M2.5 3h11v8h-6l-3 2.5V11h-2z",""],"capture":["M2 5h2.5l1-1.5h5l1 1.5H14v8H2zM8 6.8a2.2 2.2 0 1 0 0 4.4 2.2 2.2 0 0 0 0-4.4z",""],"annotate":["M3 13l.6-2.8L11 2.8 13.2 5l-7.4 7.4zM9.8 4L12 6.2",""],"mic":["M8 2a2 2 0 0 0-2 2v4a2 2 0 0 0 4 0V4a2 2 0 0 0-2-2zM4 8a4 4 0 0 0 8 0M8 12v2",""],"send":["M8 13V3M4 7l4-4 4 4",""],"queue":["M2.5 4h11M2.5 8h11M2.5 12h7",""],"commit":["M8 5.5a2.5 2.5 0 1 0 0 5 2.5 2.5 0 0 0 0-5zM2 8h3.5M10.5 8H14",""],"terminal":["M2 3h12v10H2zM4.5 6.5l2 1.5-2 1.5M8 10h3",""],"record":["M8 2.5a5.5 5.5 0 1 0 0 11 5.5 5.5 0 0 0 0-11z","M8 5.5a2.5 2.5 0 1 0 0 5 2.5 2.5 0 0 0 0-5z"],"replay":["M3 8a5 5 0 1 0 1.6-3.7M3 2.5v3h3","M6.8 6l3.2 2-3.2 2z"],"chevron-left":["M10 3.5L5.5 8l4.5 4.5",""],"calendar":["M2.5 3.5h11v10h-11zM2.5 6.5h11M5.5 2v3M10.5 2v3",""],"import":["M8 2v8M4.5 6.5L8 10l3.5-3.5M2.5 10.5v3h11v-3",""],"bolt":["M9 1.5L3.5 9H8l-1 5.5L12.5 7H8z",""],"cook":["M2 3h5v4H2zM9 9h5v4H9zM4.5 7v3.5H9M7.5 8.5l2 2-2 2",""],"wireframe":["M8 2a6 6 0 1 0 0 12A6 6 0 0 0 8 2zM2 8h12M8 2c-2.5 2-2.5 10 0 12M8 2c2.5 2 2.5 10 0 12",""]};

  function Icon(p) {
    var d = ICONS[p.name];
    if (!d) return null;
    var size = p.size || 16;
    return h('svg', {
      className: cx('ee-icon', p.className), width: size, height: size, viewBox: '0 0 16 16', focusable: 'false',
      role: p.label ? 'img' : undefined, 'aria-label': p.label || undefined, 'aria-hidden': p.label ? undefined : true
    },
      d[0] ? h('path', { d: d[0], fill: 'none', stroke: 'currentColor', strokeWidth: 1.25, strokeLinecap: 'round', strokeLinejoin: 'round' }) : null,
      d[1] ? h('path', { d: d[1], fill: 'currentColor' }) : null);
  }
  Icon.names = Object.keys(ICONS);

  function Chevron(open) {
    return h(Icon, { name: open ? 'chevron-down' : 'chevron-right', size: 12 });
  }

  function Button(p) {
    var variant = p.variant && p.variant !== 'default' ? 'ee-btn--' + p.variant : null;
    return h('button', {
      type: p.type || 'button',
      className: cx('ee-btn', variant, p.block && 'ee-btn--block', p.icon && p.children == null && 'ee-btn--icon', p.className),
      disabled: p.disabled,
      'data-autofocus': p.autoFocus ? true : undefined,
      title: p.title,
      'aria-label': p['aria-label'],
      'aria-pressed': p.pressed == null ? undefined : !!p.pressed,
      onClick: p.onClick
    }, p.icon, p.children);
  }

  function Panel(p) {
    var st = React.useState(!!p.defaultCollapsed);
    var collapsed = !!p.collapsible && st[0];
    var title = h('span', { className: 'ee-panel__title' }, p.title);
    var header = p.title == null ? null : h('div', { className: cx('ee-panel__header', p.collapsible && 'ee-panel__header--toggle') },
      p.collapsible
        ? h('button', { type: 'button', className: 'ee-panel__toggle', 'aria-expanded': !collapsed, onClick: function () { st[1](!st[0]); } }, Chevron(!collapsed), title)
        : title,
      p.actions);
    return h('section', { className: cx('ee-panel', p.className), style: p.style },
      header,
      collapsed ? null : h('div', { className: cx('ee-panel__body', p.padded && 'ee-panel__body--padded') }, p.children));
  }

  function TabBar(p) {
    var tabs = p.tabs || [];
    function pick(id) { if (p.onChange) p.onChange(id); }
    function onKey(e, i) {
      var d = e.key === 'ArrowRight' ? 1 : e.key === 'ArrowLeft' ? -1 : 0;
      if (d) {
        e.preventDefault();
        var n = (i + d + tabs.length) % tabs.length;
        pick(tabs[n].id);
        var el = e.currentTarget.parentNode.querySelectorAll('[role="tab"]')[n];
        if (el) el.focus();
      } else if (e.key === 'Enter' || e.key === ' ') {
        e.preventDefault();
        pick(tabs[i].id);
      }
    }
    return h('div', { className: cx('ee-tabs', p.className), role: 'tablist', 'aria-label': p.label },
      tabs.map(function (t, i) {
        var on = t.id === p.active;
        return h('div', {
          key: t.id, role: 'tab', tabIndex: on ? 0 : -1, 'aria-selected': on, className: 'ee-tab',
          draggable: p.onTabDragStart ? true : undefined,
          onDragStart: p.onTabDragStart ? function (e) { p.onTabDragStart(t.id, e); } : undefined, onDragEnd: p.onTabDragEnd,
          onClick: function () { pick(t.id); },
          onKeyDown: function (e) { onKey(e, i); }
        },
          t.icon,
          h('span', { className: 'ee-tab__label' }, t.label),
          t.badge || null,
          t.dirty ? h('span', { className: 'ee-tab__dirty', role: 'img', 'aria-label': 'unsaved changes', title: 'Unsaved changes' }, '\u25CF') : null,
          p.onClose && t.closable !== false
            ? h('button', { type: 'button', tabIndex: -1, className: 'ee-tab__close', 'aria-label': 'Close ' + t.label, onClick: function (e) { e.stopPropagation(); p.onClose(t.id); } }, '\u00D7')
            : null);
      }),
      p.trailing ? h('div', { className: 'ee-tabs__trailing' }, p.trailing) : null);
  }

  function TreeRow(p) {
    var depth = p.depth || 0;
    var branch = p.expanded !== undefined;
    var where = React.useState(null);
    function at(e) { var r = e.currentTarget.getBoundingClientRect(), y = (e.clientY - r.top) / r.height; return p.dropInside === false ? (y < 0.5 ? 'before' : 'after') : y < 0.25 ? 'before' : y > 0.75 ? 'after' : 'inside'; }
    function toggle(e) { if (e) e.stopPropagation(); if (p.onToggle) p.onToggle(); }
    function onKey(e) {
      if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); if (p.onSelect) p.onSelect(e); }
      else if (branch && ((e.key === 'ArrowRight' && !p.expanded) || (e.key === 'ArrowLeft' && p.expanded))) { e.preventDefault(); toggle(); }
    }
    return h('div', {
      role: 'treeitem', 'aria-level': depth + 1, 'aria-selected': !!p.selected, 'aria-expanded': branch ? !!p.expanded : undefined,
      tabIndex: p.tabIndex == null ? 0 : p.tabIndex,
      className: cx('ee-row', p.muted && 'ee-row--muted', where[0] && 'is-drop-' + where[0], p.className),
      draggable: p.drag ? true : undefined,
      onDragStart: p.drag ? function (e) { e.stopPropagation(); dndStart(e, p.drag); } : undefined, onDragEnd: p.drag ? dndEnd : undefined,
      onDragOver: p.onDrop ? function (e) { if (!dndOk(p.accept) || (p.drag && DND.cur.data === p.drag.data)) return; e.preventDefault(); var w = at(e); if (w !== where[0]) where[1](w); } : undefined,
      onDragLeave: p.onDrop ? function () { where[1](null); } : undefined,
      onDrop: p.onDrop ? function (e) { if (!dndOk(p.accept)) return; e.preventDefault(); e.stopPropagation(); var c = DND.cur, w = at(e); where[1](null); dndEnd(); p.onDrop(c.data, w, c.type); } : undefined,
      style: { paddingLeft: 'calc(var(--space-1) + ' + depth + ' * var(--space-4))' },
      onClick: p.onSelect, onKeyDown: onKey
    },
      h('span', { className: 'ee-row__chev', 'aria-hidden': true, onClick: branch ? toggle : undefined }, branch ? Chevron(!!p.expanded) : null),
      p.icon ? h('span', { className: 'ee-row__icon', 'aria-hidden': true }, p.icon) : null,
      h('span', { className: 'ee-row__label' }, p.label),
      p.trailing ? h('span', { className: 'ee-row__trailing' }, p.trailing) : null);
  }

  var GRIP = h('svg', { width: 12, height: 12, viewBox: '0 0 12 12', 'aria-hidden': true },
    h('path', { d: 'M4 3L1 6l3 3M8 3l3 3-3 3', fill: 'none', stroke: 'currentColor', strokeWidth: 1.5, strokeLinecap: 'round', strokeLinejoin: 'round' }));

  function NumberScrubber(p) {
    var step = p.step == null ? 0.1 : p.step;
    var precision = p.precision == null ? 2 : p.precision;
    var controlled = p.value !== undefined;
    var inner = React.useState(p.defaultValue == null ? 0 : p.defaultValue);
    var draft = React.useState(null);
    var drag = React.useRef(null);
    var v = controlled ? p.value : inner[0];

    function set(n) {
      if (typeof n !== 'number' || isNaN(n)) return;
      if (p.min != null) n = Math.max(p.min, n);
      if (p.max != null) n = Math.min(p.max, n);
      n = Number(n.toFixed(6));
      if (!controlled) inner[1](n);
      if (p.onChange) p.onChange(n);
    }
    function commit() {
      if (draft[0] !== null) { set(parseFloat(draft[0])); draft[1](null); }
    }
    function down(e) {
      if (p.disabled) return;
      e.preventDefault();
      if (e.currentTarget.setPointerCapture) e.currentTarget.setPointerCapture(e.pointerId);
      drag.current = { x: e.clientX, v: v };
    }
    function move(e) {
      var d = drag.current;
      if (!d) return;
      var k = e.shiftKey ? 10 : e.altKey ? 0.1 : 1;
      set(d.v + Math.round(e.clientX - d.x) * step * k);
    }
    function up() { drag.current = null; }
    function onKey(e) {
      if (e.key === 'Enter') { commit(); }
      else if (e.key === 'Escape') { draft[1](null); }
      else if (e.key === 'ArrowUp' || e.key === 'ArrowDown') {
        e.preventDefault();
        var base = draft[0] !== null ? parseFloat(draft[0]) : v;
        if (isNaN(base)) base = v;
        draft[1](null);
        set(base + (e.key === 'ArrowUp' ? 1 : -1) * step * (e.shiftKey ? 10 : 1));
      }
    }
    var axis = p.axis ? String(p.axis).toLowerCase() : null;
    var name = p['aria-label'] || p.label || (axis ? axis.toUpperCase() : 'Value');
    return h('span', { className: cx('ee-num', p.disabled && 'ee-num--disabled', p.invalid && 'ee-num--invalid', p.className), style: p.style },
      h('span', {
        className: cx('ee-num__handle', axis && 'ee-num__handle--' + axis),
        title: 'Drag to change. Shift: \u00D710, Alt: \u00D70.1', 'aria-hidden': true,
        onPointerDown: down, onPointerMove: move, onPointerUp: up, onPointerCancel: up
      }, axis ? axis.toUpperCase() : GRIP),
      h('input', {
        className: 'ee-num__input', type: 'text', inputMode: 'decimal', role: 'spinbutton', spellCheck: false, autoComplete: 'off',
        'aria-label': name, 'aria-valuenow': v, 'aria-valuemin': p.min, 'aria-valuemax': p.max,
        disabled: p.disabled,
        value: draft[0] !== null ? draft[0] : Number(v).toFixed(precision),
        onChange: function (e) { draft[1](e.target.value); },
        onFocus: function (e) { e.target.select(); },
        onBlur: commit, onKeyDown: onKey
      }),
      p.unit ? h('span', { className: 'ee-num__unit', 'aria-hidden': true }, p.unit) : null);
  }

  function VectorField(p) {
    var axes = p.axes || ['x', 'y', 'z'];
    var controlled = p.value !== undefined;
    var inner = React.useState(p.defaultValue || axes.map(function () { return 0; }));
    var val = controlled ? p.value : inner[0];
    function setAt(i, n) {
      var next = val.slice();
      next[i] = n;
      if (!controlled) inner[1](next);
      if (p.onChange) p.onChange(next);
    }
    return h('div', { className: cx('ee-vec', p.className), role: 'group', 'aria-label': p.label },
      p.label ? h('span', { className: 'ee-vec__label' }, p.label) : null,
      axes.map(function (a, i) {
        return h(NumberScrubber, {
          key: a, axis: a, value: val[i], step: p.step, precision: p.precision, disabled: p.disabled,
          'aria-label': (p.label ? p.label + ' ' : '') + String(a).toUpperCase(),
          onChange: function (n) { setAt(i, n); }
        });
      }));
  }

  /* ---------- popups ---------- */

  function usePopup() {
    var st = React.useState(null);
    var anchor = React.useRef(null);
    var pop = React.useRef(null);
    function close() { st[1](null); }
    function open(rows, width) {
      var r = anchor.current.getBoundingClientRect();
      var est = (rows || 6) * 24 + 12;
      var top = r.bottom + 2;
      if (top + est > window.innerHeight && r.top - est - 2 > 0) top = r.top - est - 2;
      st[1]({ left: Math.max(4, Math.min(r.left, window.innerWidth - (width || r.width) - 4)), top: top, minWidth: r.width });
    }
    var isOpen = !!st[0];
    React.useEffect(function () {
      if (!isOpen) return undefined;
      function down(e) {
        if (pop.current && pop.current.contains(e.target)) return;
        if (anchor.current && anchor.current.contains(e.target)) return;
        close();
      }
      document.addEventListener('pointerdown', down, true);
      window.addEventListener('resize', close);
      return function () {
        document.removeEventListener('pointerdown', down, true);
        window.removeEventListener('resize', close);
      };
    }, [isOpen]);
    return { pos: st[0], open: open, close: close, anchor: anchor, pop: pop };
  }

  /* ---------- Checkbox ---------- */

  function Checkbox(p) {
    var controlled = p.checked !== undefined;
    var inner = React.useState(!!p.defaultChecked);
    var on = controlled ? !!p.checked : inner[0];
    var ref = React.useRef(null);
    React.useEffect(function () { if (ref.current) ref.current.indeterminate = !!p.indeterminate; }, [p.indeterminate]);
    return h('label', { className: cx('ee-check', p.disabled && 'ee-check--disabled', p.className) },
      h('input', {
        ref: ref, type: 'checkbox', className: 'ee-check__input', checked: on, disabled: p.disabled, 'aria-label': p['aria-label'],
        onChange: function (e) { if (!controlled) inner[1](e.target.checked); if (p.onChange) p.onChange(e.target.checked); }
      }),
      h('span', { className: 'ee-check__box', 'aria-hidden': true },
        p.indeterminate ? h('span', { className: 'ee-check__dash' }) : on ? h(Icon, { name: 'check', size: 12 }) : null),
      p.children != null ? h('span', { className: 'ee-check__label' }, p.children) : null);
  }

  /* ---------- TextField ---------- */

  function TextField(p) {
    var controlled = p.value !== undefined;
    var inner = React.useState(p.defaultValue || '');
    var val = controlled ? p.value : inner[0];
    return h('span', { className: cx('ee-field', p.mono && 'ee-field--mono', p.multiline && 'ee-field--multi', p.invalid && 'ee-field--invalid', p.disabled && 'ee-field--disabled', p.className), style: p.style },
      p.icon ? h('span', { className: 'ee-field__icon', 'aria-hidden': true }, p.icon) : null,
      h(p.multiline ? 'textarea' : 'input', {
        className: 'ee-field__input', type: p.multiline ? undefined : p.type || 'text', rows: p.multiline ? p.rows || 3 : undefined,
        value: val, placeholder: p.placeholder, disabled: p.disabled,
        'aria-label': p.label, 'aria-invalid': p.invalid || undefined, spellCheck: false, autoComplete: 'off',
        onChange: function (e) { if (!controlled) inner[1](e.target.value); if (p.onChange) p.onChange(e.target.value); },
        onKeyDown: p.onKeyDown, onBlur: p.onBlur
      }));
  }

  /* ---------- Menu ---------- */

  function isItem(el) { var r = el.getAttribute && el.getAttribute('role'); return !!r && r.indexOf('menuitem') === 0; }
  function menuRows(el) {
    var out = [];
    for (var i = 0; i < el.children.length; i++) {
      var c = el.children[i];
      var row = isItem(c) ? c : (c.className === 'ee-menu__wrap' ? c.firstChild : null);
      if (row && row.getAttribute('aria-disabled') !== 'true') out.push(row);
    }
    return out;
  }

  function Menu(p) {
    var items = p.items || [];
    var sub = React.useState(null);
    var ref = React.useRef(null);
    var hasMark = items.some(function (it) { return it.icon || it.checked !== undefined; });
    React.useEffect(function () {
      if (p.autoFocus && ref.current) { var rows = menuRows(ref.current), first = rows[0]; rows.forEach(function (r) { if (r.getAttribute('role') === 'menuitemradio' && r.getAttribute('aria-checked') === 'true') first = r; }); if (first) first.focus(); }
    }, []);
    function activate(it, e) {
      if (it.disabled) return;
      if (it.items) { openSub(it, e, true); return; }
      if (p.onSelect) p.onSelect(it.id, it);
    }
    function openSub(it, e, focusIn) {
      sub[1](it.id);
      if (!focusIn) return;
      var wrap = e.currentTarget.parentNode;
      setTimeout(function () { var m = wrap.querySelector('.ee-menu--sub'); var rows = m ? menuRows(m) : []; if (rows[0]) rows[0].focus(); }, 0);
    }
    function onKey(it, e) {
      var rows = menuRows(ref.current), i = rows.indexOf(e.currentTarget), k = e.key, done = true;
      if (k === 'ArrowDown') rows[(i + 1) % rows.length].focus();
      else if (k === 'ArrowUp') rows[(i - 1 + rows.length) % rows.length].focus();
      else if (k === 'Home') rows[0].focus();
      else if (k === 'End') rows[rows.length - 1].focus();
      else if (k === 'Enter' || k === ' ') activate(it, e);
      else if (k === 'ArrowRight' && it.items && !it.disabled) openSub(it, e, true);
      else if (k === 'Escape' && p.onClose) p.onClose();
      else if (k === 'ArrowLeft' && p.sub && p.onClose) p.onClose();
      else done = false;
      if (done) { e.preventDefault(); e.stopPropagation(); }
    }
    return h('div', { ref: ref, role: 'menu', 'aria-label': p.label, className: cx('ee-menu', p.sub && 'ee-menu--sub', p.className), style: p.style },
      items.map(function (it, n) {
        if (it.separator) return h('div', { key: 's' + n, role: 'separator', className: 'ee-menu__sep' });
        if (it.heading) return h('div', { key: 'h' + n, className: 'ee-menu__heading' }, it.heading);
        var open = !!it.items && sub[0] === it.id;
        var role = it.radio ? 'menuitemradio' : it.checked !== undefined ? 'menuitemcheckbox' : 'menuitem';
        var row = h('div', {
          key: it.id, role: role, tabIndex: -1, className: cx('ee-menu__item', open && 'is-open'),
          'aria-disabled': it.disabled ? true : undefined,
          'aria-checked': it.checked !== undefined ? !!it.checked : undefined,
          'aria-haspopup': it.items ? 'menu' : undefined, 'aria-expanded': it.items ? open : undefined,
          onClick: function (e) { activate(it, e); },
          onMouseEnter: function (e) { if (it.disabled) return; e.currentTarget.focus(); if (it.items) openSub(it, e, false); else sub[1](null); },
          onKeyDown: function (e) { onKey(it, e); }
        },
          hasMark ? h('span', { className: 'ee-menu__mark', 'aria-hidden': true }, it.checked ? h(Icon, { name: 'check' }) : it.icon || null) : null,
          h('span', { className: 'ee-menu__label' }, it.label),
          it.shortcut ? h('span', { className: 'ee-menu__key' }, it.shortcut) : null,
          it.items ? h(Icon, { name: 'chevron-right', size: 12 }) : null);
        if (!it.items) return row;
        return h('div', { key: it.id, className: 'ee-menu__wrap' }, row,
          open ? h(Menu, {
            sub: true, label: typeof it.label === 'string' ? it.label : undefined, items: it.items, onSelect: p.onSelect,
            onClose: function () { sub[1](null); var rows = menuRows(ref.current); for (var i = 0; i < rows.length; i++) if (rows[i].getAttribute('aria-expanded') === 'true') { rows[i].focus(); break; } }
          }) : null);
      }));
  }

  /* ---------- Dropdown ---------- */

  function Dropdown(p) {
    var options = p.options || [];
    var controlled = p.value !== undefined;
    var inner = React.useState(p.defaultValue !== undefined ? p.defaultValue : (options[0] ? options[0].value : undefined));
    var val = controlled ? p.value : inner[0];
    var pu = usePopup();
    var cur = null;
    options.forEach(function (o) { if (o.value === val) cur = o; });
    function shut() { pu.close(); if (pu.anchor.current) pu.anchor.current.focus(); }
    function pick(v) { if (!controlled) inner[1](v); if (p.onChange) p.onChange(v); shut(); }
    function toggle() { if (pu.pos) pu.close(); else pu.open(options.length); }
    return h('span', { className: cx('ee-dd', p.invalid && 'ee-dd--invalid', p.className), style: p.style },
      h('button', {
        ref: pu.anchor, type: 'button', className: 'ee-dd__btn', disabled: p.disabled,
        'aria-haspopup': 'menu', 'aria-expanded': !!pu.pos,
        'aria-label': p.label ? p.label + ': ' + (cur ? cur.label : 'none') : undefined,
        onClick: toggle,
        onKeyDown: function (e) { if (e.key === 'ArrowDown' && !pu.pos) { e.preventDefault(); pu.open(options.length); } }
      },
        cur && cur.icon ? cur.icon : null,
        h('span', { className: 'ee-dd__label' }, cur ? cur.label : p.placeholder || ''),
        h(Icon, { name: 'chevron-down', size: 12 })),
      pu.pos ? h('div', { ref: pu.pop, className: 'ee-pop', style: { left: pu.pos.left, top: pu.pos.top, minWidth: pu.pos.minWidth } },
        h(Menu, {
          label: p.label, autoFocus: true, style: { minWidth: pu.pos.minWidth },
          items: options.map(function (o, i) { return { id: String(i), label: o.label, checked: o.value === val, radio: true, disabled: o.disabled }; }),
          onSelect: function (id) { pick(options[+id].value); }, onClose: shut
        })) : null);
  }

  /* ---------- MenuBar ---------- */

  function MenuBar(p) {
    var menus = p.menus || [];
    var open = React.useState(null);
    var ref = React.useRef(null);
    var pop = React.useRef(null);
    function btn(i) { return ref.current.querySelectorAll('.ee-menubar__item')[i]; }
    function show(i) { var r = btn(i).getBoundingClientRect(); open[1]({ i: i, left: r.left, top: r.bottom + 2 }); }
    function close(refocus) { var o = open[0]; open[1](null); if (refocus && o) btn(o.i).focus(); }
    var isOpen = !!open[0];
    React.useEffect(function () {
      if (p.defaultOpen == null) return;
      for (var i = 0; i < menus.length; i++) if (menus[i].id === p.defaultOpen) show(i);
    }, []);
    React.useEffect(function () {
      if (!isOpen) return undefined;
      function down(e) {
        if (pop.current && pop.current.contains(e.target)) return;
        if (ref.current && ref.current.contains(e.target)) return;
        open[1](null);
      }
      function gone() { open[1](null); }
      document.addEventListener('pointerdown', down, true);
      window.addEventListener('resize', gone);
      return function () { document.removeEventListener('pointerdown', down, true); window.removeEventListener('resize', gone); };
    }, [isOpen]);
    function step(i, d, openIt) {
      var n = (i + d + menus.length) % menus.length;
      if (openIt) show(n); else btn(n).focus();
    }
    return h('div', { ref: ref, role: 'menubar', 'aria-label': p.label || 'Menu bar', className: cx('ee-menubar', p.className) },
      menus.map(function (m, i) {
        var on = isOpen && open[0].i === i;
        return h('button', {
          key: m.id, type: 'button', role: 'menuitem', className: 'ee-menubar__item', 'aria-haspopup': 'menu', 'aria-expanded': on,
          tabIndex: i === 0 ? 0 : -1,
          onClick: function () { if (on) close(false); else show(i); },
          onMouseEnter: function () { if (isOpen && !on) show(i); },
          onKeyDown: function (e) {
            if (e.key === 'ArrowDown' || e.key === 'Enter' || e.key === ' ') { e.preventDefault(); show(i); }
            else if (e.key === 'ArrowRight') { e.preventDefault(); step(i, 1, false); }
            else if (e.key === 'ArrowLeft') { e.preventDefault(); step(i, -1, false); }
          }
        }, m.label);
      }),
      isOpen ? h('div', {
        ref: pop, className: 'ee-pop', style: { left: open[0].left, top: open[0].top },
        onKeyDown: function (e) {
          if (e.key === 'ArrowRight') { e.preventDefault(); step(open[0].i, 1, true); }
          else if (e.key === 'ArrowLeft') { e.preventDefault(); step(open[0].i, -1, true); }
        }
      },
        h(Menu, {
          key: menus[open[0].i].id, label: menus[open[0].i].label, items: menus[open[0].i].items, autoFocus: true,
          onSelect: function (id, it) { close(true); if (p.onSelect) p.onSelect(id, it); },
          onClose: function () { close(true); }
        })) : null);
  }

  /* ---------- Toolbar ---------- */

  function Toolbar(p) {
    return h('div', { role: 'toolbar', 'aria-label': p.label, className: cx('ee-toolbar', p.className) },
      h('div', { className: 'ee-toolbar__zone' }, p.leading),
      h('div', { className: 'ee-toolbar__zone ee-toolbar__zone--center' }, p.center),
      h('div', { className: 'ee-toolbar__zone ee-toolbar__zone--trailing' }, p.trailing));
  }
  Toolbar.Group = function ToolbarGroup(p) { return h('div', { role: 'group', 'aria-label': p.label, className: 'ee-toolbar__group' }, p.children); };
  Toolbar.Title = function ToolbarTitle(p) { return h('span', { className: 'ee-toolbar__title' }, p.children); };

  /* ---------- Timeline ---------- */

  function Timeline(p) {
    var length = p.length || 120, fps = p.fps || 24, tracks = p.tracks || [];
    var controlled = p.current !== undefined;
    var inner = React.useState(p.defaultCurrent || 0);
    var cur = controlled ? p.current : inner[0];
    var lanes = React.useRef(null);
    var drag = React.useRef(false);
    var wid = React.useState(0);
    React.useEffect(function () {
      var el = lanes.current;
      if (!el) return undefined;
      function measure() { wid[1](el.clientWidth); }
      measure();
      if (typeof ResizeObserver === 'undefined') return undefined;
      var ro = new ResizeObserver(measure);
      ro.observe(el);
      return function () { ro.disconnect(); };
    }, []);
    var maxTicks = wid[0] ? Math.max(2, Math.floor(wid[0] / 56)) : 12;
    function set(f) {
      f = Math.max(0, Math.min(length, Math.round(f)));
      if (!controlled) inner[1](f);
      if (p.onScrub) p.onScrub(f);
    }
    function frameAt(e) {
      var r = lanes.current.getBoundingClientRect();
      var pad = parseFloat(getComputedStyle(lanes.current).getPropertyValue('--space-3')) || 12;
      return (e.clientX - r.left - pad) / (r.width - 2 * pad) * length;
    }
    function down(e) {
      if (e.target.closest && e.target.closest('.ee-tl__key')) return;
      if (e.currentTarget.setPointerCapture) e.currentTarget.setPointerCapture(e.pointerId);
      drag.current = true;
      set(frameAt(e));
    }
    function move(e) { if (drag.current) set(frameAt(e)); }
    function up() { drag.current = false; }
    function onKey(e) {
      var k = e.key, d = e.shiftKey ? 10 : 1;
      if (k === 'ArrowRight') set(cur + d); else if (k === 'ArrowLeft') set(cur - d);
      else if (k === 'Home') set(0); else if (k === 'End') set(length); else return;
      e.preventDefault();
    }
    function left(f) { return 'calc(var(--space-3) + (100% - 2 * var(--space-3)) * ' + (f / length).toFixed(5) + ')'; }
    var steps = [1, 2, 5, 10, Math.round(fps / 2), fps, fps * 2, fps * 5, fps * 10, fps * 30, fps * 60].sort(function (a, b) { return a - b; });
    var step = steps[steps.length - 1];
    for (var s = 0; s < steps.length; s++) if (steps[s] > 0 && length / steps[s] <= maxTicks) { step = steps[s]; break; }
    var ticks = [];
    for (var f = 0; f <= length; f += step) ticks.push(f);
    var sel = p.selectedKey;
    return h('div', { className: cx('ee-tl', p.className), style: p.style },
      h('div', { className: 'ee-tl__labels', style: { width: p.labelWidth || 168 } },
        h('div', { className: 'ee-tl__corner' },
          h('span', { className: 'ee-tl__frame' }, String(cur)),
          h('span', { className: 'ee-tl__of' }, '/ ' + length + ' \u00B7 ' + (cur / fps).toFixed(2) + ' s')),
        tracks.map(function (t) {
          return h(TreeRow, {
            key: t.id, label: t.label, depth: t.depth, icon: t.icon, expanded: t.expanded, muted: t.muted, tabIndex: -1,
            selected: p.selectedTrack === t.id,
            onSelect: p.onSelectTrack ? function () { p.onSelectTrack(t.id); } : undefined,
            onToggle: p.onToggleTrack ? function () { p.onToggleTrack(t.id); } : undefined
          });
        })),
      h('div', { ref: lanes, className: 'ee-tl__lanes', onPointerDown: down, onPointerMove: move, onPointerUp: up, onPointerCancel: up },
        h('div', {
          className: 'ee-tl__ruler', role: 'slider', tabIndex: 0, 'aria-label': p.label || 'Current frame', 'aria-orientation': 'horizontal',
          'aria-valuemin': 0, 'aria-valuemax': length, 'aria-valuenow': cur, 'aria-valuetext': 'Frame ' + cur + ' of ' + length, onKeyDown: onKey
        },
          ticks.map(function (t) { return h('span', { key: t, className: cx('ee-tl__tick', t === length && t > 0 && 'ee-tl__tick--end'), style: { left: left(t) } }, t === length && t > 0 ? null : p.format === 'time' ? (t / fps).toFixed(1) + 's' : String(t)); })),
        tracks.map(function (t) {
          return h('div', { key: t.id, className: 'ee-tl__lane' },
            (t.keys || []).map(function (k) {
              var on = !!sel && sel.track === t.id && sel.frame === k;
              return h('button', {
                key: k, type: 'button', tabIndex: -1, 'aria-pressed': on,
                className: cx('ee-tl__key', t.axis && 'ee-tl__key--' + t.axis, t.summary && 'ee-tl__key--summary'),
                'aria-label': (typeof t.label === 'string' ? t.label : 'Track') + ' key at frame ' + k, style: { left: left(k) },
                onClick: function () { if (p.onSelectKey) p.onSelectKey({ track: t.id, frame: k }); }
              });
            }));
        }),
        ticks.map(function (t) { return h('span', { key: 'g' + t, className: 'ee-tl__grid', style: { left: left(t) } }); }),
        h('span', { className: 'ee-tl__playhead', style: { left: left(cur) } })));
  }

  /* ---------- Field, Separator ---------- */

  var uid = 0;

  function Field(p) {
    var own = p.labelWidth ? { '--ee-label-w': p.labelWidth + 'px' } : undefined;
    var row = h('div', { className: cx('ee-fieldrow', p.className), style: own },
      h('span', { className: 'ee-fieldrow__label', title: typeof p.label === 'string' ? p.label : undefined }, p.label),
      h('div', { className: 'ee-fieldrow__control' }, p.children));
    var msg = p.error || p.hint;
    if (!msg) return row;
    return h('div', { className: 'ee-fieldwrap', style: own }, row,
      h('div', { className: cx('ee-fieldmsg', p.error && 'ee-fieldmsg--error'), role: p.error ? 'alert' : undefined },
        p.error ? h(Icon, { name: 'error', size: 12 }) : null, h('span', null, msg)));
  }

  function Separator(p) {
    return h('div', { role: 'separator', className: cx('ee-sep', p.className) },
      p.label ? h('span', { className: 'ee-sep__label' }, p.label) : null,
      h('span', { className: 'ee-sep__line' }));
  }

  /* ---------- RadioGroup ---------- */

  function RadioGroup(p) {
    var controlled = p.value !== undefined;
    var inner = React.useState(p.defaultValue);
    var val = controlled ? p.value : inner[0];
    var name = React.useRef(p.name || 'ee-radio-' + (++uid)).current;
    return h('div', { role: 'radiogroup', 'aria-label': p.label, className: cx('ee-radios', p.direction === 'horizontal' && 'ee-radios--row', p.className) },
      (p.options || []).map(function (o) {
        var off = o.disabled || p.disabled;
        return h('label', { key: String(o.value), className: cx('ee-radio', off && 'ee-radio--disabled') },
          h('input', {
            type: 'radio', className: 'ee-radio__input', name: name, checked: o.value === val, disabled: off,
            onChange: function () { if (!controlled) inner[1](o.value); if (p.onChange) p.onChange(o.value); }
          }),
          h('span', { className: 'ee-radio__dot', 'aria-hidden': true }),
          h('span', null, o.label));
      }));
  }

  /* ---------- Slider ---------- */

  function Slider(p) {
    var min = p.min == null ? 0 : p.min, max = p.max == null ? 1 : p.max;
    var step = p.step == null ? (max - min) / 100 : p.step;
    var precision = p.precision == null ? (step >= 1 ? 0 : 2) : p.precision;
    var controlled = p.value !== undefined;
    var inner = React.useState(p.defaultValue == null ? min : p.defaultValue);
    var v = controlled ? p.value : inner[0];
    var track = React.useRef(null), drag = React.useRef(false);
    function set(n) {
      n = Math.round((Math.max(min, Math.min(max, n)) - min) / step) * step + min;
      n = Number(Math.max(min, Math.min(max, n)).toFixed(6));
      if (!controlled) inner[1](n);
      if (p.onChange) p.onChange(n);
    }
    function at(e) { var r = track.current.getBoundingClientRect(); return min + (e.clientX - r.left) / r.width * (max - min); }
    function down(e) {
      if (p.disabled) return;
      if (e.currentTarget.setPointerCapture) e.currentTarget.setPointerCapture(e.pointerId);
      drag.current = true; set(at(e));
    }
    function onKey(e) {
      var k = e.key, d = step * (e.shiftKey ? 10 : 1);
      if (k === 'ArrowRight' || k === 'ArrowUp') set(v + d);
      else if (k === 'ArrowLeft' || k === 'ArrowDown') set(v - d);
      else if (k === 'Home') set(min); else if (k === 'End') set(max); else return;
      e.preventDefault();
    }
    var pct = ((v - min) / (max - min) * 100) + '%';
    var text = Number(v).toFixed(precision) + (p.unit ? ' ' + p.unit : '');
    return h('span', { className: cx('ee-slider', p.disabled && 'ee-slider--disabled', p.className), style: p.style },
      h('span', {
        ref: track, className: 'ee-slider__track', role: 'slider', tabIndex: p.disabled ? -1 : 0,
        'aria-label': p.label, 'aria-valuemin': min, 'aria-valuemax': max, 'aria-valuenow': v, 'aria-valuetext': text, 'aria-disabled': p.disabled || undefined,
        onPointerDown: down, onPointerMove: function (e) { if (drag.current) set(at(e)); },
        onPointerUp: function () { drag.current = false; }, onPointerCancel: function () { drag.current = false; }, onKeyDown: onKey
      },
        h('span', { className: 'ee-slider__rail', style: p.railStyle }),
        p.fill === false ? null : h('span', { className: 'ee-slider__fill', style: { width: pct } }),
        h('span', { className: 'ee-slider__thumb', style: { left: pct } })),
      p.showValue === false ? null : h('span', { className: 'ee-slider__value' }, text));
  }

  /* ---------- ListBox ---------- */

  function ListBox(p) {
    var opts = p.options || [], multi = !!p.multiple;
    var controlled = p.value !== undefined;
    var inner = React.useState(p.defaultValue !== undefined ? p.defaultValue : (multi ? [] : undefined));
    var val = controlled ? p.value : inner[0];
    var active = React.useState(0);
    var anchor = React.useRef(0);
    var id = React.useRef('ee-lb-' + (++uid)).current;
    function isSel(o) { return multi ? (val || []).indexOf(o.value) >= 0 : o.value === val; }
    function choose(i, shift) {
      var o = opts[i];
      if (!o || o.disabled) return;
      active[1](i);
      var next;
      if (multi && shift) {
        next = (val || []).slice();
        for (var n = Math.min(anchor.current, i); n <= Math.max(anchor.current, i); n++) if (!opts[n].disabled && next.indexOf(opts[n].value) < 0) next.push(opts[n].value);
      } else if (multi) {
        anchor.current = i; next = (val || []).slice(); var k = next.indexOf(o.value); if (k >= 0) next.splice(k, 1); else next.push(o.value); }
      else next = o.value;
      if (!controlled) inner[1](next);
      if (p.onChange) p.onChange(next);
    }
    function go(i, shift) { i = Math.max(0, Math.min(opts.length - 1, i)); if (multi && shift) choose(i, true); else if (multi) active[1](i); else choose(i); }
    function onKey(e) {
      var k = e.key;
      if (k === 'ArrowDown') go(active[0] + 1, e.shiftKey); else if (k === 'ArrowUp') go(active[0] - 1, e.shiftKey);
      else if (k === 'Home') go(0); else if (k === 'End') go(opts.length - 1);
      else if (k === ' ' || k === 'Enter') choose(active[0]); else return;
      e.preventDefault();
    }
    return h('div', {
      role: 'listbox', tabIndex: 0, 'aria-label': p.label, 'aria-multiselectable': multi || undefined, 'aria-activedescendant': id + '-' + active[0],
      className: cx('ee-list', p.className), style: Object.assign({ maxHeight: p.rows ? p.rows * 24 + 2 : undefined }, p.style), onKeyDown: onKey
    },
      opts.map(function (o, i) {
        return h('div', {
          key: String(o.value), id: id + '-' + i, role: 'option', 'aria-selected': isSel(o), 'aria-disabled': o.disabled || undefined,
          className: cx('ee-list__item', i === active[0] && 'is-active'), onClick: function (e) { choose(i, e.shiftKey); }
        },
          multi ? h('span', { className: 'ee-list__check', 'aria-hidden': true }, isSel(o) ? h(Icon, { name: 'check', size: 12 }) : null) : null,
          o.icon ? h('span', { className: 'ee-row__icon', 'aria-hidden': true }, o.icon) : null,
          h('span', { className: 'ee-row__label' }, o.label),
          o.trailing != null ? h('span', { className: 'ee-row__trailing' }, o.trailing) : null);
      }));
  }

  /* ---------- ColorField ---------- */

  function hexToRgb(hx) {
    var m = /^#?([0-9a-f]{6})(?:[0-9a-f]{2})?$/i.exec(hx || '');
    if (m) hx = m[1]; else { m = /^#?([0-9a-f]{3})$/i.exec(hx || ''); if (!m) return null; hx = m[1].replace(/./g, '$&$&'); }
    var n = parseInt(hx, 16);
    return [n >> 16 & 255, n >> 8 & 255, n & 255];
  }
  function rgbToHex(r) { return '#' + r.map(function (c) { c = Math.round(c).toString(16); return c.length < 2 ? '0' + c : c; }).join(''); }
  function rgbToHsv(r) {
    var R = r[0] / 255, G = r[1] / 255, B = r[2] / 255, mx = Math.max(R, G, B), mn = Math.min(R, G, B), d = mx - mn, hh = 0;
    if (d) { if (mx === R) hh = ((G - B) / d) % 6; else if (mx === G) hh = (B - R) / d + 2; else hh = (R - G) / d + 4; hh *= 60; if (hh < 0) hh += 360; }
    return [hh, mx ? d / mx : 0, mx];
  }
  function hsvToRgb(a) {
    var c = a[2] * a[1], x = c * (1 - Math.abs((a[0] / 60) % 2 - 1)), m = a[2] - c;
    var r = [[c, x, 0], [x, c, 0], [0, c, x], [0, x, c], [x, 0, c], [c, 0, x]][Math.floor(a[0] / 60) % 6];
    return r.map(function (k) { return (k + m) * 255; });
  }

  function ColorField(p) {
    var controlled = p.value !== undefined;
    var start = hexToRgb(controlled ? p.value : p.defaultValue) || [255, 255, 255];
    var hsv = React.useState(rgbToHsv(start));
    var am = /^#?[0-9a-f]{6}([0-9a-f]{2})$/i.exec((controlled ? p.value : p.defaultValue) || '');
    var alpha = React.useState(am ? parseInt(am[1], 16) / 255 : 1);
    var draft = React.useState(null);
    var stopsInner = React.useState(p.defaultIntensity || 0);
    var stops = p.intensity !== undefined ? p.intensity : stopsInner[0];
    var pu = usePopup();
    var sv = React.useRef(null), drag = React.useRef(false);
    var hex = rgbToHex(hsvToRgb(hsv[0]));
    function withA(hx, a) { if (!p.alpha) return hx; var n = Math.round(a * 255).toString(16); return hx + (n.length < 2 ? '0' + n : n); }
    var full = withA(hex, alpha[0]);
    React.useEffect(function () {
      if (!controlled) return;
      var rgb = hexToRgb(p.value);
      if (rgb && rgbToHex(rgb) !== hex) hsv[1](rgbToHsv(rgb));
    }, [p.value]);
    function set(next, a) { hsv[1](next); if (a !== undefined) alpha[1](a); if (p.onChange) p.onChange(withA(rgbToHex(hsvToRgb(next)), a !== undefined ? a : alpha[0])); }
    function svAt(e) {
      var r = sv.current.getBoundingClientRect();
      set([hsv[0][0], Math.max(0, Math.min(1, (e.clientX - r.left) / r.width)), Math.max(0, Math.min(1, 1 - (e.clientY - r.top) / r.height))]);
    }
    function svKey(e) {
      var d = e.shiftKey ? 0.1 : 0.02, s = hsv[0][1], v = hsv[0][2], k = e.key;
      if (k === 'ArrowRight') s += d; else if (k === 'ArrowLeft') s -= d; else if (k === 'ArrowUp') v += d; else if (k === 'ArrowDown') v -= d; else return;
      e.preventDefault();
      set([hsv[0][0], Math.max(0, Math.min(1, s)), Math.max(0, Math.min(1, v))]);
    }
    function shut() { pu.close(); if (pu.anchor.current) pu.anchor.current.focus(); }
    return h('span', { className: cx('ee-color', p.className), style: p.style },
      h('button', {
        ref: pu.anchor, type: 'button', className: 'ee-color__btn', disabled: p.disabled, 'aria-haspopup': 'dialog', 'aria-expanded': !!pu.pos,
        'aria-label': (p.label || 'Colour') + ': ' + full, onClick: function () { if (pu.pos) pu.close(); else pu.open(9 + (p.alpha ? 1 : 0) + (p.hdr ? 1 : 0), 208); }
      },
        h('span', { className: 'ee-color__swatch', style: { background: p.alpha ? 'linear-gradient(to right, ' + hex + ' 50%, rgba(0,0,0,0) 50%), linear-gradient(' + full + ', ' + full + '), repeating-conic-gradient(#808080 0% 25%, #c0c0c0 0% 50%) 50% / 8px 8px' : hex } }),
        h('span', { className: 'ee-color__hex' }, full.toUpperCase() + (p.hdr ? ' ' + (stops >= 0 ? '+' : '\u2212') + Math.abs(stops).toFixed(1) : ''))),
      pu.pos ? h('div', {
        ref: pu.pop, className: 'ee-pop ee-color__pop', role: 'dialog', 'aria-label': p.label || 'Colour', style: { left: pu.pos.left, top: pu.pos.top },
        onKeyDown: function (e) { if (e.key === 'Escape') { e.stopPropagation(); shut(); } }
      },
        h('div', {
          ref: sv, className: 'ee-color__sv', tabIndex: 0, role: 'slider', 'aria-label': 'Saturation and brightness',
          'aria-valuenow': Math.round(hsv[0][1] * 100), 'aria-valuemin': 0, 'aria-valuemax': 100,
          'aria-valuetext': 'Saturation ' + Math.round(hsv[0][1] * 100) + '%, brightness ' + Math.round(hsv[0][2] * 100) + '%',
          style: { background: 'linear-gradient(to top, #000, rgba(0,0,0,0)), linear-gradient(to right, #fff, rgba(255,255,255,0)), hsl(' + Math.round(hsv[0][0]) + ', 100%, 50%)' },
          onPointerDown: function (e) { if (e.currentTarget.setPointerCapture) e.currentTarget.setPointerCapture(e.pointerId); drag.current = true; svAt(e); },
          onPointerMove: function (e) { if (drag.current) svAt(e); },
          onPointerUp: function () { drag.current = false; }, onPointerCancel: function () { drag.current = false; }, onKeyDown: svKey
        }, h('span', { className: 'ee-color__knob', style: { left: (hsv[0][1] * 100) + '%', top: ((1 - hsv[0][2]) * 100) + '%' } })),
        h(Slider, {
          label: 'Hue', min: 0, max: 360, step: 1, value: Math.round(hsv[0][0]), showValue: false, fill: false,
          railStyle: { background: 'linear-gradient(to right, #f00, #ff0, #0f0, #0ff, #00f, #f0f, #f00)' },
          onChange: function (hh) { set([Math.min(359.9, hh), hsv[0][1], hsv[0][2]]); }
        }),
        p.hdr ? h(Field, { label: 'Intensity' }, h(NumberScrubber, { label: 'Intensity in stops', value: stops, step: 0.1, precision: 1, min: -10, max: 10, unit: 'stops', onChange: function (n) { if (p.intensity === undefined) stopsInner[1](n); if (p.onIntensity) p.onIntensity(n); } })) : null,
        p.alpha ? h(Slider, { label: 'Opacity', min: 0, max: 100, step: 1, unit: '%', value: Math.round(alpha[0] * 100), onChange: function (n) { set(hsv[0], n / 100); } }) : null,
        h(TextField, {
          label: 'Hex', mono: true, value: draft[0] !== null ? draft[0] : full.toUpperCase(),
          onChange: function (t) { draft[1](t); var rgb = hexToRgb(t.trim()); if (rgb) { var x = /^#?[0-9a-f]{6}([0-9a-f]{2})$/i.exec(t.trim()); set(rgbToHsv(rgb), p.alpha && x ? parseInt(x[1], 16) / 255 : undefined); } },
          onBlur: function () { draft[1](null); }
        })) : null);
  }

  /* ---------- ProgressBar ---------- */

  function ProgressBar(p) {
    var det = typeof p.value === 'number';
    var v = det ? Math.max(0, Math.min(1, p.value)) : 0;
    return h('div', { className: cx('ee-progress', !det && 'ee-progress--busy', p.inline && 'ee-progress--inline', p.status && 'ee-progress--' + p.status, p.className), style: p.style },
      p.label != null ? h('span', { className: 'ee-progress__label' }, p.label) : null,
      h('div', {
        className: 'ee-progress__track', role: 'progressbar', 'aria-label': typeof p.label === 'string' ? p.label : p['aria-label'],
        'aria-valuemin': 0, 'aria-valuemax': 100, 'aria-valuenow': det ? Math.round(v * 100) : undefined
      }, h('span', { className: 'ee-progress__fill', style: det ? { width: (v * 100) + '%' } : undefined })),
      det && p.showValue !== false ? h('span', { className: 'ee-progress__value' }, Math.round(v * 100) + '%') : null);
  }

  /* ---------- Plot ---------- */

  function Plot(p) {
    var vals = p.values || [], ht = p.height || 48, W = 200;
    var lo = vals.length ? Math.min.apply(null, vals) : 0, hi = vals.length ? Math.max.apply(null, vals) : 1;
    var mn = p.min != null ? p.min : Math.min(lo, 0), mx = p.max != null ? p.max : hi;
    if (mx === mn) mx = mn + 1;
    function y(v) { return ht - 2 - (Math.max(mn, Math.min(mx, v)) - mn) / (mx - mn) * (ht - 4); }
    function f(n) { return Number(n).toFixed(p.precision == null ? 1 : p.precision); }
    var body;
    if (p.type === 'bars') {
      var bw = W / Math.max(1, vals.length);
      body = vals.map(function (v, i) { var yy = y(v); return h('rect', { key: i, className: 'ee-plot__bar', x: i * bw + 0.5, y: yy, width: Math.max(0.5, bw - 1), height: Math.max(0, ht - yy) }); });
    } else {
      body = h('polyline', { className: 'ee-plot__line', vectorEffect: 'non-scaling-stroke', points: vals.map(function (v, i) { return (vals.length > 1 ? i / (vals.length - 1) * W : 0).toFixed(1) + ',' + y(v).toFixed(1); }).join(' ') });
    }
    return h('div', {
      className: cx('ee-plot', p.className), style: Object.assign({ height: ht }, p.style), role: 'img',
      'aria-label': (p.label || 'Plot') + ': latest ' + f(vals.length ? vals[vals.length - 1] : 0) + ', lowest ' + f(lo) + ', highest ' + f(hi) + (p.unit ? ' ' + p.unit : '')
    },
      h('svg', { viewBox: '0 0 ' + W + ' ' + ht, preserveAspectRatio: 'none', 'aria-hidden': true },
        p.threshold != null ? h('line', { className: 'ee-plot__limit', vectorEffect: 'non-scaling-stroke', x1: 0, x2: W, y1: y(p.threshold), y2: y(p.threshold) }) : null,
        body),
      h('span', { className: 'ee-plot__label' }, p.label),
      p.overlay != null ? h('span', { className: 'ee-plot__overlay' }, p.overlay) : null,
      p.threshold != null && p.thresholdLabel ? h('span', { className: 'ee-plot__limitlabel', style: { top: y(p.threshold) } }, p.thresholdLabel) : null);
  }

  /* ---------- Tooltip ---------- */

  var TipDepth = React.createContext(0);
  function Tooltip(p) {
    var rich = p.content != null;
    var lockMs = rich ? (p.lockAfter == null ? 1200 : p.lockAfter) : 0;
    var st = React.useState(null), lk = React.useState(false);
    var ref = React.useRef(null), tipRef = React.useRef(null);
    var timer = React.useRef(null), lockTimer = React.useRef(null), leaveTimer = React.useRef(null);
    var live = React.useRef({}); live.current = { open: !!st[0], locked: lk[0] };
    var depth = React.useContext(TipDepth);
    var id = React.useRef('ee-tip-' + (++uid)).current;
    function clear() { clearTimeout(timer.current); clearTimeout(lockTimer.current); clearTimeout(leaveTimer.current); }
    function hide() { clear(); st[1](null); lk[1](false); }
    function place() {
      if (!ref.current) return;
      var r = (ref.current.firstElementChild || ref.current).getBoundingClientRect();
      if (rich) {
        var w = p.width || 280, below = r.bottom + 160 < window.innerHeight || r.top < 160;
        var pos = { left: Math.max(8, Math.min(window.innerWidth - w - 8, r.left)), width: w };
        if (below) pos.top = r.bottom + 6; else pos.bottom = window.innerHeight - r.top + 6;
        st[1](pos);
      } else {
        var half = (String(p.text).length + (p.shortcut ? p.shortcut.length + 2 : 0)) * 3.4 + 12;
        var under = r.bottom + 32 < window.innerHeight;
        st[1]({ left: Math.max(half + 4, Math.min(window.innerWidth - half - 4, r.left + r.width / 2)), top: under ? r.bottom + 6 : r.top - 6, up: !under });
      }
    }
    function arm() {
      clearTimeout(lockTimer.current);
      if (lockMs > 0) lockTimer.current = setTimeout(function () { lk[1](true); }, lockMs);
    }
    function show(delay) {
      clearTimeout(leaveTimer.current);
      if (live.current.open) return;
      clearTimeout(timer.current);
      timer.current = setTimeout(function () { place(); arm(); }, delay);
    }
    /* Before it locks, leaving dismisses at once. After, there is a short grace so the pointer can cross the gap. */
    function leave() {
      if (live.current.locked) { clearTimeout(leaveTimer.current); leaveTimer.current = setTimeout(hide, 300); }
      else hide();
    }
    React.useEffect(function () {
      if (p.defaultOpen) { place(); if (p.defaultLocked) lk[1](true); else arm(); }
      return clear;
    }, []);
    React.useEffect(function () {
      if (!lk[0]) return;
      function away(e) { if (ref.current && !ref.current.contains(e.target)) hide(); }
      document.addEventListener('pointerdown', away, true);
      return function () { document.removeEventListener('pointerdown', away, true); };
    }, [lk[0]]);
    var tip = null;
    if (st[0] && rich) {
      tip = h('span', {
        ref: tipRef, id: id, role: 'tooltip', className: cx('ee-tip', 'ee-tip--rich', lk[0] && 'is-locked'),
        style: { left: st[0].left, top: st[0].top, bottom: st[0].bottom, width: st[0].width, zIndex: 1100 + depth + 1 }
      },
        p.text ? h('span', { className: 'ee-tip__head' }, h('span', { className: 'ee-tip__title' }, p.text), p.shortcut ? h('span', { className: 'ee-tip__key' }, p.shortcut) : null) : null,
        h(TipDepth.Provider, { value: depth + 1 }, h('span', { className: 'ee-tip__body' }, p.content)),
        lockMs > 0 ? (lk[0]
          ? h('span', { className: 'ee-tip__locked' }, h(Icon, { name: 'lock', size: 12 }), 'Locked')
          : h('span', { className: 'ee-tip__count', role: 'presentation' }, h('span', { style: { animationDuration: lockMs + 'ms' } }))) : null);
    } else if (st[0]) {
      tip = h('span', { id: id, role: 'tooltip', className: cx('ee-tip', st[0].up && 'ee-tip--up'), style: { left: st[0].left, top: st[0].top } },
        p.text, p.shortcut ? h('span', { className: 'ee-tip__key' }, p.shortcut) : null);
    }
    return h('span', {
      ref: ref, className: cx('ee-tipwrap', p.term && 'ee-tipwrap--term'), 'aria-describedby': st[0] ? id : undefined,
      onMouseEnter: function () { show(p.delay == null ? 500 : p.delay); }, onMouseLeave: leave,
      onFocus: function () { show(0); },
      onBlur: function (e) { if (!(e.relatedTarget && ref.current && ref.current.contains(e.relatedTarget))) leave(); },
      onPointerDown: function (e) { if (!(tipRef.current && tipRef.current.contains(e.target))) hide(); },
      onKeyDown: function (e) {
        if (e.key !== 'Escape' || !live.current.open) return;
        e.stopPropagation();
        var inside = tipRef.current && tipRef.current.contains(document.activeElement);
        hide();
        if (inside && ref.current) { var t = ref.current.querySelector('[tabindex],button,a,input'); if (t) t.focus(); }
      }
    }, p.children, tip);
  }
  /* A word inside a locked tooltip that has a tooltip of its own. */
  Tooltip.Term = function (p) {
    return h(Tooltip, { text: p.title, content: p.content, lockAfter: p.lockAfter, delay: p.delay == null ? 300 : p.delay, width: p.width, term: true, defaultOpen: p.defaultOpen, defaultLocked: p.defaultLocked },
      h('span', { className: 'ee-term', tabIndex: 0 }, p.children));
  };

  /* ---------- Dialog ---------- */

  function Dialog(p) {
    var ref = React.useRef(null), prev = React.useRef(null);
    React.useEffect(function () {
      if (!p.open) return undefined;
      prev.current = document.activeElement;
      var el = ref.current;
      var first = el.querySelector('[data-autofocus]') || el.querySelector('.ee-dialog__actions .ee-btn--primary') || el;
      first.focus();
      return function () { if (prev.current && prev.current.focus) prev.current.focus(); };
    }, [p.open]);
    if (!p.open) return null;
    function onKey(e) {
      if (e.key === 'Escape') { e.stopPropagation(); if (p.onClose) p.onClose(); return; }
      if (e.key !== 'Tab') return;
      var fs = Array.prototype.slice.call(ref.current.querySelectorAll('button:not([disabled]),input:not([disabled]),textarea,[tabindex="0"]'));
      if (!fs.length) { e.preventDefault(); return; }
      var i = fs.indexOf(document.activeElement);
      if (e.shiftKey && i <= 0) { e.preventDefault(); fs[fs.length - 1].focus(); }
      else if (!e.shiftKey && i === fs.length - 1) { e.preventDefault(); fs[0].focus(); }
    }
    return h('div', { className: 'ee-scrim', onPointerDown: function (e) { if (e.target === e.currentTarget && p.dismissable && p.onClose) p.onClose(); } },
      h('div', { ref: ref, role: p.alert ? 'alertdialog' : 'dialog', 'aria-modal': true, 'aria-label': p.title, tabIndex: -1, className: cx('ee-dialog', p.className), style: { width: p.width || 360 }, onKeyDown: onKey },
        h('div', { className: 'ee-dialog__title' }, p.title),
        p.children != null ? h('div', { className: 'ee-dialog__body' }, p.children) : null,
        p.actions ? h('div', { className: 'ee-dialog__actions' }, p.actions) : null));
  }

  /* ---------- ContextMenu ---------- */

  function ContextMenu(p) {
    var st = React.useState(null), pop = React.useRef(null);
    var isOpen = !!st[0];
    React.useEffect(function () {
      if (!isOpen) return undefined;
      function down(e) { if (pop.current && pop.current.contains(e.target)) return; st[1](null); }
      document.addEventListener('pointerdown', down, true);
      return function () { document.removeEventListener('pointerdown', down, true); };
    }, [isOpen]);
    function openAt(x, y) {
      var est = (p.items || []).length * 24 + 12;
      st[1]({ left: Math.max(4, Math.min(x, window.innerWidth - 184)), top: y + est > window.innerHeight ? Math.max(4, y - est) : y });
    }
    return h('div', {
      className: 'ee-ctx',
      onContextMenu: function (e) { e.preventDefault(); openAt(e.clientX, e.clientY); },
      onKeyDown: function (e) {
        if (e.key === 'ContextMenu' || (e.shiftKey && e.key === 'F10')) { e.preventDefault(); var r = e.target.getBoundingClientRect(); openAt(r.left + 8, r.bottom); }
      }
    },
      p.children,
      st[0] ? h('div', { ref: pop, className: 'ee-pop', style: st[0] },
        h(Menu, { items: p.items, label: p.label, autoFocus: true, onSelect: function (id, it) { st[1](null); if (p.onSelect) p.onSelect(id, it); }, onClose: function () { st[1](null); } })) : null);
  }

  /* ---------- Window ---------- */

  function Window(p) {
    var pos = React.useState(p.defaultPosition || { x: 16, y: 16 });
    var col = React.useState(!!p.defaultCollapsed);
    var size = React.useState({ w: p.width || 280, h: p.height });
    var drag = React.useRef(null), rs = React.useRef(null), box = React.useRef(null);
    function resize(w, hh) { size[1]({ w: Math.max(160, Math.round(w)), h: Math.max(80, Math.round(hh)) }); }
    function toggle() { if (p.collapsible !== false) col[1](!col[0]); }
    function down(e) {
      if (e.target.closest && e.target.closest('button')) return;
      if (e.currentTarget.setPointerCapture) e.currentTarget.setPointerCapture(e.pointerId);
      drag.current = { px: e.clientX, py: e.clientY, x: pos[0].x, y: pos[0].y };
    }
    function move(e) { var d = drag.current; if (d) pos[1]({ x: Math.max(0, d.x + e.clientX - d.px), y: Math.max(0, d.y + e.clientY - d.py) }); }
    function up() { drag.current = null; }
    function onKey(e) {
      if (e.target !== e.currentTarget) return;
      var s = e.shiftKey ? 32 : 8, m = { ArrowLeft: [-s, 0], ArrowRight: [s, 0], ArrowUp: [0, -s], ArrowDown: [0, s] }[e.key];
      if (!m) return;
      e.preventDefault();
      pos[1]({ x: Math.max(0, pos[0].x + m[0]), y: Math.max(0, pos[0].y + m[1]) });
    }
    return h('section', {
      ref: box, className: cx('ee-window', col[0] && 'ee-window--collapsed', p.className), 'aria-label': typeof p.title === 'string' ? p.title : undefined,
      style: Object.assign({ left: pos[0].x, top: pos[0].y, width: size[0].w, height: col[0] ? undefined : size[0].h }, p.style)
    },
      h('div', { className: 'ee-window__bar', tabIndex: 0, onPointerDown: down, onPointerMove: move, onPointerUp: up, onPointerCancel: up, onKeyDown: onKey, onDoubleClick: toggle },
        p.collapsible === false ? null : h('button', { type: 'button', className: 'ee-window__btn', 'aria-label': col[0] ? 'Expand' : 'Collapse', 'aria-expanded': !col[0], onClick: toggle }, Chevron(!col[0])),
        p.icon ? h('span', { className: 'ee-row__icon', 'aria-hidden': true }, p.icon) : null,
        h('span', { className: 'ee-window__title' }, p.title),
        p.tag ? h('span', { className: 'ee-window__tag' }, p.tag) : null,
        p.actions,
        p.onClose ? h('button', { type: 'button', className: 'ee-window__btn', 'aria-label': 'Close' + (typeof p.title === 'string' ? ' ' + p.title : ''), onClick: p.onClose }, h(Icon, { name: 'close', size: 12 })) : null),
      col[0] ? null : h('div', { className: cx('ee-window__body', p.padded && 'ee-window__body--padded') }, p.children),
      p.footer && !col[0] ? h('div', { className: 'ee-window__foot' }, p.footer) : null,
      p.resizable && !col[0] ? h('span', {
        className: 'ee-window__grip', role: 'separator', tabIndex: 0, 'aria-label': 'Resize window. Arrow keys resize.',
        onPointerDown: function (e) { e.preventDefault(); if (e.currentTarget.setPointerCapture) e.currentTarget.setPointerCapture(e.pointerId); var r = box.current.getBoundingClientRect(); rs.current = { x: e.clientX, y: e.clientY, w: r.width, h: r.height }; },
        onPointerMove: function (e) { var s = rs.current; if (s) resize(s.w + e.clientX - s.x, s.h + e.clientY - s.y); },
        onPointerUp: function () { rs.current = null; }, onPointerCancel: function () { rs.current = null; },
        onKeyDown: function (e) {
          var m = { ArrowLeft: [-16, 0], ArrowRight: [16, 0], ArrowUp: [0, -16], ArrowDown: [0, 16] }[e.key];
          if (!m) return;
          e.preventDefault();
          var r = box.current.getBoundingClientRect(); resize(r.width + m[0], r.height + m[1]);
        }
      }) : null);
  }

  /* ---------- Annotator ---------- */

  function Annotator(p) {
    var marks = p.marks || [];
    var ref = React.useRef(null), start = React.useRef(null), live = React.useState(null);
    function pt(e) {
      var r = ref.current.getBoundingClientRect();
      return { x: Math.max(0, Math.min(100, (e.clientX - r.left) / r.width * 100)), y: Math.max(0, Math.min(100, (e.clientY - r.top) / r.height * 100)) };
    }
    function down(e) {
      if (p.readOnly || (e.target.closest && e.target.closest('button'))) return;
      if (e.currentTarget.setPointerCapture) e.currentTarget.setPointerCapture(e.pointerId);
      start.current = pt(e); live[1](null);
    }
    function move(e) {
      var s = start.current; if (!s) return;
      var q = pt(e);
      live[1]({ x: Math.min(s.x, q.x), y: Math.min(s.y, q.y), w: Math.abs(q.x - s.x), h: Math.abs(q.y - s.y) });
    }
    function up() {
      var s = start.current; if (!s) return;
      start.current = null;
      var m = live[0]; live[1](null);
      if (p.onChange) p.onChange(marks.concat([m && m.w > 2 && m.h > 2 ? m : { x: s.x, y: s.y }]));
    }
    function remove(i) { if (p.onChange) p.onChange(marks.filter(function (_, k) { return k !== i; })); }
    function badge(i, cls) {
      return p.readOnly ? h('span', { className: cls }, i + 1)
        : h('button', { type: 'button', className: cls, 'aria-label': 'Remove mark ' + (i + 1), title: 'Remove mark ' + (i + 1), onClick: function () { remove(i); } }, i + 1);
    }
    return h('div', { ref: ref, className: cx('ee-annot', p.readOnly && 'ee-annot--readonly', p.className), style: p.style, onPointerDown: down, onPointerMove: move, onPointerUp: up, onPointerCancel: up },
      p.children,
      marks.map(function (m, i) {
        return m.w != null
          ? h('span', { key: i, className: 'ee-annot__box', style: { left: m.x + '%', top: m.y + '%', width: m.w + '%', height: m.h + '%' } }, badge(i, 'ee-annot__num'))
          : h('span', { key: i, className: 'ee-annot__pinwrap', style: { left: m.x + '%', top: m.y + '%' } }, badge(i, 'ee-annot__num ee-annot__num--pin'));
      }),
      live[0] ? h('span', { className: 'ee-annot__box', style: { left: live[0].x + '%', top: live[0].y + '%', width: live[0].w + '%', height: live[0].h + '%' } }) : null);
  }

  /* ---------- Assistant ---------- */

  function Assistant(p) {
    var text = React.useState('');
    var thread = React.useRef(null);
    var msgs = p.messages || [], ctx = p.context || [];
    React.useEffect(function () { if (thread.current) thread.current.scrollTop = thread.current.scrollHeight; }, [msgs.length, msgs.length ? msgs[msgs.length - 1].status : null]);
    function submit(kind) {
      var t = text[0].trim();
      if (!t && !p.shot) return;
      text[1]('');
      var fn = kind === 'queue' ? p.onQueue : p.onSend;
      if (fn) fn(t);
    }
    function chips(list) {
      return list && list.length ? h('div', { className: 'ee-assist__chips' }, list.map(function (c, i) { return h('span', { key: i, className: 'ee-assist__chip' }, c); })) : null;
    }
    function message(m) {
      if (m.role === 'agent') {
        var st = m.status || 'done';
        return h('div', { key: m.id, className: 'ee-assist__msg' },
          h('div', { className: 'ee-assist__meta' }, h(Icon, { name: 'assistant' }), h('span', { className: 'ee-assist__who' }, 'Assistant'), h('span', { className: 'ee-assist__tag' }, 'AI'), m.time ? h('span', null, m.time) : null),
          h('div', { className: cx('ee-assist__status', 'ee-assist__status--' + st) },
            st === 'working' ? h(Spinner, { label: 'Working' }) : h(Icon, { name: st === 'failed' ? 'error' : st === 'reverted' ? 'undo' : 'success' }),
            h('span', null, m.activity)),
          st === 'working' ? h(ProgressBar, { 'aria-label': 'Assistant is working' }) : null,
          m.text ? h('div', { className: 'ee-assist__text' }, m.text) : null,
          m.changes && m.changes.length ? h('ul', { className: 'ee-assist__changes' }, m.changes.map(function (c) {
            return h('li', { key: c.file }, h('span', { className: 'ee-assist__file' }, c.file), h('span', { className: 'ee-assist__add' }, '+' + c.added), h('span', { className: 'ee-assist__del' }, '\u2212' + c.removed));
          })) : null,
          chips(m.commit ? ['Commit ' + m.commit] : null),
          h('div', { className: 'ee-assist__msgacts' },
            st === 'working' && p.onStop ? h(Button, { icon: h(Icon, { name: 'stop' }), onClick: function () { p.onStop(m.id); } }, 'Stop') : null,
            st === 'done' && m.changes && m.changes.length && p.onRevert ? h(Button, { icon: h(Icon, { name: 'undo' }), onClick: function () { p.onRevert(m.id); } }, 'Roll back') : null,
            (st === 'done' || st === 'failed' || st === 'reverted') && p.onRetry ? h(Button, { variant: 'ghost', icon: h(Icon, { name: 'refresh' }), onClick: function () { p.onRetry(m.id); } }, 'Retry') : null));
      }
      return h('div', { key: m.id, className: 'ee-assist__msg ee-assist__msg--note' },
        h('div', { className: 'ee-assist__meta' }, h('span', { className: 'ee-assist__who' }, 'You'), m.time ? h('span', null, m.time) : null, m.status === 'queued' ? h('span', { className: 'ee-assist__tag' }, 'Queued') : null),
        m.shot ? h('div', { className: 'ee-assist__shot' }, m.shot, m.marks ? h('span', { className: 'ee-assist__marks' }, m.marks + (m.marks === 1 ? ' mark' : ' marks')) : null) : null,
        m.text ? h('div', { className: 'ee-assist__text' }, m.text) : null,
        chips(m.context));
    }
    return h('div', { className: cx('ee-assist', p.className), style: p.style },
      h('div', { ref: thread, className: 'ee-assist__thread', role: 'log', 'aria-label': 'Assistant conversation' },
        msgs.length ? msgs.map(message) : h('div', { className: 'ee-assist__empty' }, p.empty || 'Capture a frame while playing, then say what is wrong. The game pauses, and the assistant sees the screenshot and whatever is ticked below.')),
      p.queued ? h('div', { className: 'ee-assist__queue' },
        h(Icon, { name: 'queue' }), h('span', null, p.queued + (p.queued === 1 ? ' note queued' : ' notes queued')),
        h(Button, { onClick: p.onSendQueue }, 'Send all')) : null,
      h('div', { className: 'ee-assist__composer' },
        p.paused ? h('div', { className: 'ee-assist__paused' }, h(Icon, { name: 'pause' }), h('span', null, p.paused), p.onResume ? h(Button, { icon: h(Icon, { name: 'play' }), onClick: p.onResume }, 'Resume') : null) : null,
        p.shot ? h('div', { className: 'ee-assist__attach' },
          h('div', { className: 'ee-assist__shot' }, p.shot, p.marks ? h('span', { className: 'ee-assist__marks' }, p.marks + (p.marks === 1 ? ' mark' : ' marks')) : null),
          h('div', { className: 'ee-assist__shotacts' },
            p.onAnnotate ? h(Button, { icon: h(Icon, { name: 'annotate' }), onClick: p.onAnnotate }, 'Annotate') : null,
            p.onCapture ? h(Button, { variant: 'ghost', icon: h(Icon, { name: 'capture' }), onClick: p.onCapture }, 'Retake') : null,
            p.onRemoveShot ? h(Button, { variant: 'ghost', icon: h(Icon, { name: 'close' }), 'aria-label': 'Remove screenshot', title: 'Remove screenshot', onClick: p.onRemoveShot }) : null))
          : p.onCapture ? h('div', null, h(Button, { icon: h(Icon, { name: 'capture' }), onClick: p.onCapture }, 'Capture frame')) : null,
        ctx.length ? h('div', { className: 'ee-assist__ctx', role: 'group', 'aria-label': 'Sent with this note' },
          h('span', { className: 'ee-assist__ctxlabel' }, 'Sent with this note'),
          ctx.map(function (c) {
            return h(Checkbox, { key: c.id, checked: !!c.on, onChange: function (v) { if (p.onToggleContext) p.onToggleContext(c.id, v); } },
              c.label, c.detail ? h('span', { className: 'ee-assist__detail' }, c.detail) : null);
          })) : null,
        h(TextField, {
          multiline: true, rows: 2, label: 'Note', placeholder: p.placeholder || 'Describe what is wrong', value: text[0], onChange: text[1],
          onKeyDown: function (e) { if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) { e.preventDefault(); submit('send'); } }
        }),
        h('div', { className: 'ee-assist__actions' },
          p.onVoice ? h(Button, { variant: 'ghost', icon: h(Icon, { name: 'mic' }), pressed: !!p.recording, 'aria-label': p.recording ? 'Stop recording' : 'Record voice note', title: p.recording ? 'Stop recording' : 'Record voice note', onClick: p.onVoice }) : null,
          h('span', { className: 'ee-assist__hint' }, p.recording ? 'Recording\u2026' : 'Ctrl+Enter sends'),
          p.onQueue ? h(Button, { onClick: function () { submit('queue'); } }, 'Queue') : null,
          h(Button, { variant: 'primary', icon: h(Icon, { name: 'send' }), onClick: function () { submit('send'); } }, 'Send')),
        h('div', { className: 'ee-assist__note' }, p.disclaimer || 'AI assistant. It edits code directly and can be wrong. Review each change and commit often.')));
  }

  /* ---------- SegmentedControl ---------- */

  function SegmentedControl(p) {
    var opts = p.options || [];
    var controlled = p.value !== undefined;
    var inner = React.useState(p.defaultValue !== undefined ? p.defaultValue : (opts[0] ? opts[0].value : undefined));
    var val = controlled ? p.value : inner[0];
    var ref = React.useRef(null);
    function pick(v) { if (!controlled) inner[1](v); if (p.onChange) p.onChange(v); }
    function onKey(e, i) {
      var d = (e.key === 'ArrowRight' || e.key === 'ArrowDown') ? 1 : (e.key === 'ArrowLeft' || e.key === 'ArrowUp') ? -1 : 0;
      if (!d) return;
      e.preventDefault();
      for (var n = 1; n <= opts.length; n++) {
        var j = (i + d * n + opts.length * n) % opts.length;
        if (!opts[j].disabled) { pick(opts[j].value); ref.current.children[j].focus(); return; }
      }
    }
    return h('div', { ref: ref, role: 'radiogroup', 'aria-label': p.label, className: cx('ee-seg', p.iconOnly && 'ee-seg--icons', p.className) },
      opts.map(function (o, i) {
        var on = o.value === val;
        return h('button', {
          key: String(o.value), type: 'button', role: 'radio', 'aria-checked': on, tabIndex: on ? 0 : -1, disabled: o.disabled || p.disabled,
          'aria-label': p.iconOnly ? o.label : undefined, title: p.iconOnly ? o.label + (o.shortcut ? ' (' + o.shortcut + ')' : '') : undefined,
          className: 'ee-seg__item', onClick: function () { pick(o.value); }, onKeyDown: function (e) { onKey(e, i); }
        }, o.icon, p.iconOnly ? null : h('span', null, o.label));
      }));
  }

  /* ---------- Popover ---------- */

  function Popover(p) {
    var pu = usePopup();
    var isOpen = !!pu.pos;
    React.useEffect(function () {
      if (p.onOpenChange) p.onOpenChange(isOpen);
      if (isOpen && pu.pop.current) {
        var f = pu.pop.current.querySelector('button,input,textarea,[tabindex="0"]');
        (f || pu.pop.current).focus();
      }
    }, [isOpen]);
    function shut() { pu.close(); var b = pu.anchor.current && pu.anchor.current.querySelector('button'); if (b) b.focus(); }
    return h('span', { className: 'ee-popwrap' },
      h('span', { ref: pu.anchor, className: 'ee-popwrap__trigger', onClick: function () { if (pu.pos) pu.close(); else pu.open(p.rows || 8, p.width || 240); } }, p.trigger),
      pu.pos ? h('div', {
        ref: pu.pop, role: 'dialog', 'aria-label': p.label || (typeof p.title === 'string' ? p.title : undefined), tabIndex: -1, className: cx('ee-pop ee-popover', p.className),
        style: { left: pu.pos.left, top: pu.pos.top, width: p.width || 240 },
        onKeyDown: function (e) { if (e.key === 'Escape') { e.stopPropagation(); shut(); } }
      }, p.title ? h('div', { className: 'ee-popover__title' }, p.title) : null, p.children) : null);
  }

  /* ---------- Autocomplete ---------- */

  function Autocomplete(p) {
    var opts = p.options || [], multi = !!p.multiple;
    var controlled = p.value !== undefined;
    var inner = React.useState(p.defaultValue !== undefined ? p.defaultValue : (multi ? [] : undefined));
    var val = controlled ? p.value : inner[0];
    var text = React.useState(null), active = React.useState(0);
    var pu = usePopup();
    var id = React.useRef('ee-ac-' + (++uid)).current;
    var chosen = multi ? (val || []) : [];
    function find(v) { for (var i = 0; i < opts.length; i++) if (opts[i].value === v) return opts[i]; return null; }
    var cur = multi ? null : find(val);
    var q = (text[0] === null ? '' : text[0]).trim().toLowerCase();
    var list = (q ? opts.filter(function (o) { return (o.label + ' ' + (o.detail || '')).toLowerCase().indexOf(q) >= 0; }) : opts).slice(0, p.maxRows || 8);
    function emit(next, o) { if (!controlled) inner[1](next); if (p.onChange) p.onChange(next, o); }
    function pick(o) {
      if (multi) {
        var next = chosen.slice(), k = next.indexOf(o.value);
        if (k >= 0) next.splice(k, 1); else next.push(o.value);
        emit(next, o); text[1]('');
      } else { emit(o.value, o); text[1](null); pu.close(); }
    }
    function onKey(e) {
      if (e.key === 'ArrowDown') { e.preventDefault(); if (!pu.pos) pu.open(8); else active[1](Math.min(list.length - 1, active[0] + 1)); }
      else if (e.key === 'ArrowUp') { e.preventDefault(); active[1](Math.max(0, active[0] - 1)); }
      else if (e.key === 'Enter' && pu.pos && list[active[0]]) { e.preventDefault(); pick(list[active[0]]); }
      else if (e.key === 'Escape' && pu.pos) { e.stopPropagation(); text[1](null); pu.close(); }
      else if (e.key === 'Backspace' && multi && !e.target.value && chosen.length) { emit(chosen.slice(0, -1), null); }
    }
    var lead = (!multi && text[0] === null && cur && cur.icon) || p.icon;
    var dropOver = React.useState(false);
    function dropFind(c) { var d = c && c.data, key = d && (d.value !== undefined ? d.value : d.name !== undefined ? d.name : d.id); for (var i = 0; i < opts.length; i++) if (opts[i].value === key || opts[i].label === key) return opts[i]; return null; }
    var dropProps = p.dropType ? {
      onDragOver: function (e) { if (dndOk([].concat(p.dropType)) && dropFind(DND.cur)) { e.preventDefault(); if (!dropOver[0]) dropOver[1](true); } },
      onDragLeave: function () { dropOver[1](false); },
      onDrop: function (e) { var o = dndOk([].concat(p.dropType)) && dropFind(DND.cur); dropOver[1](false); if (!o) return; e.preventDefault(); dndEnd(); if (multi) { if (chosen.indexOf(o.value) < 0) emit(chosen.concat([o.value]), o); } else emit(o.value, o); }
    } : {};
    return h('span', Object.assign({ ref: pu.anchor, className: cx('ee-field', 'ee-auto', multi && 'ee-auto--multi', dropOver[0] && 'is-over', p.invalid && 'ee-field--invalid', p.disabled && 'ee-field--disabled', p.className), style: p.style }, dropProps),
      lead ? h('span', { className: 'ee-field__icon', 'aria-hidden': true }, lead) : null,
      multi ? chosen.map(function (v) {
        var o = find(v);
        return h(Chip, { key: String(v), disabled: p.disabled, onRemove: function () { emit(chosen.filter(function (x) { return x !== v; }), o); } }, o ? o.label : String(v));
      }) : null,
      h('input', {
        className: 'ee-field__input', type: 'text', role: 'combobox', 'aria-label': p.label, 'aria-autocomplete': 'list', 'aria-expanded': !!pu.pos, 'aria-controls': id,
        'aria-activedescendant': pu.pos && list[active[0]] ? id + '-' + active[0] : undefined, 'aria-invalid': p.invalid || undefined,
        placeholder: multi && chosen.length ? undefined : p.placeholder, disabled: p.disabled, spellCheck: false, autoComplete: 'off',
        value: text[0] !== null ? text[0] : (cur ? cur.label : ''),
        onChange: function (e) { text[1](e.target.value); active[1](0); if (!pu.pos) pu.open(8); },
        onFocus: function (e) { e.target.select(); }, onClick: function () { if (!pu.pos) pu.open(8); }, onKeyDown: onKey,
        onBlur: function () { setTimeout(function () { text[1](null); pu.close(); }, 120); }
      }),
      h(Icon, { name: 'chevron-down', size: 12 }),
      pu.pos ? h('div', { ref: pu.pop, className: 'ee-pop', style: { left: pu.pos.left, top: pu.pos.top } },
        h('div', { id: id, role: 'listbox', 'aria-label': p.label, 'aria-multiselectable': multi || undefined, className: 'ee-menu', style: { minWidth: pu.pos.minWidth } },
          list.length ? list.map(function (o, i) {
            var on = multi ? chosen.indexOf(o.value) >= 0 : o.value === val;
            return h('div', {
              key: String(o.value), id: id + '-' + i, role: 'option', 'aria-selected': on, className: cx('ee-menu__item', i === active[0] && 'is-active'),
              onMouseDown: function (e) { e.preventDefault(); pick(o); }, onMouseEnter: function () { active[1](i); }
            }, multi ? h('span', { className: 'ee-menu__mark', 'aria-hidden': true }, on ? h(Icon, { name: 'check' }) : null) : o.icon ? h('span', { className: 'ee-menu__mark', 'aria-hidden': true }, o.icon) : null,
              h('span', { className: 'ee-menu__label' }, o.label), o.detail ? h('span', { className: 'ee-menu__key' }, o.detail) : null);
          }) : h('div', { className: 'ee-auto__empty' }, p.emptyText || 'No matches'))) : null);
  }

  /* ---------- Notice ---------- */

  function Notice(p) {
    var st = p.status || 'info';
    return h('div', { role: st === 'error' ? 'alert' : 'status', className: cx('ee-notice', 'ee-notice--' + st, p.className) },
      h('span', { className: 'ee-notice__icon', 'aria-hidden': true }, h(Icon, { name: st })),
      h('div', { className: 'ee-notice__text' }, p.title ? h('span', { className: 'ee-notice__title' }, p.title) : null, p.children),
      p.action,
      p.onDismiss ? h('button', { type: 'button', className: 'ee-window__btn', 'aria-label': 'Dismiss', onClick: p.onDismiss }, h(Icon, { name: 'close', size: 12 })) : null);
  }

  /* ---------- Breadcrumbs ---------- */

  function Breadcrumbs(p) {
    var items = p.items || [], max = Math.max(3, p.max || 4), pu = usePopup();
    var hidden = [], shown = items;
    if (items.length > max) { hidden = items.slice(1, items.length - (max - 2)); shown = [items[0], null].concat(items.slice(items.length - (max - 2))); }
    function go(id) { if (p.onSelect) p.onSelect(id); }
    var out = [];
    shown.forEach(function (it, i) {
      var last = i === shown.length - 1;
      if (it === null) {
        out.push(h('span', { key: 'more', className: 'ee-crumbs__more' },
          h('button', { ref: pu.anchor, type: 'button', className: 'ee-crumbs__item', 'aria-label': 'Show ' + hidden.length + ' more', 'aria-haspopup': 'menu', 'aria-expanded': !!pu.pos, onClick: function () { if (pu.pos) pu.close(); else pu.open(hidden.length); } }, h(Icon, { name: 'more' })),
          pu.pos ? h('div', { ref: pu.pop, className: 'ee-pop', style: { left: pu.pos.left, top: pu.pos.top } },
            h(Menu, { autoFocus: true, items: hidden.map(function (x, n) { return { id: String(n), label: x.label }; }), onSelect: function (n) { pu.close(); go(hidden[+n].id); }, onClose: pu.close })) : null));
      } else if (last) {
        out.push(h('span', { key: 'c' + i, className: 'ee-crumbs__current', 'aria-current': 'page' }, it.icon, h('span', null, it.label)));
      } else {
        out.push(h('button', { key: 'c' + i, type: 'button', className: 'ee-crumbs__item', onClick: function () { go(it.id); } }, it.icon, h('span', null, it.label)));
      }
      if (!last) out.push(h(Icon, { key: 's' + i, name: 'chevron-right', size: 12, className: 'ee-crumbs__sep' }));
    });
    return h('nav', { 'aria-label': p.label || 'Path', className: cx('ee-crumbs', p.className) }, out);
  }

  /* ---------- Chip ---------- */

  function Chip(p) {
    var clickable = !!p.onClick;
    return h('span', { className: cx('ee-chip', p.selected && 'ee-chip--on', p.disabled && 'ee-chip--disabled', p.className) },
      h(clickable ? 'button' : 'span', {
        className: 'ee-chip__body', type: clickable ? 'button' : undefined, disabled: clickable ? p.disabled : undefined,
        'aria-pressed': clickable && p.selected !== undefined ? !!p.selected : undefined, onClick: p.onClick
      }, p.icon, h('span', null, p.children), p.count != null ? h('span', { className: cx('ee-badge', p.status && 'ee-badge--' + p.status) }, p.count) : null),
      p.onRemove ? h('button', { type: 'button', className: 'ee-chip__x', disabled: p.disabled, 'aria-label': 'Remove ' + (typeof p.children === 'string' ? p.children : 'item'), onClick: p.onRemove }, h(Icon, { name: 'close', size: 12 })) : null);
  }
  Chip.Group = function ChipGroup(p) { return h('div', { role: 'group', 'aria-label': p.label, className: 'ee-chips' }, p.children); };

  /* ---------- Badge ---------- */

  function Badge(p) {
    var n = p.count, max = p.max || 99;
    var show = p.dot || (n != null && n !== 0);
    var b = show ? h('span', {
      className: cx('ee-badge', p.dot && 'ee-badge--dot', p.status && 'ee-badge--' + p.status, p.children != null && 'ee-badge--corner'), role: 'status', 'aria-label': p.label
    }, p.dot ? null : (typeof n === 'number' && n > max ? max + '+' : n)) : null;
    if (p.children == null) return b;
    return h('span', { className: 'ee-badgewrap' }, p.children, b);
  }

  /* ---------- Spinner ---------- */

  function Spinner(p) {
    var s = p.size || 16;
    return h('span', { className: cx('ee-spinner', p.className), role: 'status', 'aria-label': p.label || 'Working', style: { width: s, height: s } },
      h('svg', { viewBox: '0 0 16 16', width: s, height: s, 'aria-hidden': true },
        h('circle', { cx: 8, cy: 8, r: 6, className: 'ee-spinner__track' }),
        h('path', { d: 'M8 2a6 6 0 0 1 6 6', className: 'ee-spinner__arc' })));
  }

  /* ---------- DropZone ---------- */

  function DropZone(p) {
    var over = React.useState(false), depth = React.useRef(0), input = React.useRef(null);
    function has(e) { var t = e.dataTransfer && e.dataTransfer.types; return !!t && Array.prototype.indexOf.call(t, 'Files') >= 0; }
    function give(list) { if (p.onDrop) p.onDrop(Array.prototype.slice.call(list || [])); }
    return h('div', {
      className: cx('ee-drop', p.className), style: p.style,
      onDragEnter: function (e) { if (!has(e)) return; e.preventDefault(); depth.current++; over[1](true); },
      onDragOver: function (e) { if (has(e)) e.preventDefault(); },
      onDragLeave: function (e) { if (!has(e)) return; depth.current = Math.max(0, depth.current - 1); if (!depth.current) over[1](false); },
      onDrop: function (e) { if (!has(e)) return; e.preventDefault(); depth.current = 0; over[1](false); give(e.dataTransfer.files); }
    },
      p.children != null ? (typeof p.children === 'function' ? p.children({ browse: function () { input.current.click(); } }) : p.children) : h('div', { className: 'ee-drop__empty' },
        h(Icon, { name: 'import' }), h('span', null, p.label || 'Drop files here to import'),
        p.hint ? h('span', { className: 'ee-drop__hint' }, p.hint) : null,
        h(Button, { onClick: function () { input.current.click(); } }, p.browseLabel || 'Choose files\u2026')),
      h('input', { ref: input, type: 'file', multiple: p.multiple !== false, accept: p.accept, className: 'ee-drop__input', tabIndex: -1, 'aria-hidden': true, onChange: function (e) { give(e.target.files); e.target.value = ''; } }),
      over[0] || p.active ? h('div', { className: 'ee-drop__overlay', 'aria-hidden': true }, h(Icon, { name: 'import' }), h('span', null, p.overLabel || 'Drop to import')) : null);
  }

  /* ---------- DateField ---------- */

  function pad2(n) { return n < 10 ? '0' + n : '' + n; }
  function parseIso(s) {
    var m = /^(\d{4})-(\d{2})-(\d{2})(?:[T ](\d{2}):(\d{2}))?$/.exec((s || '').trim());
    if (!m) return null;
    var d = new Date(+m[1], +m[2] - 1, +m[3], +(m[4] || 0), +(m[5] || 0));
    return isNaN(d.getTime()) || d.getMonth() !== +m[2] - 1 ? null : d;
  }
  function dayOnly(d) { return d.getFullYear() + '-' + pad2(d.getMonth() + 1) + '-' + pad2(d.getDate()); }

  function DateField(p) {
    var range = !!p.range, time = !!p.time && !range;
    var controlled = p.value !== undefined;
    var inner = React.useState(p.defaultValue !== undefined ? p.defaultValue : (range ? ['', ''] : ''));
    var val = controlled ? p.value : inner[0];
    var a = parseIso(range ? (val || [])[0] : val), b = range ? parseIso((val || [])[1]) : null;
    var date = a;
    var pu = usePopup();
    var view = React.useState(null), draft = React.useState(null);
    var ws = p.weekStart == null ? 1 : p.weekStart;
    var base = date || new Date();
    var vy = view[0] ? view[0].y : base.getFullYear(), vm = view[0] ? view[0].m : base.getMonth();
    function fmt(d, sep) { return dayOnly(d) + (time ? sep + pad2(d.getHours()) + ':' + pad2(d.getMinutes()) : ''); }
    function emit(v) { if (!controlled) inner[1](v); if (p.onChange) p.onChange(v); }
    function set(d) { emit(fmt(d, 'T')); }
    function shut() { pu.close(); view[1](null); var i = pu.anchor.current && pu.anchor.current.querySelector('input'); if (i) i.focus(); }
    function step(d) { var n = new Date(vy, vm + d, 1); view[1]({ y: n.getFullYear(), m: n.getMonth() }); }
    function pickDay(day) {
      var d = new Date(vy, vm, day, date && time ? date.getHours() : 0, date && time ? date.getMinutes() : 0);
      if (!range) { set(d); if (!time) shut(); return; }
      view[1]({ y: vy, m: vm });
      if (!a || b) emit([dayOnly(d), '']);
      else if (d < a) emit([dayOnly(d), dayOnly(a)]);
      else { emit([dayOnly(a), dayOnly(d)]); shut(); }
    }
    function commit() {
      if (draft[0] === null) return;
      if (range) {
        var parts = draft[0].split(/\s+to\s+|\s*\/\s*/), x = parseIso(parts[0]), y = parseIso(parts[1] || '');
        if (x && y) emit(x <= y ? [dayOnly(x), dayOnly(y)] : [dayOnly(y), dayOnly(x)]); else if (x && !parts[1]) emit([dayOnly(x), '']);
      } else { var d = parseIso(draft[0]); if (d) set(d); }
      draft[1](null);
    }
    function gridKey(e) {
      var d = { ArrowLeft: -1, ArrowRight: 1, ArrowUp: -7, ArrowDown: 7 }[e.key];
      if (!d || !e.target.getAttribute('data-day')) return;
      e.preventDefault();
      var t = e.currentTarget.querySelector('[data-day="' + (+e.target.getAttribute('data-day') + d) + '"]');
      if (t) t.focus();
    }
    var first = new Date(vy, vm, 1), offset = (first.getDay() - ws + 7) % 7, count = new Date(vy, vm + 1, 0).getDate();
    var today = new Date(), cells = [], i;
    for (i = 0; i < 7; i++) cells.push(h('span', { key: 'w' + i, className: 'ee-date__dow', 'aria-hidden': true }, new Date(2024, 0, 7 + ws + i).toLocaleDateString(undefined, { weekday: 'narrow' })));
    for (i = 0; i < offset; i++) cells.push(h('span', { key: 'b' + i }));
    for (i = 1; i <= count; i++) (function (day) {
      var d = new Date(vy, vm, day), key = dayOnly(d);
      var on = (!!a && dayOnly(a) === key) || (!!b && dayOnly(b) === key);
      var between = range && a && b && d > a && d < b;
      cells.push(h('button', {
        key: day, type: 'button', 'data-day': day, 'aria-pressed': on, 'aria-label': d.toLocaleDateString(undefined, { dateStyle: 'full' }),
        className: cx('ee-date__day', on && 'is-on', between && 'is-between', dayOnly(today) === key && 'is-today'), onClick: function () { pickDay(day); }
      }, day));
    })(i);
    var shown = range ? (a ? dayOnly(a) + (b ? ' to ' + dayOnly(b) : ' to ') : '') : (date ? fmt(date, ' ') : '');
    return h('span', { className: cx('ee-date', p.className), style: p.style },
      h('span', { ref: pu.anchor, className: cx('ee-field', 'ee-field--mono', p.invalid && 'ee-field--invalid', p.disabled && 'ee-field--disabled') },
        h('input', {
          className: 'ee-field__input', type: 'text', 'aria-label': p.label, disabled: p.disabled, spellCheck: false, autoComplete: 'off',
          placeholder: range ? 'YYYY-MM-DD to YYYY-MM-DD' : time ? 'YYYY-MM-DD HH:MM' : 'YYYY-MM-DD',
          value: draft[0] !== null ? draft[0] : shown,
          onChange: function (e) { draft[1](e.target.value); }, onBlur: commit,
          onKeyDown: function (e) { if (e.key === 'Enter') commit(); else if (e.key === 'ArrowDown' && !pu.pos) { e.preventDefault(); pu.open(10, 216); } }
        }),
        h('button', { type: 'button', className: 'ee-date__btn', disabled: p.disabled, 'aria-label': range ? 'Choose dates' : 'Choose date', 'aria-haspopup': 'dialog', 'aria-expanded': !!pu.pos, onClick: function () { if (pu.pos) pu.close(); else pu.open(10, 216); } }, h(Icon, { name: 'calendar' }))),
      pu.pos ? h('div', {
        ref: pu.pop, role: 'dialog', 'aria-label': p.label || 'Choose date', className: 'ee-pop ee-popover ee-date__pop', style: { left: pu.pos.left, top: pu.pos.top },
        onKeyDown: function (e) { if (e.key === 'Escape') { e.stopPropagation(); shut(); } }
      },
        h('div', { className: 'ee-date__head' },
          h('button', { type: 'button', className: 'ee-window__btn', 'aria-label': 'Previous month', onClick: function () { step(-1); } }, h(Icon, { name: 'chevron-left', size: 12 })),
          h('span', { className: 'ee-date__title', 'aria-live': 'polite' }, first.toLocaleDateString(undefined, { month: 'long', year: 'numeric' })),
          h('button', { type: 'button', className: 'ee-window__btn', 'aria-label': 'Next month', onClick: function () { step(1); } }, h(Icon, { name: 'chevron-right', size: 12 }))),
        h('div', { className: 'ee-date__grid', onKeyDown: gridKey }, cells),
        range ? h('div', { className: 'ee-date__hint' }, !a || b ? 'Choose the first day' : 'Choose the last day') : null,
        time ? h('div', { className: 'ee-date__time' },
          h('span', { className: 'ee-date__timelabel' }, 'Time'),
          h(NumberScrubber, { label: 'Hour', value: date ? date.getHours() : 0, min: 0, max: 23, step: 1, precision: 0, unit: 'h', onChange: function (n) { var d = new Date(base); d.setHours(n); set(d); } }),
          h(NumberScrubber, { label: 'Minute', value: date ? date.getMinutes() : 0, min: 0, max: 59, step: 1, precision: 0, unit: 'm', onChange: function (n) { var d = new Date(base); d.setMinutes(n); set(d); } })) : null,
        h('div', { className: 'ee-date__foot' },
          range
            ? h(Button, { variant: 'ghost', onClick: function () { emit(['', '']); } }, 'Clear')
            : h(Button, { variant: 'ghost', onClick: function () { var n = new Date(); view[1](null); set(new Date(n.getFullYear(), n.getMonth(), n.getDate(), date ? date.getHours() : 0, date ? date.getMinutes() : 0)); } }, 'Today'),
          time || range ? h(Button, { onClick: shut }, 'Done') : null)) : null);
  }

  /* ---------- Table ---------- */

  function Table(p) {
    var rows = p.rows || [];
    var sortC = p.sort !== undefined, selC = p.selected !== undefined;
    var innerSort = React.useState(p.defaultSort || null), innerSel = React.useState(p.defaultSelected);
    var widths = React.useState({}), filters = React.useState({}), edits = React.useState({}), editing = React.useState(null);
    var order = React.useState(null), closed = React.useState({}), scroll = React.useState({ top: 0, h: 0 }), hidden = React.useState({});
    var anchorRow = React.useRef(null);
    var grip = React.useRef(null), dragCol = React.useRef(null), wrap = React.useRef(null);
    var sort = sortC ? p.sort : innerSort[0], sel = selC ? p.selected : innerSel[0];
    var cols = p.columns || [];
    if (order[0]) cols = order[0].map(function (id) { for (var i = 0; i < cols.length; i++) if (cols[i].id === id) return cols[i]; return null; }).filter(Boolean)
      .concat(cols.filter(function (c) { return order[0].indexOf(c.id) < 0; }));
    var allCols = cols;
    cols = cols.filter(function (c) { return !hidden[0][c.id]; });
    var span = cols.length + (p.hideable ? 1 : 0);
    function isSel(r) { return p.multiple ? (sel || []).indexOf(r.id) >= 0 : sel === r.id; }
    function col(id) { for (var i = 0; i < cols.length; i++) if (cols[i].id === id) return cols[i]; return null; }
    function cell(r, c) { var e = edits[0][r.id]; return e && c.id in e ? e[c.id] : r[c.id]; }
    function cmp(c, dir) {
      return function (a, b) {
        var x = cell(a, c), z = cell(b, c);
        var k = typeof x === 'number' && typeof z === 'number' ? x - z : String(x).localeCompare(String(z));
        return dir === 'desc' ? -k : k;
      };
    }
    React.useEffect(function () {
      if (!p.virtual || !wrap.current) return undefined;
      var el = wrap.current;
      function measure() { scroll[1](function (s) { return s.h === el.clientHeight ? s : { top: s.top, h: el.clientHeight }; }); }
      measure();
      if (typeof ResizeObserver === 'undefined') return undefined;
      var ro = new ResizeObserver(measure); ro.observe(el);
      return function () { ro.disconnect(); };
    }, [p.virtual]);

    var view = rows;
    if (p.filterable) {
      view = view.filter(function (r) {
        return cols.every(function (c) { var f = (filters[0][c.id] || '').trim().toLowerCase(); return !f || String(cell(r, c)).toLowerCase().indexOf(f) >= 0; });
      });
    }
    if (!sortC && sort && col(sort.id)) view = view.slice().sort(cmp(col(sort.id), sort.dir));
    var items = [];
    var gc = p.groupBy ? col(p.groupBy) || { id: p.groupBy } : null;
    if (gc) {
      var groups = [], byKey = {};
      view.forEach(function (r) { var k = String(cell(r, gc)); if (!byKey[k]) { byKey[k] = []; groups.push(k); } byKey[k].push(r); });
      groups.forEach(function (k) {
        items.push({ group: k, count: byKey[k].length });
        if (!closed[0][k]) byKey[k].forEach(function (r) { items.push({ row: r }); });
      });
    } else items = view.map(function (r) { return { row: r }; });

    var head = p.filterable ? 48 : 24, start = 0, end = items.length;
    if (p.virtual) {
      start = Math.max(0, Math.floor(scroll[0].top / 24) - 6);
      end = Math.min(items.length, start + Math.ceil((scroll[0].h || 240) / 24) + 12);
    }

    function clickSort(c) {
      var next = sort && sort.id === c.id && sort.dir === 'asc' ? { id: c.id, dir: 'desc' } : { id: c.id, dir: 'asc' };
      if (!sortC) innerSort[1](next);
      if (p.onSort) p.onSort(next);
    }
    function pick(r, e) {
      var next = r.id;
      if (p.multiple) {
        var cur = sel || [], ids = items.filter(function (it) { return it.row; }).map(function (it) { return it.row.id; });
        if (e && e.shiftKey && anchorRow.current != null && ids.indexOf(anchorRow.current) >= 0) {
          var a = ids.indexOf(anchorRow.current), z = ids.indexOf(r.id);
          next = ids.slice(Math.min(a, z), Math.max(a, z) + 1);
        } else if (e && (e.ctrlKey || e.metaKey)) { next = cur.indexOf(r.id) >= 0 ? cur.filter(function (x) { return x !== r.id; }) : cur.concat([r.id]); anchorRow.current = r.id; }
        else { next = [r.id]; anchorRow.current = r.id; }
      }
      if (!selC) innerSel[1](next);
      if (p.onSelect) p.onSelect(next, r);
    }
    function startEdit(r, c) { if (c && c.editable) editing[1]({ r: r.id, c: c.id, v: String(cell(r, c)), num: typeof r[c.id] === 'number' }); }
    function commit() {
      var ed = editing[0]; if (!ed) return;
      editing[1](null);
      var v = ed.num ? parseFloat(ed.v) : ed.v;
      if (ed.num && isNaN(v)) return;
      var n = Object.assign({}, edits[0]); n[ed.r] = Object.assign({}, n[ed.r]); n[ed.r][ed.c] = v; edits[1](n);
      if (p.onEdit) p.onEdit(ed.r, ed.c, v);
    }
    function rowKey(e, r) {
      if (e.target.tagName === 'INPUT' || e.target.tagName === 'BUTTON') return;
      if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); pick(r, e); }
      else if (e.key === 'F2') { e.preventDefault(); startEdit(r, cols.filter(function (c) { return c.editable; })[0]); }
      else if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
        var n = e.key === 'ArrowDown' ? e.currentTarget.nextElementSibling : e.currentTarget.previousElementSibling;
        if (n && n.tabIndex === 0) { e.preventDefault(); n.focus(); }
      }
    }
    function setWidth(id, w) { var n = Object.assign({}, widths[0]); n[id] = Math.max(48, Math.round(w)); widths[1](n); }
    function gripDown(e, c) {
      e.preventDefault(); e.stopPropagation();
      if (e.currentTarget.setPointerCapture) e.currentTarget.setPointerCapture(e.pointerId);
      grip.current = { id: c.id, x: e.clientX, w: e.currentTarget.parentNode.getBoundingClientRect().width };
    }
    function move(id, to) {
      var ids = cols.map(function (c) { return c.id; }), from = ids.indexOf(id);
      if (from < 0 || to < 0 || to >= ids.length || from === to) return;
      ids.splice(to, 0, ids.splice(from, 1)[0]);
      order[1](ids);
      if (p.onReorder) p.onReorder(ids);
    }
    function headKey(e, c, i) {
      if (!p.reorderable || !e.altKey) return;
      var d = e.key === 'ArrowRight' ? 1 : e.key === 'ArrowLeft' ? -1 : 0;
      if (!d) return;
      e.preventDefault(); e.stopPropagation();
      move(c.id, i + d);
    }
    function body(it, n) {
      var alt = n % 2 === 1;
      if (it.group !== undefined) {
        var open = !closed[0][it.group];
        return h('tr', { key: 'g:' + it.group, className: 'ee-table__group' }, h('td', { colSpan: span },
          h('button', { type: 'button', className: 'ee-table__groupbtn', 'aria-expanded': open, onClick: function () { var c = Object.assign({}, closed[0]); c[it.group] = open; closed[1](c); } },
            Chevron(open), h('span', null, it.group), h('span', { className: 'ee-table__count' }, it.count))));
      }
      var r = it.row;
      var dg = p.rowDrag ? p.rowDrag(r) : null;
      return h('tr', { key: r.id, tabIndex: 0, className: alt ? 'is-alt' : undefined, 'aria-selected': isSel(r),
        draggable: dg ? true : undefined, onDragStart: dg ? function (e) { dndStart(e, dg); } : undefined, onDragEnd: dg ? dndEnd : undefined, onClick: function (e) { pick(r, e); }, onKeyDown: function (e) { rowKey(e, r); } },
        cols.map(function (c) {
          var ed = editing[0] && editing[0].r === r.id && editing[0].c === c.id;
          return h('td', { key: c.id, className: cx(c.mono && 'ee-table__mono', c.editable && 'ee-table__editable'), style: { textAlign: c.align }, onDoubleClick: function () { startEdit(r, c); } },
            ed ? h('input', {
              className: 'ee-table__edit', autoFocus: true, 'aria-label': 'Edit ' + c.label, value: editing[0].v, style: { textAlign: c.align },
              onChange: function (e) { editing[1](Object.assign({}, editing[0], { v: e.target.value })); },
              onClick: function (e) { e.stopPropagation(); }, onBlur: commit,
              onKeyDown: function (e) { if (e.key === 'Enter') commit(); else if (e.key === 'Escape') editing[1](null); }
            }) : c.render ? c.render(r) : cell(r, c));
        }).concat(p.hideable ? [h('td', { key: '__cols' })] : []));
    }
    var out = [];
    if (start > 0) out.push(h('tr', { key: 'pad-top', 'aria-hidden': true, className: 'ee-table__pad' }, h('td', { colSpan: span, style: { height: start * 24 } })));
    for (var n = start; n < end; n++) out.push(body(items[n], n));
    if (end < items.length) out.push(h('tr', { key: 'pad-bot', 'aria-hidden': true, className: 'ee-table__pad' }, h('td', { colSpan: span, style: { height: (items.length - end) * 24 } })));
    if (!items.length) out.push(h('tr', { key: 'none', className: 'ee-table__none' }, h('td', { colSpan: span }, p.emptyText || 'No rows match')));

    return h('div', {
      ref: wrap, className: cx('ee-tablewrap', p.className),
      style: Object.assign({ maxHeight: p.rowsVisible ? p.rowsVisible * 24 + head : undefined }, p.style),
      onScroll: p.virtual ? function (e) { var t = e.currentTarget.scrollTop; if (Math.abs(t - scroll[0].top) >= 24) scroll[1]({ top: t, h: e.currentTarget.clientHeight }); } : undefined
    },
      h('table', { className: cx('ee-table', p.striped !== false && 'ee-table--striped'), 'aria-label': p.label, 'aria-multiselectable': p.multiple || undefined, 'aria-rowcount': p.virtual ? view.length : undefined },
        h('thead', null,
          h('tr', null, cols.map(function (c, i) {
            var on = sort && sort.id === c.id;
            return h('th', {
              key: c.id, scope: 'col', style: { width: widths[0][c.id] || c.width, textAlign: c.align },
              'aria-sort': c.sortable ? (on ? (sort.dir === 'desc' ? 'descending' : 'ascending') : 'none') : undefined,
              draggable: p.reorderable || undefined, tabIndex: p.reorderable && !c.sortable ? 0 : undefined,
              title: p.reorderable ? 'Drag to reorder, or Alt+Left and Alt+Right' : undefined,
              onDragStart: p.reorderable ? function (e) { dragCol.current = c.id; if (e.dataTransfer) { e.dataTransfer.effectAllowed = 'move'; e.dataTransfer.setData('text/plain', c.id); } } : undefined,
              onDragOver: p.reorderable ? function (e) { if (dragCol.current) e.preventDefault(); } : undefined,
              onDrop: p.reorderable ? function (e) { e.preventDefault(); if (dragCol.current) move(dragCol.current, i); dragCol.current = null; } : undefined,
              onKeyDown: function (e) { headKey(e, c, i); }
            },
              c.sortable
                ? h('button', { type: 'button', className: cx('ee-table__sort', c.align === 'right' && 'ee-table__sort--right'), onClick: function () { clickSort(c); } },
                    h('span', null, c.label), on ? h(Icon, { name: sort.dir === 'desc' ? 'chevron-down' : 'chevron-up', size: 12 }) : null)
                : c.label,
              p.resizable ? h('span', {
                className: 'ee-table__grip', role: 'separator', tabIndex: 0, 'aria-orientation': 'vertical', 'aria-label': 'Resize ' + c.label + ' column', draggable: false,
                onPointerDown: function (e) { gripDown(e, c); },
                onPointerMove: function (e) { var g = grip.current; if (g) setWidth(g.id, g.w + e.clientX - g.x); },
                onPointerUp: function () { grip.current = null; }, onPointerCancel: function () { grip.current = null; },
                onKeyDown: function (e) {
                  if (e.altKey) return;
                  var d = e.key === 'ArrowRight' ? 16 : e.key === 'ArrowLeft' ? -16 : 0;
                  if (d) { e.preventDefault(); setWidth(c.id, e.currentTarget.parentNode.getBoundingClientRect().width + d); }
                }
              }) : null);
          }).concat(p.hideable ? [h('th', { key: '__cols', className: 'ee-table__colsbtn', style: { width: 28 } },
            h(Popover, { title: 'Columns', width: 200, trigger: h('button', { type: 'button', className: 'ee-window__btn', 'aria-label': 'Show or hide columns', title: 'Columns' }, h(Icon, { name: 'settings', size: 12 })) },
              allCols.filter(function (c) { return c.label; }).map(function (c) {
                var shown = !hidden[0][c.id];
                return h(Checkbox, { key: c.id, checked: shown, disabled: shown && cols.length === 1, onChange: function (v) { var n = Object.assign({}, hidden[0]); n[c.id] = !v; hidden[1](n); } }, c.label);
              })))] : [])),
          p.filterable ? h('tr', { className: 'ee-table__filters' }, cols.map(function (c) {
            return h('th', { key: c.id }, c.filterable === false ? null : h(TextField, {
              label: 'Filter ' + c.label, placeholder: 'Filter', value: filters[0][c.id] || '', mono: c.mono,
              onChange: function (v) { var f = Object.assign({}, filters[0]); f[c.id] = v; filters[1](f); }
            }));
          }).concat(p.hideable ? [h('th', { key: '__cols' })] : [])) : null),
        h('tbody', null, out)));
  }

  /* ---------- Drag and drop ---------- */

  var DND = { cur: null };
  function dndStart(e, payload) {
    DND.cur = payload;
    if (!e.dataTransfer) return;
    e.dataTransfer.effectAllowed = 'move';
    try { e.dataTransfer.setData('text/plain', String(payload.label || payload.type || '')); } catch (err) {}
    if (e.dataTransfer.setDragImage && payload.label) {
      var g = document.createElement('div');
      g.className = 'ee-dragghost';
      g.textContent = payload.label;
      document.body.appendChild(g);
      e.dataTransfer.setDragImage(g, 8, 10);
      setTimeout(function () { if (g.parentNode) g.parentNode.removeChild(g); }, 0);
    }
  }
  function dndEnd() { DND.cur = null; }
  function dndOk(accept) { return !!DND.cur && (!accept || accept.indexOf(DND.cur.type) >= 0); }

  function DragSource(p) {
    return h('span', {
      className: cx('ee-dragsrc', p.className), draggable: !p.disabled, title: p.title,
      onDragStart: function (e) { e.stopPropagation(); dndStart(e, { type: p.type, data: p.data, label: p.label }); }, onDragEnd: dndEnd
    }, p.children);
  }

  function DropTarget(p) {
    var over = React.useState(false), depth = React.useRef(0);
    var accept = p.accept ? [].concat(p.accept) : null;
    return h('div', {
      className: cx('ee-droptarget', over[0] && 'is-over', p.className), style: p.style, 'aria-label': p.label,
      onDragEnter: function (e) { if (!dndOk(accept)) return; e.preventDefault(); depth.current++; over[1](true); },
      onDragOver: function (e) { if (dndOk(accept)) { e.preventDefault(); if (e.dataTransfer) e.dataTransfer.dropEffect = 'move'; } },
      onDragLeave: function () { if (!over[0]) return; depth.current = Math.max(0, depth.current - 1); if (!depth.current) over[1](false); },
      onDrop: function (e) { if (!dndOk(accept)) return; e.preventDefault(); e.stopPropagation(); var c = DND.cur; depth.current = 0; over[1](false); dndEnd(); if (p.onDrop) p.onDrop(c.data, c.type); }
    }, p.children, over[0] && p.overLabel ? h('span', { className: 'ee-droptarget__label', 'aria-hidden': true }, p.overLabel) : null);
  }

  /* ---------- DockLayout ---------- */

  var DOCK_ZONES = [['left', 'Dock Left'], ['right', 'Dock Right'], ['bottom', 'Dock Bottom'], ['float', 'Float']];

  function DockMenu(p) {
    var pu = usePopup();
    return h('span', { className: 'ee-dock__menu' },
      h('button', { ref: pu.anchor, type: 'button', className: 'ee-window__btn', 'aria-label': 'Move ' + p.title + ' panel', title: 'Move panel', 'aria-haspopup': 'menu', 'aria-expanded': !!pu.pos, onClick: function () { if (pu.pos) pu.close(); else pu.open(4, 168); } }, h(Icon, { name: 'more', size: 12 })),
      pu.pos ? h('div', { ref: pu.pop, className: 'ee-pop', style: { left: pu.pos.left, top: pu.pos.top } },
        h(Menu, { autoFocus: true, label: 'Move panel', items: DOCK_ZONES.map(function (z) { return { id: z[0], label: z[1], disabled: z[0] === p.zone }; }), onSelect: function (id) { pu.close(); p.onMove(id); }, onClose: pu.close })) : null);
  }

  function DockLayout(p) {
    var panels = p.panels || [];
    var controlled = p.layout !== undefined;
    var inner = React.useState(p.defaultLayout || { left: { tabs: [], size: 248 }, right: { tabs: [], size: 304 }, bottom: { tabs: [], size: 232 }, floating: [] });
    var L = controlled ? p.layout : inner[0];
    var dragging = React.useState(null);
    var root = React.useRef(null), sp = React.useRef(null);
    function panel(id) { for (var i = 0; i < panels.length; i++) if (panels[i].id === id) return panels[i]; return null; }
    function emit(n) { if (!controlled) inner[1](n); if (p.onLayoutChange) p.onLayoutChange(n); }
    function zoneOf(id) {
      for (var i = 0; i < 3; i++) { var k = DOCK_ZONES[i][0]; if (L[k] && L[k].tabs.indexOf(id) >= 0) return k; }
      return 'float';
    }
    function move(id, to) {
      var n = { floating: (L.floating || []).filter(function (f) { return f.id !== id; }) };
      ['left', 'right', 'bottom'].forEach(function (k) {
        var z = L[k] || { tabs: [], size: 240 }, tabs = z.tabs.filter(function (t) { return t !== id; });
        n[k] = { tabs: tabs, size: z.size, active: z.active === id || tabs.indexOf(z.active) < 0 ? tabs[0] : z.active };
      });
      if (to === 'float') n.floating.push({ id: id, x: 280 + n.floating.length * 24, y: 48 + n.floating.length * 24 });
      else { n[to].tabs.push(id); n[to].active = id; }
      emit(n);
    }
    function setZone(k, v) { var n = Object.assign({}, L); n[k] = Object.assign({}, L[k], v); emit(n); }
    function shown(k) { return L[k] && L[k].tabs.length && !(p.collapsed && p.collapsed[k]); }
    function splitDown(e, k) {
      e.preventDefault();
      if (e.currentTarget.setPointerCapture) e.currentTarget.setPointerCapture(e.pointerId);
      sp.current = { k: k, x: e.clientX, y: e.clientY, size: L[k].size };
    }
    function splitMove(e) {
      var s = sp.current; if (!s) return;
      var d = s.k === 'left' ? e.clientX - s.x : s.k === 'right' ? s.x - e.clientX : s.y - e.clientY;
      setZone(s.k, { size: Math.max(120, Math.min(640, s.size + d)) });
    }
    function splitKey(e, k) {
      var grow = { left: 'ArrowRight', right: 'ArrowLeft', bottom: 'ArrowUp' }[k], shrink = { left: 'ArrowLeft', right: 'ArrowRight', bottom: 'ArrowDown' }[k];
      var d = e.key === grow ? 16 : e.key === shrink ? -16 : 0;
      if (!d) return;
      e.preventDefault(); setZone(k, { size: Math.max(120, Math.min(640, L[k].size + d)) });
    }
    function split(k) {
      return shown(k) ? h('div', {
        key: 's' + k, className: 'ee-dock__split ee-dock__split--' + k, role: 'separator', tabIndex: 0, 'aria-orientation': k === 'bottom' ? 'horizontal' : 'vertical', 'aria-label': 'Resize ' + k + ' panels',
        onPointerDown: function (e) { splitDown(e, k); }, onPointerMove: splitMove, onPointerUp: function () { sp.current = null; }, onPointerCancel: function () { sp.current = null; }, onKeyDown: function (e) { splitKey(e, k); }
      }) : null;
    }
    function zone(k) {
      if (!shown(k)) return null;
      var z = L[k], active = z.tabs.indexOf(z.active) >= 0 ? z.active : z.tabs[0], cur = panel(active);
      return h('div', { key: k, className: 'ee-dock__zone ee-dock__zone--' + k },
        h(TabBar, {
          label: k + ' panels', active: active, onChange: function (id) { setZone(k, { active: id }); },
          tabs: z.tabs.map(function (id) { var d = panel(id) || { title: id }; return { id: id, label: d.title, icon: d.icon, badge: d.badge }; }),
          onTabDragStart: function (id, e) { var d = panel(id) || {}; dndStart(e, { type: 'ee-panel', data: id, label: d.title }); dragging[1](id); },
          onTabDragEnd: function () { dndEnd(); dragging[1](null); },
          trailing: cur ? h(DockMenu, { title: cur.title, zone: k, onMove: function (to) { move(active, to); } }) : null
        }),
        h('div', { className: 'ee-dock__body' }, cur ? cur.content : null));
    }
    var cols = (shown('left') ? L.left.size + 'px 4px ' : '') + 'minmax(0,1fr)' + (shown('right') ? ' 4px ' + L.right.size + 'px' : '');
    var rows = 'minmax(0,1fr)' + (shown('bottom') ? ' 4px ' + L.bottom.size + 'px' : '');
    var lc = shown('left') ? 2 : 0, cc = lc + 1;
    return h('div', { ref: root, className: cx('ee-dock', p.className), style: Object.assign({ gridTemplateColumns: cols, gridTemplateRows: rows }, p.style) },
      shown('left') ? h('div', { className: 'ee-dock__cell', style: { gridColumn: 1, gridRow: 1 } }, zone('left')) : null,
      shown('left') ? h('div', { className: 'ee-dock__cell', style: { gridColumn: 2, gridRow: 1 } }, split('left')) : null,
      h('div', { className: 'ee-dock__cell ee-dock__center', style: { gridColumn: cc, gridRow: 1 } }, p.children),
      shown('bottom') ? h('div', { className: 'ee-dock__cell', style: { gridColumn: '1 / ' + (cc + 1), gridRow: 2 } }, split('bottom')) : null,
      shown('bottom') ? h('div', { className: 'ee-dock__cell', style: { gridColumn: '1 / ' + (cc + 1), gridRow: 3 } }, zone('bottom')) : null,
      shown('right') ? h('div', { className: 'ee-dock__cell', style: { gridColumn: cc + 1, gridRow: '1 / -1' } }, split('right')) : null,
      shown('right') ? h('div', { className: 'ee-dock__cell', style: { gridColumn: cc + 2, gridRow: '1 / -1' } }, zone('right')) : null,
      (L.floating || []).map(function (f) {
        var d = panel(f.id); if (!d) return null;
        return h(Window, {
          key: f.id, title: d.title, icon: d.icon, resizable: true, width: f.w || 340, height: f.h || 260, defaultPosition: { x: f.x, y: f.y },
          actions: h(DockMenu, { title: d.title, zone: 'float', onMove: function (to) { move(f.id, to); } })
        }, d.content);
      }),
      dragging[0] ? h('div', { className: 'ee-dock__targets' }, DOCK_ZONES.map(function (z) {
        return h(DropTarget, { key: z[0], className: 'ee-dock__target ee-dock__target--' + z[0], accept: 'ee-panel', onDrop: function (id) { dragging[1](null); move(id, z[0]); } }, h('span', null, z[1]));
      })) : null);
  }

  /* ---------- Form ---------- */

  function Form(p) {
    return h('div', { role: p.label ? 'group' : undefined, 'aria-label': p.label, className: cx('ee-form', p.className), style: Object.assign({ '--ee-label-w': (p.labelWidth || 72) + 'px' }, p.style) }, p.children);
  }

  /* ---------- Console ---------- */

  var LEVELS = { error: ['error', 'ERROR'], warn: ['warning', 'WARN'], ok: ['success', 'OK'], info: ['info', 'INFO'] };

  function Console(p) {
    var entries = p.entries || [], commands = p.commands || [];
    var modeC = p.mode !== undefined;
    var innerMode = React.useState(p.defaultMode || 'command');
    var mode = modeC ? p.mode : innerMode[0];
    var show = React.useState({ cmd: true, chat: true });
    var find = React.useState(''), text = React.useState(''), hist = React.useState([]), hpos = React.useState(-1), act = React.useState(0);
    var log = React.useRef(null), stick = React.useRef(true);
    var channels = p.channels || [], users = p.users || [];
    var chanInner = React.useState(p.defaultChannel !== undefined ? p.defaultChannel : (channels[0] ? channels[0].id : undefined));
    var chan = p.channel !== undefined ? p.channel : chanInner[0];
    var chanShow = React.useState('*');
    function chanLabel(id) { for (var i = 0; i < channels.length; i++) if (channels[i].id === id) return channels[i].label; return null; }
    function mentionsMe(e) { return !!p.me && e.level === 'chat' && new RegExp('@' + String(p.me).replace(/[^\w]/g, '') + '\\b', 'i').test(String(e.text)); }
    function rich(t) {
      if (typeof t !== 'string' || t.indexOf('@') < 0) return t;
      return t.split(/(@[\w-]+)/g).map(function (part, i) { return part.charAt(0) === '@' && part.length > 1 ? h('span', { key: i, className: 'ee-console__mention' }, part) : part; });
    }
    React.useEffect(function () { var el = log.current; if (el && stick.current) el.scrollTop = el.scrollHeight; }, [entries.length]);
    function setMode(m) { if (!modeC) innerMode[1](m); if (p.onModeChange) p.onModeChange(m); }
    function kind(e) { return e.level === 'chat' ? 'chat' : 'cmd'; }
    var q = find[0].trim().toLowerCase();
    var view = entries.filter(function (e) {
      if (!show[0][kind(e)]) return false;
      if (chanShow[0] !== '*' && e.level === 'chat' && e.channel !== chanShow[0]) return false;
      return !q || (String(e.text) + ' ' + (e.author || '')).toLowerCase().indexOf(q) >= 0;
    });
    var typed = text[0].trim().toLowerCase();
    var sugg = mode === 'command' && typed && typed.indexOf(' ') < 0 ? commands.filter(function (c) { return c.name.toLowerCase().indexOf(typed) === 0 && c.name.toLowerCase() !== typed; }).slice(0, 5) : [];
    var at = mode === 'chat' ? /(^|\s)@([\w-]*)$/.exec(text[0]) : null;
    if (at) sugg = users.filter(function (u) { return u.name.toLowerCase().indexOf(at[2].toLowerCase()) === 0; }).slice(0, 5).map(function (u) { return { name: '@' + u.name, usage: '@' + u.name, hint: u.role, mention: true }; });
    function complete(c) { if (c.mention) text[1](text[0].replace(/@[\w-]*$/, c.name + ' ')); else text[1](c.name + ' '); act[1](0); }
    function submit() {
      var t = text[0].trim();
      if (!t) return;
      hist[1](hist[0].concat([t])); hpos[1](-1); text[1](''); stick.current = true;
      if (p.onSubmit) p.onSubmit(t, mode, mode === 'chat' ? chan : undefined);
    }
    function onKey(e) {
      if (e.key === 'Enter' && at && sugg.length) { e.preventDefault(); complete(sugg[Math.min(act[0], sugg.length - 1)]); }
      else if (e.key === 'Enter') { e.preventDefault(); submit(); }
      else if (e.key === 'Tab' && sugg.length) { e.preventDefault(); complete(sugg[Math.min(act[0], sugg.length - 1)]); }
      else if (e.key === 'ArrowUp' || e.key === 'ArrowDown') {
        var d = e.key === 'ArrowUp' ? 1 : -1;
        e.preventDefault();
        if (sugg.length) { act[1](Math.max(0, Math.min(sugg.length - 1, act[0] - d))); return; }
        var n = Math.max(-1, Math.min(hist[0].length - 1, hpos[0] + d));
        hpos[1](n); text[1](n < 0 ? '' : hist[0][hist[0].length - 1 - n]);
      }
    }
    function chip(k, label, icon) {
      return h(Chip, { key: k, icon: h(Icon, { name: icon }), selected: show[0][k], onClick: function () { var n = Object.assign({}, show[0]); n[k] = !n[k]; show[1](n); } }, label);
    }
    return h('div', { className: cx('ee-console', p.className), style: p.style },
      h('div', { className: 'ee-console__bar' },
        p.chat === false ? null : h(Chip.Group, { label: 'Show' }, chip('cmd', 'Commands', 'terminal'), chip('chat', 'Chat', 'assistant')),
        channels.length && p.chat !== false ? h(Dropdown, { label: 'Show channel', value: chanShow[0], onChange: chanShow[1], style: { width: 128 }, options: [{ value: '*', label: 'All channels' }].concat(channels.map(function (c) { return { value: c.id, label: c.label }; })) }) : null,
        h('span', { className: 'ee-console__gap' }),
        h(TextField, { label: 'Filter console', icon: h(Icon, { name: 'search' }), placeholder: 'Filter', value: find[0], onChange: find[1], style: { width: 160 } }),
        p.onClear ? h(Button, { variant: 'ghost', icon: h(Icon, { name: 'delete' }), 'aria-label': 'Clear console', title: 'Clear console', onClick: p.onClear }) : null),
      h('div', { ref: log, className: 'ee-console__log', role: 'log', 'aria-label': 'Console', tabIndex: 0, onScroll: function (e) { var el = e.currentTarget; stick.current = el.scrollHeight - el.scrollTop - el.clientHeight < 24; } },
        view.length ? view.map(function (e, i) {
          var L = LEVELS[e.level];
          return h('div', { key: e.id != null ? e.id : i, className: cx('ee-console__line ee-console__line--' + (e.level || 'result'), mentionsMe(e) && 'is-mention') },
            h('span', { className: 'ee-console__time' }, e.time),
            e.level === 'chat' ? h('span', { className: 'ee-console__who' }, e.author || 'Player')
              : e.level === 'command' ? h('span', { className: 'ee-console__lvl' }, h(Icon, { name: 'chevron-right', size: 12, label: 'Command' }))
              : L ? h('span', { className: 'ee-console__lvl' }, h(Icon, { name: L[0] }), L[1])
              : h('span', { className: 'ee-console__lvl' }),
            h('span', { className: 'ee-console__text' }, e.level === 'chat' ? rich(e.text) : e.text),
            e.level === 'chat' && chanLabel(e.channel) ? h('span', { className: 'ee-console__chan' }, chanLabel(e.channel)) : null,
            mentionsMe(e) ? h(Badge, { dot: true, label: 'Mentions you' }) : null);
        }) : h('div', { className: 'ee-console__none' }, entries.length ? 'Nothing matches the filter.' : 'Nothing yet. Type a command below.')),
      sugg.length ? h('div', { className: 'ee-console__sugg', role: 'listbox', 'aria-label': at ? 'People' : 'Commands' }, sugg.map(function (c, i) {
        return h('div', { key: c.name, role: 'option', 'aria-selected': i === act[0], className: cx('ee-menu__item', i === act[0] && 'is-active'), onMouseDown: function (e) { e.preventDefault(); complete(c); } },
          h('span', { className: 'ee-menu__label ee-console__cmd' }, c.usage || c.name), c.hint ? h('span', { className: 'ee-menu__key' }, c.hint) : null);
      })) : null,
      h('div', { className: 'ee-console__input' },
        p.chat === false ? null : h(SegmentedControl, { label: 'Send as', value: mode, onChange: setMode, options: [{ value: 'command', label: 'Command' }, { value: 'chat', label: 'Chat' }] }),
        mode === 'chat' && channels.length ? h(Dropdown, { label: 'Send to channel', value: chan, onChange: function (v) { if (p.channel === undefined) chanInner[1](v); if (p.onChannel) p.onChannel(v); }, style: { width: 112 }, options: channels.map(function (c) { return { value: c.id, label: c.label }; }) }) : null,
        h('span', { className: 'ee-field ee-field--mono ee-console__field' },
          h('span', { className: 'ee-field__icon', 'aria-hidden': true }, h(Icon, { name: mode === 'chat' ? 'assistant' : 'chevron-right' })),
          h('input', {
            className: 'ee-field__input', type: 'text', spellCheck: false, autoComplete: 'off', 'aria-label': mode === 'chat' ? 'Chat message' : 'Command',
            placeholder: mode === 'chat' ? (p.chatPlaceholder || (chanLabel(chan) ? 'Message ' + chanLabel(chan) + '. @ mentions someone.' : 'Message everyone')) : (p.placeholder || 'Type a command. Tab completes, Up recalls.'),
            value: text[0], onChange: function (e) { text[1](e.target.value); act[1](0); hpos[1](-1); }, onKeyDown: onKey
          })),
        h(Button, { onClick: submit }, mode === 'chat' ? 'Send' : 'Run')));
  }

  /* ---------- Diagnostics ---------- */

  function Diagnostics(p) {
    var entries = p.entries || [];
    var show = React.useState({ error: true, warn: true, info: true });
    var find = React.useState(''), open = React.useState(null);
    function kind(e) { return e.level === 'error' ? 'error' : e.level === 'warn' ? 'warn' : 'info'; }
    var counts = { error: 0, warn: 0, info: 0 };
    entries.forEach(function (e) { counts[kind(e)] += e.count || 1; });
    var q = find[0].trim().toLowerCase();
    var view = entries.filter(function (e) {
      if (!show[0][kind(e)]) return false;
      return !q || (String(e.text) + ' ' + (e.source || '')).toLowerCase().indexOf(q) >= 0;
    });
    function chip(k, label, icon) {
      return h(Chip, { key: k, className: 'ee-chip--' + k, icon: h(Icon, { name: icon }), count: counts[k], status: k === 'error' ? 'error' : k === 'warn' ? 'warning' : undefined, selected: show[0][k], onClick: function () { var n = Object.assign({}, show[0]); n[k] = !n[k]; show[1](n); } }, label);
    }
    function copy(e) {
      var t = '[' + (e.time || '') + '] ' + (LEVELS[e.level] || LEVELS.info)[1] + ' ' + e.text + (e.source ? ' (' + e.source + ')' : '') + (e.detail ? '\n' + e.detail : '');
      if (p.onCopy) p.onCopy(t, e); else if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(t);
    }
    return h('div', { className: cx('ee-console ee-diag', p.className), style: p.style },
      h('div', { className: 'ee-console__bar' },
        h(Chip.Group, { label: 'Show' }, chip('error', 'Errors', 'error'), chip('warn', 'Warnings', 'warning'), chip('info', 'Info', 'info')),
        h('span', { className: 'ee-console__gap' }),
        h(TextField, { label: 'Filter diagnostics', icon: h(Icon, { name: 'search' }), placeholder: 'Filter', value: find[0], onChange: find[1], style: { width: 160 } }),
        p.onClear ? h(Button, { variant: 'ghost', icon: h(Icon, { name: 'delete' }), 'aria-label': 'Clear diagnostics', title: 'Clear diagnostics', onClick: p.onClear }) : null),
      h('div', { className: 'ee-console__log', role: 'log', 'aria-label': 'Diagnostics' },
        view.length ? view.map(function (e, i) {
          var id = e.id != null ? e.id : i, L = LEVELS[e.level] || LEVELS.info, on = open[0] === id;
          return h('div', { key: id, className: cx('ee-diag__entry', on && 'is-open') },
            h('button', { type: 'button', className: 'ee-console__line ee-diag__row ee-console__line--' + (e.level || 'info'), 'aria-expanded': on, onClick: function () { open[1](on ? null : id); } },
              h('span', { className: 'ee-diag__chev' }, Chevron(on)),
              h('span', { className: 'ee-console__time' }, e.time),
              h('span', { className: 'ee-console__lvl' }, h(Icon, { name: L[0] }), L[1]),
              h('span', { className: 'ee-console__text' }, e.text),
              e.count > 1 ? h(Badge, { count: e.count, label: 'Repeated ' + e.count + ' times' }) : null,
              e.source ? h('span', { className: 'ee-diag__src' }, e.source) : null),
            on ? h('div', { className: 'ee-diag__detail' },
              e.detail ? h('pre', { className: 'ee-diag__pre' }, e.detail) : null,
              h('div', { className: 'ee-diag__acts' },
                h(Button, { onClick: function () { copy(e); } }, 'Copy'),
                e.source && p.onOpen ? h(Button, { icon: h(Icon, { name: 'script' }), onClick: function () { p.onOpen(e); } }, 'Open source') : null,
                p.onAsk ? h(Button, { icon: h(Icon, { name: 'assistant' }), onClick: function () { p.onAsk(e); } }, 'Ask assistant') : null)) : null);
        }) : h('div', { className: 'ee-console__none' }, entries.length ? 'Nothing matches the filter.' : 'No errors, warnings or messages.')));
  }

  /* ---------- AssetBrowser ---------- */

  var ASSET_STATE = { cooked: ['success', 'Cooked'], stale: ['warning', 'Raw changed'], failed: ['error', 'Failed'], raw: ['info', 'Not cooked'], cooking: [null, 'Cooking'], waiting: ['pause', 'Waiting to reload'], restart: ['refresh', 'Reloads on next run'] };

  function AssetBrowser(p) {
    var assets = p.assets || [];
    var find = React.useState(''), only = React.useState(null);
    var q = find[0].trim().toLowerCase();
    var counts = { stale: 0, failed: 0, cooking: 0, raw: 0, waiting: 0 };
    assets.forEach(function (a) { if (a.state in counts) counts[a.state]++; });
    var todo = assets.filter(function (a) { return a.state === 'stale' || a.state === 'raw' || a.state === 'failed'; });
    var view = assets.filter(function (a) {
      if (only[0] && a.state !== only[0]) return false;
      return !q || (a.name + ' ' + (a.raw || '') + ' ' + (a.type || '')).toLowerCase().indexOf(q) >= 0;
    });
    function cook(ids) { if (p.onCook && ids.length) p.onCook(ids); }
    function stateCell(a) {
      var s = ASSET_STATE[a.state] || ASSET_STATE.raw;
      if (a.state === 'cooking') return h('span', { className: 'ee-assets__state' }, h(Spinner, { size: 12, label: 'Cooking ' + a.name }), 'Cooking ' + Math.round((a.progress || 0) * 100) + '%');
      if (a.state === 'cooked' && a.justReloaded) return h('span', { className: 'ee-assets__state ee-assets__state--cooked' }, h(Icon, { name: 'bolt' }), 'Reloaded just now');
      var keep = a.state === 'failed' && a.cookedAt ? ' The ' + a.cookedAt + ' version is still running.' : '';
      return h('span', { className: 'ee-assets__state ee-assets__state--' + a.state, title: a.error ? a.error + '.' + keep : undefined }, h(Icon, { name: s[0] }), a.state === 'failed' && a.error ? a.error : s[1]);
    }
    var columns = [
      { id: 'name', label: 'Asset', width: 176, sortable: true, render: function (a) { return h('span', { className: 'ee-assets__name' }, h(Icon, { name: a.icon || 'file' }), h('span', null, a.name)); } },
      { id: 'raw', label: 'Raw source', mono: true, sortable: true },
      { id: 'size', label: 'Raw to cooked', width: 136, align: 'right', mono: true, render: function (a) { return (a.rawSize || '\u2013') + ' \u2192 ' + (a.cookedSize || '\u2013'); } },
      { id: 'state', label: 'State', width: 150, sortable: true, render: stateCell },
      { id: 'reloadedAt', label: 'Reloaded', width: 84, mono: true, render: function (a) { return a.reloadedAt || '\u2013'; } },
      { id: 'act', label: '', width: 32, render: function (a) {
          return a.state === 'cooking' || a.state === 'cooked' ? null
            : h('button', { type: 'button', className: 'ee-window__btn', 'aria-label': 'Cook ' + a.name, title: 'Cook', onClick: function (e) { e.stopPropagation(); cook([a.id]); } }, h(Icon, { name: 'cook', size: 12 }));
        } }
    ];
    function filter(k, label) {
      return counts[k] ? h(Chip, { key: k, className: 'ee-chip--' + (k === 'failed' ? 'error' : k === 'stale' || k === 'waiting' ? 'warn' : 'info'), icon: h(Icon, { name: ASSET_STATE[k][0] || 'refresh' }), count: counts[k], status: k === 'failed' ? 'error' : k === 'stale' || k === 'waiting' ? 'warning' : undefined, selected: only[0] === k, onClick: function () { only[1](only[0] === k ? null : k); } }, label) : null;
    }
    var selected = null;
    assets.forEach(function (a) { if (a.id === p.selected) selected = a; });
    return h('div', { className: cx('ee-assets', p.className), style: p.style },
      h('div', { className: 'ee-assets__bar' },
        p.path ? h(Breadcrumbs, { label: 'Asset folder', items: p.path, onSelect: p.onNavigate }) : null,
        h('span', { className: 'ee-console__gap' }),
        p.platforms ? h(Dropdown, { label: 'Cook for', value: p.platform, onChange: p.onPlatform, options: p.platforms, style: { width: 112 } }) : null,
        p.onHotReload ? h(Button, { icon: h(Icon, { name: 'bolt' }), pressed: !!p.hotReload, onClick: function () { p.onHotReload(!p.hotReload); } }, 'Hot reload') : null,
        p.onReload && counts.waiting ? h(Button, { icon: h(Icon, { name: 'refresh' }), onClick: function () { p.onReload(assets.filter(function (a) { return a.state === 'waiting'; }).map(function (a) { return a.id; })); } }, 'Reload ' + counts.waiting + ' now') : null,
        h(Button, { icon: h(Icon, { name: 'cook' }), disabled: !todo.length, onClick: function () { cook(todo.map(function (a) { return a.id; })); } }, todo.length ? 'Cook ' + todo.length : 'Cook all')),
      h('div', { className: 'ee-assets__bar' },
        h(Chip.Group, { label: 'Show only' }, filter('stale', 'Raw changed'), filter('waiting', 'Waiting'), filter('raw', 'Not cooked'), filter('failed', 'Failed'), filter('cooking', 'Cooking')),
        h('span', { className: 'ee-console__gap' }),
        h(TextField, { label: 'Filter assets', icon: h(Icon, { name: 'search' }), placeholder: 'Filter', value: find[0], onChange: find[1], style: { width: 160 } })),
      h(DropZone, { className: 'ee-assets__body', overLabel: 'Drop raw files to import and cook', onDrop: p.onDrop },
        h(Table, { label: 'Assets', columns: columns, rows: view, selected: p.selected, onSelect: p.onSelect, rowDrag: function (a) { return { type: 'asset', data: a, label: a.name }; }, defaultSort: { id: 'name', dir: 'asc' }, emptyText: assets.length ? 'No assets match.' : 'No assets yet. Drop raw files here to import them.' })),
      h('div', { className: 'ee-assets__foot' },
        h('span', { className: 'ee-assets__state' }, h(Icon, { name: 'bolt' }), p.hotReload ? 'Hot reload on: a changed raw file is cooked and swapped into the running game.' : 'Hot reload off: changed assets wait until you reload them or run again.'),
        h('span', { className: 'ee-console__gap' }),
        selected ? h('span', { className: 'ee-assets__sel' }, selected.name + (selected.cookedAt ? ' \u00B7 cooked ' + selected.cookedAt : ' \u00B7 never cooked')) : null));
  }

  /* ---------- HotReload ---------- */
  var RELOAD = { reloaded: ['success', 'Reloaded'], failed: ['error', 'Failed'], reloading: [null, 'Reloading'], waiting: ['pause', 'Waiting'], restart: ['refresh', 'On next run'] };
  function HotReload(p) {
    var ev = p.events || [], busy = p.busy || 0, waiting = p.waiting || 0, failing = p.failing || 0;
    var flash = React.useState(false);
    var key = p.last ? p.last.id || p.last.asset + p.last.time : null;
    React.useEffect(function () {
      if (!key) return;
      flash[1](true);
      var t = setTimeout(function () { flash[1](false); }, p.flashMs || 5000);
      return function () { clearTimeout(t); };
    }, [key]);
    var kind, icon, text;
    if (failing) { kind = 'error'; icon = h(Icon, { name: 'error' }); text = failing + ' failed to reload'; }
    else if (busy) { kind = 'busy'; icon = h(Spinner, { size: 12, label: 'Reloading' }); text = 'Reloading ' + busy; }
    else if (waiting) { kind = 'warn'; icon = h(Icon, { name: 'pause' }); text = (p.on ? '' : 'Hot reload off \u00B7 ') + waiting + ' waiting'; }
    else if (p.on && flash[0] && p.last) { kind = 'ok'; icon = h(Icon, { name: 'success' }); text = 'Reloaded ' + p.last.asset + (p.last.ms != null ? ' \u00B7 ' + (p.last.ms / 1000).toFixed(1) + ' s' : ''); }
    else { kind = p.on ? 'on' : 'off'; icon = h(Icon, { name: 'bolt' }); text = p.on ? 'Hot reload on' : 'Hot reload off'; }
    var trigger = h('button', { type: 'button', className: 'ee-hot ee-hot--' + kind, 'aria-haspopup': 'dialog' }, icon, h('span', { 'aria-live': 'polite' }, text));
    return h(Popover, { label: 'Hot reload', title: 'Hot reload', width: p.width || 336, rows: 12, trigger: trigger, className: 'ee-hot__pop' },
      h(Checkbox, { checked: !!p.on, onChange: function (v) { if (p.onToggle) p.onToggle(v); } }, 'Reload assets when their raw files change'),
      h('div', { className: 'ee-hot__row' },
        h('span', { className: 'ee-hot__muted' }, waiting ? waiting + (waiting === 1 ? ' asset is' : ' assets are') + ' waiting.' : 'Nothing is waiting.'),
        h(Button, { icon: h(Icon, { name: 'refresh' }), disabled: !waiting, onClick: p.onReloadNow }, 'Reload now')),
      h(Separator, null),
      h('div', { className: 'ee-popover__title' }, 'Recent'),
      ev.length ? h('ul', { className: 'ee-hot__list' }, ev.slice(0, p.max || 8).map(function (e) {
        var r = RELOAD[e.result] || RELOAD.reloaded;
        return h('li', { key: e.id, className: 'ee-hot__ev ee-hot__ev--' + e.result },
          e.result === 'reloading' ? h(Spinner, { size: 12, label: 'Reloading ' + e.asset }) : h(Icon, { name: r[0] }),
          h('span', { className: 'ee-hot__name' }, e.asset),
          h('span', { className: 'ee-hot__what' }, e.result === 'failed' ? (e.error || 'Failed') : e.result === 'reloaded' && e.ms != null ? (e.ms / 1000).toFixed(1) + ' s' : r[1]),
          e.result === 'failed' && p.onShow ? h('button', { type: 'button', className: 'ee-hot__show', onClick: function () { p.onShow(e); } }, 'Show') : h('span', { className: 'ee-hot__time' }, e.time));
      })) : h('div', { className: 'ee-hot__muted' }, 'Nothing has reloaded yet.'),
      failing ? h('div', { className: 'ee-hot__note' }, h(Icon, { name: 'info' }), 'A failed asset keeps running its last good version.') : null,
      p.watching ? h('div', { className: 'ee-hot__foot' }, 'Watching ' + p.watching) : null);
  }

  /* ---- Studio: making assets with AI (sound and music first) ---- */
  function fmtTime(s) {
    s = Math.max(0, s || 0);
    var m = Math.floor(s / 60), r = s - m * 60;
    return m + ':' + (r < 10 ? '0' : '') + r.toFixed(2);
  }
  function Steps(p) {
    var steps = p.steps || [], cur = Math.max(0, steps.findIndex(function (s) { return s.id === p.current; }));
    return h('ol', { className: cx('ee-steps', p.className), 'aria-label': p.label || 'Steps' }, steps.map(function (s, i) {
      var state = i < cur ? 'done' : i === cur ? 'current' : 'todo';
      var can = !!p.onSelect && i < cur;
      var inner = [
        h('span', { key: 'n', className: 'ee-steps__n', 'aria-hidden': true }, state === 'done' ? h(Icon, { name: 'check', size: 12 }) : i + 1),
        h('span', { key: 'l', className: 'ee-steps__label' }, s.label),
        s.note ? h('span', { key: 'm', className: 'ee-steps__note' }, s.note) : null
      ];
      return h('li', { key: s.id, className: 'ee-steps__step is-' + state, 'aria-current': state === 'current' ? 'step' : undefined },
        can ? h('button', { type: 'button', className: 'ee-steps__btn', onClick: function () { p.onSelect(s.id); } }, inner) : h('span', { className: 'ee-steps__btn' }, inner));
    }));
  }
  function Prompt(p) {
    var id = React.useRef('ee-prompt-' + (++uid)).current;
    var value = p.value || '', max = p.maxLength || 450, over = value.length > max;
    var can = !p.disabled && !p.generating && value.trim().length > 0 && !over;
    function gen() { if (can && p.onGenerate) p.onGenerate(); }
    return h('div', { className: cx('ee-prompt', p.className) },
      h('div', { className: 'ee-prompt__head' },
        h('label', { className: 'ee-prompt__label', htmlFor: id }, p.label || 'Describe it'),
        h('span', { className: 'ee-prompt__ai' }, h(Icon, { name: 'assistant', size: 12 }), p.service ? 'Made by AI, with ' + p.service : 'Made by AI')),
      h('textarea', { id: id, className: cx('ee-prompt__text', over && 'is-invalid'), rows: p.rows || 3, value: value, placeholder: p.placeholder, disabled: p.disabled || p.generating,
        'aria-describedby': id + '-count', 'aria-invalid': over || undefined,
        onChange: function (e) { if (p.onChange) p.onChange(e.target.value); },
        onKeyDown: function (e) { if (e.key === 'Enter' && (e.metaKey || e.ctrlKey)) { e.preventDefault(); gen(); } } }),
      h('div', { className: 'ee-prompt__meta' },
        p.suggestions && p.suggestions.length ? h('div', { className: 'ee-prompt__sugg', role: 'group', 'aria-label': 'Add to the description' }, p.suggestions.map(function (s) {
          var has = value.toLowerCase().indexOf(s.toLowerCase()) >= 0;
          return h('button', { key: s, type: 'button', className: 'ee-prompt__add', disabled: has || p.disabled || p.generating,
            onClick: function () { if (p.onChange) p.onChange((value.trim() ? value.trim().replace(/[.,;]?$/, ', ') : '') + s); } }, h(Icon, { name: has ? 'check' : 'add', size: 12 }), s);
        })) : h('span'),
        h('span', { id: id + '-count', className: cx('ee-prompt__count', over && 'is-over') }, value.length + ' / ' + max + (over ? ' too long' : ''))),
      p.settings ? h('div', { className: 'ee-prompt__settings' }, p.settings) : null,
      p.error ? h('div', { className: 'ee-prompt__error', role: 'alert' }, h(Icon, { name: 'error', size: 12 }), p.error) : null,
      p.generating
        ? h('div', { className: 'ee-prompt__foot' },
            h(ProgressBar, { value: p.progress, label: p.progressLabel || 'Generating', showValue: p.progress != null, style: { flex: 1 } }),
            h(Button, { onClick: p.onCancel }, 'Cancel'))
        : h('div', { className: 'ee-prompt__foot' },
            h('span', { className: 'ee-prompt__cost' }, p.cost || ''),
            h(Button, { variant: p.primary === false ? undefined : 'primary', disabled: !can, onClick: gen, title: 'Generate (Ctrl+Enter)' }, p.generateLabel || 'Generate')));
  }
  function wavePath(peaks, W, H, n) {
    var out = [], bw = W / n, mid = H / 2;
    for (var i = 0; i < n; i++) {
      var a = Math.floor(i / n * peaks.length), b = Math.max(a + 1, Math.floor((i + 1) / n * peaks.length)), v = 0;
      for (var j = a; j < b && j < peaks.length; j++) v = Math.max(v, peaks[j] || 0);
      var hh = Math.max(1, v * (H - 2));
      out.push({ x: i * bw, y: mid - hh / 2, w: Math.max(1, bw - 1), h: hh, t: (i + 0.5) / n });
    }
    return out;
  }
  function Waveform(p) {
    var peaks = p.peaks || [], dur = p.duration || 0, H = p.height || 64, W = 600;
    var trim = p.trim || [0, dur], pos = Math.min(dur, Math.max(0, p.position || 0));
    var ref = React.useRef(null), drag = React.useRef(null);
    var bars = wavePath(peaks, W, H, Math.min(200, Math.max(1, peaks.length)));
    function timeAt(e) { var r = ref.current.getBoundingClientRect(); return Math.min(dur, Math.max(0, (e.clientX - r.left) / r.width * dur)); }
    function setTrim(which, t) {
      if (!p.onTrim) return;
      var a = trim[0], b = trim[1], gap = Math.min(dur, 0.02);
      if (which === 0) a = Math.min(Math.max(0, t), b - gap); else b = Math.max(Math.min(dur, t), a + gap);
      p.onTrim([+a.toFixed(3), +b.toFixed(3)]);
    }
    function down(which) { return function (e) { e.preventDefault(); e.stopPropagation(); drag.current = which; e.currentTarget.setPointerCapture(e.pointerId); }; }
    function move(e) { if (drag.current != null) setTrim(drag.current, timeAt(e)); }
    function up() { drag.current = null; }
    function handleKey(which) { return function (e) {
      var step = e.shiftKey ? 0.1 : 0.01;
      if (e.key === 'ArrowLeft') { setTrim(which, trim[which] - step); e.preventDefault(); e.stopPropagation(); }
      else if (e.key === 'ArrowRight') { setTrim(which, trim[which] + step); e.preventDefault(); e.stopPropagation(); }
    }; }
    function key(e) {
      if (e.key === ' ' && p.onPlayToggle) { e.preventDefault(); p.onPlayToggle(); }
      else if (e.key === 'ArrowLeft' && p.onSeek) { e.preventDefault(); p.onSeek(Math.max(0, pos - (e.shiftKey ? 1 : 0.1))); }
      else if (e.key === 'ArrowRight' && p.onSeek) { e.preventDefault(); p.onSeek(Math.min(dur, pos + (e.shiftKey ? 1 : 0.1))); }
      else if (e.key === 'Home' && p.onSeek) { e.preventDefault(); p.onSeek(trim[0]); }
    }
    var pct = function (t) { return (dur ? t / dur * 100 : 0) + '%'; };
    var trimmed = p.trim && (trim[0] > 0 || trim[1] < dur);
    return h('div', { className: cx('ee-wave', p.className) },
      h('div', { className: 'ee-wave__bar' },
        p.onPlayToggle ? h(Button, { icon: h(Icon, { name: p.playing ? 'pause' : 'play' }), 'aria-label': p.playing ? 'Pause' : 'Play', title: p.playing ? 'Pause (Space)' : 'Play (Space)', onClick: p.onPlayToggle }) : null,
        p.label ? h('span', { className: 'ee-wave__label' }, p.label) : null,
        h('span', { className: 'ee-wave__time' }, fmtTime(pos) + ' / ' + fmtTime(dur)),
        p.actions ? h('span', { className: 'ee-wave__actions' }, p.actions) : null),
      h('div', { ref: ref, className: 'ee-wave__plot', style: { height: H }, tabIndex: 0, role: 'slider', 'aria-label': (p.label || 'Sound') + ', position', 'aria-valuemin': 0, 'aria-valuemax': +dur.toFixed(2), 'aria-valuenow': +pos.toFixed(2), 'aria-valuetext': fmtTime(pos),
        onKeyDown: key, onPointerDown: function (e) { if (p.onSeek) p.onSeek(timeAt(e)); } },
        h('svg', { viewBox: '0 0 ' + W + ' ' + H, preserveAspectRatio: 'none', 'aria-hidden': true },
          bars.map(function (b, i) {
            var t = b.t * dur, out = t < trim[0] || t > trim[1];
            return h('rect', { key: i, x: b.x, y: b.y, width: b.w, height: b.h, className: out ? 'is-out' : t <= pos ? 'is-played' : undefined });
          })),
        p.loop ? h('div', { className: 'ee-wave__loop', style: { left: pct(p.loop[0]), width: pct(p.loop[1] - p.loop[0]) } }, h('span', null, 'Loop')) : null,
        (p.markers || []).map(function (m, i) { return h('div', { key: i, className: 'ee-wave__marker', style: { left: pct(m.at) } }, h('span', null, m.label)); }),
        p.onTrim ? [0, 1].map(function (w) {
          return h('div', { key: w, className: 'ee-wave__handle ee-wave__handle--' + (w ? 'end' : 'start'), style: { left: pct(trim[w]) }, tabIndex: 0, role: 'slider',
            'aria-label': w ? 'End' : 'Start', 'aria-valuemin': 0, 'aria-valuemax': +dur.toFixed(2), 'aria-valuenow': trim[w], 'aria-valuetext': fmtTime(trim[w]),
            onPointerDown: down(w), onPointerMove: move, onPointerUp: up, onKeyDown: handleKey(w) });
        }) : null,
        h('div', { className: 'ee-wave__head', style: { left: pct(pos) } })),
      trimmed ? h('div', { className: 'ee-wave__kept' }, 'Keeping ' + fmtTime(trim[0]) + ' to ' + fmtTime(trim[1]) + ' (' + (trim[1] - trim[0]).toFixed(2) + ' s). The rest is hidden, not deleted.') : null);
  }
  function Takes(p) {
    var takes = p.takes || [];
    function key(e) {
      var i = takes.findIndex(function (t) { return t.id === p.selected; }), t = takes[i], k = e.key;
      if (k === 'ArrowDown') { if (takes[i + 1] && p.onSelect) p.onSelect(takes[i + 1].id); }
      else if (k === 'ArrowUp') { if (takes[i - 1] && p.onSelect) p.onSelect(takes[i - 1].id); else if (i < 0 && takes[0] && p.onSelect) p.onSelect(takes[0].id); }
      else if (k === ' ') { if (t && p.onPlay) p.onPlay(t.id); }
      else if (k === 'k' || k === 'K') { if (t && p.onKeep) p.onKeep(t.id); }
      else if (k === 'Delete' || k === 'Backspace') { if (t && p.onDiscard) p.onDiscard(t.id); }
      else return;
      e.preventDefault();
    }
    var busy = [];
    for (var g = 0; g < (p.generating || 0); g++) busy.push(h('div', { key: 'g' + g, className: 'ee-takes__row is-busy' }, h(Spinner, { size: 12 }), h('span', { className: 'ee-takes__name' }, 'Generating a take')));
    return h('div', { className: cx('ee-takes', p.className), tabIndex: 0, role: 'listbox', 'aria-label': p.label || 'Takes', onKeyDown: key },
      takes.length || busy.length ? null : h('div', { className: 'ee-takes__empty' }, p.emptyText || 'No takes yet. Describe the sound, then press Generate.'),
      takes.map(function (t) {
        var sel = t.id === p.selected, playing = t.id === p.playing, bars = wavePath(t.peaks || [], 96, 20, 32);
        return h('div', { key: t.id, role: 'option', 'aria-selected': sel, className: cx('ee-takes__row', sel && 'is-selected', t.kept && 'is-kept'),
          onClick: function () { if (p.onSelect) p.onSelect(t.id); } },
          p.onPlay ? h(Button, { variant: 'ghost', icon: h(Icon, { name: playing ? 'stop' : 'play' }), 'aria-label': (playing ? 'Stop ' : 'Play ') + t.name, onClick: function (e) { e.stopPropagation(); p.onPlay(t.id); } }) : null,
          t.thumb ? h('span', { className: 'ee-takes__thumb' }, t.thumb) : t.mesh ? h('span', { className: 'ee-takes__thumb' }, h(ModelView, { mesh: t.mesh, bare: true, height: 28 })) : h('svg', { className: 'ee-takes__wave', viewBox: '0 0 96 20', preserveAspectRatio: 'none', 'aria-hidden': true }, bars.map(function (b, i) { return h('rect', { key: i, x: b.x, y: b.y, width: b.w, height: b.h }); })),
          h('span', { className: 'ee-takes__name' }, t.name, t.note ? h('span', { className: 'ee-takes__note' }, t.note) : null),
          t.duration != null ? h('span', { className: 'ee-takes__dur' }, t.duration.toFixed(2) + ' s') : t.info ? h('span', { className: 'ee-takes__dur' }, t.info) : null,
          h('span', { className: 'ee-takes__actions' },
            p.onKeep ? h(Button, { className: 'ee-takes__keep', pressed: !!t.kept, icon: t.kept ? h(Icon, { name: 'check', size: 12 }) : undefined, 'aria-label': (t.kept ? 'Kept, ' : 'Keep ') + t.name, title: t.kept ? 'Kept. Press to stop keeping it (K)' : 'Keep this take (K)', onClick: function (e) { e.stopPropagation(); p.onKeep(t.id); } }, t.kept ? 'Kept' : 'Keep') : null,
            p.onVary ? h(Button, { variant: 'ghost', icon: h(Icon, { name: 'duplicate' }), 'aria-label': 'More like ' + t.name, title: 'More like this', onClick: function (e) { e.stopPropagation(); p.onVary(t.id); } }) : null,
            p.onDiscard ? h(Button, { variant: 'ghost', icon: h(Icon, { name: 'delete' }), 'aria-label': 'Discard ' + t.name, title: 'Discard (Delete)', onClick: function (e) { e.stopPropagation(); p.onDiscard(t.id); } }) : null));
      }),
      busy);
  }
  function Provenance(p) {
    return h('section', { className: cx('ee-prov', p.className), 'aria-label': p.title || 'How this was made' },
      h('div', { className: 'ee-prov__head' }, h(Icon, { name: 'assistant', size: 12 }), h('span', null, p.title || 'How this was made')),
      p.prompt ? h('blockquote', { className: 'ee-prov__prompt' }, p.prompt) : null,
      h('dl', { className: 'ee-prov__rows' }, (p.rows || []).map(function (r, i) {
        return [h('dt', { key: 'k' + i }, r.label), h('dd', { key: 'v' + i, className: r.mono ? 'is-mono' : undefined }, r.value)];
      })),
      p.onReuse || p.actions ? h('div', { className: 'ee-prov__foot' }, p.onReuse ? h(Button, { icon: h(Icon, { name: 'replay' }), onClick: p.onReuse }, 'Use this description again') : null, p.actions) : null);
  }

  /* ---- Studio: the status bar and the card ---- */
  function StatusBar(p) {
    return h('footer', { className: cx('ee-statusbar', p.className), role: 'status', 'aria-label': p.label || 'Status' },
      h('div', { className: 'ee-statusbar__zone' }, p.leading),
      h('div', { className: 'ee-statusbar__zone ee-statusbar__zone--end' }, p.trailing),
      p.children);
  }
  var STATUS_ICON = { success: 'success', warning: 'warning', error: 'error' };
  StatusBar.Item = function (p) {
    var ic = p.icon || (STATUS_ICON[p.status] ? h(Icon, { name: STATUS_ICON[p.status], size: 12 }) : null);
    var cls = cx('ee-statusbar__item', p.status && 'ee-statusbar__item--' + p.status, p.mono && 'is-mono', p.className);
    var inner = [ic ? h('span', { key: 'i', className: 'ee-statusbar__icon', 'aria-hidden': true }, ic) : null, h('span', { key: 't' }, p.children)];
    return p.onClick ? h('button', { type: 'button', className: cls, title: p.title, onClick: p.onClick }, inner) : h('span', { className: cls, title: p.title }, inner);
  };
  function Card(p) {
    var head = p.title || p.icon || p.actions || p.tag;
    var body = [
      head ? h('div', { key: 'h', className: 'ee-card__head' },
        p.icon ? h('span', { className: 'ee-card__icon', 'aria-hidden': true }, p.icon) : null,
        p.title ? h('span', { className: 'ee-card__title' }, p.title) : null,
        p.tag ? h('span', { className: 'ee-card__tag' }, p.tag) : null,
        p.actions ? h('span', { className: 'ee-card__actions' }, p.actions) : null) : null,
      p.children != null ? h('div', { key: 'b', className: 'ee-card__body' }, p.children) : null,
      p.footer ? h('div', { key: 'f', className: 'ee-card__foot' }, p.footer) : null];
    var cls = cx('ee-card', p.selected && 'is-selected', p.status && 'ee-card--' + p.status, p.onClick && 'ee-card--button', p.className);
    return p.onClick ? h('button', { type: 'button', className: cls, 'aria-pressed': p.selected != null ? !!p.selected : undefined, onClick: p.onClick }, body) : h('div', { className: cls }, body);
  }
  /* ---- Studio: the picture of a running game or app ---- */
  var FRAME_STATE = { live: 'Live', paused: 'Paused', captured: 'Captured', offline: 'Not running' };
  function Frame(p) {
    var state = FRAME_STATE[p.state] ? p.state : 'live', ar = p.aspect || 16 / 9, off = state === 'offline';
    return h('section', { className: cx('ee-frame', 'ee-frame--' + state, p.fill && 'ee-frame--fill', p.active && 'is-active', p.className), style: p.style, 'aria-label': p.title || 'Game' },
      h('header', { className: 'ee-frame__head' },
        h('span', { className: 'ee-frame__title' }, p.title || 'Game'),
        h('span', { className: 'ee-frame__state' }, h('i', { 'aria-hidden': true }), FRAME_STATE[state], p.stateNote ? h('span', { className: 'ee-frame__note' }, p.stateNote) : null),
        p.meta ? h('span', { className: 'ee-frame__meta' }, p.meta) : null,
        p.actions ? h('span', { className: 'ee-frame__actions' }, p.actions) : null),
      h('div', { className: 'ee-frame__body' },
        off ? h('div', { className: 'ee-frame__empty' }, h('p', null, p.emptyText || 'The game is not running.'), p.emptyAction || null)
          : h('div', { className: 'ee-frame__pic', style: { '--ee-frame-ar': ar, aspectRatio: String(ar) } }, p.children, p.overlay ? h('div', { className: 'ee-frame__overlay' }, p.overlay) : null)),
      p.active && !off ? h('div', { className: 'ee-frame__foot' }, p.activeNote || 'Keys and the mouse go to the game. Press Shift+Esc to give them back to Studio.') : null);
  }
  /* ---- Studio: a 3D model, turned to look at ---- */
  function ModelView(p) {
    var mesh = p.mesh || { vertices: [], faces: [] }, H = p.height || 200, W = p.width || (p.bare ? H : 320);
    var st = React.useState(p.defaultRotation != null ? p.defaultRotation : 30), rot = p.rotation != null ? p.rotation : st[0];
    var turning = React.useState(false), drag = React.useRef(null);
    function setRot(v) { v = ((v % 360) + 360) % 360; if (p.rotation == null) st[1](v); if (p.onRotate) p.onRotate(v); }
    React.useEffect(function () {
      if (!turning[0]) return;
      var id = setInterval(function () { st[1](function (r) { return (r + 3) % 360; }); }, 50);
      return function () { clearInterval(id); };
    }, [turning[0]]);
    var a = rot * Math.PI / 180, ca = Math.cos(a), sa = Math.sin(a), tilt = 0.35, ct = Math.cos(tilt), stl = Math.sin(tilt);
    var minY = Infinity, r = 0.0001;
    mesh.vertices.forEach(function (v) { minY = Math.min(minY, v[1]); r = Math.max(r, Math.sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2])); });
    var k = (Math.min(W, H) / 2 - (p.bare ? 2 : 16)) / r * Math.min(1, p.scale || 1);
    var pts = mesh.vertices.map(function (v) {
      var x = v[0] * ca + v[2] * sa, z = -v[0] * sa + v[2] * ca, y = v[1] * ct - z * stl, z2 = v[1] * stl + z * ct;
      return [W / 2 + x * k, H / 2 - y * k, z2];
    });
    var tris = mesh.faces.map(function (f) {
      var A = pts[f[0]], B = pts[f[1]], C = pts[f[2]];
      var nx = (B[1] - A[1]) * (C[2] - A[2]) - (B[2] - A[2]) * (C[1] - A[1]), ny = (B[2] - A[2]) * (C[0] - A[0]) - (B[0] - A[0]) * (C[2] - A[2]), nz = (B[0] - A[0]) * (C[1] - A[1]) - (B[1] - A[1]) * (C[0] - A[0]);
      var len = Math.sqrt(nx * nx + ny * ny + nz * nz) || 1;
      return { d: A[2] + B[2] + C[2], s: 'M' + A[0].toFixed(1) + ' ' + A[1].toFixed(1) + 'L' + B[0].toFixed(1) + ' ' + B[1].toFixed(1) + 'L' + C[0].toFixed(1) + ' ' + C[1].toFixed(1) + 'Z', lit: Math.abs((nx * -0.4 + ny * -0.7 + nz * 0.6) / len) };
    }).sort(function (x, y) { return x.d - y.d; });
    var groundY = H / 2 - (minY * ct) * k;
    var svg = h('svg', { viewBox: '0 0 ' + W + ' ' + H, width: p.bare ? W : undefined, height: p.bare ? H : undefined, 'aria-hidden': true },
      p.grounded && !p.bare ? h('ellipse', { cx: W / 2, cy: groundY, rx: r * k * 0.9, ry: r * k * 0.9 * stl, className: 'ee-model__ground' }) : null,
      tris.map(function (t, i) { return h('path', { key: i, d: t.s, className: p.wireframe ? 'ee-model__wire' : 'ee-model__face', style: p.wireframe ? undefined : { fillOpacity: (0.25 + 0.75 * t.lit).toFixed(2) } }); }));
    if (p.bare) return h('span', { className: cx('ee-model ee-model--bare', p.className) }, svg);
    return h('div', { className: cx('ee-model', p.className) },
      h('div', { className: 'ee-model__bar' },
        h(Button, { icon: h(Icon, { name: turning[0] ? 'pause' : 'rotate' }), pressed: turning[0], 'aria-label': turning[0] ? 'Stop turning' : 'Turn it slowly', title: turning[0] ? 'Stop turning' : 'Turn it slowly', onClick: function () { turning[1](!turning[0]); } }),
        p.label ? h('span', { className: 'ee-model__label' }, p.label) : null,
        p.info ? h('span', { className: 'ee-model__info' }, p.info) : null,
        p.actions ? h('span', { className: 'ee-model__actions' }, p.actions) : null),
      h('div', { className: 'ee-model__view', style: { height: H }, tabIndex: 0, role: 'img', 'aria-label': (p.label || 'Model') + '. Drag or use the arrow keys to turn it.',
        onKeyDown: function (e) { if (e.key === 'ArrowLeft') { setRot(rot - 15); e.preventDefault(); } else if (e.key === 'ArrowRight') { setRot(rot + 15); e.preventDefault(); } },
        onPointerDown: function (e) { drag.current = { x: e.clientX, r: rot }; e.currentTarget.setPointerCapture(e.pointerId); },
        onPointerMove: function (e) { if (drag.current) setRot(drag.current.r + (e.clientX - drag.current.x) * 0.8); },
        onPointerUp: function () { drag.current = null; } }, svg));
  }
  /* ---- Studio: the whole job of making one asset with AI ---- */
  var ASSET_KINDS = {
    sound: { noun: 'sound', label: 'Describe the sound', review: 'Listen', suggestions: ['no reverb', 'no music', 'short and dry', 'gentle'], len: [0.5, 5, 0.5], use: 'Plays when',
      empty: 'No takes yet. Check the description, then press Generate. Nothing is spent until you do.', none: 'Generate takes, then choose one to listen to it, tidy it and add it to the game.' },
    music: { noun: 'music', label: 'Describe the music', review: 'Listen', suggestions: ['loops cleanly', 'no vocals', 'no drums', 'slow'], len: [4, 120, 2], use: 'Plays when',
      empty: 'No takes yet. Check the description, then press Generate. Nothing is spent until you do.', none: 'Generate takes, then choose one to listen to it, tidy it and add it to the game.' },
    model: { noun: 'model', label: 'Describe the model', review: 'Look', suggestions: ['low poly', 'flat colours', 'one piece', 'worn'], use: 'Used for',
      empty: 'No takes yet. Check the description, then press Generate. Nothing is spent until you do.', none: 'Generate takes, then choose one to turn it around, tidy it and add it to the game.' }
  };
  var DETAIL = [{ value: 'low', label: 'Low' }, { value: 'medium', label: 'Medium' }, { value: 'high', label: 'High' }];
  function AssetWorkflow(p) {
    var K = ASSET_KINDS[p.kind] || ASSET_KINDS.sound, audio = p.kind !== 'model', music = p.kind === 'music';
    var takes = p.takes || [], take = takes.filter(function (t) { return t.id === p.selected; })[0];
    var s = p.settings || {}, need = p.need || {};
    var gen = p.generating, isAdded = !!take && p.added === take.id;
    var step = p.added ? 'add' : takes.some(function (t) { return t.kept; }) ? 'tidy' : takes.length ? 'review' : 'describe';
    function setS(k) { return function (v) { if (p.onSettings) { var o = {}; o[k] = v; p.onSettings(o); } }; }
    function upd(patch) { if (p.onTakeChange && take) p.onTakeChange(take.id, patch); }
    function changes() {
      var c = [];
      if (audio) { if (take.trim && (take.trim[0] > 0 || take.trim[1] < take.duration)) c.push('trimmed to ' + (take.trim[1] - take.trim[0]).toFixed(2) + ' s'); if (take.matched) c.push('loudness matched'); }
      else { if (take.size && take.size !== 1) c.push('resized to ' + take.size + ' m'); if (take.detail && take.detail !== 'high') c.push(take.detail + ' detail'); if (take.grounded) c.push('set on the ground'); }
      var t = c.join(', '); return t ? t.charAt(0).toUpperCase() + t.slice(1) : 'None';
    }
    var settings = h(Form, { labelWidth: 150 },
      audio ? h(Field, { label: 'Length' }, h(Slider, { value: s.length != null ? s.length : K.len[0], onChange: setS('length'), min: K.len[0], max: K.len[1], step: K.len[2], unit: 's', label: 'Length' })) : null,
      h(Field, { label: 'Takes' }, h(SegmentedControl, { label: 'Takes', value: s.takes || 4, onChange: setS('takes'), options: [{ value: 2, label: '2' }, { value: 4, label: '4' }, { value: 6, label: '6' }] })),
      h(Field, { label: 'Follow the description', hint: 'Loosely gives more variety. Closely gives what the words say.' }, h(Slider, { value: s.closeness != null ? s.closeness : 75, onChange: setS('closeness'), min: 0, max: 100, step: 25, unit: '%', label: 'Follow the description' })));
    var view = !take ? null : audio
      ? [h(Waveform, { key: 'v', peaks: take.peaks || [], duration: take.duration, position: p.playing === take.id ? p.position : (take.trim || [0])[0], playing: p.playing === take.id, trim: take.trim || [0, take.duration], height: 72,
          loop: music ? take.loop : undefined, markers: music ? take.markers : undefined,
          onTrim: function (t) { upd({ trim: t }); }, onSeek: function () {}, onPlayToggle: function () { if (p.onPlay) p.onPlay(take.id); } }),
        h('div', { key: 'b', className: 'ee-flow__btns' },
          p.onTrimSilence ? h(Button, { onClick: function () { p.onTrimSilence(take.id); } }, 'Trim silence') : null,
          h(Button, { pressed: !!take.matched, onClick: function () { upd({ matched: !take.matched }); } }, take.matched ? 'Loudness matched' : 'Match loudness'),
          music && take.loop && p.onPlay ? h(Button, { icon: h(Icon, { name: 'replay' }), onClick: function () { p.onPlay(take.id, { loop: true }); } }, 'Hear the loop') : null),
        h('p', { key: 'n', className: 'ee-flow__note' }, take.matched ? 'As loud as the other ' + (music ? 'music' : 'sounds of its kind') + ' in the game.' : 'Match loudness makes it as loud as the other ' + (music ? 'music' : 'sounds of its kind') + ', so nothing jumps out.')]
      : [h(ModelView, { key: 'v', mesh: take.mesh, height: 200, grounded: !!take.grounded, scale: take.size ? Math.min(1, 0.5 + take.size / 4) : 1, info: take.triangles ? Number(take.triangles).toLocaleString('en-US') + ' triangles' : null }),
        h(Form, { key: 'f', labelWidth: 120 },
          h(Field, { label: 'Size in the game', hint: 'How tall it stands. A person is about 1.8 m.' }, h(Slider, { value: take.size || 1, onChange: function (v) { upd({ size: v }); }, min: 0.25, max: 4, step: 0.25, unit: 'm', precision: 2, label: 'Size in the game' })),
          h(Field, { label: 'Detail', hint: 'Lower detail lets the game show more of them at once.' }, h(SegmentedControl, { label: 'Detail', value: take.detail || 'high', onChange: function (v) { upd({ detail: v }); }, options: DETAIL })),
          h(Field, { label: 'Ground' }, h(Button, { pressed: !!take.grounded, onClick: function () { upd({ grounded: !take.grounded }); } }, take.grounded ? 'Sits on the ground' : 'Set on the ground')))];
    var licence = p.licence ? p.licence : h('span', { className: 'ee-flow__warn' }, h(Icon, { name: 'warning', size: 12 }), 'Not checked. Ask before shipping it.');
    return h('div', { className: cx('ee-flow', p.className) },
      h('div', { className: 'ee-flow__head' },
        h('div', { className: 'ee-flow__title' }, h('strong', null, need.name || 'New ' + K.noun), need.file ? h('code', null, need.file) : null),
        h(Steps, { steps: [{ id: 'describe', label: 'Describe' }, { id: 'review', label: K.review, note: takes.length ? takes.length + (takes.length === 1 ? ' take' : ' takes') : null }, { id: 'tidy', label: 'Tidy up' }, { id: 'add', label: 'Add to game' }], current: step })),
      h('div', { className: 'ee-flow__cols' },
        h('div', { className: 'ee-flow__col' },
          h(Prompt, { label: K.label, value: p.prompt, onChange: p.onPromptChange, service: p.service, suggestions: p.suggestions || K.suggestions, settings: settings, cost: p.cost, error: p.error,
            generating: !!gen, progress: gen && gen.total ? gen.done / gen.total : undefined, progressLabel: gen ? 'Making take ' + (gen.done + 1) + ' of ' + gen.total : undefined,
            generateLabel: takes.length ? 'Generate more' : 'Generate', primary: step === 'describe' || step === 'review', onGenerate: function () { if (p.onGenerate) p.onGenerate(null); }, onCancel: p.onCancel }),
          h(Separator),
          h(Takes, { takes: takes, selected: p.selected, playing: p.playing, generating: gen ? gen.total - gen.done : 0, emptyText: K.empty, onSelect: p.onSelect,
            onPlay: audio && p.onPlay ? function (id) { p.onPlay(id); } : undefined,
            onKeep: function (id) { var t = takes.filter(function (x) { return x.id === id; })[0]; if (p.onSelect) p.onSelect(id); if (p.onTakeChange) p.onTakeChange(id, { kept: !t.kept }); },
            onVary: p.onGenerate ? function (id) { p.onGenerate(id); } : undefined, onDiscard: p.onDiscard })),
        h('div', { className: 'ee-flow__col' },
          take ? [
            h('div', { key: 'h', className: 'ee-flow__take' }, take.name, take.note ? h('span', null, take.note) : null),
            view,
            h(Separator, { key: 's1' }),
            h(Form, { key: 'nf', labelWidth: 120 },
              h(Field, { label: 'Name', hint: need.file ? h('span', null, 'Saved as ', h('code', null, need.file)) : null }, h(TextField, { label: 'Name', value: p.name != null ? p.name : need.name, onChange: p.onName })),
              need.use ? h(Field, { label: K.use }, h('span', null, need.use)) : null),
            h('div', { key: 'ab', className: 'ee-flow__btns ee-flow__btns--end' },
              p.onTry ? h(Button, { icon: h(Icon, { name: 'play' }), onClick: function () { p.onTry(take.id); } }, 'Try in game') : null,
              h(Button, { variant: step === 'tidy' || step === 'add' ? 'primary' : undefined, disabled: !take.kept, onClick: function () { if (isAdded) { if (p.onRemove) p.onRemove(take.id); } else if (p.onAdd) p.onAdd(take.id); } }, isAdded ? 'Remove from game' : p.added ? 'Use this take instead' : 'Add to game')),
            h('p', { key: 'an', className: 'ee-flow__note' }, !take.kept ? 'Keep this take to add it to the game.' : isAdded ? 'This take is the one in the game.' : 'Adding can be undone.'),
            h(Separator, { key: 's2' }),
            h(Provenance, { key: 'p', prompt: take.prompt || p.prompt, rows: [{ label: 'Made with', value: p.service || 'AI' }, p.by ? { label: 'By', value: p.by } : null, { label: 'Take', value: take.name + (take.note ? ', ' + take.note : '') }, { label: 'Changes', value: changes() }, p.takeCost ? { label: 'Cost', value: p.takeCost } : null, { label: 'Licence', value: licence }].filter(Boolean), onReuse: p.onReuse })
          ] : h('p', { className: 'ee-flow__note' }, K.none))));
  }

  function memBytes(n) { var u = ['B', 'KB', 'MB', 'GB'], i = 0; while (n >= 1024 && i < 3) { n /= 1024; i++; } return (i === 0 ? String(Math.round(n)) : n.toFixed(n >= 100 ? 0 : n >= 10 ? 1 : 2)) + ' ' + u[i]; }
  function memCount(n) { return n >= 1e6 ? (n / 1e6).toFixed(1) + ' M' : n >= 1e4 ? (n / 1e3).toFixed(1) + ' K' : Number(n).toLocaleString('en-US'); }
  function memClock(t) { t = Math.max(0, Math.round(t)); var m = Math.floor(t / 60), s = t % 60; return m ? m + ' m ' + (s < 10 ? '0' : '') + s + ' s' : s + ' s'; }
  function MemorySnapshots(p) {
    var snaps = p.snapshots || [], selS = React.useState(p.defaultSelected || []), sel = p.selected || selS[0];
    function setSel(v) { if (!p.selected) selS[1](v); if (p.onSelect) p.onSelect(v); }
    function toggle(id, on) { var v = sel.filter(function (x) { return x !== id; }); if (on) { v.push(id); if (v.length > 2) v.shift(); } setSel(v); }
    if (!snaps.length) return h('div', { className: cx('ee-memsnap', 'ee-memsnap--empty', p.className) }, h('strong', null, 'No snapshots yet'),
      h('span', null, p.emptyHint || 'Take one in the running game: open the debug menu, then Profile, then Take memory snapshot.'));
    var picked = snaps.filter(function (s) { return sel.indexOf(s.id) >= 0; }), a = picked[0], b = picked[1], cmp = a && b ? p.comparison : null;
    function row(cells, cls, key) { return h('tr', { key: key, className: cls }, cells.map(function (x, i) { return h(i === 0 ? 'th' : 'td', { key: i, scope: i === 0 ? 'row' : undefined }, x); })); }
    function change(d) { return d === 0 ? 'No change' : (d > 0 ? '+' : '\u2212') + memBytes(Math.abs(d)); }
    var detail;
    if (!a) detail = h('p', { className: 'ee-memsnap__hint' }, 'Tick one snapshot to see what is in it, or two to see what changed between them.');
    else if (!b) detail = h('div', { className: 'ee-memsnap__detail' }, h('h3', null, a.name + ': what is in memory'),
      h('table', { className: 'ee-memsnap__table' }, h('thead', null, h('tr', null, h('th', { scope: 'col' }, 'Allocator'), h('th', { scope: 'col' }, 'In use'), h('th', { scope: 'col' }, 'Allocations'), h('th', { scope: 'col' }, 'Share'))),
        h('tbody', null, (a.allocators || []).slice().sort(function (x, y) { return y.used - x.used; }).map(function (x) { return row([x.label, memBytes(x.used), x.count != null ? memCount(x.count) : '\u2013', Math.round(x.used / (a.used || 1) * 100) + '%'], null, x.label); }),
          row(['Total', memBytes(a.used), a.count != null ? memCount(a.count) : '\u2013', '100%'], 'ee-memsnap__sum', 'total'))));
    else {
      var labels = [], seen = {};
      (a.allocators || []).concat(b.allocators || []).forEach(function (x) { if (!seen[x.label]) { seen[x.label] = 1; labels.push(x.label); } });
      function of(s, l) { var hit = (s.allocators || []).filter(function (x) { return x.label === l; })[0]; return hit ? hit.used : 0; }
      var rows = labels.map(function (l) { return { label: l, a: of(a, l), b: of(b, l) }; }).sort(function (x, y) { return (y.b - y.a) - (x.b - x.a); }), scale = Math.max(a.used, b.used) || 1;
      function bar(name, parts) { return h('div', { className: 'ee-memsnap__bar' }, h('span', { className: 'ee-memsnap__barname' }, name),
        h('span', { className: 'ee-memsnap__track' }, parts.map(function (q, i) { return q[1] > 0 ? h('span', { key: i, className: 'ee-memsnap__seg ee-memsnap__seg--' + q[0], style: { width: q[1] / scale * 100 + '%' } }) : null; })),
        h('span', { className: 'ee-memsnap__barsum' }, parts.map(function (q) { return memBytes(q[1]) + ' ' + q[2]; }).join(', '))); }
      detail = h('div', { className: 'ee-memsnap__detail' }, h('h3', null, 'What changed from ' + a.name + ' to ' + b.name),
        cmp ? h('div', { className: 'ee-memsnap__bars' },
          bar(a.name, [['kept', cmp.survived, 'still in memory'], ['freed', cmp.freed, 'freed since']]),
          bar(b.name, [['kept', cmp.survived, 'still in memory'], ['new', cmp.added, 'new']]),
          h('div', { className: 'ee-memsnap__key' }, h('span', null, h('i', { className: 'ee-memsnap__seg--kept' }), 'In both snapshots'), h('span', null, h('i', { className: 'ee-memsnap__seg--freed' }), 'Freed after ' + a.name), h('span', null, h('i', { className: 'ee-memsnap__seg--new' }), 'New since ' + a.name))) : null,
        h('table', { className: 'ee-memsnap__table' }, h('thead', null, h('tr', null, h('th', { scope: 'col' }, 'Allocator'), h('th', { scope: 'col' }, a.name), h('th', { scope: 'col' }, b.name), h('th', { scope: 'col' }, 'Change'))),
          h('tbody', null, rows.map(function (x) { return row([x.label, memBytes(x.a), memBytes(x.b), change(x.b - x.a)], null, x.label); }),
            row(['Total', memBytes(a.used), memBytes(b.used), change(b.used - a.used)], 'ee-memsnap__sum', 'total'))),
        h('p', { className: 'ee-memsnap__hint' }, 'Biggest growth first. Memory that grows between two snapshots of the same moment in the game, such as two visits to the same menu, is worth a look.'));
    }
    return h('div', { className: cx('ee-memsnap', p.className) },
      h('div', { className: 'ee-memsnap__cards', role: 'list' }, snaps.map(function (s, i) {
        var prev = snaps[i - 1], d = prev ? s.used - prev.used : 0, on = sel.indexOf(s.id) >= 0;
        return h('div', { key: s.id, role: 'listitem', className: cx('ee-memsnap__card', on && 'is-on') },
          h('div', { className: 'ee-memsnap__head' }, h('strong', null, s.name), s.at != null ? h('span', null, 'at ' + memClock(s.at)) : null),
          h('div', { className: 'ee-memsnap__big' }, memBytes(s.used), h('span', null, ' in use')),
          s.reserved ? h('div', { className: 'ee-memsnap__meter', 'aria-hidden': true }, h('i', { style: { width: Math.min(100, s.used / s.reserved * 100) + '%' } })) : null,
          h('div', { className: 'ee-memsnap__facts' }, s.reserved ? h('span', null, 'of ' + memBytes(s.reserved) + ' reserved') : null, s.count != null ? h('span', null, memCount(s.count) + ' allocations') : null,
            prev ? h('span', null, d === 0 ? 'Same as ' + prev.name : memBytes(Math.abs(d)) + (d > 0 ? ' more than ' : ' less than ') + prev.name) : h('span', null, 'First snapshot')),
          h(Checkbox, { checked: on, onChange: function (v) { toggle(s.id, v); } }, 'Compare'));
      })),
      detail);
  }

  window.Bottlenose = { StudioIcon: Icon, StudioButton: Button, StudioSegmentedControl: SegmentedControl, StudioCheckbox: Checkbox, StudioRadioGroup: RadioGroup, StudioTextField: TextField, StudioNumberScrubber: NumberScrubber, StudioVectorField: VectorField, StudioSlider: Slider, StudioDropdown: Dropdown, StudioAutocomplete: Autocomplete, StudioListBox: ListBox, StudioColorField: ColorField, StudioDateField: DateField, StudioForm: Form, StudioField: Field, StudioSeparator: Separator, StudioMenu: Menu, StudioMenuBar: MenuBar, StudioContextMenu: ContextMenu, StudioPopover: Popover, StudioToolbar: Toolbar, StudioDockLayout: DockLayout, StudioPanel: Panel, StudioWindow: Window, StudioTabBar: TabBar, StudioTreeRow: TreeRow, StudioBreadcrumbs: Breadcrumbs, StudioTable: Table, StudioConsole: Console, StudioDiagnostics: Diagnostics, StudioAssetBrowser: AssetBrowser, StudioHotReload: HotReload, StudioTimeline: Timeline, StudioProgressBar: ProgressBar, StudioPlot: Plot, StudioSpinner: Spinner, StudioBadge: Badge, StudioChip: Chip, StudioNotice: Notice, StudioDropZone: DropZone, StudioDragSource: DragSource, StudioDropTarget: DropTarget, StudioTooltip: Tooltip, StudioDialog: Dialog, StudioAssistant: Assistant, StudioAnnotator: Annotator, StudioSteps: Steps, StudioPrompt: Prompt, StudioWaveform: Waveform, StudioTakes: Takes, StudioProvenance: Provenance, StudioStatusBar: StatusBar, StudioCard: Card, StudioMemorySnapshots: MemorySnapshots, StudioFrame: Frame, StudioModelView: ModelView, StudioAssetWorkflow: AssetWorkflow };
})();
