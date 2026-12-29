# StudioField

StudioField lays out one property as a label on the left and its control on the right. It is the row every inspector and settings window is made of.

You provide the `label` and the control as children. Give the control its own `label` prop too, with the same words, for assistive tech.

- The label column is 72px in `text-muted`. Put Fields in a `StudioForm` and set `labelWidth` there, so every label and control in the group lines up.
- Stack Fields `space-1` apart so labels and controls line up.
- For a checkbox, leave `label` empty and let the checkbox carry its own label, so the text sits beside the box.
- `hint` adds a line of help under the control in `text-muted`. Use it for units, limits and consequences, not to repeat the label.
- `error` replaces the hint with a message in `error` with an error icon, and is announced at once. Say what is wrong and what is allowed: "Range must be greater than 0." Set `invalid` on the control too, which outlines it in `error`.
- Validate when people leave the field or commit, not on every keystroke, and clear the error as soon as the value is valid.
- Children can be plain text for a read-only value.

## Props

```ts
export interface StudioFieldProps {
  /** The property name. Leave empty for a checkbox row. */
  label?: React.ReactNode;
  /** Width of the label column in px. Prefer setting it once on the `Form`. */
  labelWidth?: number;
  /** A line of help under the control. */
  hint?: React.ReactNode;
  /** What is wrong with the value. Replaces the hint; set `invalid` on the control too. */
  error?: React.ReactNode;
  className?: string;
  /** The control, or plain text for a read-only value. */
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioField.html) (open the file in a browser).
