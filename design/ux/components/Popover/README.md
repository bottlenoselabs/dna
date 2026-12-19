Popover is a small floating panel attached to the button that opens it, for a handful of related settings that do not deserve a window: snapping, gizmo options, filters.

You provide the `trigger` (a Button) and the content as children, with an optional `title`.

- It does not block the rest of the editor. Clicking outside or pressing Escape closes it; there is no Cancel or Done.
- Changes apply at once. If the content needs confirming, it is a `Dialog`.
- Keep it to about six controls. More than that is a `Window`, which people can move and keep open.
- It opens under its trigger and stays on screen. Focus moves into it and returns to the trigger when it closes.
- Do not open a popover from inside a popover.
