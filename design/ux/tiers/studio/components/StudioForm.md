# StudioForm

StudioForm stacks `StudioField`s and makes their labels and controls line up: one label column, one control column, `space-1` between rows.

You provide Fields (and `StudioVectorField`s) as children, and a `labelWidth` if the default 72px is too narrow for the longest label.

- Every label in a Form starts at the same left edge and every control starts at the same x. Set the width once on the Form, never on single Fields.
- Pick `labelWidth` for the longest label in that form. A label that still does not fit is cut with an ellipsis and shows in full as a tooltip; rewrite it shorter rather than widening the column past about 120px.
- Controls stretch to the right edge of the Form, so right edges line up too. Do not give controls inside a Form their own widths.
- One Form per section. Two sections in the same panel should use the same `labelWidth`.
- Use `StudioSeparator` between groups inside one Form.

## Props

```ts
export interface StudioFormProps {
  /** Width of the label column for every Field inside, in px. Default 72. */
  labelWidth?: number;
  /** Accessible name of the group. */
  label?: string;
  className?: string;
  style?: React.CSSProperties;
  /** Fields and VectorFields. */
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioForm.html) (open the file in a browser).
