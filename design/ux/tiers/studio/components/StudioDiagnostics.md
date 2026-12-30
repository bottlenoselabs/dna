# StudioDiagnostics

StudioDiagnostics is the engine's report: errors, warnings and information from compiling, importing, cooking and running. It is separate from the `StudioConsole`, which is for typing commands and chat.

You provide `entries` and optionally `onClear`, `onOpen(entry)` and `onAsk(entry)`. Put it in a docked `StudioPanel` area or a `StudioWindow`; it fills its container.

- An entry is `{ id, time, level, text, source, detail, count }`. `level` is `error`, `warn`, `info` or `ok`.
- Every line shows its level as an icon and a word, so colour is never the only signal. Repeats collapse into one line with a count.
- `source` is where it came from, right-aligned in mono: a file and line ("Scripts/CraneController.cs:48") or a subsystem ("Lighting").
- A line opens to show `detail` (a stack trace or the full message) with its actions: Copy, "Open source" when you pass `onOpen`, and "Ask assistant" when you pass `onAsk`, which should open the `StudioAssistant` with this entry attached.
- Filter chips show or hide errors, warnings and info. Each carries its count in its own colour: `error`, `warning`, and neutral for info. "OK" lines count as info. The text filter matches the message and the source.
- Put a `StudioBadge` with the error count on the tab that holds it, so errors are visible when the panel is not.
- Messages say what is wrong and what to do: "Crane_01: material slot 2 is empty. Assign a material or remove the slot."
- It only reports. Nothing here is typed into; commands go in the `StudioConsole`.

## Props

```ts
export interface StudioDiagnosticsProps {
  entries: DiagnosticEntry[];
  /** Give this to show the clear button. */
  onClear?: () => void;
  /** Give this to show "Open source" on entries with a source. */
  onOpen?: (entry: DiagnosticEntry) => void;
  /** Give this to show "Ask assistant". */
  onAsk?: (entry: DiagnosticEntry) => void;
  /** Replaces the clipboard write. */
  onCopy?: (text: string, entry: DiagnosticEntry) => void;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioDiagnostics.html) (open the file in a browser).
