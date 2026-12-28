# EditorPopover

EditorPopover is a small floating panel attached to the button that opens it, for a handful of related settings that do not deserve a window: snapping, gizmo options, filters.

You provide the `trigger` (a Button) and the content as children, with an optional `title`.

- It does not block the rest of the editor. Clicking outside or pressing Escape closes it; there is no Cancel or Done.
- Changes apply at once. If the content needs confirming, it is a `EditorDialog`.
- Keep it to about six controls. More than that is a `EditorWindow`, which people can move and keep open.
- It opens under its trigger and stays on screen. Focus moves into it and returns to the trigger when it closes.
- Do not open a popover from inside a popover.

## Props

```ts
export interface EditorPopoverProps {
  /** The Button that opens it. */
  trigger: React.ReactNode;
  /** Small uppercase heading. */
  title?: string;
  /** Accessible name when there is no title. */
  label?: string;
  /** Width in px. Default 240. */
  width?: number;
  onOpenChange?: (open: boolean) => void;
  className?: string;
  /** About six controls at most. */
  children?: React.ReactNode;
}
```

See it working: `previews/EditorPopover.html`.
