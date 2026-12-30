# GameMainMenu

GameMainMenu is the title screen: the game's name, the first menu a player sees, and the build version. It is a `GameScreen` holding one `GameMenu`, with the standard rows already in the right order.

You provide the `title`, say whether a save exists with `hasSave`, and pass a handler for each row you want. Optional: `backdrop`, `version`, `notice`, `device`, and an `overlay` for a `GameDialog`.

- The rows are always in this order: Continue, New game, Load game, Settings, Credits, Quit to desktop. A row appears only if you pass its handler.
- **Continue comes first and has focus when a save exists.** A returning player gets back into the game with one press. With no save there is no Continue row, New game is first, and Load game is shown but disabled.
- **New game asks first when a save exists.** Show a `GameDialog` saying what happens to the existing save. If saves use separate slots and nothing is overwritten, do not ask.
- **Leave out Quit to desktop on consoles and on the web.** A game there cannot close itself, so the row would do nothing.
- Quit to desktop does not ask for confirmation from the title screen: nothing is lost.
- Use `items` only when the game truly needs different entries, such as Multiplayer. Keep Settings and Quit in their usual places.
- The title is the game's name in `game-display`, or the game's own logo as an image. The Bottlenose Labs logo does not go here; it belongs on a splash screen before this one, or in Credits.
- Behind the menu, use title art or a slow scene, dimmed. Nothing there should need the player's attention.
- `version` sits bottom right in mono. Show it in every build: it is what a player quotes in a bug report.
- Do not add news, store links or social buttons to this screen. If they are needed, they are one more row.

## Props

```ts
export interface GameMainMenuProps {
  /** The game's name, in `game-display`. May be an image of the game's own logo. */
  title: React.ReactNode;
  /** Small uppercase line above the title: an edition or chapter. */
  kicker?: React.ReactNode;
  /** Title art or a slow scene behind the menu. Dimmed unless `dim` is false. */
  backdrop?: React.ReactNode;
  dim?: boolean | 'light';
  /** The player's safe-area setting, as a percentage. Default 5. */
  safeArea?: number;
  /** Whether a saved game exists. Adds Continue, first and focused, and enables Load game. */
  hasSave?: boolean;
  /** Each handler given adds its row, in this fixed order: Continue, New game, Load game, Settings, Credits, Quit to desktop. */
  onContinue?: () => void;
  onNewGame?: () => void;
  onLoad?: () => void;
  onSettings?: () => void;
  onCredits?: () => void;
  /** Leave out on consoles and on the web, where a game cannot quit itself. */
  onQuit?: () => void;
  /** Replace the standard rows entirely. Use only when the game needs different entries. */
  items?: GameMenuItem[];
  /** Called for any row, standard or custom. */
  onSelect?: (id: string, item: GameMenuItem) => void;
  /** Build version, bottom right, in mono: "0.1.0 (c09d3aa)". */
  version?: string;
  /** One line above the version: the signed-in player, or a copyright line. */
  notice?: React.ReactNode;
  focus?: string;
  onFocus?: (id: string) => void;
  device?: GameDevice;
  autoFocus?: boolean;
  resetKey?: any;
  /** A `GameDialog`, such as "Start a new game?" when a save exists. */
  overlay?: React.ReactNode;
  scale?: number;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/GameMainMenu.html) (open the file in a browser).
