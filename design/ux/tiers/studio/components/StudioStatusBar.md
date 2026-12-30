# StudioStatusBar

StudioStatusBar is the single line along the bottom of the Studio window. It says what is open, what Studio is doing right now, and whether anything is wrong.

You provide items for `leading` (left) and `trailing` (right), each a `StudioStatusBar.Item` or a small status component.

- One Studio window has one status bar, always visible, 24px tall.
- **Left: what is open and what is happening.** The open scene or document, whether it has unsaved changes, then anything in progress: a `StudioProgressBar` with `inline`, the `StudioHotReload` control, "Recording", "Paused".
- **Right: is anything wrong, then the connection, then one live number.** Counts of errors and warnings, "Connected to device", the frame rate. The right side never scrolls away; the left side shrinks first.
- **It reports; it does not ask.** Nothing here needs an answer. Anything that does is a `StudioNotice` or a `StudioDialog`.
- **A status colour always has words and an icon:** "1 error", "2 warnings", "Connected". Set `status` on the item; never colour the whole bar.
- **A count is a button** (`onClick`) that opens the place with the detail: errors and warnings open Diagnostics. Plain facts are not buttons.
- An item is a few words. Use plain ones: "Unsaved changes", not "Dirty". Numbers that change are `mono` so they do not jiggle.
- Something that finished does not stay. Progress disappears when done; a failure stays until it is fixed.
- No toasts, and nothing animates except a progress bar. The status bar is where people look to find out, not something that calls for attention.
- It is not a toolbar: no tools, no primary button, no menus beyond the popover a status control opens.

## Props

```ts
export interface StudioStatusBarProps {
  /** Left: what is open and what Studio is doing now. Shrinks first when space is short. */
  leading?: React.ReactNode;
  /** Right: counts of problems, the connection, then a live number. Always visible. */
  trailing?: React.ReactNode;
  label?: string;
  className?: string;
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioStatusBar.html) (open the file in a browser).
