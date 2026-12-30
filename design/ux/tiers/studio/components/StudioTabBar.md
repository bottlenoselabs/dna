# StudioTabBar

StudioTabBar switches between documents or views that share one dock area: Scene and Game, Console and Assets, open files.

You provide `tabs` (`id`, `label`, and optionally `dirty`, `closable`, `icon`), the `active` id, and `onChange`. You render the content of the active tab yourself, directly beneath the bar.

- The bar sits on `bg-viewport`; the active tab is `bg-panel` with an `accent` top marker so it joins the panel below it.
- Set `dirty` on a tab with unsaved changes. Give `onClose` to show close buttons; set `closable: false` on tabs that must stay (Scene).
- Use `trailing` for view options or counts that belong to the whole dock area.
- Inside a `StudioDockLayout` tabs are draggable, to move a panel to another dock or float it.
- A tab can carry a `badge` (a `StudioBadge`) for a count that needs attention, such as errors on Console.
- Left and Right arrow keys move between tabs.
- Keep labels to one or two words. More than about seven tabs needs a different pattern.

## Props

```ts
export interface StudioTabBarProps {
  tabs: Tab[];
  /** The id of the selected tab. */
  active: string;
  onChange?: (id: string) => void;
  /** Give this to show a close button on each tab. */
  onClose?: (id: string) => void;
  /** Accessible name of the tab list. */
  label?: string;
  /** Content at the right end of the bar (view options, counts). */
  trailing?: React.ReactNode;
  className?: string;
}
```

[See it working](../previews/StudioTabBar.html) (open the file in a browser).
