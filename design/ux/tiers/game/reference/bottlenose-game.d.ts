import * as React from "react";

/* ==== GAME:START ==== */
/* ===== Game tier ===== */

export type GameDevice = 'keyboard' | 'gamepad';
export type GameAction = 'move' | 'change' | 'confirm' | 'back' | 'prev' | 'next';

export interface GameKeyProps {
  /** Which control glyphs to show. Follow the device the player used last. Default `keyboard`. */
  device?: GameDevice;
  /** Show the glyph for an action on that device. Or pass the control's name as children: "W", "Right Shift", "Left mouse button". */
  action?: GameAction;
  /** A gamepad's face button. */
  round?: boolean;
  children?: React.ReactNode;
}

export interface GameScreenProps {
  /** Screen title in `game-title`. */
  title?: React.ReactNode;
  /** Use `game-display` for the title. Title screen and results only. */
  display?: boolean;
  /** Small uppercase line above the title: the game's name on a pause screen. */
  kicker?: React.ReactNode;
  /** What sits behind the menu: the paused game, or title art. */
  backdrop?: React.ReactNode;
  /** Dim the backdrop with `scrim`. `true` over a paused game or title art. `'light'` (half as dark) when the game is still running behind the menu, or while a setting that changes the picture has focus. */
  dim?: boolean | 'light';
  /** A `GameDialog`, drawn over everything. */
  overlay?: React.ReactNode;
  /** Size of one 1080p reference pixel, in px. Default: the screen's width divided by 1920. */
  scale?: number;
  /** The player's safe-area setting: how far content stays from each edge, as a percentage of the screen. Default 5. */
  safeArea?: number;
  /** Draw corner marks at the safe area, while the player is adjusting it. */
  safeGuides?: boolean;
  children?: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
}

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

export interface GameDialogProps {
  /** A question, in full: "Quit to the title screen?" */
  title: string;
  /** What will be lost, in one sentence. */
  children?: React.ReactNode;
  /** The safe choice. On the left, and focused when the dialog opens. Default "Cancel". */
  cancel?: string;
  /** A verb that names the action: "Quit". */
  confirm?: string;
  /** Destructive: confirm label in `error`. */
  danger?: boolean;
  onConfirm?: () => void;
  onCancel?: () => void;
  device?: GameDevice;
}

export const GameKey: React.FC<GameKeyProps>;
export const GameScreen: React.FC<GameScreenProps>;
export const GameMenu: React.FC<GameMenuProps>;
export const GameDialog: React.FC<GameDialogProps>;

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
export const GameMenuDialog: React.FC<GameMenuDialogProps>;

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
export const GameMainMenu: React.FC<GameMainMenuProps>;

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
export const GameSettings: React.FC<GameSettingsProps>;

/* ==== GAME:END ==== */
