# GameMenuDialog

GameMenuDialog is a short menu in a dialog over the game: the pause menu, or a choice among a few options.

You provide a `title` and `items`, the same items a `GameMenu` takes, and handle `onSelect`, `onChange` and `onBack`.

- **Which one to use:**
  - Two answers to one question, such as "Quit?" with Quit and Cancel: `GameDialog`.
  - Three to six actions or choices, with the game still visible behind: `GameMenuDialog`.
  - A destination with its own title, tabs or many rows, such as the title screen or settings: `GameScreen` with `GameMenu`, or `GameSettings`.
- It is for the pause menu, and for choices with more than two answers: "Keep playing", "Save and leave", "Leave without saving".
- **The first row is the safe one and has focus** when it opens: "Resume", "Keep playing". A player who presses confirm by reflex loses nothing.
- **Back closes it and does what the safe row does.** `backLabel` names that in the hints: "Resume".
- Keep it to about six rows. It does not scroll and has no tabs. A row that leads somewhere bigger is a `submenu` row that opens a screen, such as Settings.
- A row that loses progress is marked `danger` (its label in `error`), is never first, and still asks with a `GameDialog` unless its label already says exactly what is lost.
- A quick setting may sit here as a `slider` or `toggle` row (music volume, for one). More than one or two belong in Settings.
- The title says what this is ("Paused") or asks the question ("Leave the harbor?"). One sentence of body text at most.
- The game behind is frozen and dimmed, as for any menu. Pass it to `GameScreen` as `overlay`, or draw it over the HUD.
- It uses the player's safe area and button glyphs like every other menu.

## Props

```ts
export interface GameMenuDialogProps {
  /** What this is, or the question: "Paused", "Leave the harbor?". */
  title: string;
  /** Small text above the title. */
  kicker?: string;
  /** One sentence under the title. */
  children?: React.ReactNode;
  /** Up to about six rows. The first is the safe one. */
  items: GameMenuItem[];
  focus?: string;
  defaultFocus?: string;
  onFocus?: (id: string) => void;
  onSelect?: (id: string) => void;
  onChange?: (id: string, value: any) => void;
  /** Back closes the dialog and does what the safe row does. */
  onBack?: () => void;
  backLabel?: string;
  device?: 'keyboard' | 'gamepad';
  /** Takes focus when it opens. Default true. */
  autoFocus?: boolean;
  resetKey?: any;
  className?: string;
}
```

[See it working](../previews/GameMenuDialog.html) (open the file in a browser).
