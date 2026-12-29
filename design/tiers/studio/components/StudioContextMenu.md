# StudioContextMenu

StudioContextMenu wraps any content and opens a `StudioMenu` at the pointer on right-click.

You provide `items` (as for `StudioMenu`), handle `onSelect(id)`, and wrap the rows or area the commands act on.

- It holds a small number of the commands most relevant to the thing clicked. Every command in it also exists in the menu bar.
- Select the row that was right-clicked before showing the menu, so the commands act on what people see highlighted.
- Shift+F10 or the Menu key opens it for the focused row.
- Item rules are in the `StudioMenu` guidelines.

## Props

```ts
export interface StudioContextMenuProps {
  items: MenuItem[];
  onSelect?: (id: string, item: MenuItem) => void;
  label?: string;
  /** The rows or area the commands act on. */
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioContextMenu.html) (open the file in a browser).
