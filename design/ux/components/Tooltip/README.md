Tooltip shows a short name for a control, and its shortcut, after the pointer rests on it or it takes keyboard focus.

You provide `text`, optionally `shortcut`, and wrap exactly one control.

- Every icon-only Button gets one. The text is the command's name as it appears in the menu bar: "Move", "Step Forward".
- A brief phrase only: what the control does, never how to use it or why. No full stops.
- Change the text with the control's state: "Hide sidebar" when shown, "Show sidebar" when hidden.
- It appears after half a second on hover and at once on focus, and never holds anything interactive.
- The control still needs its own `aria-label`; the tooltip does not replace it.
