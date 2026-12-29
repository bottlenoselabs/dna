/* Bottlenose Labs UI/UX: dev tier reference (React 18). Behaviour reference only; the engine draws the real thing. */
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

  /* ==== DEV:START ====================================================
     Dev tier: overlays drawn inside the running game for developers.
     Works with a controller alone: arrows = d-pad, Enter = confirm, Escape = back.
     Every size is multiplied by --ds, the dev scale (1 desk, 1.5 handheld, 2 television).
     ==================================================================== */
  var DEV_GLYPHS = {
    keyboard: { move: '\u2191\u2193', change: '\u2190\u2192', confirm: 'Enter', back: 'Esc', open: '`', next: 'Tab' },
    gamepad: { move: 'D-pad', change: '\u25C0\u25B6', confirm: 'A', back: 'B', open: 'L3+R3', next: 'RB' }
  };
  function DevKey(p) {
    var t = p.action ? (DEV_GLYPHS[p.device || 'keyboard'] || DEV_GLYPHS.keyboard)[p.action] : p.children;
    var round = p.round || (p.device === 'gamepad' && (p.action === 'confirm' || p.action === 'back'));
    return h('kbd', { className: cx('dv-key', round && 'dv-key--round', p.className) }, t);
  }
  function DevHints(p) {
    return h('div', { className: cx('dv-hints', p.className) }, (p.hints || []).map(function (x, i) {
      return h('span', { key: i, className: 'dv-hint' }, h(DevKey, { device: p.device, action: x.action }, x.key), x.label);
    }));
  }
  function DevOverlay(p) {
    var style = Object.assign({}, p.style);
    if (p.scale) style['--ds'] = p.scale;
    function slot(name, c) { return c ? h('div', { className: 'dv-overlay__slot dv-overlay__slot--' + name }, c) : null; }
    return h('div', { className: cx('dv-overlay', p.safe === false && 'dv-overlay--bleed', p.className), style: style },
      slot('tl', p.topLeft), slot('tr', p.topRight), slot('bl', p.bottomLeft), slot('br', p.bottomRight), slot('c', p.center),
      p.hints ? h('div', { className: 'dv-overlay__slot dv-overlay__slot--hints' }, h(DevHints, { device: p.device, hints: p.hints })) : null,
      p.children);
  }
  function DevStat(p) {
    var bad = p.status === 'warning' || p.status === 'error';
    return h('div', { className: cx('dv-stat', bad && 'dv-stat--' + p.status, p.className) },
      h('span', { className: 'dv-stat__label' }, p.label),
      h('span', { className: 'dv-stat__value' }, p.value, p.unit ? h('span', { className: 'dv-stat__unit' }, ' ' + p.unit) : null),
      bad ? h('span', { className: 'dv-stat__note' }, p.note || (p.status === 'error' ? 'far over budget' : 'over budget')) : null);
  }
  DevStat.Group = function (p) {
    return h('div', { className: cx('dv-stats', p.row && 'dv-stats--row', p.className), role: 'group', 'aria-label': p.label }, p.children);
  };
  function DevGraph(p) {
    var vals = p.values || [], W = p.width || 240, H = p.height || 56, budget = p.budget;
    var n = p.samples || vals.length || 1, bw = W / n;
    var max = p.max || Math.max.apply(null, vals.concat([budget != null ? budget * 2 : 1]));
    var last = vals.length ? vals[vals.length - 1] : null;
    var over = budget != null && last != null && last > budget;
    var fmt = p.format || function (v) { return v.toFixed(1); };
    var unit = p.unit ? ' ' + p.unit : '';
    return h('figure', { className: cx('dv-graph', p.className), style: { width: 'calc(' + W + 'px * var(--ds, 1))' } },
      h('figcaption', { className: 'dv-graph__head' },
        h('span', { className: 'dv-graph__label' }, p.label),
        h('span', { className: cx('dv-graph__value', over && 'is-over') }, last != null ? fmt(last) + unit : '\u2013', over ? ' over budget' : '')),
      h('svg', { className: 'dv-graph__plot', viewBox: '0 0 ' + W + ' ' + H, preserveAspectRatio: 'none', role: 'img',
        'aria-label': (p.label || 'Graph') + (last != null ? ', now ' + fmt(last) + unit : '') + (budget != null ? ', budget ' + budget + unit : '') },
        vals.map(function (v, i) {
          var hh = Math.max(1, Math.min(H, v / max * H));
          return h('rect', { key: i, x: (n - vals.length + i) * bw, y: H - hh, width: Math.max(1, bw - 1), height: hh,
            className: budget != null && v > budget ? 'dv-graph__bar is-over' : 'dv-graph__bar' });
        }),
        budget != null ? h('line', { x1: 0, x2: W, y1: H - budget / max * H, y2: H - budget / max * H, className: 'dv-graph__budget' }) : null),
      budget != null ? h('div', { className: 'dv-graph__foot' }, 'Budget ' + budget + unit) : null);
  }
  function DevWindow(p) {
    return h('section', { className: cx('dv-window', p.focused && 'is-focused', p.className), 'aria-label': p.title,
      style: p.width ? { width: 'calc(' + p.width + 'px * var(--ds, 1))' } : undefined },
      h('header', { className: 'dv-window__head' },
        h('span', { className: 'dv-window__title' }, p.title),
        p.meta ? h('span', { className: 'dv-window__meta' }, p.meta) : null,
        p.onClose ? h('button', { type: 'button', className: 'dv-window__close', 'aria-label': 'Close ' + p.title, onClick: p.onClose }, '\u00D7') : null),
      h('div', { className: 'dv-window__body' }, p.children));
  }
  function devFocusOnMount(ref, on) {
    React.useEffect(function () { if (on && ref.current) ref.current.focus({ preventScroll: true }); }, []);
  }
  function DevMenu(p) {
    var items = p.items || [];
    var first = (items.filter(function (it) { return !it.disabled; })[0] || {}).id;
    var st = React.useState(p.defaultFocus || first);
    var focus = p.focus != null ? p.focus : st[0];
    if (!items.some(function (it) { return it.id === focus; })) focus = first;
    var ref = React.useRef(null);
    devFocusOnMount(ref, p.autoFocus);
    function setFocus(id) { if (p.focus == null) st[1](id); if (p.onFocus) p.onFocus(id); }
    function move(d) {
      var i = items.findIndex(function (it) { return it.id === focus; }), n = items.length;
      for (var k = 0; k < n; k++) { i = (i + d + n) % n; if (!items[i].disabled) { setFocus(items[i].id); return; } }
    }
    function change(it, d) {
      if (!it || it.disabled || !p.onChange) return;
      if (it.kind === 'toggle') p.onChange(it.id, !it.value);
      else if (it.kind === 'option') {
        var o = it.options || [], j = o.indexOf(it.value);
        p.onChange(it.id, o[(j + d + o.length) % o.length]);
      } else if (it.kind === 'slider') {
        var s = it.step || 1, v = Math.min(it.max, Math.max(it.min, it.value + d * s));
        p.onChange(it.id, Math.round(v / s) * s === v ? v : +v.toFixed(4));
      }
    }
    function activate(it) {
      if (!it || it.disabled) return;
      if (it.kind === 'toggle' || it.kind === 'option') change(it, 1);
      else if (it.kind !== 'slider' && p.onSelect) p.onSelect(it.id);
    }
    function onKey(e) {
      var it = items.filter(function (x) { return x.id === focus; })[0], k = e.key;
      if (k === 'ArrowDown') move(1); else if (k === 'ArrowUp') move(-1);
      else if (k === 'ArrowRight') { if (it && it.kind === 'submenu') activate(it); else change(it, 1); }
      else if (k === 'ArrowLeft') { if (it && (it.kind === 'option' || it.kind === 'slider' || it.kind === 'toggle')) change(it, -1); else if (p.onBack) p.onBack(); }
      else if (k === 'Enter' || k === ' ') activate(it);
      else if (k === 'Escape' || k === 'Backspace') { if (p.onBack) p.onBack(); }
      else return;
      e.preventDefault(); e.stopPropagation();
    }
    var cur = items.filter(function (x) { return x.id === focus; })[0];
    var hints = p.hints || [{ action: 'move', label: 'Move' }, { action: 'change', label: 'Change' }, { action: 'confirm', label: 'Select' }, { action: 'back', label: p.backLabel || 'Close' }];
    return h('div', { ref: ref, className: cx('dv-menu', p.className), tabIndex: 0, role: 'menu', 'aria-label': p.title, onKeyDown: onKey,
      style: p.width ? { width: 'calc(' + p.width + 'px * var(--ds, 1))' } : undefined },
      p.title ? h('div', { className: 'dv-menu__head' }, p.path ? h('span', { className: 'dv-menu__path' }, p.path + ' / ') : null, p.title) : null,
      h('div', { className: 'dv-menu__rows' }, items.map(function (it) {
        var val = null;
        if (it.kind === 'toggle') val = h('span', { className: cx('dv-menu__state', it.value && 'is-on') }, it.value ? 'On' : 'Off');
        else if (it.kind === 'option') val = h('span', { className: 'dv-menu__value' }, '\u2039 ' + it.value + ' \u203A');
        else if (it.kind === 'slider') val = h('span', { className: 'dv-menu__value' },
          h('span', { className: 'dv-menu__track', 'aria-hidden': true }, h('span', { className: 'dv-menu__fill', style: { width: ((it.value - it.min) / (it.max - it.min) * 100) + '%' } })),
          (it.format ? it.format(it.value) : it.value) + (it.unit ? ' ' + it.unit : ''));
        else if (it.kind === 'submenu') val = h('span', { className: 'dv-menu__value' }, '\u203A');
        return h('div', { key: it.id, role: it.kind === 'toggle' ? 'menuitemcheckbox' : 'menuitem', 'aria-checked': it.kind === 'toggle' ? !!it.value : undefined,
          'aria-disabled': it.disabled || undefined, className: cx('dv-menu__row', it.id === focus && 'is-focus', it.disabled && 'is-disabled', it.danger && 'is-danger'),
          onMouseEnter: function () { if (!it.disabled) setFocus(it.id); }, onClick: function () { if (!it.disabled) { setFocus(it.id); activate(it); } } },
          h('span', { className: 'dv-menu__label' }, it.label), val);
      })),
      cur && cur.hint ? h('div', { className: 'dv-menu__hint' }, cur.hint) : null,
      p.hints === false ? null : h(DevHints, { device: p.device, hints: hints }));
  }
  function DevProfiler(p) {
    var rows = p.rows || [], total = p.total != null ? p.total : (rows.filter(function (r) { return !r.depth; }).reduce(function (a, r) { return a + r.ms; }, 0));
    var cst = React.useState(p.defaultCollapsed || []); var collapsed = cst[0];
    var vis = [], hideBelow = null;
    rows.forEach(function (r, i) {
      var d = r.depth || 0;
      if (hideBelow != null && d > hideBelow) return;
      hideBelow = null;
      var parent = rows[i + 1] && (rows[i + 1].depth || 0) > d;
      vis.push({ r: r, parent: parent, open: parent && collapsed.indexOf(r.id) < 0 });
      if (parent && collapsed.indexOf(r.id) >= 0) hideBelow = d;
    });
    var fst = React.useState(p.defaultFocus || (vis[0] && vis[0].r.id));
    var focus = p.focus != null ? p.focus : fst[0];
    if (!vis.some(function (v) { return v.r.id === focus; })) focus = vis[0] && vis[0].r.id;
    var ref = React.useRef(null);
    devFocusOnMount(ref, p.autoFocus);
    function setFocus(id) { if (p.focus == null) fst[1](id); if (p.onFocus) p.onFocus(id); }
    function setOpen(id, open) { cst[1](open ? collapsed.filter(function (x) { return x !== id; }) : collapsed.concat([id])); }
    function onKey(e) {
      var i = vis.findIndex(function (v) { return v.r.id === focus; }), v = vis[i], k = e.key;
      if (k === 'ArrowDown') { if (vis[i + 1]) setFocus(vis[i + 1].r.id); }
      else if (k === 'ArrowUp') { if (vis[i - 1]) setFocus(vis[i - 1].r.id); }
      else if (k === 'ArrowRight') { if (v && v.parent && !v.open) setOpen(v.r.id, true); }
      else if (k === 'ArrowLeft') { if (v && v.parent && v.open) setOpen(v.r.id, false); }
      else if (k === 'Enter' || k === ' ') { if (v && v.parent) setOpen(v.r.id, !v.open); }
      else if (k === 'Escape' || k === 'Backspace') { if (p.onBack) p.onBack(); else return; }
      else return;
      e.preventDefault(); e.stopPropagation();
    }
    var over = p.budget != null && total > p.budget;
    return h('div', { ref: ref, className: cx('dv-profiler', p.className), tabIndex: 0, role: 'treegrid', 'aria-label': p.label || 'Profiler', onKeyDown: onKey },
      h('div', { className: 'dv-profiler__sum' },
        h('span', null, 'Frame'),
        h('span', { className: cx('dv-profiler__total', over && 'is-over') }, total.toFixed(1) + ' ms' + (over ? ' over budget' : '')),
        p.budget != null ? h('span', { className: 'dv-profiler__budget' }, 'Budget ' + p.budget + ' ms') : null),
      h('div', { className: 'dv-profiler__cols', 'aria-hidden': true }, h('span', null, 'Scope'), h('span', null, 'ms'), h('span', null, '%')),
      vis.map(function (v) {
        var r = v.r, share = total ? r.ms / total : 0;
        return h('div', { key: r.id, role: 'row', 'aria-level': (r.depth || 0) + 1, 'aria-expanded': v.parent ? v.open : undefined,
          className: cx('dv-profiler__row', r.id === focus && 'is-focus'),
          onClick: function () { setFocus(r.id); if (v.parent) setOpen(r.id, !v.open); } },
          h('span', { className: 'dv-profiler__name', style: { paddingLeft: 'calc(' + ((r.depth || 0) * 12) + 'px * var(--ds, 1))' } },
            h('span', { className: 'dv-profiler__twist', 'aria-hidden': true }, v.parent ? (v.open ? '\u25BE' : '\u25B8') : ''), r.name),
          h('span', { className: 'dv-profiler__bar', 'aria-hidden': true }, h('span', { style: { width: Math.min(100, share * 100) + '%' } })),
          h('span', { className: 'dv-profiler__ms' }, r.ms.toFixed(2)),
          h('span', { className: 'dv-profiler__pct' }, Math.round(share * 100)));
      }));
  }
  var DEV_LEVEL = { warning: 'Warning', error: 'Error' };
  function DevConsole(p) {
    var lines = (p.lines || []).slice(-(p.max || 8)), cmds = p.commands || [], pad = p.device === 'gamepad';
    var ist = React.useState(''); var fst = React.useState(0);
    var ref = React.useRef(null);
    devFocusOnMount(ref, p.autoFocus && pad);
    function run(text) { text = (text || '').trim(); if (text && p.onCommand) p.onCommand(text); }
    function onKey(e) {
      var k = e.key;
      if (k === 'ArrowDown') fst[1](Math.min(cmds.length - 1, fst[0] + 1));
      else if (k === 'ArrowUp') fst[1](Math.max(0, fst[0] - 1));
      else if (k === 'Enter' || k === ' ') run(cmds[fst[0]]);
      else if (k === 'Escape' || k === 'Backspace') { if (p.onBack) p.onBack(); else return; }
      else return;
      e.preventDefault(); e.stopPropagation();
    }
    return h('div', { className: cx('dv-console', p.className) },
      h('div', { className: 'dv-console__log', role: 'log', 'aria-label': 'Log' }, lines.length ? lines.map(function (l, i) {
        return h('div', { key: i, className: cx('dv-console__line', l.level && 'dv-console__line--' + l.level) },
          l.time ? h('span', { className: 'dv-console__time' }, l.time) : null,
          DEV_LEVEL[l.level] ? h('span', { className: 'dv-console__level' }, DEV_LEVEL[l.level]) : null,
          h('span', { className: 'dv-console__text' }, l.text));
      }) : h('div', { className: 'dv-console__empty' }, 'Nothing logged yet.')),
      pad
        ? h('div', { ref: ref, className: 'dv-console__cmds', tabIndex: 0, role: 'listbox', 'aria-label': 'Commands', onKeyDown: onKey },
            h('div', { className: 'dv-console__cap' }, 'Commands'),
            cmds.length ? cmds.map(function (c, i) {
              return h('div', { key: c, role: 'option', 'aria-selected': i === fst[0], className: cx('dv-console__cmd', i === fst[0] && 'is-focus'),
                onMouseEnter: function () { fst[1](i); }, onClick: function () { fst[1](i); run(c); } }, c);
            }) : h('div', { className: 'dv-console__empty' }, 'No pinned commands. Pin some from Studio.'))
        : h('form', { className: 'dv-console__input', onSubmit: function (e) { e.preventDefault(); run(ist[0]); ist[1](''); } },
            h('span', { className: 'dv-console__prompt', 'aria-hidden': true }, '>'),
            h('input', { type: 'text', value: ist[0], 'aria-label': 'Command', placeholder: 'Command', autoComplete: 'off', spellCheck: false,
              autoFocus: !!p.autoFocus,
              onChange: function (e) { ist[1](e.target.value); },
              onKeyDown: function (e) { if (e.key === 'Escape' && p.onBack) { e.preventDefault(); p.onBack(); } e.stopPropagation(); } })));
  }
  /* ==== DEV:END ==== */

  window.Bottlenose = { DevOverlay: DevOverlay, DevWindow: DevWindow, DevMenu: DevMenu, DevStat: DevStat, DevGraph: DevGraph, DevProfiler: DevProfiler, DevConsole: DevConsole, DevKey: DevKey, DevHints: DevHints };
})();
