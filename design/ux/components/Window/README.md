Window is a floating panel drawn over the running game: stats, tweak panels, the assistant. It is how the editor appears in game when it is not docked.

You provide a `title`, the content as children, and a positioned ancestor that covers the game view. Give it a `width`, and a `height` if its content scrolls.

- Drag the title bar to move it. With the bar focused, arrow keys move it by 8px, Shift by 32px. The chevron or a double-click on the bar collapses it to its title.
- `resizable` adds a grip at the bottom-right corner. Drag it, or focus it and use the arrow keys. A window never shrinks below 160 by 80.
- Give `onClose` to show a close button. A closed window can always be reopened from the Window or View menu.
- Windows are opaque `bg-panel` with a `border-strong` edge and `shadow-float`, so they stay legible over any frame of the game. Do not make them translucent.
- Titles are one to three words in sentence case and are not uppercased, which tells a window from a docked `Panel`.
- `tag` shows a short state after the title: "Paused", "Read only".
- Keep windows small and few. Anything used all the time belongs in a docked `Panel`.
