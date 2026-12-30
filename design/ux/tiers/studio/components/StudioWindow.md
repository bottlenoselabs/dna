# StudioWindow

StudioWindow is a floating panel over the Studio workspace: a tweak panel, the assistant, a reference image. For a window drawn inside the running game, use `DevWindow`.

You provide a `title`, the content as children, and a positioned ancestor that covers the game view. Give it a `width`, and a `height` if its content scrolls.

- Drag the title bar to move it. With the bar focused, arrow keys move it by 8px, Shift by 32px. The chevron or a double-click on the bar collapses it to its title.
- `resizable` adds a grip at the bottom-right corner. Drag it, or focus it and use the arrow keys. A window never shrinks below 160 by 80.
- Give `onClose` to show a close button. A closed window can always be reopened from the Window or View menu.
- Windows are opaque `bg-panel` with a `border-strong` edge and `shadow-float`, so they stay legible over any frame of the game. Do not make them translucent.
- Titles are one to three words in sentence case and are not uppercased, which tells a window from a docked `StudioPanel`.
- `tag` shows a short state after the title: "Paused", "Read only".
- `footer` stays at the bottom while the content scrolls. Use it for the box someone types in, or for the window's one row of buttons. In code this is sometimes called a window footer; it is this prop, not a separate component.
- Keep windows small and few. Anything used all the time belongs in a docked `StudioPanel`.

## Props

```ts
export interface StudioWindowProps {
  /** One to three words, sentence case. */
  title: React.ReactNode;
  icon?: React.ReactNode;
  /** A short state mark after the title: "Paused", "Read only". */
  tag?: string;
  /** Extra controls in the title bar. */
  actions?: React.ReactNode;
  /** Top-left corner inside the positioned ancestor. Default 16, 16. */
  defaultPosition?: { x: number; y: number };
  /** Default 280. */
  width?: number;
  height?: number;
  /** Show a resize grip at the bottom-right corner. */
  resizable?: boolean;
  /** Default true. */
  collapsible?: boolean;
  defaultCollapsed?: boolean;
  /** Give this to show a close button. */
  onClose?: () => void;
  /** Inset the body by `space-3`. */
  padded?: boolean;
  /** Stays at the bottom while the content scrolls: a message box, or the window's buttons. */
  footer?: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioWindow.html) (open the file in a browser).
