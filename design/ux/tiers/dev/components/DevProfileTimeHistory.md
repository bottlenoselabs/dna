# DevProfileTimeHistory

DevProfileTimeHistory shows one frame: a row for each of its four stages, a row for each thread with its work as blocks along time, and the frame's two targets as bands behind them. The frames around it are drawn in gray.

You provide the `frame` (its stages, rows and blocks), the `target` and `acceptable` frame rates, and the `categories` of work.

- It answers "what ran when, and on which thread". For which scope costs the most use `DevProfileStatistics`; for memory use `DevProfileMemoryBudgets`; for frame time over many frames use `DevGraph`.
- **It is called "Time history" on screen,** in its title and in its row under Profile.
- **It shows the frames the game has kept,** one at a time with its neighbours in gray. The game keeps only a few, 16 today, because each takes memory. `position` says which one is showing: "3 of 16". To keep more, capture them.
- It is one of the three profile views. Each is its own row under Profile in `DevMenu`, and only one is open at a time.
- Back closes the view and opens the debug menu on Profile, with this view's row focused. `` ` ``, or the chord on a controller, closes it and gives input back to the game. While it is open it always has the focus.
- **It may fill the screen.** The profile views are the only Dev surfaces allowed the whole safe area, in `DevOverlay`'s `fill` slot, because a frame across many threads needs the width. The game stays visible through it; see the tier's rules on opacity.
- **Four stage rows are first: Input, Update, Draw and GPU.** The GPU runs a frame's commands after the frame has ended on the game's thread, so a frame's stages are spread over more time than the frame.
- **Then a row for each thread.** The game's own thread is first, with the blocks a piece of work is inside stacked above it, outermost on top. Every other thread has one lane. The number at the right is how much of the frame that thread was running a block.
- **A gap is time in which that thread ran nothing.**
- **Two targets, three bands.** `target` is the frame rate the game aims for; `acceptable` is the slowest that is still all right. Time inside the target has the `frame-target` band, between the two `frame-acceptable`, past it `frame-slow`. Each band is named in words at its start. A line in `text` marks where the frame ended.
- The header says the frame's time in words against the targets: "within 60 FPS", "below 60 FPS" in `warning`, "below 30 FPS" in `error`.
- **Colour is the kind of work, not the block's name.** The kinds are the game's own words, given in `categories`: any text, such as "Physics" or "Ai". The game declares up to sixteen, in a fixed order; each keeps one of `block-1` to `block-16`. Everything else, and a seventeenth kind, is `block-other`. Use the first six for the kinds that matter most: they are the easiest to tell apart. A legend names them. No block is blue, because blue is the selection.
- **Colour is never the only way to tell.** A block wide enough shows its name; the selected block's name, time, thread and kind are written under the plot; "Show this name" grays out every block with another name.
- **Selection is an `accent` outline,** on a block or a stage. Left and right step through a thread's blocks in time order; up and down move to the nearest block in time on the next thread. On the game's row, stepping visits the innermost blocks.
- **Zoom has three steps,** on one button. "Whole frame" goes from the frame's start until the GPU is done with it, or to the frame's end if that is later, with 2% of room after it. "Against the targets" goes from zero to just past the acceptable one, so frames can be compared, and is never narrower than the whole frame. "Close up" is on the selection, and is never wider than the whole frame.
- A white line marks where the frame ended on the game's thread. The time in the header is the frame's, without the GPU's time after it.
- **Frames:** previous and next move through the recorded frames, keeping the same thread and time. "Slowest frame" jumps to the worst one recorded.
- A block is never drawn narrower than one pixel. Neighbours with the same name that are closer than a pixel are drawn as one.
- **With more threads than fit,** the stage rows, the game's thread and the time axis stay in place. The other rows shrink to 10px, with their names at 9px, then scroll to keep the selected thread in view, and the top left of the plot says which are showing: "9 to 24 of 32". No thread is hidden for good.
- Everything works with a d-pad, confirm, back, the two shoulder buttons, two face buttons and the Menu button. A mouse click selects a block or a stage.
- A thread that is not measured says so in its row, with `note`.
- `notice` is one line under the header. With `noticeStatus` `error` it is for when the profile trap caught this frame: "Profile trap: frame 908 took 38.2 ms, below 30 FPS. The game is paused."
- `paused` shows "Paused" in the header whenever the game's clock is stopped.
- **Capture.** `onCapture` saves the recorded frames to a file, to be read later in DNA Studio. The key is C, or View on a controller, in every profile view. Say that it was saved in `notice`.

