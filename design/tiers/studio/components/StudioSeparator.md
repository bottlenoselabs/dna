# StudioSeparator

StudioSeparator divides groups of controls inside one panel or window, with an optional short title.

You provide nothing, or a `label`.

- Use it between groups of Fields that belong to one section. For sections people open and close, use a collapsible `StudioPanel` instead.
- Labels are one or two words in sentence case; the component uppercases them.
- Do not stack separators or use one as the first thing in a panel.

## Props

```ts
export interface StudioSeparatorProps {
  /** Optional group title, shown uppercase. */
  label?: string;
  className?: string;
}
```

[See it working](../previews/StudioSeparator.html) (open the file in a browser).
