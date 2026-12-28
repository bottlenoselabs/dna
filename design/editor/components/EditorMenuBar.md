# EditorMenuBar

EditorMenuBar is the row of menu titles at the top of the editor window. It holds every command the editor has.

You provide `menus` (`id`, one-word `label`, `items` as for `EditorMenu`) and handle `onSelect(id)`.

- Every toolbar button and every panel action also appears here; the menu bar is the complete list, the toolbar is the short list.
- Order the menus File, Edit, then the editor's own (Object, View, Playback), then Window and Help.
- A menu stays openable even when every item in it is disabled.
- Click opens a menu; while one is open, moving across the titles switches menus. Left and Right arrows do the same.
- Item rules are in the `EditorMenu` guidelines.

## Props

```ts
export interface EditorMenuBarProps {
  menus: MenuBarMenu[];
  onSelect?: (id: string, item: MenuItem) => void;
  /** Open this menu on mount. For previews and screenshots only. */
  defaultOpen?: string;
  label?: string;
  className?: string;
}
```

See it working: `previews/EditorMenuBar.html`.