**Stage rows**

| Part | Value |
|---|---|
| Height of a stage's row | 14px |
| Height of a block | 13px |
| Room above the first row and below the last | 3px each, so 62px for all four |
| Name on the left | Like a thread's name: `text-muted`, or `text` when something in its row is selected |
| Number on the right | The stage's share of the frame's time. Input has none |
| Line | One `divider` line above the four rows, none between them |

| Block | Looks |
|---|---|
| A stage of the shown frame | Filled with `text`. Its words are `on-accent` |
| A stage of another frame | Filled with `border-strong` at 55%, the gray that blocks with other names get. Its words are `text` |
| A wait | A 1px outline without a fill, in the colour that its frame's blocks have. Its words are `text` |

- **Words are in `block-label`,** and the longest that fits is used:
  - the shown frame: "Frame 104, 8.81 ms", then "Frame 104", then "104", then nothing
  - another frame: "Frame 105", then "105", then nothing
  - a wait: "Wait for the GPU" or "Wait for the screen", then "Wait", then nothing. In the shown frame its time comes after the long form, if it fits.
- **Waits are in the Update row, before the update.** A wait shorter than 50 µs isn't drawn.
- **Stages don't use the block colours.** Those are for the kinds of work.
- When no recorded frame has a GPU time, the GPU's row says "not timed".

**Other frames**

- The two frames before the shown one and the two after it are drawn too, when they were recorded.
- In the stage rows, blocks of two frames can overlap. The shown frame's block is always whole, and the other frame's block is cut where they meet.
- In the threads' rows, the next two frames' blocks are gray, without names, and only to the right of the white line. Earlier frames' blocks aren't drawn there.
- Other frames' stages and blocks can't be selected.
- Show the newest frame that the GPU is done with, not the newest one.

**Selecting a stage**

- Up from the game's thread goes to GPU, then Draw, Update and Input. Down goes back.
- Left and right in the Update row go between the waits and the update.
- "Show this name" doesn't apply to a stage, so its hint is hidden. The hint shows only while a block is selected.

**The two lines under the plot**

- With nothing selected: "From input to finished image: 14.8 ms to 22.8 ms", then "No block selected. Move with the arrow keys to choose one." The first number is for a key pressed just before the update began, the second for one pressed when Input opened. The first line is left out when Input or the GPU wasn't timed.
- With a block selected: its name, time, start, thread and kind, then what it is inside and how many blocks have its name.
- With a stage selected: its name and time, then what it is:

| Stage | Second line |
|---|---|
| Input | What a player pressed in this time is in this frame. |
| Wait for the GPU | Until the GPU was done with an earlier frame. |
| Wait for the screen | Until it was time for another image. |
| Update | The game's systems and its Ui. |
| Draw | Writes the commands for the GPU. |
| GPU | Runs the commands of the frame. |

**Keys**

| Keyboard | Controller | Hint |
|---|---|---|
| Arrows | D-pad | Move |
| Enter | Confirm | Show this name, or Show all names |
| [ ] | Shoulder buttons | Frame |
| Z | X | Zoom, with the step's name |
| S | Y | Slowest frame |
| C | View | Capture |
| P | Menu | Pause, or Resume while paused. Hidden for a player who can't pause |
| Esc | Back | Back: closes the view and opens the debug menu on Profile, on this view's row |
| `` ` `` | The chord that opens the debug menu | Close: closes the view and gives input back to the game |

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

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
```

[See it working](../previews/DevProfileTimeHistory.html) (open the file in a browser).
