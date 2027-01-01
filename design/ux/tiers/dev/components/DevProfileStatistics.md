# DevProfileStatistics

DevProfileStatistics is a table of scopes: how long each took, its share of the frame and of its parent, its slowest frame, and how often it ran.

You provide `scopes`, parents before their children, and a `note` saying what the numbers cover.

- It answers "which scope costs the most". For when a scope ran, and on which thread, use `DevProfileTimeHistory`.
- It is one of the three profile views. Each is its own row under Profile in `DevMenu`, and only one is open at a time. It may fill the screen, in `DevOverlay`'s `fill` slot.
- Back closes the view and opens the debug menu on Profile, with this view's row focused. `` ` ``, or the chord on a controller, closes it and gives input back to the game. While it is open it always has the focus.
- A row is a scope, with its children indented under it. The columns are milliseconds, share of the frame, share of its parent, the slowest frame in the period ("Spike"), and calls in a frame.
- Always say what the numbers cover in `note`: "Average of the last 30 frames."
- Up and down move. The selected row is an `accent` fill, and a line under the table repeats it in words.
- Confirm calls `onShowInTimeHistory`: open `DevProfileTimeHistory` on that scope's longest block.
- A scope has the colour of its kind, with the same `categories` in the same order as the time history. A legend names them.
- Numbers are mono and right-aligned, with a fixed number of decimals.
- `paused` shows "Paused" in the header whenever the game's clock is stopped.
- `onCapture` saves these numbers to a file for DNA Studio, with C or the View button, as in every profile view.

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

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
```

[See it working](../previews/DevProfileStatistics.html) (open the file in a browser).
