# StudioDragSource

StudioDragSource makes its content draggable and says what is being dragged; DropTarget marks where it can land. Together they carry assets, objects and values between panels.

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
export interface StudioDragSourceProps {
  /** A plain noun: `asset`, `object`, `material`. */
  type: string;
  /** Handed to the target's `onDrop`. */
  data: any;
  /** Shown on the drag image. */
  label?: string;
  disabled?: boolean;
  title?: string;
  className?: string;
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioDragSource.html) (open the file in a browser).
