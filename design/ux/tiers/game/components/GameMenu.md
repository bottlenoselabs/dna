# GameMenu

GameMenu is the building block inside every player menu screen: the list a player moves through with a controller, keyboard or mouse. Its rows can be actions, doors to other screens, or settings changed in place.

Most of the time you will not use it directly. The title screen is `GameMainMenu` and the settings screen is `GameSettings`; both are built from it. Use `GameMenu` inside a `GameScreen` for any other screen: pause, load game, photo mode.

You provide `items` and handle `onSelect`, `onChange` and `onBack`. Optional: `tabs` with `tab` and `onTab` for categories, `device` for the control glyphs, and `narrow` for menus with no values.

- An item is `{ id, label, kind, value, hint }`. Kinds: `action` runs something, `submenu` opens another screen, `toggle`, `option` and `slider` hold a setting, and `control` holds the key or button for an action.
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

**A `control` row**

- The action's name is on the left: "Jump". Its control is on the right, drawn as a `GameKey`. Two controls are joined by the word "or" in `text-muted`: "X or Y". More than two never show.
- The keys are `text`, whether or not the row has focus. The label is cut with an ellipsis before a key is.
- Left and right do nothing. Confirm, or a click, starts waiting. The footer reads "Move" and "Change".
- **A `fixed` row shows its control and can't be changed.** The word "Fixed" is before the key, in `text-muted`. Focus does not skip it, unlike a disabled row, so its hint can say why: "Running is always on the left stick." Confirm does nothing, and the footer has no "Change".
- A row with no control says "Not set".

**While a row waits for a press**

- The next key, mouse button or gamepad button that the player presses becomes the control.
- **It says so in words.** In place of the key, the row reads "Press a key or mouse button" on a keyboard and "Press a button" on a gamepad, in `text` at weight 600. The line under the list reads "Press the key or mouse button for Jump. It replaces W.", in `text`.
- The row keeps its focus bar. Every other row and the tabs are drawn at 45% and don't react to the pointer or to any key.
- **The footer shows one hint: Cancel.** It is Esc on a keyboard and Menu on a gamepad. B and the mouse buttons can't cancel, because the player may be choosing them. Cancel leaves the control as it was.
- It waits until the player presses something or cancels. There is no countdown.
- A key that is held does not count twice, and the press that started the wait is not taken as the answer.
- **Nothing moves or pulses,** so Reduce motion changes nothing here.

**After the press**

- **The control was free:** it applies at once, the row shows it, and waiting ends. The line under the list says so: "Jump is now Space."
- **Another action had it:** that action loses it. If that leaves it with none, it gets the changed action's old control. The line under the list names both: "Jump is now D. Run right is now W." The other row shows the word "Changed" before its key, in `text` at weight 600, until another control is changed or the player leaves the list.
- **The control can't be chosen:** the row keeps waiting, and the line under the list says why and what to do: "Caps Lock can't be used. Press another key, or Esc to cancel." It is plain `text`: this is not an error.
- The line about the last change (`notice`) replaces the focused row's hint until focus moves.
- Choosing a new control replaces all of the action's controls on that device.

## Props

```ts
export interface GameMenuItem {
  id: string;
  /** Sentence case, no shortcut, no ellipsis. */
  label: string;
  /** `action` runs something. `submenu` opens another screen. `toggle`, `option` and `slider` hold a setting changed with left and right. `control` holds the key or button for an action: confirm, then press the new one. */
  kind?: 'action' | 'submenu' | 'toggle' | 'option' | 'slider' | 'control';
  /** For `control`: one control or two, by name, as the player should read them: "W", "Right Shift", "Left mouse button". Give `{ label, round: true }` for a gamepad's face button. */
  value?: any;
  /** For `control`: it shows its control but can't be changed, such as "Left stick" for running. Focus still stops on it, so its hint can say why. */
  fixed?: boolean;
  /** For `control`: another row's change gave this row a new control. Shows the word "Changed" until another control is changed or the player leaves the list. */
  changed?: boolean;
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
  /** The player pressed something for a waiting `control` row. `control` is its name. Return nothing to accept it, or a sentence saying why it can't be chosen: the row then keeps waiting and shows the sentence. */
  onControl?: (id: string, control: string) => string | void;
  /** A `control` row started waiting for a press (its id), or stopped (`null`). */
  onListen?: (id: string | null) => void;
  /** The row that is waiting for a press. Omit to let the menu keep it. */
  listening?: string | null;
  /** Shown while a row waits, in place of the prompt: why the last press can't be chosen. Omit to let the menu keep what `onControl` returned. */
  refusal?: string | null;
  /** News about the last change, shown under the list in place of the hint until focus moves: "Run right is now W." */
  notice?: string | null;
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
