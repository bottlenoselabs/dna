# StudioDropZone

StudioDropZone marks an area that accepts files dragged in from outside Studio: importing into the asset browser, attaching a file to a note.

You provide `onDrop(files)`, and either nothing (it draws an empty state with a "Choose files…" button) or the content that files are dropped onto, as children.

- While files are dragged over it, the area is covered by a dashed `accent` outline and "Drop to import". Change the words with `overLabel` to say what will happen.
- Dragging is never the only way. The empty state has a button. When you wrap content, pass a function as children: it receives `{ browse }`, which opens the file chooser, so an Import button in the panel header does the same job as a drop.
- `hint` names what is accepted: "Models, textures, audio". Set `accept` to match.
- After a drop, show progress and the result where the files land, not in the zone.
- `active` forces the drop state, for previews.

## Props

```ts
export interface StudioDropZoneProps {
  onDrop?: (files: File[]) => void;
  /** Empty-state text. Default "Drop files here to import". */
  label?: string;
  /** What is accepted: "Models, textures, audio". */
  hint?: string;
  /** Shown over the area while files are dragged in. Default "Drop to import". */
  overLabel?: string;
  /** Default "Choose files…". */
  browseLabel?: string;
  /** File input `accept` string. */
  accept?: string;
  /** Default true. */
  multiple?: boolean;
  /** Force the drop state. For previews only. */
  active?: boolean;
  className?: string;
  style?: React.CSSProperties;
  /** The content files are dropped onto, or a function that receives `{ browse }` to open the file chooser. Omit for the empty state. */
  children?: React.ReactNode | ((zone: { browse: () => void }) => React.ReactNode);
}
```

[See it working](../previews/StudioDropZone.html) (open the file in a browser).
