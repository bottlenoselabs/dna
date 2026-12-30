# DevWindow

DevWindow is a small titled window drawn over the running game: the profiler, a log, a list of toggles.

You provide a `title` and the content as children.

- Open one on purpose, from the debug menu, and close it when done. Passive readouts (`DevStat`, `DevGraph`) do not need a window.
- Place it in a corner of `DevOverlay`, never over the centre of the screen.
- At most one window has input focus. Set `focused` on it: it gets the `accent` outline, and every button goes to it. Unfocused windows keep updating but ignore input.
- On a controller, the `next` button moves focus to the next window and `back` returns input to the game. It cannot be dragged; it stays in its corner.
- With a mouse, the close button works. Nothing else needs a pointer.
- Titles are sentence case and name the content: "Profiler", "Log". `meta` holds a short mono fact such as the frame number.
- It has a `border-strong` edge and no shadow. Its surface follows the overlay's opacity; its text does not.
- This is a Dev-tier component. For windows in the desktop app use `StudioWindow`.

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

export interface DevWindowProps {
  title: string;
  /** Short mono text at the right of the title bar, such as a frame number. */
  meta?: string;
  /** This window has input focus: draws the accent outline. At most one window is focused. */
  focused?: boolean;
  onClose?: () => void;
  /** Width in pixels at dev scale 1. */
  width?: number;
  children?: React.ReactNode;
  className?: string;
}
```

[See it working](../previews/DevWindow.html) (open the file in a browser).
