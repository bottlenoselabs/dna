# DevProfileMemoryBudgets

DevProfileMemoryBudgets is a table of allocators: how much memory each uses against its budget, its peak, and what it allocated in one frame.

You provide `allocators`, each with a `label`, `used` and a `budget`, in bytes.

- It answers "which allocator is close to its budget". For one number at a glance use a `DevStat` with `of`.
- It is one of the three profile views. Each is its own row under Profile in `DevMenu`, and only one is open at a time. It may fill the screen, in `DevOverlay`'s `fill` slot.
- Back closes the view and opens the debug menu on Profile, with this view's row focused. `` ` ``, or the chord on a controller, closes it and gives input back to the game. While it is open it always has the focus.
- A row is an allocator, in the game's own words: "Frame stack", "Entities". The columns are bytes used, the budget, the peak, and the count and size of what was allocated in this frame.
- The bar is used against budget, and the tick is the peak. At 90% of its budget a row is `warning` and says "nearly full"; past it, `error` and "over budget". Colour is never the only sign.
- Up and down move. The selected row is an `accent` fill, and a line under the table repeats it in words.
- Give `frame`, `position` and `onFrame` to step through recorded frames, so a frame that allocated can be found.
- Sizes are in B, KB, MB or GB, by 1024.
- `paused` shows "Paused" in the header whenever the game's clock is stopped.
- `onCapture` saves a memory snapshot for DNA Studio, with C or the View button, as in every profile view. For memory over time use `DevProfileMemoryHistory`.

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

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
```

[See it working](../previews/DevProfileMemoryBudgets.html) (open the file in a browser).
