# GameDialog

GameDialog asks the player to confirm before something is lost, or to make a choice the game cannot make for them.

You provide a `title` that is a full question, one sentence of body text, the `confirm` label, and handle `onConfirm` and `onCancel`. Set `danger` when progress or data will be lost.

- Use it for leaving a game in progress, overwriting or deleting a save, and keeping a display change. Not for news, tips or errors the player can do nothing about.
- The title is the question: "Quit to the title screen?" The body says exactly what is lost: "Progress since the last checkpoint, 4 minutes ago, will be lost."
- The safe choice is on the left and has focus when the dialog opens. A player who presses confirm by reflex loses nothing.
- The confirm label is a verb naming the action: "Quit", "Delete", "Overwrite". Never "OK" or "Yes".
- `danger` puts the confirm label in `error`. It is still only a label colour; the button is never filled.
- Back always cancels.
- Pass it to `GameScreen` as `overlay`. The menu underneath stays where it was and gets focus back when the dialog closes.

## Props

```ts
export interface GameDialogProps {
  /** A question, in full: "Quit to the title screen?" */
  title: string;
  /** What will be lost, in one sentence. */
  children?: React.ReactNode;
  /** The safe choice. On the left, and focused when the dialog opens. Default "Cancel". */
  cancel?: string;
  /** A verb that names the action: "Quit". */
  confirm?: string;
  /** Destructive: confirm label in `error`. */
  danger?: boolean;
  onConfirm?: () => void;
  onCancel?: () => void;
  device?: GameDevice;
}
```

[See it working](../previews/GameDialog.html) (open the file in a browser).
