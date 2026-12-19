Diagnostics is the engine's report: errors, warnings and information from compiling, importing, cooking and running. It is separate from the `Console`, which is for typing commands and chat.

You provide `entries` and optionally `onClear`, `onOpen(entry)` and `onAsk(entry)`. Put it in a docked `Panel` area or a `Window`; it fills its container.

- An entry is `{ id, time, level, text, source, detail, count }`. `level` is `error`, `warn`, `info` or `ok`.
- Every line shows its level as an icon and a word, so colour is never the only signal. Repeats collapse into one line with a count.
- `source` is where it came from, right-aligned in mono: a file and line ("Scripts/CraneController.cs:48") or a subsystem ("Lighting").
- A line opens to show `detail` (a stack trace or the full message) with its actions: Copy, "Open source" when you pass `onOpen`, and "Ask assistant" when you pass `onAsk`, which should open the `Assistant` with this entry attached.
- Filter chips show or hide errors, warnings and info. Each carries its count in its own colour: `error`, `warning`, and neutral for info. "OK" lines count as info. The text filter matches the message and the source.
- Put a `Badge` with the error count on the tab that holds it, so errors are visible when the panel is not.
- Messages say what is wrong and what to do: "Crane_01: material slot 2 is empty. Assign a material or remove the slot."
- It only reports. Nothing here is typed into; commands go in the `Console`.
