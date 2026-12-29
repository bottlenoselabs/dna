# StudioDialog

StudioDialog is a modal window that stops everything until it is answered: a confirmation before something that cannot be undone, or a short form.

You provide `open`, a `title`, the message as children, the buttons as `actions`, and `onClose`.

- Use it rarely. Never to report something that needs no decision; put that in the console or status bar. Never to confirm an everyday action people can undo.
- The title is the question in plain words: "Delete 3 objects and their children?". The body adds what will happen and whether it can be undone.
- Buttons name the action: "Delete objects" and "Cancel", never "Yes", "No" or "OK".
- Order: Cancel on the left, the action on the right. The action people are most likely to choose is always rightmost.
- A safe action is `primary`, and Enter chooses it.
- A destructive action is a `danger` Button, with its label in `error`, and is never `primary`. A destructive dialog has no default button, so Enter does nothing and people have to read before they choose. Cancel is always there and is never the default.
- If the dialog only confirms something people just asked for on purpose and can undo, do not show it at all.
- Set `alert` when it warns about loss, so assistive tech announces it at once.
- Escape and Cancel do the same thing. Focus starts on the `primary` button if there is one, otherwise on the dialog itself, and returns to where it was when the dialog closes.

## Props

```ts
export interface StudioDialogProps {
  open: boolean;
  /** The question, in plain words. */
  title: string;
  /** Buttons, Cancel first, the action last. Each names its action. A safe action is `primary`; a destructive one is `danger` and never `primary`. */
  actions?: React.ReactNode;
  /** Called on Escape. Close the dialog and treat it as Cancel. */
  onClose?: () => void;
  /** Warns about loss; announced at once by assistive tech. */
  alert?: boolean;
  /** Clicking outside also closes. Only for dialogs with nothing to lose. */
  dismissable?: boolean;
  /** Width in px. Default 360. */
  width?: number;
  className?: string;
  /** What will happen, and whether it can be undone. */
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioDialog.html) (open the file in a browser).
