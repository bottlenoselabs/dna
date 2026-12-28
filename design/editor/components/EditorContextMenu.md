# EditorContextMenu

EditorContextMenu wraps any content and opens a `EditorMenu` at the pointer on right-click.

You provide `items` (as for `EditorMenu`), handle `onSelect(id)`, and wrap the rows or area the commands act on.

- It holds a small number of the commands most relevant to the thing clicked. Every command in it also exists in the menu bar.
- Select the row that was right-clicked before showing the menu, so the commands act on what people see highlighted.
- Shift+F10 or the Menu key opens it for the focused row.
- Item rules are in the `EditorMenu` guidelines.

## Props

```ts
export interface EditorContextMenuProps {
  items: MenuItem[];
  onSelect?: (id: string, item: MenuItem) => void;
  label?: string;
  /** The rows or area the commands act on. */
  children?: React.ReactNode;
}
```

See it working: `previews/EditorContextMenu.html`.
