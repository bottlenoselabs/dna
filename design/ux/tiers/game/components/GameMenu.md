# GameMenu

GameMenu is the building block inside every player menu screen: the list a player moves through with a controller, keyboard or mouse. Its rows can be actions, doors to other screens, or settings changed in place.

Most of the time you will not use it directly. The title screen is `GameMainMenu` and the settings screen is `GameSettings`; both are built from it. Use `GameMenu` inside a `GameScreen` for any other screen: pause, load game, photo mode.

You provide `items` and handle `onSelect`, `onChange` and `onBack`. Optional: `tabs` with `tab` and `onTab` for categories, `device` for the control glyphs, and `narrow` for menus with no values.

- An item is `{ id, label, kind, value, hint }`. Kinds: `action` runs something, `submenu` opens another screen, `toggle`, `option` and `slider` hold a setting.
- **Focus is blue, chosen is grey.** The focused row has a 4px `accent` bar and a `bg-raised` fill. A setting's current value, and the current tab, use `toggle-on`. A row can show both.
- Rows are 64px tall at 1080p. Show at most 8 before the list scrolls.
- Up and down move and wrap around. Disabled rows are skipped. Left and right change the focused setting at once; there is no separate "apply" unless the change could break the display.
- Confirm on a toggle or option steps it forward, so a player who never finds left and right can still change it.
- Give every setting a `hint`: one sentence, shown under the list while the row has focus, saying what it does.
- The footer shows the controls for the focused row and updates as focus moves. Pass `device` from whichever input the player used last.
- Labels are sentence case, with no shortcuts and no ellipses. Order rows by how often they are used, with the safe default first and anything destructive last, marked `danger`.
- Remember focus. Coming back to a screen puts the player on the row they left from.
- A destructive row never acts at once. It opens a `GameDialog`.
- Tabs are for settings categories only, at most five, switched with the shoulder buttons. `GameSettings` sets them up for you.

## Props

```ts
export interface GameMenuItem {
  id: string;
  /** Sentence case, no shortcut, no ellipsis. */
  label: string;
  /** `action` runs something. `submenu` opens another screen. `toggle`, `option` and `slider` hold a setting changed with left and right. */
  kind?: 'action' | 'submenu' | 'toggle' | 'option' | 'slider';
  value?: any;
  /** For `option`. Wraps around. */
  options?: Array<string | { value: any; label: string }>;
  /** For `slider`. */
  min?: number; max?: number; step?: number; unit?: string;
  /** One line shown under the list while this row has focus: what the setting does. */
  hint?: string;
  /** Destructive: label in `error`. Never the first row. */
  danger?: boolean;
  disabled?: boolean;
}

export interface GameMenuProps {
  items: GameMenuItem[];
  /** Name for assistive technology. */
  label?: string;
  /** Focused row. Omit to let the menu keep it. */
  focus?: string;
  defaultFocus?: string;
  onFocus?: (id: string) => void;
  /** An `action` or `submenu` row was chosen. */
  onSelect?: (id: string, item: GameMenuItem) => void;
  /** A setting changed. */
  onChange?: (id: string, value: any) => void;
  /** Back was pressed. Give this on every screen except the first. */
  onBack?: () => void;
  backLabel?: string;
  /** Categories across the top, switched with the shoulder buttons. */
  tabs?: Array<{ id: string; label: string }>;
  tab?: string;
  onTab?: (id: string) => void;
  device?: GameDevice;
  /** 480 wide at 1080p instead of 960. For menus with no values. */
  narrow?: boolean;
  /** Take keyboard focus when it appears. One menu per screen. */
  autoFocus?: boolean;
  /** Change it to take focus again, when the same menu is shown for a new screen. */
  resetKey?: any;
  /** `false` hides the footer of control hints. */
  hints?: boolean;
  extraHints?: Array<{ action?: GameAction; key?: string; label: string }>;
  /** `false` hides the description line. */
  describe?: boolean;
  className?: string;
}
```

[See it working](../previews/GameMenu.html) (open the file in a browser).
