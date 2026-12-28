# EditorSpinner

EditorSpinner shows that something small is busy when there is no room for a `EditorProgressBar` and no known length: a row being reimported, a button waiting on the engine.

You provide a `label` that says what is happening, and optionally a `size` (16 by default, 12 inside rows and buttons).

- Put the same words next to it wherever there is room: "Compiling shaders". On its own it only says "busy".
- If the work can report progress, use a `EditorProgressBar` with a real percentage instead.
- It spins. When the system asks for reduced motion it holds still as a partial ring, so the text beside it must carry the meaning.
- Never more than a few on screen. For a whole panel that is loading, show one and its label.

## Props

```ts
export interface EditorSpinnerProps {
  /** What is happening. Default "Working". */
  label?: string;
  /** Pixel size. Default 16; use 12 in rows and buttons. */
  size?: number;
  className?: string;
}
```

See it working: `previews/EditorSpinner.html`.
