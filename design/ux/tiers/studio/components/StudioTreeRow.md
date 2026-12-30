# StudioTreeRow

StudioTreeRow is one 24px row of a tree: a scene object, an asset, a folder.

You provide the `label` and `depth`, and you own the tree: which rows are visible, which is selected, which are expanded. Wrap the rows in an element with `role="tree"`.

- Pass `expanded` as `true` or `false` for a branch; leave it undefined for a leaf. Handle `onToggle` and `onSelect`.
- A selected row fills with `toggle-on` and its text becomes `on-toggle`, the same as every other selected thing.
- `muted` dims inactive or hidden objects. Do not use it for disabled commands.
- `icon` is a `StudioIcon` for the object or file type (`mesh`, `light`, `camera`, `folder`). `trailing` holds a count or a small toggle, set in mono.
- `drag` (`type`, `data`, `label`) makes the row draggable. `accept` and `onDrop(data, where)` let things be dropped on it: `where` is `before`, `inside` or `after`, shown as a line above or below the row or an outline around it. Set `dropInside={false}` on leaves. Offer "Move To…" in the row's context menu as the keyboard path.
- Enter or Space selects. Right arrow expands, Left arrow collapses.

## Props

```ts
export interface StudioTreeRowProps {
  label: React.ReactNode;
  /** Nesting level, from 0. Each level indents by `space-4`. */
  depth?: number;
  /** `true` or `false` makes the row a branch with a chevron; leave undefined for a leaf. */
  expanded?: boolean;
  selected?: boolean;
  /** Dim the row: inactive or hidden objects. */
  muted?: boolean;
  /** An `Icon` for the object or file type, before the label. */
  icon?: React.ReactNode;
  /** Right-aligned content: a count, a visibility toggle. */
  trailing?: React.ReactNode;
  /** Make the row draggable. */
  drag?: DragPayload;
  /** Types that can be dropped on this row. */
  accept?: string[];
  /** Called with the dropped data and where it landed. */
  onDrop?: (data: any, where: 'before' | 'inside' | 'after', type: string) => void;
  /** Set false on leaves, so drops are only before or after. */
  dropInside?: boolean;
  tabIndex?: number;
  onSelect?: (e: React.SyntheticEvent) => void;
  onToggle?: () => void;
  className?: string;
}
```

[See it working](../previews/StudioTreeRow.html) (open the file in a browser).
