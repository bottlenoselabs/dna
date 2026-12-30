# StudioDockLayout

StudioDockLayout arranges Studio's panels around the game view: a left, right and bottom dock, each a tabbed group, plus floating windows. People rearrange it by dragging tabs.

You provide `panels` (`id`, `title`, `content`, optional `icon` and `badge`), a `defaultLayout` (or a controlled `layout` with `onLayoutChange`), and the game view as children.

- A layout is `{ left, right, bottom, floating }`. Each dock is `{ tabs: [ids], active, size }`; `floating` is a list of `{ id, x, y, w, h }`.
- **Drag a tab** to move its panel. While dragging, four targets appear: Dock Left, Dock Right, Dock Bottom and Float. Dropping anywhere else leaves the panel where it was.
- **Every move also has a menu.** The "more" button at the right of each tab bar, and in each floating window's title bar, offers the same four destinations for the active panel. Dragging is never the only way.
- **Splitters** between a dock and the view resize it by dragging, or with the arrow keys when focused. Docks stay between 120 and 640 px.
- A dock with no panels disappears and gives its space to the view. `collapsed` hides a dock without emptying it, for a "Hide Sidebar" command.
- A floating panel is a `StudioWindow`: movable, resizable, collapsible. Its menu docks it again.
- Save the layout from `onLayoutChange` and restore it on launch. Offer "Reset Layout" in the Window menu.
- Panels are docked by default. Float only what is glanced at or used briefly.

## Props

```ts
export interface StudioDockLayoutProps {
  panels: DockPanel[];
  layout?: DockState;
  defaultLayout?: DockState;
  onLayoutChange?: (layout: DockState) => void;
  /** Hide a dock without emptying it. */
  collapsed?: { left?: boolean; right?: boolean; bottom?: boolean };
  className?: string;
  style?: React.CSSProperties;
  /** The game view. */
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioDockLayout.html) (open the file in a browser).
