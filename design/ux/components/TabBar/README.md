TabBar switches between documents or views that share one dock area: Scene and Game, Console and Assets, open files.

You provide `tabs` (`id`, `label`, and optionally `dirty`, `closable`, `icon`), the `active` id, and `onChange`. You render the content of the active tab yourself, directly beneath the bar.

- The bar sits on `bg-viewport`; the active tab is `bg-panel` with an `accent` top marker so it joins the panel below it.
- Set `dirty` on a tab with unsaved changes. Give `onClose` to show close buttons; set `closable: false` on tabs that must stay (Scene).
- Use `trailing` for view options or counts that belong to the whole dock area.
- Inside a `DockLayout` tabs are draggable, to move a panel to another dock or float it.
- A tab can carry a `badge` (a `Badge`) for a count that needs attention, such as errors on Console.
- Left and Right arrow keys move between tabs.
- Keep labels to one or two words. More than about seven tabs needs a different pattern.
