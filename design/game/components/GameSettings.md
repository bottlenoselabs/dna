# GameSettings

GameSettings is the settings screen: categories across the top, and in each a list of settings the player changes in place.

You provide `categories` (each with its `settings`), the current `values` by id, and handle `onChange` and `onBack`. Optional: `onReset`, a `backdrop` when opened over a paused game, and `device`.

- It is a `GameScreen` holding one `GameMenu` with tabs. Use it as is; do not rebuild a settings screen by hand.
- **Categories, in this order where they exist:** Gameplay, Display, Audio, Controls, Accessibility. At most five. The shoulder buttons switch between them, and each opens on its first setting.
- **Every setting applies at once.** There is no Apply or Save. The one exception is a change that can leave the player with no picture, such as resolution: apply it, then ask "Keep this resolution?" with a `GameDialog` that reverts by itself.
- **Kinds.** `toggle` for on or off. `option` for one of a few named choices; it wraps around. `slider` for a number, with `min`, `max`, `step` and a `unit`.
- **Every setting has a `hint`:** one sentence saying what it does, shown under the list while it has focus. Say the effect, not the mechanism: "Stops tearing. Can add a little input delay."
- **Mark settings that change the picture with `preview`.** While one has focus, the dim over the game lightens so the player sees the result as they change it.
- The current value uses `toggle-on` or plain text. Blue is only ever the focus bar.
- Labels are nouns in sentence case: "Field of view", "Subtitle size". Do not phrase a setting as a question or start it with "Enable".
- Order settings in a category by how often players change them. At most 8 before the list scrolls.
- `onReset` adds "Reset … to defaults" as the last row of each category. Confirm before resetting.
- Accessibility settings are also reachable before the game starts, from the title screen.
- Opened from the pause menu, pass the paused game as `backdrop`. Back returns to wherever the player came from, with focus on Settings.

## Props

```ts
export interface GameSetting extends GameMenuItem {
  /** This setting changes the picture (brightness, field of view, HUD scale). While it has focus the dim over the game lightens so the player can see the result. */
  preview?: boolean;
}

export interface GameSettingsCategory {
  id: string;
  /** One word where possible: "Gameplay", "Display", "Audio", "Controls", "Accessibility". */
  label: string;
  /** Usually `toggle`, `option` or `slider`. A `submenu` opens a further screen, such as key bindings. */
  settings: GameSetting[];
}

export interface GameSettingsProps {
  /** At most five. One category shows no tabs. */
  categories: GameSettingsCategory[];
  /** Current value of every setting, by id. */
  values?: Record<string, any>;
  /** A setting changed. Apply it at once. */
  onChange?: (id: string, value: any, categoryId: string) => void;
  /** A `submenu` or `action` row was chosen. */
  onSelect?: (id: string, categoryId: string) => void;
  /** Back was pressed. Always give this. */
  onBack?: () => void;
  /** Adds a "Reset … to defaults" row to the end of each category. Ask before resetting. */
  onReset?: (categoryId: string) => void;
  /** Shown category. Omit to let the screen keep it. */
  category?: string;
  defaultCategory?: string;
  onCategory?: (id: string) => void;
  /** Default "Settings". */
  title?: React.ReactNode;
  kicker?: React.ReactNode;
  /** The paused game, when opened from the pause menu. */
  backdrop?: React.ReactNode;
  dim?: boolean | 'light';
  overlay?: React.ReactNode;
  device?: GameDevice;
  autoFocus?: boolean;
  resetKey?: any;
  scale?: number;
  className?: string;
  style?: React.CSSProperties;
}
```

See it working: `previews/GameSettings.html`.
