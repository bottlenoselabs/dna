# WebTextField

WebTextField takes a line or a few lines of text.

You provide a `label`, and the `value` with `onChange`. Optional: `hint`, `error`, `placeholder`, `type`, `multiline`.

- The label is always visible above the field. A placeholder is an example, never the label.
- 40px tall with 16px text, outlined in `border-strong` on `bg-viewport`.
- `error` replaces the hint, turns the border `error`, and says what is wrong and how to fix it.
- Focus is a 2px `accent` ring.
- **Blazor:** `MudTextField` with `Variant.Outlined` and `Margin.Dense`.

## Props

```ts
export interface WebTextFieldProps {
  /** Always visible, above the field. */
  label: string;
  value?: string; defaultValue?: string; onChange?: (value: string) => void;
  placeholder?: string; type?: string; multiline?: boolean; rows?: number;
  /** Help under the field. */
  hint?: string;
  /** What is wrong and how to fix it. Replaces the hint. */
  error?: string;
  disabled?: boolean; required?: boolean;
  className?: string; style?: React.CSSProperties;
}
```

[See it working](../previews/WebTextField.html) (open the file in a browser).
