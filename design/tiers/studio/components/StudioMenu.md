# StudioMenu

StudioMenu is a floating list of commands, toggles and submenus. `StudioMenuBar` and `StudioDropdown` open one for you; use it directly for context menus and "More" buttons.

You provide `items`, handle `onSelect(id)`, and own where and when it appears: render it in a fixed-position layer at the pointer or under its button, pass `autoFocus`, and close it from `onClose`, on select, and on an outside click.

- Write command labels in title-style capitalization with a verb first and no articles: "Duplicate", "Save As…", "Add Component…". End with an ellipsis when the command needs more input before it runs.
- Put the most used commands first. Separate groups with `{ separator: true }`, and keep related commands in one group even when some are rare.
- Dim a command that cannot run now with `disabled`; do not remove it. A submenu stays openable even when everything in it is disabled.
- Show state with `checked` ("Grid", "Loop"), or with one label that changes ("Hide Sidebar" / "Show Sidebar"). Do not list both states.
- Icons are optional. Within one group give every item an icon or none; never invent an icon for an item that has no clear one.
- One level of submenu, about five items at most. When a word repeats across three items ("Add Mesh Cube", "Add Mesh Sphere"), make it the submenu's label.
- Show the keyboard shortcut for every command that has one.
- The item under the pointer or arrow keys is highlighted with `accent`: it is what will run next. A checkmark, not a fill, shows what is already on.
- Up and Down move, Right opens a submenu, Left closes it, Enter runs, Escape closes.

## Props

```ts
export interface StudioMenuProps {
  items: MenuItem[];
  onSelect?: (id: string, item: MenuItem) => void;
  /** Called on Escape. The parent closes the menu and restores focus. */
  onClose?: () => void;
  /** Focus the first item on mount. Set it when the menu opens from a click or key press. */
  autoFocus?: boolean;
  /** Accessible name. */
  label?: string;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioMenu.html) (open the file in a browser).
