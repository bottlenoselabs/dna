# DevProfileTimeline

DevProfileTimeline shows one frame, thread by thread: a row for each thread, its work as blocks along time, and the frame's two targets as bands behind them.

You provide the `frame` (its rows and blocks), the `target` and `acceptable` frame rates, and the `categories` of work.

- It answers "what ran when, and on which thread". For which scope costs the most use `DevProfileStatistics`; for memory use `DevProfileMemoryBudgets`; for frame time over many frames use `DevGraph`.
- It is one of the three profile views. Each is its own row under Profile in `DevMenu`, and only one is open at a time.
- **It may fill the screen.** The profile views are the only Dev surfaces allowed the whole safe area, in `DevOverlay`'s `fill` slot, because a frame across many threads needs the width. The game stays visible through it; see the tier's rules on opacity.
- **A row is a thread.** The game's own thread is first, with the blocks a piece of work is inside stacked above it, outermost on top. Every other thread has one lane. The number at the right is how much of the frame that thread was running a block.
- **A gap is time in which that thread ran nothing.**
- **Two targets, three bands.** `target` is the frame rate the game aims for; `acceptable` is the slowest that is still all right. Time inside the target has the `frame-target` band, between the two `frame-acceptable`, past it `frame-slow`. Each band is named in words at its start. A line in `text` marks where the frame ended.
- The header says the frame's time in words against the targets: "within 60 FPS", "below 60 FPS" in `warning`, "below 30 FPS" in `error`.
- **Colour is the kind of work, not the block's name.** The kinds are the game's own words, given in `categories`: any text, such as "Physics" or "Ai". The game declares up to sixteen, in a fixed order; each keeps one of `block-1` to `block-16`. Everything else, and a seventeenth kind, is `block-other`. Use the first six for the kinds that matter most: they are the easiest to tell apart. A legend names them. No block is blue, because blue is the selection.
- **Colour is never the only way to tell.** A block wide enough shows its name; the selected block's name, time, thread and kind are written under the plot; "Show this kind" greys out every other name.
- **Selection is an `accent` outline.** Left and right step through a thread's blocks in time order; up and down move to the nearest block in time on the next thread. On the game's row, stepping visits the innermost blocks.
- **Zoom has three steps,** on one button: the whole frame; against the targets, from zero to just past the acceptable one, so frames can be compared; close up on the selected block.
- **Frames:** previous and next move through the recorded frames, keeping the same thread and time. "Slowest frame" jumps to the worst one recorded.
- A block is never drawn narrower than one pixel. Neighbours with the same name that are closer than a pixel are drawn as one.
- With more threads than fit, rows shrink to 10px, then the plot scrolls to keep the selected thread in view. The time axis and header never scroll away.
- Everything works with a d-pad, confirm, back, the two shoulder buttons and two face buttons. A mouse click selects a block.
- A thread that is not measured says so in its row, as the GPU does until it is timed.
- `notice` is one line under the header, for when the profile trap caught this frame: "Profile trap: frame 908 took 38.2 ms, below 30 FPS. The game is paused."
- `paused` shows "Paused" in the header whenever the game's clock is stopped.

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

export interface DevProfileTimelineRow {
  /** "Game", "Worker 3", "GPU". */
  label: string;
  /** `game` is the game's own thread: its blocks nest, one lane for each level. Every other row has one lane. */
  kind?: 'game' | 'worker' | 'gpu';
  /** Share of the frame this thread was running a block, 0 to 1. */
  busy?: number;
  /** Shown in place of blocks, such as "not timed yet". */
  note?: string;
}

export interface DevProfileTimelineBlock {
  /** Index into `rows`. */
  row: number;
  /** Nesting level on the game's row, 0 for the outermost. */
  depth?: number;
  name: string;
  /** 1 to 6: which kind of work, as an index into `categories`. Leave out for "Other". */
  category?: number;
  /** Milliseconds from the start of the frame. */
  start: number;
  /** Milliseconds. */
  length: number;
}

export interface DevProfileTimelineFrame {
  number: number;
  /** How long the frame took, in milliseconds. */
  ms: number;
  rows: DevProfileTimelineRow[];
  blocks: DevProfileTimelineBlock[];
}

export interface DevProfileTimelineProps {
  frame: DevProfileTimelineFrame;
  /** The frame rate the game aims for. Default 60. */
  target?: number;
  /** The slowest frame rate that is still acceptable. Default 30. */
  acceptable?: number;
  /** Up to sixteen kinds of work, in a fixed order. Each gets one block colour and a place in the legend. */
  categories?: string[];
  /** The game's clock is stopped. Shows "Paused" in the header. */
  paused?: boolean;
  /** Index into `frame.blocks`, or null. Leave out to let the timeline keep it. */
  selected?: number | null;
  defaultSelected?: number;
  onSelect?: (index: number) => void;
  /** `frame`: the whole frame. `target`: from zero to just past the acceptable target, so frames compare. `step`: close up on the selected block. */
  zoom?: 'frame' | 'target' | 'step';
  defaultZoom?: 'frame' | 'target' | 'step';
  onZoom?: (zoom: 'frame' | 'target' | 'step') => void;
  /** Grey out every block that is not the selected kind. */
  sameKind?: boolean;
  onSameKind?: (on: boolean) => void;
  /** Previous (-1) or next (1) recorded frame. */
  onFrame?: (delta: number) => void;
  /** Jump to the slowest recorded frame. */
  onSlowest?: () => void;
  /** Where this frame is among those recorded: "3 of 6". */
  position?: string;
  /** One line under the title, such as why the game paused. */
  notice?: React.ReactNode;
  /** Returns input to the game. */
  onBack?: () => void;
  onClose?: () => void;
  device?: DevDevice;
  /** This timeline has input focus. */
  focused?: boolean;
  autoFocus?: boolean;
  /** Fill the space the parent gives, as in the overlay's `fill` slot. Rows shrink to fit, then scroll. */
  fill?: boolean;
  /** Height of the plot in pixels at dev scale 1, when not filling. */
  height?: number;
  title?: string;
  hints?: DevHint[] | false;
  className?: string;
}
```

[See it working](../previews/DevProfileTimeline.html) (open the file in a browser).
