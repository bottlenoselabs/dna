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
  /** The whole safe area. Only the three profile views may use it, one at a time. */
  fill?: React.ReactNode;
  /** How solid Dev surfaces are, 0.4 to 1. Text, blocks and the focused row stay fully solid. Sets `--dv-alpha`. */
  opacity?: number;
  /** Button hints along the bottom edge. */
  hints?: DevHint[];
  /** The game's clock is stopped. Shows "Paused" at the bottom edge, beside the hints. Not shown under `fill`; give `DevProfileTimeHistory` its own `paused`. */
  paused?: boolean;
  device?: DevDevice;
  children?: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
}
export const DevOverlay: React.FC<DevOverlayProps>;

export interface DevStatProps {
  label: string;
  value: React.ReactNode;
  /** The budget, in the same unit: "119.9 of 120 MB". */
  of?: string;
  unit?: string;
  /** `warning` from 90% of the budget, `error` past it. Always shown with words. */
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
  /** The target, drawn as a dashed line; bars above it turn `warning`. */
  budget?: number;
  /** The acceptable limit, drawn as a second dashed line; bars above it turn `error` and the value reads "too slow". */
  limit?: number;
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
export const DevMenu: React.FC<DevMenuProps>;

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
export interface DevProfileTimeHistoryRow {
  /** "Game", "Worker 3". */
  label: string;
  /** `game` is the game's own thread: its blocks nest, one lane for each level. Every other row has one lane. */
  kind?: 'game' | 'worker';
  /** Share of the frame this thread was running a block, 0 to 1. */
  busy?: number;
  /** Shown in place of blocks, when a thread is not measured. */
  note?: string;
}
export interface DevProfileTimeHistoryBlock {
  /** Index into `rows`. */
  row: number;
  /** Nesting level on the game's row, 0 for the outermost. */
  depth?: number;
  name: string;
  /** 1 to 16: which kind of work, as an index into `categories`. Leave out for "Other". */
  category?: number;
  /** Milliseconds from the start of the frame. */
  start: number;
  /** Milliseconds. */
  length: number;
}
export interface DevProfileTimeHistoryStage {
  stage: 'input' | 'update' | 'draw' | 'gpu';
  /** The number of the frame it belongs to. The shown frame's blocks are bright, others are gray. */
  frame: number;
  /** A wait, drawn as an outline in the Update row. */
  wait?: 'gpu' | 'screen';
  /** Milliseconds from the start of the shown frame. Below 0 when it began earlier, as Input does. */
  start: number;
  /** Milliseconds. */
  length: number;
}
export interface DevProfileTimeHistoryFrame {
  number: number;
  /** How long the frame took on the game's thread, in milliseconds, without the GPU's time after it. */
  ms: number;
  rows: DevProfileTimeHistoryRow[];
  blocks: DevProfileTimeHistoryBlock[];
  /** The stages of this frame and of the two before and after it. Give it to show the four stage rows. */
  stages?: DevProfileTimeHistoryStage[];
  /** Blocks of the next two frames, drawn gray after the end of this one. */
  nextBlocks?: DevProfileTimeHistoryBlock[];
}
export interface DevProfileTimeHistoryProps {
  frame: DevProfileTimeHistoryFrame;
  /** The frame rate the game aims for. Default 60. */
  target?: number;
  /** The slowest frame rate that is still acceptable. Default 30. */
  acceptable?: number;
  /** Up to sixteen kinds of work, in a fixed order. Each gets one block colour and a place in the legend. */
  categories?: string[];
  /** The game's clock is stopped. Shows "Paused" in the header. */
  paused?: boolean;
  /** Index into `frame.blocks`, or null. Leave out to let the view keep it. */
  selected?: number | null;
  defaultSelected?: number;
  onSelect?: (index: number | null) => void;
  /** Index into `frame.stages`, or null. A stage is selected only while no block is. Leave out to let the view keep it. */
  selectedStage?: number | null;
  onSelectStage?: (index: number) => void;
  /** `frame`: from the frame's start until the GPU is done with it. `target`: from zero to just past the acceptable target, so frames compare; never narrower than `frame`. `step`: close up on the selection; never wider than `frame`. */
  zoom?: 'frame' | 'target' | 'step';
  defaultZoom?: 'frame' | 'target' | 'step';
  onZoom?: (zoom: 'frame' | 'target' | 'step') => void;
  /** Gray out every block whose name is not the selected block's. */
  sameName?: boolean;
  onSameName?: (on: boolean) => void;
  /** Pause or resume the game's clock. Leave out where this player can't pause, as in someone else's game: the hint is then hidden. */
  onPause?: () => void;
  /** Previous (-1) or next (1) recorded frame. */
  onFrame?: (delta: number) => void;
  /** Jump to the slowest recorded frame. */
  onSlowest?: () => void;
  /** Where this frame is among those recorded: "3 of 6". */
  position?: string;
  /** One line under the title, such as why the game paused, or that a capture was saved. */
  notice?: React.ReactNode;
  /** `error` for the profile trap's line. Leave out for plain news, such as a saved capture. */
  noticeStatus?: 'error';
  /** Saves what this view shows to a file for DNA Studio. Leave out where a capture can't be saved: the hint is then hidden. */
  onCapture?: () => void;
  /** Closes the view and opens the debug menu on Profile, with this view's row focused. The game stays paused if it was. */
  onBack?: () => void;
  /** Closes the view and gives input back to the game. */
  onClose?: () => void;
  device?: DevDevice;
  autoFocus?: boolean;
  /** Fill the space the parent gives, as in the overlay's `fill` slot. The workers' rows shrink to fit, then scroll. */
  fill?: boolean;
  /** Height of the plot in pixels at dev scale 1, when not filling. */
  height?: number;
  title?: string;
  hints?: DevHint[] | false;
  className?: string;
}
export const DevProfileTimeHistory: React.FC<DevProfileTimeHistoryProps>;

export interface DevProfileScope {
  name: string;
  /** 0 for a top-level scope, 1 for its children, and so on. */
  depth?: number;
  /** Time in milliseconds. */
  ms: number;
  /** The slowest single frame in the period, in milliseconds. */
  spike?: number;
  /** How many times it ran in a frame. */
  calls?: number;
  /** 1 to 16, an index into `categories`. Leave out for "Other". */
  category?: number;
}
export interface DevProfileAllocator {
  /** The allocator's name, in the game's own words: "Frame stack". */
  label: string;
  /** Bytes in use. */
  used: number;
  /** Bytes allowed. At 90% the row is `warning`, "nearly full"; past it, `error`, "over budget". */
  budget?: number;
  /** The most bytes in use so far. */
  peak?: number;
  /** Bytes allocated in this frame. */
  frame?: number;
  /** Allocations made in this frame. */
  count?: number;
  note?: string;
}
export interface DevProfileStatisticsProps {
  /** Scopes, parents before their children. */
  scopes: DevProfileScope[];
  /** What the numbers cover: "Average of the last 30 frames." */
  note?: string;
  /** The same kinds of work, in the same order, as the time history's. */
  categories?: string[];
  /** The row selected at first. */
  defaultSelected?: number;
  /** Confirm on a scope. Open `DevProfileTimeHistory` on it. */
  onShowInTimeHistory?: (scope: DevProfileScope) => void;
  /** The game's clock is stopped. Shows "Paused" in the header. */
  paused?: boolean;
  /** One line under the title, such as that a capture was saved. */
  notice?: React.ReactNode;
  /** Saves what this view shows to a file for DNA Studio. Leave out where a capture can't be saved: the hint is then hidden. */
  onCapture?: () => void;
  /** Closes the view and opens the debug menu on Profile, with this view's row focused. The game stays paused if it was. */
  onBack?: () => void;
  /** Closes the view and gives input back to the game. */
  onClose?: () => void;
  device?: DevDevice;
  autoFocus?: boolean;
  /** Fill the space the parent gives, as in the overlay's `fill` slot. */
  fill?: boolean;
  /** Height of the table in pixels at dev scale 1, when not filling. Leave out to show every row. */
  height?: number;
  title?: string;
  hints?: DevHint[] | false;
  className?: string;
}
export const DevProfileStatistics: React.FC<DevProfileStatisticsProps>;

export interface DevProfileMemoryBudgetsProps {
  allocators: DevProfileAllocator[];
  /** The row selected at first. */
  defaultSelected?: number;
  /** The frame the "This frame" column is for. Only its `number` is used. */
  frame?: { number: number };
  /** Where this frame is among those recorded: "3 of 6". */
  position?: string;
  /** Previous (-1) or next (1) recorded frame. */
  onFrame?: (delta: number) => void;
  /** The game's clock is stopped. Shows "Paused" in the header. */
  paused?: boolean;
  /** One line under the title, such as that a capture was saved. */
  notice?: React.ReactNode;
  /** Saves what this view shows to a file for DNA Studio. Leave out where a capture can't be saved: the hint is then hidden. */
  onCapture?: () => void;
  /** Closes the view and opens the debug menu on Profile, with this view's row focused. The game stays paused if it was. */
  onBack?: () => void;
  /** Closes the view and gives input back to the game. */
  onClose?: () => void;
  device?: DevDevice;
  autoFocus?: boolean;
  /** Fill the space the parent gives, as in the overlay's `fill` slot. */
  fill?: boolean;
  /** Height of the table in pixels at dev scale 1, when not filling. Leave out to show every row. */
  height?: number;
  title?: string;
  hints?: DevHint[] | false;
  className?: string;
}
export const DevProfileMemoryBudgets: React.FC<DevProfileMemoryBudgetsProps>;
export interface DevProfileMemorySample {
  /** Seconds since the game started. */
  t: number;
  /** Bytes in use for each allocator, in the order of `allocators`. */
  values: number[];
}
export interface DevProfileMemorySnapshotMark {
  number: number;
  /** Seconds since the game started. */
  t: number;
  label?: string;
}
export interface DevProfileMemoryHistoryProps {
  /** One sample a second is enough. The last one is now. */
  samples: DevProfileMemorySample[];
  /** Up to sixteen allocators, in a fixed order, in the game's own words. Each keeps one block colour. The first is at the bottom of the stack. */
  allocators: string[];
  /** Bytes the game may use in all. Drawn as a dashed line. */
  budget?: number;
  /** The snapshots taken so far. */
  snapshots?: DevProfileMemorySnapshotMark[];
  /** Saves a snapshot for DNA Studio. Leave out where snapshots can't be saved: the hint is then hidden. */
  onSnapshot?: () => void;
  /** Clears the samples and the marks, and starts recording again from now. The view asks first: the button is pressed twice. Snapshots already saved are kept. Leave out to hide the hint. */
  onClear?: () => void;
  /** One line under the title, such as "Snapshot 3 saved. Open it in DNA Studio." */
  notice?: React.ReactNode;
  /** How much the "Last minute" zoom shows, in seconds. Default 60. */
  recentSeconds?: number;
  paused?: boolean;
  onPause?: () => void;
  /** Closes the view and opens the debug menu on Profile, with this view's row focused. The game stays paused if it was. */
  onBack?: () => void;
  /** Closes the view and gives input back to the game. */
  onClose?: () => void;
  device?: DevDevice;
  autoFocus?: boolean;
  /** Fill the space the parent gives, as in the overlay's `fill` slot. */
  fill?: boolean;
  /** Height of the plot in pixels at dev scale 1, when not filling. Default 220. */
  height?: number;
  title?: string;
  hints?: DevHint[] | false;
  className?: string;
}
export const DevProfileMemoryHistory: React.FC<DevProfileMemoryHistoryProps>;
/* ==== DEV:END ==== */
