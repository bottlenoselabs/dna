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
    if (p.opacity != null) style['--dv-alpha'] = Math.min(1, Math.max(0.4, p.opacity));
    function slot(name, c) { return c ? h('div', { className: 'dv-overlay__slot dv-overlay__slot--' + name }, c) : null; }
    return h('div', { className: cx('dv-overlay', p.safe === false && 'dv-overlay--bleed', p.className), style: style },
      slot('tl', p.topLeft), slot('tr', p.topRight), slot('fill', p.fill), slot('bl', p.bottomLeft), slot('br', p.bottomRight),
      p.hints || (p.paused && !p.fill) ? h('div', { className: 'dv-overlay__slot dv-overlay__slot--hints' },
        p.paused && !p.fill ? h('span', { className: 'dv-overlay__paused', role: 'status' }, 'Paused') : null,
        p.hints ? h(DevHints, { device: p.device, hints: p.hints }) : null) : null,
      p.children);
  }
  function DevStat(p) {
    var bad = p.status === 'warning' || p.status === 'error';
    return h('div', { className: cx('dv-stat', bad && 'dv-stat--' + p.status, p.className) },
      h('span', { className: 'dv-stat__label' }, p.label),
      h('span', { className: 'dv-stat__value' }, p.value, p.of != null ? h('span', { className: 'dv-stat__unit' }, ' of ' + p.of) : null, p.unit ? h('span', { className: 'dv-stat__unit' }, ' ' + p.unit) : null),
      bad ? h('span', { className: 'dv-stat__note' }, p.note || (p.status === 'error' ? 'far over budget' : 'over budget')) : null);
  }
  DevStat.Group = function (p) {
    return h('div', { className: cx('dv-stats', p.row && 'dv-stats--row', p.className), role: 'group', 'aria-label': p.label }, p.children);
  };
  function DevGraph(p) {
    var vals = p.values || [], W = p.width || 240, H = p.height || 56, budget = p.budget;
    var n = p.samples || vals.length || 1, bw = W / n;
    var max = p.max || Math.max.apply(null, vals.concat([p.limit != null ? p.limit * 1.25 : budget != null ? budget * 2 : 1]));
    var last = vals.length ? vals[vals.length - 1] : null;
    var over = budget != null && last != null && last > budget, limit = p.limit, slow = limit != null && last != null && last > limit;
    var fmt = p.format || function (v) { return v.toFixed(1); };
    var unit = p.unit ? ' ' + p.unit : '';
    return h('figure', { className: cx('dv-graph', p.className), style: { width: 'calc(' + W + 'px * var(--ds, 1))' } },
      h('figcaption', { className: 'dv-graph__head' },
        h('span', { className: 'dv-graph__label' }, p.label),
        h('span', { className: cx('dv-graph__value', over && 'is-over', slow && 'is-slow') }, last != null ? fmt(last) + unit : '\u2013', slow ? ' too slow' : over ? ' over budget' : '')),
      h('svg', { className: 'dv-graph__plot', viewBox: '0 0 ' + W + ' ' + H, preserveAspectRatio: 'none', role: 'img',
        'aria-label': (p.label || 'Graph') + (last != null ? ', now ' + fmt(last) + unit : '') + (budget != null ? ', budget ' + budget + unit : '') },
        vals.map(function (v, i) {
          var hh = Math.max(1, Math.min(H, v / max * H));
          return h('rect', { key: i, x: (n - vals.length + i) * bw, y: H - hh, width: Math.max(1, bw - 1), height: hh,
            className: limit != null && v > limit ? 'dv-graph__bar is-slow' : budget != null && v > budget ? 'dv-graph__bar is-over' : 'dv-graph__bar' });
        }),
        budget != null ? h('line', { x1: 0, x2: W, y1: H - budget / max * H, y2: H - budget / max * H, className: 'dv-graph__budget' }) : null,
        limit != null && limit < max ? h('line', { x1: 0, x2: W, y1: H - limit / max * H, y2: H - limit / max * H, className: 'dv-graph__budget' }) : null),
      budget != null ? h('div', { className: 'dv-graph__foot' }, (limit != null ? 'Target ' + budget + ', acceptable ' + limit + unit : 'Target ' + budget + unit)) : null);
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
    var ref = React.useRef(null), list = React.useRef(null), maxVisible = p.maxVisible || 16;
    devFocusOnMount(ref, p.autoFocus);
    React.useEffect(function () {
      var box = list.current, row = box && box.querySelector('.is-focus'); if (!row) return;
      var top = row.offsetTop - box.offsetTop, pad = parseFloat(getComputedStyle(box).paddingTop) || 0;
      if (top - pad < box.scrollTop) box.scrollTop = top - pad; else if (top + row.offsetHeight + pad > box.scrollTop + box.clientHeight) box.scrollTop = top + row.offsetHeight + pad - box.clientHeight;
    });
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
    var status = (p.status || []).length ? h('span', { className: 'dv-menu__status' }, p.status.map(function (x, i) {
      return h('span', { key: i, className: cx('dv-menu__stat', x.status && 'is-' + x.status) },
        x.label ? h('span', { className: 'dv-menu__statlabel' }, x.label) : null, x.value, x.status && x.note ? ', ' + x.note : '');
    })) : null;
    var head = p.title || status ? h('div', { className: 'dv-menu__head' },
      h('span', { className: 'dv-menu__title' }, p.path ? h('span', { className: 'dv-menu__path' }, p.path + ' / ') : null, p.title), status,
      p.collapsed ? h(DevKey, { device: p.device, action: 'open' }) : null) : null;
    if (p.collapsed) return h('div', { className: cx('dv-menu', 'dv-menu--collapsed', p.className), role: 'status', 'aria-label': p.title }, head);
    return h('div', { ref: ref, className: cx('dv-menu', p.className), tabIndex: 0, role: 'menu', 'aria-label': p.title, onKeyDown: onKey,
      style: p.width ? { width: 'calc(' + p.width + 'px * var(--ds, 1))' } : undefined },
      head,
      h('div', { ref: list, className: 'dv-menu__rows', style: items.length > maxVisible ? { maxHeight: 'calc((' + (maxVisible * 24) + 'px + 2 * var(--space-1)) * var(--ds, 1))' } : undefined }, items.map(function (it) {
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
      items.length > maxVisible ? h('div', { className: 'dv-menu__count' }, 'Row ' + (items.findIndex(function (x) { return x.id === focus; }) + 1) + ' of ' + items.length) : null,
      cur && cur.hint ? h('div', { className: 'dv-menu__hint' }, cur.hint) : null,
      p.hints === false ? null : h(DevHints, { device: p.device, hints: hints }));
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
  /* ---- Dev: one frame, thread by thread ---- */
  var TL_MODE_NAME = { timeline: 'Time history', totals: 'Statistics', memory: 'Memory budgets' };
  function tlBytes(n) { var u = ['B', 'KB', 'MB', 'GB'], i = 0; while (n >= 1024 && i < 3) { n /= 1024; i++; } return (i === 0 ? String(Math.round(n)) : n.toFixed(i === 3 ? 2 : n >= 100 ? 0 : 1)) + ' ' + u[i]; }
  var TL_ZOOMS = ['frame', 'target', 'step'], TL_ZOOM_NAME = { frame: 'Whole frame', target: 'Against the targets', step: 'Close up' };
  function tlMs(v) { return v >= 10 ? v.toFixed(1) + ' ms' : v >= 0.1 ? v.toFixed(2) + ' ms' : (v * 1000).toFixed(0) + ' \u00B5s'; }
  function devProfileSurface(p) {
    var f = p.frame || { number: 0, ms: 0, rows: [], blocks: [] }, rows = f.rows || [], blocks = f.blocks || [];
    var target = 1000 / (p.target || 60), okay = 1000 / (p.acceptable || 30);
    var selS = React.useState(p.defaultSelected != null ? p.defaultSelected : null), sel = p.selected !== undefined ? p.selected : selS[0];
    var zoomS = React.useState(p.defaultZoom || 'frame'), zoom = p.zoom || zoomS[0];
    var sameS = React.useState(false), same = p.sameName != null ? p.sameName : sameS[0];
    var hasStages = !!f.stages, stages = f.stages || [], nextBlocks = f.nextBlocks || [];
    var stS = React.useState(null), stSel = sel == null ? (p.selectedStage !== undefined ? p.selectedStage : stS[0]) : null;
    var curStage = stSel != null && stages[stSel] && stages[stSel].frame === f.number ? stages[stSel] : null; if (!curStage) stSel = null;
    var wrap = React.useRef(null), cv = React.useRef(null), size = React.useState({ w: 0, h: 0 }), geo = React.useRef(null);
    var mode = p.view || 'timeline';
    var rowS = React.useState(mode !== 'timeline' && p.defaultSelected != null ? p.defaultSelected : 0), table = React.useRef(null);
    var tableRows = mode === 'totals' ? p.totals : mode === 'memory' ? p.memory : [], trow = Math.min(rowS[0], Math.max(0, tableRows.length - 1));
    React.useEffect(function () {
      var box = table.current, row = box && box.querySelector('.is-focus'); if (!row) return;
      var top = row.offsetTop - box.offsetTop, headH = box.firstChild ? box.firstChild.offsetHeight : 0;
      if (top - headH < box.scrollTop) box.scrollTop = top - headH; else if (top + row.offsetHeight > box.scrollTop + box.clientHeight) box.scrollTop = top + row.offsetHeight - box.clientHeight;
    });
    var cur = sel != null ? blocks[sel] : null;
    function setSel(i) { if (i != null) stS[1](null); if (p.selected === undefined) selS[1](i); if (p.onSelect) p.onSelect(i); }
    function setStage(i) { if (i == null) return; stS[1](i); if (p.onSelectStage) p.onSelectStage(i); if (p.selected === undefined) selS[1](null); if (p.onSelect) p.onSelect(null); }
    React.useEffect(function () { stS[1](null); }, [f.number]);
    function setZoom(z) { if (!p.zoom) zoomS[1](z); if (p.onZoom) p.onZoom(z); }
    function setSame(v) { if (p.sameName == null) sameS[1](v); if (p.onSameName) p.onSameName(v); }
    React.useEffect(function () {
      if (!wrap.current || typeof ResizeObserver === 'undefined') return;
      var ro = new ResizeObserver(function () { var r = wrap.current.getBoundingClientRect(); size[1]({ w: Math.round(r.width), h: Math.round(r.height) }); });
      ro.observe(wrap.current); return function () { ro.disconnect(); };
    }, []);
    devFocusOnMount(wrap, p.autoFocus);
    /* The blocks a person steps through in a row: on the game's row, the innermost ones. */
    function leaves(r) {
      var out = [], maxd = 0;
      blocks.forEach(function (b, i) { if (b.row === r) { out.push(i); maxd = Math.max(maxd, b.depth || 0); } });
      if (rows[r] && rows[r].kind === 'game') out = out.filter(function (i) {
        var b = blocks[i]; return !blocks.some(function (c) { return c !== b && c.row === r && (c.depth || 0) > (b.depth || 0) && c.start >= b.start - 0.0005 && c.start + c.length <= b.start + b.length + 0.0005; });
      });
      return out.sort(function (a, b) { return blocks[a].start - blocks[b].start; });
    }
    function nearest(r, t) { var l = leaves(r), best = null; l.forEach(function (i) { if (best == null || Math.abs(blocks[i].start - t) < Math.abs(blocks[best].start - t)) best = i; }); return best; }
    function parents(b) { return blocks.filter(function (c) { return c !== b && c.row === b.row && (c.depth || 0) < (b.depth || 0) && c.start <= b.start + 0.0005 && c.start + c.length >= b.start + b.length - 0.0005; }).sort(function (a, c) { return (a.depth || 0) - (c.depth || 0); }); }
    var STAGES = ['input', 'update', 'draw', 'gpu'], STAGE_NAME = { input: 'Input', update: 'Update', draw: 'Draw', gpu: 'GPU' };
    var STAGE_SAYS = { input: 'What a player pressed in this time is in this frame.', update: 'The game\u2019s systems and its Ui.', draw: 'Writes the commands for the GPU.', gpu: 'Runs the commands of the frame.', waitgpu: 'Until the GPU was done with an earlier frame.', waitscreen: 'Until it was time for another image.' };
    function stageItems(kind) { var out = []; stages.forEach(function (x, i) { if (x.frame === f.number && x.stage === kind && !(x.wait && x.length < 0.05)) out.push(i); }); return out.sort(function (a, b) { return stages[a].start - stages[b].start; }); }
    function stageMain(kind) { var l = stageItems(kind), m = l.filter(function (i) { return !stages[i].wait; }); return m.length ? m[0] : l.length ? l[0] : null; }
    function stageName(x) { return x.wait ? (x.wait === 'gpu' ? 'Wait for the GPU' : 'Wait for the screen') : STAGE_NAME[x.stage]; }
    function whole() { var g = stageMain('gpu'), end = g != null ? stages[g].start + stages[g].length : 0; return Math.max(f.ms, end, 0.001) * 1.02; }
    function view() {
      var w = whole(), c = cur || curStage;
      if (zoom === 'target') return [0, Math.max(okay * 1.15, w)];
      if (zoom === 'step' && c) { var span = Math.min(w, Math.max(c.length * 12, f.ms / 40)), a = Math.min(Math.max(0, c.start - span * 0.35), w - span); return [a, a + span]; }
      return [0, w];
    }
    function firstRow(t) { for (var n = 0; n < rows.length; n++) { var hit = nearest(n, t); if (hit != null) return hit; } return null; }
    function onKey(e) {
      var k = e.key, c = cur;
      if (mode !== 'timeline' && (k === 'c' || k === 'C') && p.onCapture) p.onCapture();
      else if (mode !== 'timeline' && k === '`' && p.onClose) p.onClose();
      else if (mode !== 'timeline' && (k === 'ArrowUp' || k === 'ArrowDown')) rowS[1](Math.min(tableRows.length - 1, Math.max(0, trow + (k === 'ArrowUp' ? -1 : 1))));
      else if (mode !== 'timeline' && (k === 'Enter' || k === ' ' || k === 'ArrowLeft' || k === 'ArrowRight' || k === 'z' || k === 'Z')) { if (mode === 'totals' && (k === 'Enter' || k === ' ') && tableRows[trow] && p.onShowInTimeHistory) p.onShowInTimeHistory(tableRows[trow]); }
      else if (k === 'ArrowLeft' || k === 'ArrowRight') {
        if (curStage) { var sl = stageItems(curStage.stage), si = sl.indexOf(stSel); setStage(sl[Math.min(sl.length - 1, Math.max(0, si + (k === 'ArrowLeft' ? -1 : 1)))]); }
        else if (!c) { setSel(firstRow(0)); } else { var l = leaves(c.row), i = l.indexOf(sel); if (i < 0) i = l.indexOf(nearest(c.row, c.start)); setSel(l[Math.min(l.length - 1, Math.max(0, i + (k === 'ArrowLeft' ? -1 : 1)))]); }
      } else if (k === 'ArrowUp' || k === 'ArrowDown') {
        var d = k === 'ArrowUp' ? -1 : 1, found = false, q;
        if (curStage) {
          for (q = STAGES.indexOf(curStage.stage) + d; q >= 0 && q < 4; q += d) { var m = stageMain(STAGES[q]); if (m != null) { setStage(m); found = true; break; } }
          if (!found && d > 0) { var fb = firstRow(Math.max(0, curStage.start)); if (fb != null) setSel(fb); }
        } else if (!c) { setSel(firstRow(0)); }
        else {
          for (var n = c.row + d; n >= 0 && n < rows.length; n += d) { var hit = nearest(n, c.start); if (hit != null) { setSel(hit); found = true; break; } }
          if (!found && d < 0) for (q = 3; q >= 0; q--) { var m2 = stageMain(STAGES[q]); if (m2 != null) { setStage(m2); break; } }
        }
      } else if (k === 'Enter' || k === ' ') { if (c) setSame(!same); }
      else if (k === '[' || k === 'PageUp') { if (p.onFrame) p.onFrame(-1); }
      else if (k === ']' || k === 'PageDown') { if (p.onFrame) p.onFrame(1); }
      else if (k === 'z' || k === 'Z') setZoom(TL_ZOOMS[(TL_ZOOMS.indexOf(zoom) + 1) % 3]);
      else if (k === 's' || k === 'S') { if (p.onSlowest) p.onSlowest(); }
      else if (k === 'p' || k === 'P') { if (p.onPause) p.onPause(); else return; }
      else if (k === 'c' || k === 'C') { if (p.onCapture) p.onCapture(); else return; }
      else if (k === '`') { if (p.onClose) p.onClose(); else return; }
      else if (k === 'Escape' || k === 'Backspace') { if (p.onBack) p.onBack(); else return; }
      else return;
      e.preventDefault(); e.stopPropagation();
    }
    React.useEffect(function () {
      var c = cv.current; if (!c || !size[0].w) return;
      var cs = getComputedStyle(c), col = function (n) { return cs.getPropertyValue('--' + n).trim(); };
      var s = parseFloat(cs.getPropertyValue('--ds')) || 1, alpha = parseFloat(cs.getPropertyValue('--dv-alpha')); if (!(alpha >= 0)) alpha = 1;
      var W = c.clientWidth, H = c.clientHeight, dpr = window.devicePixelRatio || 1, g = c.getContext('2d');
      c.width = W * dpr; c.height = H * dpr; g.setTransform(dpr, 0, 0, dpr, 0, 0); g.clearRect(0, 0, W, H);
      var L = 96 * s, R = 44 * s, top = 18 * s, axis = 20 * s, v = view(), a = v[0], b = v[1], bottom = H - axis;
      var X = function (t) { return L + (t - a) / (b - a) * (W - L - R); };
      var stageTop = top, threadsTop = top + (hasStages ? 62 * s : 0);
      var lanes = rows.map(function (r, i) { var m = 0; blocks.forEach(function (x) { if (x.row === i) m = Math.max(m, x.depth || 0); }); return r.kind === 'game' ? m + 1 : 1; });
      var fixed = 0, flex = 0; rows.forEach(function (r, i) { if (r.kind === 'game') fixed += lanes[i] * 12 * s + 6 * s; else flex++; });
      var rh = flex ? Math.max(10 * s, Math.min(24 * s, (bottom - threadsTop - fixed) / flex)) : 24 * s;
      var ys = [], y = threadsTop, pinnedBottom = threadsTop, pinned = true;
      rows.forEach(function (r, i) { ys.push(y); y += r.kind === 'game' ? lanes[i] * 12 * s + 6 * s : rh; if (r.kind !== 'game') pinned = false; if (pinned) pinnedBottom = y; });
      /* The stages and the game's thread stay in place. Only the workers' rows scroll, to keep the selected one in view. */
      var scroll = 0, cr = cur ? cur.row : -1;
      if (y > bottom && cr >= 0 && rows[cr].kind !== 'game' && ys[cr] + rh > bottom) scroll = Math.min(y - bottom, ys[cr] + rh - bottom);
      geo.current = { L: L, R: R, a: a, b: b, W: W, ys: ys, rh: rh, lanes: lanes, s: s, scroll: scroll, top: top, bottom: bottom, stageTop: stageTop, pinnedBottom: pinnedBottom };
      /* One see-through layer in each place: the bands under the plot, the viewport colour under the names, the shares and the axis. */
      g.save(); g.globalAlpha = alpha; g.fillStyle = col('bg-viewport'); g.fillRect(0, 0, L, bottom); g.fillRect(W - R, 0, R, bottom); g.fillRect(0, bottom, W, axis); g.restore();
      g.save(); g.beginPath(); g.rect(L, 0, W - L - R, bottom); g.clip();
      [[-1e9, target, 'frame-target'], [target, okay, 'frame-acceptable'], [okay, 1e9, 'frame-slow']].forEach(function (z) {
        var x0 = Math.max(L, X(z[0])), x1 = Math.min(W - R, X(z[1])); if (x1 <= x0) return;
        g.globalAlpha = alpha; g.fillStyle = col(z[2]); g.fillRect(x0, 0, x1 - x0, bottom); g.globalAlpha = 1;
      });
      g.font = '500 ' + 11 * s + 'px ' + col('font-mono'); g.textBaseline = 'alphabetic';
      [[0, 'Within ' + (p.target || 60) + ' FPS'], [target, 'Within ' + (p.acceptable || 30) + ' FPS'], [okay, 'Too slow']].forEach(function (z) {
        var x = X(z[0]); if (x > W - R - 40 * s) return; g.fillStyle = col('text-muted'); g.fillText(z[1], Math.max(L, x) + 4 * s, 12 * s);
        if (z[0] > 0 && x > L) { g.fillStyle = col('text-muted'); g.fillRect(x, 0, 1, bottom); }
      });
      g.restore();
      var label = '600 ' + 10 * s + 'px ' + col('font-sans'), names = '400 ' + 12 * s + 'px ' + col('font-sans'), nums = '400 ' + 12 * s + 'px ' + col('font-mono');
      if (hasStages) {
        g.fillStyle = col('divider'); g.fillRect(0, stageTop - 1, W, 1);
        g.save(); g.beginPath(); g.rect(L, stageTop, W - L - R, 62 * s); g.clip();
        [false, true].forEach(function (shownPass) {
          stages.forEach(function (x, i) {
            var shown = x.frame === f.number; if (shown !== shownPass) return;
            var row = STAGES.indexOf(x.stage); if (row < 0 || (x.wait && x.length < 0.05)) return;
            var by = stageTop + 3 * s + row * 14 * s, bh = 13 * s, px = X(x.start), w = Math.max(1, X(x.start + x.length) - px); if (px > W - R || px + w < L) return;
            var ink = shown ? col('text') : col('border-strong');
            if (x.wait) { g.strokeStyle = ink; g.globalAlpha = shown ? 1 : 0.55; g.lineWidth = 1; g.strokeRect(px + 0.5, by + 0.5, Math.max(w - 2, 1), bh - 1); g.globalAlpha = 1; }
            else { if (shown) g.clearRect(px, by, w, bh); g.fillStyle = ink; g.globalAlpha = shown ? 1 : 0.55; g.fillRect(px, by, Math.max(w - (w > 3 ? 1 : 0), 1), bh); g.globalAlpha = 1; }
            var words = x.wait ? [stageName(x) + (shown ? ', ' + tlMs(x.length) : ''), stageName(x), 'Wait'] : shown ? ['Frame ' + x.frame + ', ' + tlMs(x.length), 'Frame ' + x.frame, String(x.frame)] : ['Frame ' + x.frame, String(x.frame)];
            var tx = Math.max(px, L) + 3 * s, room = Math.min(px + w, W - R) - tx - 3 * s; g.font = label;
            for (var k = 0; k < words.length; k++) if (g.measureText(words[k]).width <= room) { g.fillStyle = shown && !x.wait ? col('on-accent') : col('text'); g.fillText(words[k], tx, by + bh - 3.5 * s); break; }
            if (i === stSel && shown) { g.strokeStyle = col('accent'); g.lineWidth = 2; g.strokeRect(px - 1, by - 1, Math.max(w, 2) + 1, bh + 2); }
          });
        });
        g.restore();
        var gpuTimed = stages.some(function (x) { return x.stage === 'gpu'; });
        STAGES.forEach(function (kind, row) {
          var ty = stageTop + 3 * s + row * 14 * s + 10.5 * s, m = stageMain(kind);
          g.font = names; g.fillStyle = curStage && curStage.stage === kind ? col('text') : col('text-muted'); g.fillText(STAGE_NAME[kind], 8 * s, ty);
          if (kind === 'gpu' && !gpuTimed) { g.fillStyle = col('text-muted'); g.fillText('not timed', L + 6 * s, ty); }
          if (kind !== 'input' && m != null && f.ms > 0) { g.font = nums; g.fillStyle = col('text-muted'); var t = Math.round(stages[m].length / f.ms * 100) + '%'; g.fillText(t, W - 6 * s - g.measureText(t).width, ty); }
        });
      }
      function threads(pin) {
        g.save(); g.beginPath();
        if (pin) g.rect(0, threadsTop - 1, W, Math.min(pinnedBottom, bottom) - threadsTop + 1); else { g.rect(0, pinnedBottom, W, Math.max(0, bottom - pinnedBottom)); }
        g.clip(); if (!pin) g.translate(0, -scroll);
        var mine = function (i) { return (rows[i].kind === 'game' && ys[i] < pinnedBottom) === pin; };
        rows.forEach(function (r, i) { if (!mine(i)) return; g.fillStyle = col('divider'); g.fillRect(0, ys[i] - 1, W, 1); });
        g.save(); g.beginPath(); g.rect(L, 0, W - L - R, y + 10); g.clip();
        var lastEnd = {};
        function one(x, i, ghost) {
          var r = rows[x.row]; if (!r || !mine(x.row)) return;
          var game = r.kind === 'game', bh = game ? 11 * s : Math.max(6 * s, rh - 8 * s), by = ys[x.row] + (game ? (x.depth || 0) * 12 * s + 3 * s : (rh - bh) / 2);
          var px = X(x.start), w = X(x.start + x.length) - px; if (px > W || px + w < L) return;
          var key = (ghost ? 'g' : '') + x.row + ':' + (x.depth || 0), le = lastEnd[key];
          if (w < 1 && le && le.name === x.name && px - le.x < 1) return;
          w = Math.max(w, 1); lastEnd[key] = { x: px + w, name: x.name };
          var off = ghost || (same && cur && x.name !== cur.name);
          g.fillStyle = off ? col('border-strong') : col(x.category ? 'block-' + x.category : 'block-other'); g.globalAlpha = off ? 0.55 : 1;
          g.fillRect(px, by, Math.max(w - (w > 3 ? 1 : 0), 1), bh); g.globalAlpha = 1;
          if (w > 48 * s && !off && bh >= 10 * s) { g.fillStyle = col('on-accent'); g.font = label; if (g.measureText(x.name).width < w - 6 * s) g.fillText(x.name, Math.max(px, L) + 3 * s, by + bh - (bh - 7 * s) / 2 - 0.5 * s); }
          if (!ghost && i === sel) { g.strokeStyle = col('accent'); g.lineWidth = 2; g.strokeRect(px - 1, by - 1, Math.max(w, 2) + 1, bh + 2); }
        }
        blocks.forEach(function (x, i) { one(x, i, false); });
        if (nextBlocks.length) { g.save(); g.beginPath(); g.rect(X(f.ms) + 2, 0, W, y + 10); g.clip(); nextBlocks.forEach(function (x) { one(x, -1, true); }); g.restore(); }
        g.restore();
        rows.forEach(function (r, i) {
          if (!mine(i)) return;
          var small = r.kind !== 'game' && rh < 14 * s, ty = ys[i] + (r.kind === 'game' ? 13 * s : small ? rh - 1.5 * s : rh / 2 + 4 * s);
          g.font = small ? '400 ' + 9 * s + 'px ' + col('font-sans') : names; g.fillStyle = cur && cur.row === i ? col('text') : col('text-muted'); g.fillText(r.label, 8 * s, ty);
          if (r.note) { g.fillStyle = col('text-muted'); g.fillText(r.note, L + 6 * s, ty); }
          if (r.busy != null) { g.font = small ? '400 ' + 9 * s + 'px ' + col('font-mono') : nums; g.fillStyle = col('text-muted'); var t = Math.round(r.busy * 100) + '%'; g.fillText(t, W - 6 * s - g.measureText(t).width, ty); }
        });
        g.restore();
      }
      threads(true); threads(false);
      var xe = X(f.ms); if (xe >= L && xe <= W - R) { g.fillStyle = col('text'); g.fillRect(xe, 0, 2, bottom); }
      if (y > bottom) {
        var workers = [], seen = []; rows.forEach(function (r, i) { if (r.kind === 'game' && ys[i] < pinnedBottom) return; workers.push(i); if (ys[i] - scroll >= pinnedBottom - 1 && ys[i] + rh - scroll <= bottom + 1) seen.push(workers.length); });
        if (seen.length) { g.font = '500 ' + 11 * s + 'px ' + col('font-mono'); g.fillStyle = col('text'); g.fillText(seen[0] + ' to ' + seen[seen.length - 1] + ' of ' + workers.length, 8 * s, 12 * s); }
      }
      g.fillStyle = col('divider'); g.fillRect(0, bottom, W, 1);
      var steps = [0.001, 0.002, 0.005, 0.01, 0.02, 0.05, 0.1, 0.2, 0.5, 1, 2, 5, 10, 20, 50, 100], st = steps.filter(function (q) { return (W - L - R) * q / (b - a) > 76 * s; })[0] || 100;
      g.font = '400 ' + 11 * s + 'px ' + col('font-mono'); g.fillStyle = col('text-muted');
      for (var u = Math.ceil(a / st) * st; u < b; u += st) { var ux = X(u); if (ux > W - R - 30 * s) break; g.fillRect(ux, bottom, 1, 4 * s); g.fillText(st < 0.1 ? (u * 1000).toFixed(0) + ' \u00B5s' : u.toFixed(st < 1 ? 1 : 0) + ' ms', ux + 3 * s, bottom + 14 * s); }
    });
    function click(e) {
      var G = geo.current; if (!G) return; var q = cv.current.getBoundingClientRect(), mx = e.clientX - q.left, py = e.clientY - q.top;
      var t = G.a + (mx - G.L) / (G.W - G.L - G.R) * (G.b - G.a), tol = (G.b - G.a) / (G.W - G.L - G.R) * 4, best = null;
      if (hasStages && py >= G.stageTop && py < G.stageTop + 62 * G.s) {
        var row = Math.min(3, Math.max(0, Math.floor((py - G.stageTop - 3 * G.s) / (14 * G.s)))), hit = null;
        stageItems(STAGES[row]).forEach(function (i) { var x = stages[i]; if (t >= x.start - tol && t <= x.start + x.length + tol) hit = i; });
        if (hit != null) setStage(hit);
      } else {
        blocks.forEach(function (x, i) {
          var r = rows[x.row]; if (!r) return; var game = r.kind === 'game', my = py + (game && G.ys[x.row] < G.pinnedBottom ? 0 : G.scroll);
          if (!game && py < G.pinnedBottom) return;
          var by = G.ys[x.row] + (game ? (x.depth || 0) * 12 * G.s : 0), bh = game ? 12 * G.s : G.rh;
          if (my >= by && my < by + bh && t >= x.start - tol && t <= x.start + x.length + tol && (best == null || (x.depth || 0) >= (blocks[best].depth || 0))) best = i;
        });
        if (best != null) setSel(best);
      }
      if (wrap.current) wrap.current.focus({ preventScroll: true });
    }
    var zone = f.ms <= target ? 0 : f.ms <= okay ? 1 : 2, pad = p.device === 'gamepad';
    var kindCount = cur ? blocks.filter(function (x) { return x.name === cur.name; }) : [], par = cur ? parents(cur) : [];
    var sIn = stageMain('input'), sUp = stageMain('update'), sGpu = stageMain('gpu');
    var reach = sIn != null && sUp != null && sGpu != null ? [stages[sGpu].start + stages[sGpu].length - stages[sUp].start, stages[sGpu].start + stages[sGpu].length - stages[sIn].start] : null;
    var frameHint = p.onFrame ? { key: pad ? 'LB RB' : '[ ]', label: 'Frame' } : null;
    var hints = p.hints || (mode === 'timeline'
      ? [{ key: pad ? 'D-pad' : '\u2190\u2192\u2191\u2193', label: 'Move' }, cur ? { action: 'confirm', label: same ? 'Show all names' : 'Show this name' } : null, frameHint, { key: pad ? 'X' : 'Z', label: 'Zoom: ' + TL_ZOOM_NAME[zoom] }, p.onSlowest ? { key: pad ? 'Y' : 'S', label: 'Slowest frame' } : null, p.onCapture ? { key: pad ? 'View' : 'C', label: 'Capture' } : null, p.onPause ? { key: pad ? 'Menu' : 'P', label: p.paused ? 'Resume' : 'Pause' } : null, p.onBack ? { action: 'back', label: 'Back to game' } : null, p.onClose ? { action: 'open', label: 'Close' } : null]
      : [{ action: 'move', label: mode === 'totals' ? 'Scope' : 'Allocator' }, mode === 'totals' && p.onShowInTimeHistory ? { action: 'confirm', label: 'Show in time history' } : null, frameHint, p.onCapture ? { key: pad ? 'View' : 'C', label: 'Capture' } : null, p.onBack ? { action: 'back', label: 'Back to game' } : null, p.onClose ? { action: 'open', label: 'Close' } : null]).filter(Boolean);
    var plotH = 'calc(' + (p.height || (18 + 20 + (hasStages ? 62 : 0) + rows.reduce(function (n, r, i) { return n + (r.kind === 'game' ? 66 : 24); }, 0))) + 'px * var(--ds, 1))';
    function swatch(cat) { return h('i', { className: 'dv-profile__swatch', style: { background: 'var(--block-' + (cat || 'other') + ')' } }); }
    function totalsView() {
      var list = p.totals || [], root = list.reduce(function (n, x) { return n + ((x.depth || 0) === 0 ? x.ms : 0); }, 0) || 1, t = list[trow];
      function parentOf(i) { for (var j = i - 1; j >= 0; j--) if ((list[j].depth || 0) < (list[i].depth || 0)) return list[j]; return null; }
      return h(React.Fragment, null,
        h('div', { ref: table, className: 'dv-profile__table', role: 'grid', 'aria-label': 'Statistics for each scope', style: p.fill || !p.height ? undefined : { height: 'calc(' + p.height + 'px * var(--ds, 1))' } },
          h('div', { className: 'dv-profile__tr dv-profile__th', role: 'row' }, h('span', null, 'Scope'), h('span', null, 'ms'), h('span', null, '% of frame'), h('span', null, '% of parent'), h('span', null, 'Spike ms'), h('span', null, 'Calls')),
          list.map(function (x, i) {
            var par = parentOf(i);
            return h('div', { key: i, role: 'row', 'aria-selected': i === trow, className: cx('dv-profile__tr', i === trow && 'is-focus'), onClick: function () { rowS[1](i); if (wrap.current) wrap.current.focus({ preventScroll: true }); } },
              h('span', { className: 'dv-profile__scope', style: { paddingLeft: 'calc(' + ((x.depth || 0) * 12) + 'px * var(--ds, 1))' } }, swatch(x.category), x.name),
              h('span', null, x.ms.toFixed(2)), h('span', null, (x.ms / root * 100).toFixed(1)), h('span', null, par ? (x.ms / par.ms * 100).toFixed(1) : '\u2013'),
              h('span', null, x.spike != null ? x.spike.toFixed(2) : '\u2013'), h('span', null, x.calls != null ? Number(x.calls).toLocaleString('en-US') : '\u2013'));
          })),
        h('div', { className: 'dv-profile__info', 'aria-live': 'polite' },
          h('div', { className: 'dv-profile__line' }, t ? h('strong', null, t.name) : null, t ? h('span', null, t.ms.toFixed(2) + ' ms') : null, t && t.calls != null ? h('span', null, Number(t.calls).toLocaleString('en-US') + (t.calls === 1 ? ' call' : ' calls')) : null,
            t && t.spike != null ? h('span', null, 'slowest ' + t.spike.toFixed(2) + ' ms') : null),
          h('div', { className: 'dv-profile__line is-muted' }, p.totalsNote || '\u00A0')));
    }
    function memoryView() {
      var list = p.memory || [], t = list[trow];
      function state(x) { return x.budget ? (x.used > x.budget ? 2 : x.used >= x.budget * 0.9 ? 1 : 0) : 0; }
      return h(React.Fragment, null,
        h('div', { ref: table, className: 'dv-profile__table dv-profile__table--memory', role: 'grid', 'aria-label': 'Memory for each allocator', style: p.fill || !p.height ? undefined : { height: 'calc(' + p.height + 'px * var(--ds, 1))' } },
          h('div', { className: 'dv-profile__tr dv-profile__th', role: 'row' }, h('span', null, 'Allocator'), h('span', null, ''), h('span', null, 'Used'), h('span', null, 'Budget'), h('span', null, 'Peak'), h('span', null, 'This frame')),
          list.map(function (x, i) {
            var st = state(x);
            return h('div', { key: i, role: 'row', 'aria-selected': i === trow, className: cx('dv-profile__tr', i === trow && 'is-focus', st === 1 && 'is-warning', st === 2 && 'is-error'), onClick: function () { rowS[1](i); if (wrap.current) wrap.current.focus({ preventScroll: true }); } },
              h('span', { className: 'dv-profile__scope' }, x.label),
              h('span', { className: 'dv-profile__meter', 'aria-hidden': true }, x.budget ? h('i', { style: { width: Math.min(100, x.used / x.budget * 100) + '%' } }) : null, x.budget && x.peak != null ? h('b', { style: { left: Math.min(100, x.peak / x.budget * 100) + '%' } }) : null),
              h('span', { className: 'dv-profile__used' }, tlBytes(x.used) + (st === 2 ? ', over budget' : st === 1 ? ', nearly full' : '')), h('span', null, x.budget ? tlBytes(x.budget) : '\u2013'), h('span', null, x.peak != null ? tlBytes(x.peak) : '\u2013'),
              h('span', null, x.count ? Number(x.count).toLocaleString('en-US') + ' / ' + tlBytes(x.frame || 0) : '\u2013'));
          })),
        h('div', { className: 'dv-profile__info', 'aria-live': 'polite' },
          h('div', { className: 'dv-profile__line' }, t ? h('strong', null, t.label) : null, t ? h('span', null, tlBytes(t.used) + (t.budget ? ' of ' + tlBytes(t.budget) + ' used, ' + Math.round(t.used / t.budget * 100) + '%' : ' used')) : null, t && t.peak != null ? h('span', null, 'peak ' + tlBytes(t.peak)) : null),
          h('div', { className: 'dv-profile__line is-muted' }, t ? (t.count ? Number(t.count).toLocaleString('en-US') + (t.count === 1 ? ' allocation' : ' allocations') + ' in this frame, ' + tlBytes(t.frame || 0) + '.' : 'Nothing allocated in this frame.') + (t.note ? ' ' + t.note : '') : '\u00A0')));
    }
    return h('section', { ref: wrap, className: cx('dv-profile', p.focused && 'is-focused', p.fill && 'dv-profile--fill', p.className), tabIndex: 0, 'aria-label': mode === 'timeline' ? 'Time history, frame ' + f.number + '. Arrow keys move between blocks and threads.' : TL_MODE_NAME[mode], onKeyDown: onKey },
      h('header', { className: 'dv-profile__head' },
        h('span', { className: 'dv-profile__title' }, p.title || TL_MODE_NAME[mode]),
        p.frame ? h('span', { className: 'dv-profile__frame' }, 'Frame ' + Number(f.number).toLocaleString('en-US') + (p.position ? ' (' + p.position + ')' : '')) : null,
        mode === 'timeline' ? h('span', { className: cx('dv-profile__time', 'is-zone' + zone) }, tlMs(f.ms) + (zone === 0 ? ', within ' + (p.target || 60) + ' FPS' : zone === 1 ? ', below ' + (p.target || 60) + ' FPS' : ', below ' + (p.acceptable || 30) + ' FPS')) : h('span', { className: 'dv-profile__time' }),
        p.paused ? h('span', { className: 'dv-profile__paused' }, 'Paused') : null,
        p.onClose ? h('button', { type: 'button', className: 'dv-window__close', 'aria-label': 'Close', onClick: p.onClose }, '\u00D7') : null),
      p.notice ? h('div', { className: cx('dv-profile__notice', p.noticeStatus === 'error' && 'is-error'), role: 'status' }, p.notice) : null,
      mode === 'timeline' ? h('canvas', { ref: cv, className: 'dv-profile__plot', onClick: click, style: p.fill ? undefined : { height: plotH } }) : null,
      mode === 'totals' ? totalsView() : mode === 'memory' ? memoryView() : null,
      mode !== 'timeline' ? null : h('div', { className: 'dv-profile__info', 'aria-live': 'polite' },
        cur ? h('div', { className: 'dv-profile__line' }, h('strong', null, cur.name), h('span', null, tlMs(cur.length)), h('span', null, 'from ' + tlMs(cur.start)), h('span', null, 'on ' + (rows[cur.row] ? rows[cur.row].label : '')),
          cur.category && p.categories && p.categories[cur.category - 1] ? h('span', null, p.categories[cur.category - 1]) : null)
          : curStage ? h('div', { className: 'dv-profile__line' }, h('strong', null, stageName(curStage)), h('span', null, tlMs(curStage.length)))
          : reach ? h('div', { className: 'dv-profile__line' }, h('strong', null, 'From input to finished image: ' + tlMs(reach[0]) + ' to ' + tlMs(reach[1]))) : null,
        h('div', { className: 'dv-profile__line is-muted' }, cur ? (par.length ? 'In ' + par.map(function (x) { return x.name; }).join(' \u203A ') + '. ' : '') + kindCount.length + ' with this name in the frame, ' + tlMs(kindCount.reduce(function (n, x) { return n + x.length; }, 0)) + ' in all.'
          : curStage ? STAGE_SAYS[curStage.wait ? 'wait' + curStage.wait : curStage.stage] : 'No block selected. Move with the ' + (pad ? 'd-pad' : 'arrow keys') + ' to choose one.')),
      mode !== 'memory' && p.categories && p.categories.length ? h('div', { className: 'dv-profile__legend', 'aria-label': 'Kinds of work' }, p.categories.map(function (n, i) { return h('span', { key: n }, h('i', { style: { background: 'var(--block-' + (i + 1) + ')' } }), n); }), h('span', null, h('i', { style: { background: 'var(--block-other)' } }), 'Other')) : null,
      p.hints === false ? null : h(DevHints, { device: p.device, hints: hints }));
  }
  function DevProfileTimeHistory(p) { return devProfileSurface(Object.assign({}, p, { view: 'timeline' })); }
  function DevProfileStatistics(p) { return devProfileSurface(Object.assign({}, p, { view: 'totals', totals: p.scopes || [], totalsNote: p.note })); }
  function DevProfileMemoryBudgets(p) { return devProfileSurface(Object.assign({}, p, { view: 'memory', memory: p.allocators || [] })); }
  function devClock(t) { t = Math.max(0, Math.round(t)); var m = Math.floor(t / 60), s = t % 60; return m ? m + ' m ' + (s < 10 ? '0' : '') + s + ' s' : s + ' s'; }
  function DevProfileMemoryHistory(p) {
    var samples = p.samples || [], names = p.allocators || [], snaps = p.snapshots || [], pad = p.device === 'gamepad';
    var wrap = React.useRef(null); devFocusOnMount(wrap, p.autoFocus);
    var zoomS = React.useState('all'), zoom = zoomS[0], curS = React.useState(null), armS = React.useState(false), armed = armS[0] && !!p.onClear;
    var last = samples.length - 1, first = samples.length ? samples[0].t : 0, end = last >= 0 ? samples[last].t : 0;
    var start = zoom === 'recent' ? Math.max(first, end - (p.recentSeconds || 60)) : first, from = 0;
    while (from < last && samples[from].t < start) from++;
    var cur = curS[0] == null ? last : Math.max(from, Math.min(last, curS[0])), c = samples[cur];
    function total(x) { return x ? x.values.reduce(function (n, v) { return n + v; }, 0) : 0; }
    var shown = samples.slice(from), peak = shown.reduce(function (m, x) { return Math.max(m, total(x)); }, 0), top = Math.max(p.budget || 0, peak) * 1.05 || 1;
    var X = function (t) { return (t - start) / Math.max(end - start, 0.001) * 1000; }, Y = function (v) { return 100 - v / top * 100; };
    function setCur(i) { curS[1](i >= last ? null : i); }
    function nearestSample(t) { var best = from; for (var i = from; i <= last; i++) if (Math.abs(samples[i].t - t) < Math.abs(samples[best].t - t)) best = i; return best; }
    function onKey(e) {
      var k = e.key;
      if ((k === 'r' || k === 'R') && p.onClear) { if (armed) { armS[1](false); curS[1](null); p.onClear(); } else armS[1](true); e.preventDefault(); e.stopPropagation(); return; }
      if (armed) armS[1](false);
      if (k === 'ArrowLeft' || k === 'ArrowRight') setCur(Math.max(from, Math.min(last, cur + (k === 'ArrowLeft' ? -1 : 1))));
      else if (k === '[' || k === 'PageUp' || k === ']' || k === 'PageDown') {
        var back = k === '[' || k === 'PageUp', t = c ? c.t : 0, pick = null;
        snaps.forEach(function (s) { if (s.t < start) return; if (back ? s.t < t - 0.001 && (pick == null || s.t > pick.t) : s.t > t + 0.001 && (pick == null || s.t < pick.t)) pick = s; });
        if (pick) setCur(nearestSample(pick.t)); else if (!back) setCur(last);
      }
      else if (k === 'c' || k === 'C') { if (p.onSnapshot) p.onSnapshot(); else return; }
      else if (k === 'z' || k === 'Z') zoomS[1](zoom === 'all' ? 'recent' : 'all');
      else if (k === 'p' || k === 'P') { if (p.onPause) p.onPause(); else return; }
      else if (k === '`') { if (p.onClose) p.onClose(); else return; }
      else if (k === 'Escape' || k === 'Backspace') { if (p.onBack) p.onBack(); else return; }
      else return;
      e.preventDefault(); e.stopPropagation();
    }
    var areas = names.map(function (n, i) {
      var up = [], down = [];
      shown.forEach(function (x) { var lo = 0, j; for (j = 0; j < i; j++) lo += x.values[j] || 0; var hi = lo + (x.values[i] || 0); up.push(X(x.t).toFixed(1) + ',' + Y(hi).toFixed(2)); down.unshift(X(x.t).toFixed(1) + ',' + Y(lo).toFixed(2)); });
      return h('polygon', { key: i, points: up.concat(down).join(' '), fill: 'var(--block-' + (i < 16 ? i + 1 : 'other') + ')', stroke: 'var(--bg-viewport)', strokeWidth: 1, vectorEffect: 'non-scaling-stroke' });
    });
    var now = total(samples[last]), state = p.budget ? (now > p.budget ? 2 : now >= p.budget * 0.9 ? 1 : 0) : 0, before = null;
    snaps.forEach(function (s) { if (c && s.t <= c.t + 0.001 && (!before || s.t > before.t)) before = s; });
    var ticks = [0, 0.25, 0.5, 0.75, 1].map(function (q) { return start + (end - start) * q; });
    var hints = p.hints || [{ key: pad ? 'D-pad' : '\u2190\u2192', label: 'Move in time' }, snaps.length ? { key: pad ? 'LB RB' : '[ ]', label: 'Snapshot' } : null,
      p.onSnapshot ? { key: pad ? 'View' : 'C', label: 'Take snapshot' } : null, { key: pad ? 'X' : 'Z', label: 'Zoom: ' + (zoom === 'all' ? 'Whole run' : 'Last minute') },
      p.onClear ? { key: pad ? 'Y' : 'R', label: armed ? 'Press again to start over' : 'Start over' } : null,
      p.onPause ? { key: pad ? 'Menu' : 'P', label: p.paused ? 'Resume' : 'Pause' } : null, p.onBack ? { action: 'back', label: 'Back to game' } : null, p.onClose ? { action: 'open', label: 'Close' } : null].filter(Boolean);
    return h('section', { ref: wrap, className: cx('dv-profile', 'dv-memory', p.focused && 'is-focused', p.fill && 'dv-profile--fill', p.className), tabIndex: 0, 'aria-label': 'Memory history. Left and right move in time.', onKeyDown: onKey },
      h('header', { className: 'dv-profile__head' },
        h('span', { className: 'dv-profile__title' }, p.title || 'Memory history'),
        h('span', { className: 'dv-profile__frame' }, 'Running ' + devClock(end)),
        h('span', { className: cx('dv-profile__time', 'is-zone' + state) }, tlBytes(now) + (p.budget ? ' of ' + tlBytes(p.budget) : '') + (state === 2 ? ', over budget' : state === 1 ? ', nearly full' : '')),
        p.paused ? h('span', { className: 'dv-profile__paused' }, 'Paused') : null,
        p.onClose ? h('button', { type: 'button', className: 'dv-window__close', 'aria-label': 'Close the memory history', onClick: p.onClose }, '\u00D7') : null),
      armed ? h('div', { className: 'dv-profile__notice is-error', role: 'alert' }, 'Start over? This clears the history' + (snaps.length ? ' and its ' + snaps.length + (snaps.length === 1 ? ' mark' : ' marks') : '') + '. Snapshots already saved are kept. Press ' + (pad ? 'Y' : 'R') + ' again to clear, or anything else to keep it.')
        : p.notice ? h('div', { className: 'dv-profile__notice', role: 'status' }, p.notice) : null,
      h('div', { className: 'dv-memory__body', style: p.fill ? undefined : { height: 'calc(' + (p.height || 220) + 'px * var(--ds, 1))' } },
        h('div', { className: 'dv-memory__plot', onClick: function (e) { var q = e.currentTarget.getBoundingClientRect(); setCur(nearestSample(start + (e.clientX - q.left) / q.width * (end - start))); if (wrap.current) wrap.current.focus({ preventScroll: true }); } },
          h('svg', { viewBox: '0 0 1000 100', preserveAspectRatio: 'none', 'aria-hidden': true }, areas,
            p.budget ? h('line', { x1: 0, x2: 1000, y1: Y(p.budget), y2: Y(p.budget), className: 'dv-memory__budget', vectorEffect: 'non-scaling-stroke' }) : null,
            snaps.filter(function (s) { return s.t >= start; }).map(function (s) { return h('line', { key: s.number, x1: X(s.t), x2: X(s.t), y1: 0, y2: 100, className: 'dv-memory__snapline', vectorEffect: 'non-scaling-stroke' }); }),
            c ? h('line', { x1: X(c.t), x2: X(c.t), y1: 0, y2: 100, className: 'dv-memory__cursor', vectorEffect: 'non-scaling-stroke' }) : null),
          p.budget ? h('span', { className: 'dv-memory__budgetlabel', style: { top: Y(p.budget) + '%' } }, 'Budget ' + tlBytes(p.budget)) : null,
          snaps.filter(function (s) { return s.t >= start; }).map(function (s) { return h('span', { key: s.number, className: 'dv-memory__snap', style: { left: 'min(max(' + X(s.t) / 10 + '%, calc(44px * var(--ds, 1))), calc(100% - 44px * var(--ds, 1)))' } }, 'Snapshot ' + s.number); })),
        h('div', { className: 'dv-memory__legend', 'aria-label': 'Allocators' },
          names.map(function (n, i) { return h('span', { key: n }, h('i', { style: { background: 'var(--block-' + (i < 16 ? i + 1 : 'other') + ')' } }), h('em', null, n), c ? tlBytes(c.values[i] || 0) : '\u2013'); }).reverse(),
          h('span', { className: 'dv-memory__total' }, h('i', null), h('em', null, 'In use'), tlBytes(total(c))))),
      h('div', { className: 'dv-memory__axis', 'aria-hidden': true }, ticks.map(function (t, i) { return h('span', { key: i }, devClock(t)); })),
      h('div', { className: 'dv-profile__info', 'aria-live': 'polite' },
        h('div', { className: 'dv-profile__line' }, h('strong', null, (cur === last ? 'Now, ' : 'At ') + devClock(c ? c.t : 0)), h('span', null, tlBytes(total(c)) + ' in use'), cur !== last ? h('span', null, devClock(end - c.t) + ' ago') : null),
        h('div', { className: 'dv-profile__line is-muted' }, before ? 'Snapshot ' + before.number + ' was taken at ' + devClock(before.t) + (before.label ? ': ' + before.label : '') + '.' : 'No snapshot before this moment. Take one to look at it later in Studio.')),
      p.hints === false ? null : h(DevHints, { device: p.device, hints: hints }));
  }
  /* ==== DEV:END ==== */

  window.Bottlenose = { DevOverlay: DevOverlay, DevWindow: DevWindow, DevMenu: DevMenu, DevStat: DevStat, DevGraph: DevGraph, DevConsole: DevConsole, DevProfileTimeHistory: DevProfileTimeHistory, DevProfileStatistics: DevProfileStatistics, DevProfileMemoryBudgets: DevProfileMemoryBudgets, DevProfileMemoryHistory: DevProfileMemoryHistory, DevKey: DevKey, DevHints: DevHints };
})();
