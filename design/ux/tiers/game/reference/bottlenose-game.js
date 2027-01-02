/* Bottlenose Labs UI/UX: game tier reference (React 18). Behaviour reference only; the engine draws the real thing. */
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

  /* ==== GAME:START ==== */
  /* =====================================================================
     Game tier: menus the player sees in a shipped game.
     Everything is sized at a 1080p reference and scaled by --u (one reference pixel).
     ===================================================================== */
  var GLYPHS = {
    keyboard: { move: '\u2191\u2193', change: '\u2190\u2192', confirm: 'Enter', back: 'Esc', prev: 'Q', next: 'E' },
    gamepad: { move: 'D-pad', change: '\u25C0\u25B6', confirm: 'A', back: 'B', prev: 'LB', next: 'RB' }
  };
  function GameKey(p) {
    var t = p.action ? (GLYPHS[p.device || 'keyboard'] || GLYPHS.keyboard)[p.action] : p.children;
    var round = (p.device === 'gamepad' && (p.action === 'confirm' || p.action === 'back')) || p.round;
    return h('kbd', { className: cx('gm-key', round && 'gm-key--round', p.className) }, t);
  }
  function GameHints(p) {
    return h('div', { className: 'gm-hints' }, (p.hints || []).map(function (x, i) {
      return h('span', { key: i, className: 'gm-hint' }, h(GameKey, { device: p.device, action: x.action }, x.key), x.label);
    }));
  }
  function GameScreen(p) {
    var ref = React.useRef(null), u = React.useState(p.scale || null);
    React.useEffect(function () {
      if (p.scale || !ref.current) return;
      function fit() { if (ref.current) u[1](ref.current.clientWidth / 1920); }
      fit();
      if (typeof ResizeObserver === 'undefined') return;
      var ro = new ResizeObserver(fit); ro.observe(ref.current);
      return function () { ro.disconnect(); };
    }, [p.scale]);
    return h('div', { ref: ref, className: cx('gm-screen', p.className), style: Object.assign({ '--u': (p.scale || u[0] || 0.5) + 'px' }, p.safeArea != null ? { '--gm-safe': p.safeArea / 5 } : null, p.style) },
      p.backdrop ? h('div', { className: 'gm-screen__back', 'aria-hidden': true }, p.backdrop) : null,
      p.dim ? h('div', { className: cx('gm-screen__scrim', p.dim === 'light' && 'gm-screen__scrim--light') }) : null,
      h('div', { className: 'gm-screen__safe' },
        p.kicker ? h('div', { className: 'gm-kicker' }, p.kicker) : null,
        p.title ? h('h1', { className: cx('gm-title', p.display && 'gm-title--display') }, p.title) : null,
        h('div', { className: 'gm-screen__body' }, p.children)),
      p.safeGuides ? h('div', { className: 'gm-screen__guides', 'aria-hidden': true }, h('i'), h('i'), h('i'), h('i')) : null,
      p.overlay || null);
  }
  function gameControlName(e) {
    var c = e.code || '', k = e.key || '', m;
    var named = { ShiftLeft: 'Left Shift', ShiftRight: 'Right Shift', ControlLeft: 'Left Ctrl', ControlRight: 'Right Ctrl', AltLeft: 'Left Alt', AltRight: 'Right Alt', MetaLeft: 'Command or Windows', MetaRight: 'Command or Windows',
      Space: 'Space', Enter: 'Enter', NumpadEnter: 'Keypad Enter', Tab: 'Tab', Backspace: 'Backspace', CapsLock: 'Caps Lock', ArrowUp: 'Up arrow', ArrowDown: 'Down arrow', ArrowLeft: 'Left arrow', ArrowRight: 'Right arrow', Backquote: '`' };
    if (named[c]) return named[c];
    if ((m = /^Numpad(.+)$/.exec(c))) return 'Keypad ' + m[1];
    if ((m = /^Key([A-Z])$/.exec(c))) return m[1];
    if ((m = /^Digit(\d)$/.exec(c))) return m[1];
    return k.length === 1 ? k.toUpperCase() : k;
  }
  function GameMenu(p) {
    var items = (p.items || []).filter(Boolean), tabs = p.tabs, device = p.device || 'keyboard';
    var first = null; items.forEach(function (it) { if (first == null && !it.disabled) first = it.id; });
    var fs = React.useState(p.defaultFocus != null ? p.defaultFocus : first);
    var focus = p.focus !== undefined ? p.focus : fs[0];
    var at = -1; items.forEach(function (it, i) { if (it.id === focus) at = i; });
    if (at < 0 && first != null) { focus = first; items.forEach(function (it, i) { if (it.id === focus) at = i; }); }
    var cur = items[at] || null, root = React.useRef(null);
    var ws = React.useState(null), rs = React.useState(null), swallow = React.useRef(false);
    var waitingId = p.listening !== undefined ? p.listening : ws[0], waiting = items.filter(function (it) { return it.id === waitingId; })[0] || null, refusal = p.refusal !== undefined ? p.refusal : rs[0];
    var seen = React.useRef({ notice: null, focus: null }); if (seen.current.notice !== p.notice) seen.current = { notice: p.notice, focus: focus };
    var notice = p.notice && seen.current.focus === focus ? p.notice : null;
    function controls(it) { var v = it.value == null ? [] : [].concat(it.value); return v.map(function (x) { return typeof x === 'string' ? { label: x } : x; }); }
    function listen(id) { ws[1](id); rs[1](null); if (p.onListen) p.onListen(id); }
    function capture(control) {
      var refused = p.onControl ? p.onControl(waiting.id, control) : undefined;
      if (typeof refused === 'string') rs[1](refused); else listen(null);
    }
    React.useEffect(function () { if (p.autoFocus && root.current) root.current.focus(); }, [p.autoFocus, p.resetKey]);
    function setFocus(id) { fs[1](id); if (p.onFocus) p.onFocus(id); }
    function move(d) {
      if (!items.length) return;
      var i = at;
      for (var n = 0; n < items.length; n++) { i = (i + d + items.length) % items.length; if (!items[i].disabled) { setFocus(items[i].id); return; } }
    }
    function change(it, d) {
      if (!it || it.disabled || !p.onChange) return;
      if (it.kind === 'toggle') p.onChange(it.id, !it.value);
      else if (it.kind === 'option') {
        var o = it.options || [], k = 0; o.forEach(function (x, i) { if ((x.value !== undefined ? x.value : x) === it.value) k = i; });
        var nx = o[(k + d + o.length) % o.length]; p.onChange(it.id, nx.value !== undefined ? nx.value : nx);
      } else if (it.kind === 'slider') {
        var st = it.step || 1, mn = it.min == null ? 0 : it.min, mx = it.max == null ? 100 : it.max;
        p.onChange(it.id, Math.max(mn, Math.min(mx, Math.round((it.value + d * st) / st) * st)));
      }
    }
    function act(it) {
      if (!it || it.disabled) return;
      if (it.kind === 'control') { if (!it.fixed) listen(it.id); return; }
      if (it.kind === 'toggle' || it.kind === 'option') change(it, 1);
      else if (it.kind !== 'slider' && p.onSelect) p.onSelect(it.id, it);
    }
    function tab(d) {
      if (!tabs || !p.onTab) return;
      var k = 0; tabs.forEach(function (t, i) { if (t.id === p.tab) k = i; });
      p.onTab(tabs[(k + d + tabs.length) % tabs.length].id);
    }
    function key(e) {
      var k = e.key, used = true;
      if (waiting) { e.preventDefault(); e.stopPropagation(); if (e.repeat) return; if (k === 'Escape') listen(null); else capture(gameControlName(e)); return; }
      if (k === 'ArrowDown') move(1); else if (k === 'ArrowUp') move(-1);
      else if (k === 'ArrowRight') change(cur, 1); else if (k === 'ArrowLeft') change(cur, -1);
      else if (k === 'Enter' || k === ' ') act(cur);
      else if (k === 'Escape' || k === 'Backspace') { if (p.onBack) p.onBack(); else used = false; }
      else if (k === 'q' || k === 'Q' || k === 'PageUp') tab(-1); else if (k === 'e' || k === 'E' || k === 'PageDown') tab(1);
      else used = false;
      if (used) { e.preventDefault(); e.stopPropagation(); }
    }
    function label(it) {
      if (it.kind !== 'option') return null;
      var out = it.value; (it.options || []).forEach(function (x) { if (x.value !== undefined && x.value === it.value) out = x.label; });
      return out;
    }
    function value(it, on) {
      if (it.kind === 'toggle') return h('span', { className: 'gm-seg' }, h('span', { className: cx(!it.value && 'is-on') }, 'Off'), h('span', { className: cx(it.value && 'is-on') }, 'On'));
      if (it.kind === 'option') return h('span', { className: 'gm-val' }, h('span', { className: 'gm-arrow', 'aria-hidden': true }, '\u2039'), h('span', { className: 'gm-val__text' }, label(it)), h('span', { className: 'gm-arrow', 'aria-hidden': true }, '\u203A'));
      if (it.kind === 'slider') {
        var mn = it.min == null ? 0 : it.min, mx = it.max == null ? 100 : it.max;
        return h('span', { className: 'gm-slider' }, h('span', { className: 'gm-slider__bar' }, h('i', { style: { width: ((it.value - mn) / (mx - mn) * 100) + '%' } })), h('span', { className: 'gm-slider__num' }, it.value + (it.unit || '')));
      }
      if (it.kind === 'control') {
        if (waiting && waiting.id === it.id) return h('span', { className: 'gm-val gm-control is-waiting' }, device === 'gamepad' ? 'Press a button' : 'Press a key or mouse button');
        var list = controls(it), out = [];
        list.forEach(function (c, i) { if (i) out.push(h('span', { key: 'or' + i, className: 'gm-control__or' }, 'or')); out.push(h(GameKey, { key: i, round: c.round }, c.label)); });
        return h('span', { className: 'gm-val gm-control' }, it.fixed ? h('span', { className: 'gm-control__note' }, 'Fixed') : it.changed ? h('span', { className: 'gm-control__note is-changed' }, 'Changed') : null, list.length ? out : h('span', { className: 'gm-control__note' }, 'Not set'));
      }
      if (it.kind === 'submenu') return h('span', { className: 'gm-val', 'aria-hidden': true }, '\u203A');
      return it.value != null ? h('span', { className: 'gm-val' }, it.value) : null;
    }
    var hints = [{ action: 'move', label: 'Move' }];
    if (cur && (cur.kind === 'option' || cur.kind === 'slider' || cur.kind === 'toggle')) hints.push({ action: 'change', label: 'Change' });
    else if (cur && cur.kind === 'control') { if (!cur.fixed) hints.push({ action: 'confirm', label: 'Change' }); }
    else hints.push({ action: 'confirm', label: 'Select' });
    if (tabs) { hints.push({ action: 'prev', label: 'Previous' }); hints.push({ action: 'next', label: 'Next' }); }
    if (p.onBack) hints.push({ action: 'back', label: p.backLabel || 'Back' });
    var was = waiting ? controls(waiting).map(function (c) { return c.label; }).join(' and ') : '';
    var line = waiting ? (refusal || 'Press the ' + (device === 'gamepad' ? 'button' : 'key or mouse button') + ' for ' + waiting.label + '.' + (was ? ' It replaces ' + was + '.' : ''))
      : notice ? notice : cur && cur.hint ? cur.hint : '\u00A0';
    function press(e) { if (!waiting) return; e.preventDefault(); e.stopPropagation(); swallow.current = true; capture(['Left mouse button', 'Middle mouse button', 'Right mouse button'][e.button] || 'Mouse button ' + (e.button + 1)); }
    return h('div', { ref: root, className: cx('gm-menu', p.narrow && 'gm-menu--narrow', p.bare && 'gm-menu--bare', waiting && 'is-waiting', p.className), tabIndex: 0, onKeyDown: key, 'aria-label': p.label,
      onMouseDownCapture: press, onContextMenu: function (e) { if (waiting || swallow.current) e.preventDefault(); },
      onClickCapture: function (e) { if (swallow.current || waiting) { swallow.current = false; e.preventDefault(); e.stopPropagation(); } } },
      tabs ? h('div', { className: 'gm-tabs', role: 'tablist' },
        h(GameKey, { device: device, action: 'prev' }),
        tabs.map(function (t) { return h('button', { key: t.id, type: 'button', role: 'tab', tabIndex: -1, 'aria-selected': t.id === p.tab, className: cx('gm-tab', t.id === p.tab && 'is-on'), onClick: function () { if (p.onTab) p.onTab(t.id); } }, t.label); }),
        h(GameKey, { device: device, action: 'next' })) : null,
      h('ul', { className: 'gm-list', role: 'menu' }, items.map(function (it) {
        var on = it.id === focus;
        return h('li', {
          key: it.id, role: it.kind === 'toggle' ? 'menuitemcheckbox' : 'menuitem', 'aria-checked': it.kind === 'toggle' ? !!it.value : undefined, 'aria-disabled': it.disabled || undefined, 'aria-current': on || undefined,
          className: cx('gm-row', on && 'is-focus', it.danger && 'is-danger', it.disabled && 'is-disabled', waiting && waiting.id === it.id && 'is-waiting'),
          onMouseEnter: function () { if (!it.disabled && !waiting) setFocus(it.id); },
          onClick: function () { if (root.current) root.current.focus(); act(it); }
        }, h('span', { className: 'gm-row__label' }, it.label), value(it, on));
      })),
      p.describe === false && !waiting && !notice ? null : h('div', { className: cx('gm-desc', (waiting || notice) && 'is-news'), 'aria-live': 'polite' }, line),
      p.hints === false ? null : h(GameHints, { device: device, hints: waiting ? [{ key: device === 'gamepad' ? 'Menu' : 'Esc', label: 'Cancel' }] : hints.concat(p.extraHints || []) }));
  }
  function GameDialog(p) {
    var f = React.useState('cancel'), root = React.useRef(null);
    React.useEffect(function () { if (root.current) root.current.focus(); }, []);
    function key(e) {
      var k = e.key, used = true;
      if (k === 'ArrowLeft' || k === 'ArrowRight' || k === 'Tab') f[1](f[0] === 'cancel' ? 'confirm' : 'cancel');
      else if (k === 'Enter' || k === ' ') { if (f[0] === 'confirm') { if (p.onConfirm) p.onConfirm(); } else if (p.onCancel) p.onCancel(); }
      else if (k === 'Escape' || k === 'Backspace') { if (p.onCancel) p.onCancel(); }
      else used = false;
      if (used) { e.preventDefault(); e.stopPropagation(); }
    }
    function btn(id, text, danger, fn) {
      return h('button', { type: 'button', tabIndex: -1, className: cx('gm-btn', f[0] === id && 'is-focus', danger && 'gm-btn--danger'), onMouseEnter: function () { f[1](id); }, onClick: fn }, text);
    }
    return h('div', { ref: root, className: 'gm-dialog', role: 'alertdialog', 'aria-modal': true, 'aria-label': p.title, tabIndex: 0, onKeyDown: key },
      h('div', { className: 'gm-dialog__box' },
        h('h2', { className: 'gm-dialog__title' }, p.title),
        p.children ? h('div', { className: 'gm-dialog__body' }, p.children) : null,
        h('div', { className: 'gm-dialog__btns' }, btn('cancel', p.cancel || 'Cancel', false, p.onCancel), btn('confirm', p.confirm || 'OK', p.danger, p.onConfirm)),
        h(GameHints, { device: p.device, hints: [{ action: 'change', label: 'Choose' }, { action: 'confirm', label: 'Select' }, { action: 'back', label: 'Cancel' }] })));
  }

  /* A short menu in a dialog over the game: the pause menu, or a choice among a few options. */
  function GameMenuDialog(p) {
    return h('div', { className: cx('gm-dialog gm-dialog--menu', p.className), role: 'dialog', 'aria-modal': true, 'aria-label': p.title },
      h('div', { className: 'gm-dialog__box' },
        p.kicker ? h('div', { className: 'gm-dialog__kicker' }, p.kicker) : null,
        h('h2', { className: 'gm-dialog__title' }, p.title),
        p.children ? h('div', { className: 'gm-dialog__body' }, p.children) : null,
        h(GameMenu, { items: p.items, focus: p.focus, defaultFocus: p.defaultFocus, onFocus: p.onFocus, onSelect: p.onSelect, onChange: p.onChange, onBack: p.onBack, backLabel: p.backLabel || 'Close',
          device: p.device, autoFocus: p.autoFocus !== false, resetKey: p.resetKey, hints: p.hints, extraHints: p.extraHints, describe: p.describe, label: p.title })));
  }

  /* The title screen: the first menu a player sees. */
  function GameMainMenu(p) {
    var items = p.items;
    if (!items) {
      items = [];
      if (p.hasSave && p.onContinue) items.push({ id: 'continue', label: 'Continue' });
      if (p.onNewGame) items.push({ id: 'new', label: 'New game' });
      if (p.onLoad) items.push({ id: 'load', label: 'Load game', kind: 'submenu', disabled: !p.hasSave });
      if (p.onSettings) items.push({ id: 'settings', label: 'Settings', kind: 'submenu' });
      if (p.onCredits) items.push({ id: 'credits', label: 'Credits', kind: 'submenu' });
      if (p.onQuit) items.push({ id: 'quit', label: 'Quit to desktop' });
    }
    var run = { 'continue': p.onContinue, 'new': p.onNewGame, load: p.onLoad, settings: p.onSettings, credits: p.onCredits, quit: p.onQuit };
    return h(GameScreen, { safeArea: p.safeArea, title: p.title, display: true, kicker: p.kicker, backdrop: p.backdrop, dim: p.dim === undefined ? !!p.backdrop : p.dim, overlay: p.overlay, scale: p.scale, className: cx('gm-main', p.className), style: p.style },
      h(GameMenu, {
        label: 'Main menu', narrow: true, describe: false, device: p.device, autoFocus: p.autoFocus, resetKey: p.resetKey,
        focus: p.focus, onFocus: p.onFocus, items: items,
        onSelect: function (id, it) { if (p.onSelect) p.onSelect(id, it); if (run[id]) run[id](); }
      }),
      p.version || p.notice ? h('div', { className: 'gm-main__meta' }, p.notice ? h('span', null, p.notice) : null, p.version ? h('span', { className: 'gm-main__version' }, p.version) : null) : null);
  }

  /* The settings screen: categories as tabs, each a list of settings changed in place. */
  function GameSettings(p) {
    var cats = p.categories || [];
    var cs = React.useState(p.defaultCategory || (cats[0] && cats[0].id)), fs = React.useState(null);
    var cat = p.category !== undefined ? p.category : cs[0];
    var cur = cats.filter(function (c) { return c.id === cat; })[0] || cats[0] || { settings: [] };
    var vals = p.values || {};
    var items = (cur.settings || []).map(function (x) { return Object.assign({}, x, { value: x.value !== undefined ? x.value : vals[x.id] }); });
    if (p.onReset) items.push({ id: '__reset', label: 'Reset ' + (function (l) { return l === l.toUpperCase() ? l : l.toLowerCase(); })(String(cur.label || 'this page')) + ' to defaults', kind: 'action', hint: 'Puts every setting on this page back to how it started.' });
    var focused = items.filter(function (x) { return x.id === fs[0]; })[0];
    var dim = focused && focused.preview ? 'light' : (p.dim === undefined ? !!p.backdrop : p.dim);
    function setCat(id) { fs[1](null); cs[1](id); if (p.onCategory) p.onCategory(id); }
    return h(GameScreen, { title: p.title || 'Settings', kicker: p.kicker, backdrop: p.backdrop, dim: dim, overlay: p.overlay, scale: p.scale, safeArea: p.safeArea, safeGuides: !!(focused && focused.safeGuides), className: cx('gm-settings', p.className), style: p.style },
      h(GameMenu, {
        label: typeof p.title === 'string' ? p.title : 'Settings', device: p.device, autoFocus: p.autoFocus, defaultFocus: p.defaultFocus, resetKey: String(p.resetKey || '') + cur.id,
        tabs: cats.length > 1 ? cats.map(function (c) { return { id: c.id, label: c.label }; }) : null, tab: cur.id, onTab: setCat,
        items: items, onFocus: fs[1], onBack: p.onBack, notice: p.notice, onListen: p.onListen,
        onControl: p.onControl ? function (id, control) { return p.onControl(id, control, cur.id); } : undefined,
        onChange: function (id, v) { if (p.onChange) p.onChange(id, v, cur.id); },
        onSelect: function (id) { if (id === '__reset') p.onReset(cur.id); else if (p.onSelect) p.onSelect(id, cur.id); }
      }));
  }

  /* ==== GAME:END ==== */

  window.Bottlenose = { GameScreen: GameScreen, GameMenu: GameMenu, GameDialog: GameDialog, GameMenuDialog: GameMenuDialog, GameKey: GameKey, GameMainMenu: GameMainMenu, GameSettings: GameSettings };
})();
