# DevProfileMemoryHistory

DevProfileMemoryHistory shows the game's memory from its start until now: a stack of areas, one for each allocator, with a mark where each snapshot was taken.

You provide `samples` over time, the `allocators` they are for, the `budget`, and the `snapshots` taken so far.

- It answers "is memory growing, and since when". For each allocator against its budget right now use `DevProfileMemoryBudgets`.
- It is one of the profile views. Each is its own row under Profile in `DevMenu`, and only one is open at a time. It may fill the screen, in `DevOverlay`'s `fill` slot.
- Back closes the view and opens the debug menu on Profile, with this view's row focused. `` ` ``, or the chord on a controller, closes it and gives input back to the game. While it is open it always has the focus.
- **It records and captures; it does not analyse.** "Take snapshot" saves what is in memory at that moment to a file. Comparing snapshots is done later, in DNA Studio, with `StudioMemorySnapshots`.
- **An area is an allocator,** in the game's own words, such as "Entities". The first is at the bottom. Allocators take the block colours in their fixed order, and the first six are the easiest to tell apart. Past sixteen, the rest share `block-other`.
- **Colour is never the only way to tell.** The list on the right names each allocator in the stack's order, top first, with its bytes at the cursor.
- The dashed line is the budget. From 90% of it the header's number is `warning` and says "nearly full"; past it, `error` and "over budget".
- **The cursor is an `accent` line.** Left and right move it in time, and the list and the line under the plot follow. At the right edge it is "Now" and stays there as time passes.
- The shoulder buttons jump to the previous and next snapshot.
- **Zoom has two steps,** on one button: the whole run, and the last minute.
- **Start over clears the history and its marks,** and records again from now, for a clean run of one thing, such as a level loading. It asks first, in red text: the button is pressed twice, and any other button keeps the history. Snapshots already saved are kept.
- After a snapshot, say so in `notice` in plain words: "Snapshot 3 saved. Open it in DNA Studio."
- Sample once a second. More adds nothing a person can see.
- `paused` shows "Paused" in the header whenever the game's clock is stopped.

| Keyboard | Controller | Hint |
|---|---|---|
| Left, right | D-pad | Move in time |
| [ ] | Shoulder buttons | Snapshot |
| C | View | Take snapshot |
| Z | X | Zoom, with the step's name |
| R | Y | Start over; then "Press again to start over" |
| P | Menu | Pause, or Resume while paused |
| Esc | Back | Back: closes the view and opens the debug menu on Profile, on this view's row |
| `` ` `` | The chord that opens the debug menu | Close: closes the view and gives input back to the game |

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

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
```

[See it working](../previews/DevProfileMemoryHistory.html) (open the file in a browser).
