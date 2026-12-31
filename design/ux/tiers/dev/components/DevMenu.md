# DevMenu

DevMenu is the debug menu: a short list of toggles, options and actions a developer reaches inside the running game, with a controller alone if need be.

You provide a `title` and `items`, each with an `id`, a `label` and a `kind`, and you handle `onChange`, `onSelect` and `onBack`.

- It is the one way into the Dev tier: it shows and hides overlays, changes the dev scale, and runs developer actions. It is not a player menu; use `GameMenu` for those.
- Kinds: `toggle` reads "On" or "Off", `option` cycles through a few named values, `slider` steps a number, `action` runs something, `submenu` opens another DevMenu.
- Up and down move, left and right change, confirm selects, back closes. Left on a row with nothing to change also goes back. Focus wraps and skips disabled rows.
- The focused row is an `accent` fill. "On" is a neutral `toggle-on` chip, never blue.
- A change applies at once. There is no Apply or Cancel.
- Give a row a `hint` when its effect is not obvious from its label; it shows under the list while the row has focus.
- A menu has at most 30 rows. It shows 16 at once (`maxVisible`), scrolls to keep the focused row in view, and says "Row 18 of 30". Group the rest behind `submenu` rows, and pass the parent's name as `path`.
- Put what is used most first. Ten rows or fewer is still the easiest menu to use.
- Mark an action that loses state (`danger`) in `error`: "Reset save data". It is never first in the list.
- It opens in the top right corner of `DevOverlay` with a chord, and the same chord closes it. The centre of the game stays in view. Say in a row whether the game is paused while it is open.
- **It is not a window, and never goes in one.** There is one debug menu, it is the way to everything else, and it collapses instead of closing. A `DevWindow` is what one of its rows opens.
- `status` puts a few live values at the right of the title bar: frame time and frame rate, at most three. A value outside a target is `warning` or `error` and says so in words, as the tier's frame-rate targets say.
- `collapsed` is the closed menu: only the title bar, with `status` and the key that opens it. It goes in the top right corner of `DevOverlay`, where the menu opens, takes no input, and is hidden while a profile view fills the screen. Offer a row that hides it, for a clean screen.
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

export interface DevMenuStatus {
  label?: string;
  /** The value with its unit, such as "12.4 ms". */
  value: string;
  /** Colours the value. Give `note` with it, so the colour is not the only cue. */
  status?: 'warning' | 'error';
  /** Words shown after the value when `status` is set, such as "below 60 FPS". */
  note?: string;
}

export interface DevMenuProps {
  title?: string;
  /** A few live values at the right of the title bar, such as frame time and frame rate. */
  status?: DevMenuStatus[];
  /** Only the title bar, with `status` and the key that opens the menu. It takes no input. */
  collapsed?: boolean;
  /** Rows shown at once before the list scrolls. Default 16. A menu has at most 30 rows. */
  maxVisible?: number;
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
