# StudioTextField

StudioTextField is a text input: search, object names, asset paths.

You provide a `label` for assistive tech, a `value` with `onChange` (or a `defaultValue`), and a width from its container or `style`.

- Use `icon` with the `search` icon for search and filter fields, and a short placeholder: "Search".
- The placeholder is a hint, never the only label. Put the property name beside the field in `text-muted`, or pass `label`.
- `mono` for paths, identifiers and expressions.
- `multiline` with `rows` makes it a text area for notes and descriptions.
- For numbers use `StudioNumberScrubber`, which can be dragged and stepped.

## Props

```ts
export interface StudioTextFieldProps {
  value?: string;
  defaultValue?: string;
  onChange?: (value: string) => void;
  placeholder?: string;
  /** Accessible name. Always give one; the placeholder is not a label. */
  label?: string;
  /** An `Icon` at the left, such as `search`. */
  icon?: React.ReactNode;
  /** Set the text in mono: paths, identifiers, expressions. */
  mono?: boolean;
  /** Outline the field in `error`. Pair with the Field's `error` text. */
  invalid?: boolean;
  /** A text area instead of a single line. */
  multiline?: boolean;
  /** Visible lines when `multiline`. Default 3. */
  rows?: number;
  onBlur?: (e: React.FocusEvent) => void;
  type?: string;
  disabled?: boolean;
  onKeyDown?: (e: React.KeyboardEvent) => void;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioTextField.html) (open the file in a browser).
