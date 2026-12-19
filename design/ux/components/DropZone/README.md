DropZone marks an area that accepts files dragged in from outside the editor: importing into the asset browser, attaching a file to a note.

You provide `onDrop(files)`, and either nothing (it draws an empty state with a "Choose files…" button) or the content that files are dropped onto, as children.

- While files are dragged over it, the area is covered by a dashed `accent` outline and "Drop to import". Change the words with `overLabel` to say what will happen.
- Dragging is never the only way. The empty state has a button. When you wrap content, pass a function as children: it receives `{ browse }`, which opens the file chooser, so an Import button in the panel header does the same job as a drop.
- `hint` names what is accepted: "Models, textures, audio". Set `accept` to match.
- After a drop, show progress and the result where the files land, not in the zone.
- `active` forces the drop state, for previews.
