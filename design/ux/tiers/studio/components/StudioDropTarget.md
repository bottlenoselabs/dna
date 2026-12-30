# StudioDropTarget

StudioDropTarget marks a place where a dragged item can land, and DragSource makes something draggable. Together they carry assets, objects and values between panels.

You wrap the thing to drag in `StudioDragSource` with a `type`, the `data` to hand over and a short `label`. You wrap the place to drop in `StudioDropTarget` with the types it will `accept` and `onDrop(data, type)`.

- **Types decide what lights up.** A target reacts only to a type it accepts: it gets a dashed `accent` outline while a matching item is over it, and does nothing for anything else. Use plain nouns: `asset`, `object`, `material`.
- The drag image is a small chip with the `label`, so people can see what they are holding.
- `overLabel` covers the target with a few words saying what a drop will do: "Assign material", "Move here".
- **Every drop has another way.** Dragging needs a pointer, so the same result must be reachable without it: a picker (`StudioAutocomplete`), a menu command ("Move To…"), or cut and paste.
- A drop is one undo step, and reports what happened where it landed, not in a dialog.
- Several components already speak this: `StudioTreeRow` (`drag`, `accept`, `onDrop` with before, inside or after), `StudioTable` (`rowDrag`), `StudioAutocomplete` (`dropType`), `StudioAssetBrowser` rows (type `asset`) and `StudioDockLayout` tabs.
- For files dragged in from outside Studio use `StudioDropZone`.

## Props

```ts
export interface StudioDropTargetProps {
  /** Types this target reacts to. Omit to accept anything. */
  accept?: string | string[];
  onDrop?: (data: any, type: string) => void;
  /** A few words shown over the target while a match is held over it. */
  overLabel?: string;
  /** Accessible name. */
  label?: string;
  className?: string;
  style?: React.CSSProperties;
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioDropTarget.html) (open the file in a browser).
