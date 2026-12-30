# DevMenu

DevMenu is the debug menu: a short list of toggles, options and actions a developer reaches inside the running game, with a controller alone if need be.

You provide a `title` and `items`, each with an `id`, a `label` and a `kind`, and you handle `onChange`, `onSelect` and `onBack`.

- It is the one way into the Dev tier: it shows and hides overlays, changes the dev scale, and runs developer actions. It is not a player menu; use `GameMenu` for those.
- Kinds: `toggle` reads "On" or "Off", `option` cycles through a few named values, `slider` steps a number, `action` runs something, `submenu` opens another DevMenu.
- Up and down move, left and right change, confirm selects, back closes. Left on a row with nothing to change also goes back. Focus wraps and skips disabled rows.
- The focused row is an `accent` fill. "On" is a neutral `toggle-on` chip, never blue.
- A change applies at once. There is no Apply or Cancel.
- Give a row a `hint` when its effect is not obvious from its label; it shows under the list while the row has focus.
- Keep one menu to about ten rows. Group the rest behind `submenu` rows, and pass the parent's name as `path`.
- Mark an action that loses state (`danger`) in `error`: "Reset save data". It is never first in the list.
- It opens in the centre of `DevOverlay` with a chord, and the same chord closes it. Say in a row whether the game is paused while it is open.
- It draws its own button hints for the current `device`.

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

export interface DevMenuItem {
  id: string;
  label: string;
  /** `action` runs something, `submenu` opens another menu, `toggle` is on or off, `option` cycles a list, `slider` steps a number. */
  kind?: 'action' | 'submenu' | 'toggle' | 'option' | 'slider';
  value?: any;
  options?: string[];
  min?: number;
  max?: number;
  step?: number;
  unit?: string;
  format?: (v: number) => string;
  /** One line shown under the list while this row has focus. */
  hint?: string;
  danger?: boolean;
  disabled?: boolean;
}

export interface DevMenuProps {
  title?: string;
  /** The parent menu's name, shown before the title. */
  path?: string;
  items: DevMenuItem[];
  /** Focused row. Leave out to let the menu manage it. */
  focus?: string;
  defaultFocus?: string;
  onFocus?: (id: string) => void;
  /** Confirm on an `action` or `submenu` row. */
  onSelect?: (id: string) => void;
  /** Left, right or confirm on a `toggle`, `option` or `slider` row. */
  onChange?: (id: string, value: any) => void;
  /** Back, or left on a row with nothing to change. */
  onBack?: () => void;
  backLabel?: string;
  device?: DevDevice;
  /** Button hints under the list. Pass false to hide them. */
  hints?: DevHint[] | false;
  /** Take input focus when it appears. */
  autoFocus?: boolean;
  /** Width in pixels at dev scale 1. Default 320. */
  width?: number;
  className?: string;
}
```

[See it working](../previews/DevMenu.html) (open the file in a browser).
