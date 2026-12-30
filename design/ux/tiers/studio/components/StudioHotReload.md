# StudioHotReload

StudioHotReload is the one place in Studio that says what hot reload is doing. It sits in the status bar, shows a single line, and opens a popover with the switch, anything waiting, and what reloaded recently.

You provide `on` with `onToggle`, the counts `busy`, `waiting` and `failing`, the latest success as `last`, and `events` newest first. Optional: `watching`, `onReloadNow`, and `onShow` for failed events.

- It lives in the left side of the `StudioStatusBar`, and nowhere else. One Studio window has one.
- The line shows the most important thing only, in this order: a failure, work in progress, changes waiting, the latest success, then plain "Hot reload on" or "Hot reload off".
- A success shows for 5 seconds ("Reloaded T_Wood · 0.4 s") and then goes back to "Hot reload on". A failure stays until the asset reloads cleanly.
- Every state has an icon and words. Colour follows the usual meanings: `success` for on and reloaded, `warning` for waiting, `error` for failed.
- The popover holds the switch as a `StudioCheckbox`, "Reload now" for anything waiting, the last 8 events with how long each took, and what is being watched.
- "Show" on a failed event takes the person to the error. It does not open by itself.
- It never opens on its own, never moves focus, and never shows a dialog. See the Hot reload rules in the brand book.
- The spinner while reloading is the only thing that moves.

## Props

```ts
export interface HotReloadEvent {
  id: string | number;
  /** Clock time, "19:06:02". */
  time: string;
  /** The asset's name as the Assets panel shows it. */
  asset: string;
  result: 'reloaded' | 'failed' | 'reloading' | 'waiting' | 'restart';
  /** How long the cook and swap took, in ms. */
  ms?: number;
  /** Why it failed, in a few words: "Line 48: unknown symbol". */
  error?: string;
}

export interface StudioHotReloadProps {
  /** Whether changed raw files are cooked and swapped in as they change. */
  on: boolean;
  onToggle?: (on: boolean) => void;
  /** Assets being cooked or swapped right now. */
  busy?: number;
  /** Changed assets that have not been swapped in: hot reload is off, or they cannot swap while the game runs. */
  waiting?: number;
  /** Assets whose latest reload failed and are still running their last good version. */
  failing?: number;
  /** The most recent success. Shown in the status bar for `flashMs`, then the control goes back to "Hot reload on". */
  last?: { id?: string | number; asset: string; time?: string; ms?: number } | null;
  /** How long `last` stays in the status bar, in ms. Default 5000. */
  flashMs?: number;
  /** Newest first. The popover shows the first `max` (default 8). */
  events?: HotReloadEvent[];
  max?: number;
  /** What is being watched, as a phrase: "214 files in Raw/". */
  watching?: string;
  /** Swap in everything that is waiting. */
  onReloadNow?: () => void;
  /** "Show" on a failed event: take the person to the error. */
  onShow?: (event: HotReloadEvent) => void;
  width?: number;
}
```

[See it working](../previews/StudioHotReload.html) (open the file in a browser).
