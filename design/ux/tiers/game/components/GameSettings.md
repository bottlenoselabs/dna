# GameSettings

GameSettings is the settings screen: categories across the top, and in each a list of settings the player changes in place.

You provide `categories` (each with its `settings`), the current `values` by id, and handle `onChange` and `onBack`. Optional: `onReset`, a `backdrop` when opened over a paused game, and `device`.

- It is a `GameScreen` holding one `GameMenu` with tabs. Use it as is; do not rebuild a settings screen by hand.
- **Categories, in this order where they exist:** Gameplay, Display, Graphics, Audio, Controls, Accessibility. At most six. The shoulder buttons switch between them, and each opens on its first setting.
- **Display and Graphics are different questions.** Display is how the picture is shown and laid out: window mode, resolution, brightness, field of view, safe area, HUD. Graphics is quality against speed: a quality preset, the settings it controls, frame rate limit, vertical sync. Leave Graphics out where the platform offers nothing to choose.
- **A `submenu` row opens a further screen.** Use it for the HUD screen, and for controls only when a game has more actions than fit in one list. Handle `onSelect`, show another `GameSettings` with one category (it has no tabs), and on Back return with `defaultCategory` and `defaultFocus` set to the row the player came from.
- **Safe area.** Mark the safe-area setting with `safeGuides`: while it has focus, corner marks show where the area ends. Pass the current value as `safeArea` so the settings screen obeys it too.
- **Every setting applies at once.** There is no Apply or Save. The one exception is a change that can leave the player with no picture, such as resolution: apply it, then ask "Keep this resolution?" with a `GameDialog` that reverts by itself.
- **Kinds.** `toggle` for on or off. `option` for one of a few named choices; it wraps around. `slider` for a number, with `min`, `max`, `step` and a `unit`. `control` for the key or button of an action: see `GameMenu`.
- **Every setting has a `hint`:** one sentence saying what it does, shown under the list while it has focus. Say the effect, not the mechanism: "Stops tearing. Can add a little input delay."
- **Mark settings that change the picture with `preview`.** While one has focus, the dim over the game lightens so the player sees the result as they change it.
- The current value uses `toggle-on` or plain text. Blue is only ever the focus bar.
- Labels are nouns in sentence case: "Field of view", "Subtitle size". Do not phrase a setting as a question or start it with "Enable".
- Order settings in a category by how often players change them. At most 8 before the list scrolls.
- `onReset` adds "Reset … to defaults" as the last row of each category. Confirm before resetting.
- Accessibility settings are also reachable before the game starts, from the title screen.
- **Audio starts with "Global volume",** the one slider that changes everything the game plays. Never "Master volume". Music, effects and voices follow, each with its own slider.
- A setting lives in one category. Where players will look in two places, as with the HUD screen under Display and Accessibility, put the same `submenu` row in both.
- Opened from the pause menu, pass the paused game as `backdrop`. Back returns to wherever the player came from, with focus on Settings.

**The Controls category**

- **The rows are in the tab itself,** one for each action, when they all fit. A list still has at most 8 rows, with "Reset controls to defaults" as the last, which asks first.
- **It shows the controls of the device the player used last,** and switches the moment they use the other one. Keyboard and mouse are one device, and gamepads the other. The game gives the rows for that device.
- A new control replaces all of the action's controls on that device, and leaves the other device's as they are.
- **The game decides what a press does.** `onControl` gets the row and the control's name. Return nothing to accept it. Return a sentence to refuse it, and the row keeps waiting.
- **Controls that can't be chosen:** Command or Windows, Caps Lock, the key that opens the debug menu, and Esc, which cancels. On a gamepad, Menu cancels.
- **Say what changed** in `notice`, and mark a second row that changed with `changed`. Clear both when the next control changes, and when the player leaves the category.
- **The keys that move through menus, and Pause, are not in the list.** Players can't change those.
- Every row has a hint, fixed rows too: "Jumps. Hold to jump higher."
- Labels are what the player does, as a verb in sentence case: "Jump", "Run left", "Shoot".

## Props

```ts
export interface GameSetting extends GameMenuItem {
  /** This setting changes the picture (brightness, field of view, HUD scale). While it has focus the dim over the game lightens so the player can see the result. */
  preview?: boolean;
  /** This is the safe-area setting. While it has focus, corner marks show where the safe area is. */
  safeGuides?: boolean;
}

export interface GameSettingsCategory {
  id: string;
  /** One word where possible: "Gameplay", "Display", "Graphics", "Audio", "Controls", "Accessibility". */
  label: string;
  /** Usually `toggle`, `option` or `slider`. A `submenu` opens a further screen, such as key bindings. */
  settings: GameSetting[];
}

export interface GameSettingsProps {
  /** At most six. One category shows no tabs. */
  categories: GameSettingsCategory[];
  /** Current value of every setting, by id. */
  values?: Record<string, any>;
  /** A setting changed. Apply it at once. */
  onChange?: (id: string, value: any, categoryId: string) => void;
  /** A `submenu` or `action` row was chosen. */
  onSelect?: (id: string, categoryId: string) => void;
  /** The player pressed something for a waiting `control` row. Return nothing to accept it, or a sentence saying why it can't be chosen. */
  onControl?: (id: string, control: string, categoryId: string) => string | void;
  /** A `control` row started waiting for a press (its id), or stopped (`null`). */
  onListen?: (id: string | null) => void;
  /** News about the last change, shown under the list until focus moves: "Run right is now W." */
  notice?: string | null;
  /** Back was pressed. Always give this. */
  onBack?: () => void;
  /** Adds a "Reset … to defaults" row to the end of each category. Ask before resetting. */
  onReset?: (categoryId: string) => void;
  /** The player's safe-area setting, as a percentage. Pass the current value so this screen obeys it too. */
  safeArea?: number;
  /** Row focused when the screen opens: the row the player came back from. */
  defaultFocus?: string;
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

[See it working](../previews/GameSettings.html) (open the file in a browser).
