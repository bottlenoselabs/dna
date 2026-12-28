# EditorSeparator

EditorSeparator divides groups of controls inside one panel or window, with an optional short title.

You provide nothing, or a `label`.

- Use it between groups of Fields that belong to one section. For sections people open and close, use a collapsible `EditorPanel` instead.
- Labels are one or two words in sentence case; the component uppercases them.
- Do not stack separators or use one as the first thing in a panel.

## Props

```ts
export interface EditorSeparatorProps {
  /** Optional group title, shown uppercase. */
  label?: string;
  className?: string;
}
```

See it working: `previews/EditorSeparator.html`.
