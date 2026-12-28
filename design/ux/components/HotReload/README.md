HotReload is the one place in the editor that says what hot reload is doing. It sits in the status bar, shows a single line, and opens a popover with the switch, anything waiting, and what reloaded recently.

You provide `on` with `onToggle`, the counts `busy`, `waiting` and `failing`, the latest success as `last`, and `events` newest first. Optional: `watching`, `onReloadNow`, and `onShow` for failed events.

- It lives in the status bar, left of the spacer, and nowhere else. One editor has one.
- The line shows the most important thing only, in this order: a failure, work in progress, changes waiting, the latest success, then plain "Hot reload on" or "Hot reload off".
- A success shows for 5 seconds ("Reloaded T_Wood · 0.4 s") and then goes back to "Hot reload on". A failure stays until the asset reloads cleanly.
- Every state has an icon and words. Colour follows the usual meanings: `success` for on and reloaded, `warning` for waiting, `error` for failed.
- The popover holds the switch as a `Checkbox`, "Reload now" for anything waiting, the last 8 events with how long each took, and what is being watched.
- "Show" on a failed event takes the person to the error. It does not open by itself.
- It never opens on its own, never moves focus, and never shows a dialog. See the Hot reload rules in the brand book.
- The spinner while reloading is the only thing that moves.
