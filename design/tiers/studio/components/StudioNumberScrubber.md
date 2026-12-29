# StudioNumberScrubber

StudioNumberScrubber is a numeric field that can be typed into, stepped with the arrow keys, or dragged sideways by its handle.

You provide a `value` and `onChange` (or a `defaultValue`), and choose `step` and `precision` to suit the quantity: 0.1 and 2 for metres, 1 and 0 for degrees or counts, 0.01 and 3 for normalised values.

- Dragging the handle changes the value by `step` per pixel. Shift multiplies by 10, Alt by 0.1. Up and Down arrows step once.
- Enter or leaving the field commits typed text; Escape discards it.
- `axis` turns the handle into the X, Y or Z letter in its axis colour. Use it only for a world or local axis.
- `unit` is a short suffix ("m", "deg", "lm"). Put the property name in a label beside the field, in `text-muted`, and pass the same words as `label` for assistive tech.
- Set `min` and `max` whenever the engine clamps the value, so the field never shows a number the engine will reject.

## Props

```ts
export interface StudioNumberScrubberProps {
  /** Controlled value. Give `defaultValue` instead to let the field keep its own state. */
  value?: number;
  defaultValue?: number;
  onChange?: (value: number) => void;
  /** Change per pixel dragged and per arrow-key press. Default 0.1. */
  step?: number;
  /** Decimal places shown. Default 2. */
  precision?: number;
  min?: number;
  max?: number;
  /** Shows the axis letter in its axis colour as the drag handle. */
  axis?: 'x' | 'y' | 'z';
  /** A short unit after the value: "m", "deg", "lm". */
  unit?: string;
  /** Outline the field in `error`. */
  invalid?: boolean;
  /** Accessible name when there is no axis. */
  label?: string;
  'aria-label'?: string;
  disabled?: boolean;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioNumberScrubber.html) (open the file in a browser).
