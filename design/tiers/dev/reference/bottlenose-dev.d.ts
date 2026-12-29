import * as React from "react";

/* ==== DEV:START ==== Dev tier ==== */
/** Which buttons to draw: keyboard key caps or controller glyphs. */
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

export interface DevKeyProps {
  device?: DevDevice;
  /** Draws the glyph for this action on the current device. */
  action?: DevAction;
  /** Forces a round cap, as for a controller face button. */
  round?: boolean;
  /** A literal key, when no action is given. */
  children?: React.ReactNode;
  className?: string;
}
export const DevKey: React.FC<DevKeyProps>;

export interface DevHint { action?: DevAction; key?: string; label: string; }
export interface DevHintsProps {
  device?: DevDevice;
  hints: DevHint[];
  className?: string;
}
export const DevHints: React.FC<DevHintsProps>;

export interface DevOverlayProps {
  /** The dev scale: 1 on a desk, 1.5 on a handheld, 2 on a television. Sets `--ds` for everything inside. */
  scale?: number;
  /** Keep the corners inside the 5% safe area. Default true. Pass false only on a desktop window. */
  safe?: boolean;
  topLeft?: React.ReactNode;
  topRight?: React.ReactNode;
  bottomLeft?: React.ReactNode;
  bottomRight?: React.ReactNode;
  /** The centre is for the debug menu only. */
  center?: React.ReactNode;
  /** Button hints along the bottom edge. */
  hints?: DevHint[];
  device?: DevDevice;
  children?: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
}
export const DevOverlay: React.FC<DevOverlayProps>;

export interface DevStatProps {
  label: string;
  value: React.ReactNode;
  unit?: string;
  /** Over budget (`warning`) or far over (`error`). Always shown with words. */
  status?: 'warning' | 'error';
  /** Words shown beside a status. Defaults to "over budget" or "far over budget". */
  note?: string;
  className?: string;
}
export interface DevStatGroupProps {
  /** Lay the stats out in a row instead of a column. */
  row?: boolean;
  /** Accessible name for the group. */
  label?: string;
  children?: React.ReactNode;
  className?: string;
}
export const DevStat: React.FC<DevStatProps> & { Group: React.FC<DevStatGroupProps> };

export interface DevGraphProps {
  label: string;
  /** Newest value last. */
  values: number[];
  /** How many samples fit across. Defaults to the number of values. */
  samples?: number;
  /** Drawn as a dashed line; bars above it turn `warning`. */
  budget?: number;
  /** Top of the scale. Defaults to twice the budget. */
  max?: number;
  unit?: string;
  format?: (v: number) => string;
  /** Size in pixels at dev scale 1. */
  width?: number;
  height?: number;
  className?: string;
}
export const DevGraph: React.FC<DevGraphProps>;

export interface DevWindowProps {
  title: string;
  /** Short mono text at the right of the title bar, such as a frame number. */
  meta?: string;
  /** This window has input focus: draws the accent outline. At most one window is focused. */
  focused?: boolean;
  onClose?: () => void;
  /** Width in pixels at dev scale 1. */
  width?: number;
  children?: React.ReactNode;
  className?: string;
}
export const DevWindow: React.FC<DevWindowProps>;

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
export const DevMenu: React.FC<DevMenuProps>;

export interface DevProfilerRow {
  id: string;
  name: string;
  /** Time in milliseconds this frame. */
  ms: number;
  /** Nesting level, 0 for top-level scopes. Children follow their parent. */
  depth?: number;
}
export interface DevProfilerProps {
  rows: DevProfilerRow[];
  /** Whole frame in milliseconds. Defaults to the sum of top-level rows. */
  total?: number;
  budget?: number;
  focus?: string;
  defaultFocus?: string;
  onFocus?: (id: string) => void;
  /** Ids of parent rows that start closed. */
  defaultCollapsed?: string[];
  onBack?: () => void;
  autoFocus?: boolean;
  label?: string;
  className?: string;
}
export const DevProfiler: React.FC<DevProfilerProps>;

export interface DevConsoleLine {
  text: string;
  level?: 'info' | 'warning' | 'error';
  time?: string;
}
export interface DevConsoleProps {
  lines: DevConsoleLine[];
  /** How many of the newest lines to show. Default 8. */
  max?: number;
  /** With `keyboard` there is a command line. With `gamepad` there is a list of `commands` to pick from instead. */
  device?: DevDevice;
  /** Pinned and recent commands, offered when there is no keyboard. */
  commands?: string[];
  onCommand?: (text: string) => void;
  onBack?: () => void;
  autoFocus?: boolean;
  className?: string;
}
export const DevConsole: React.FC<DevConsoleProps>;
/* ==== DEV:END ==== */
