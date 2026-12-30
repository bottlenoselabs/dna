# StudioSlider

StudioSlider sets a number inside a fixed range by dragging: strength, field of view, volume.

You provide `min`, `max`, `step`, the `value` with `onChange` (or a `defaultValue`), a `label`, and a width from the container.

- Sliders are horizontal, with the minimum on the left and the maximum on the right. There is no vertical slider.
- Use a slider when the range is fixed and the feel matters more than the digit. For open-ended or exact values use `StudioNumberScrubber`.
- The current value shows to the right in mono, with its `unit`. Hide it with `showValue={false}` only when another control shows the same number.
- Left and Right step once, Shift steps ten, Home and End jump to the ends.

## Props

```ts
export interface StudioSliderProps {
  value?: number;
  defaultValue?: number;
  onChange?: (value: number) => void;
  /** Default 0. */
  min?: number;
  /** Default 1. */
  max?: number;
  /** Default one hundredth of the range. */
  step?: number;
  precision?: number;
  unit?: string;
  /** Accessible name. */
  label?: string;
  /** Show the value to the right. Default true. */
  showValue?: boolean;
  /** Draw the filled part of the rail. Default true. */
  fill?: boolean;
  /** Style for the rail, for scales that are themselves a picture (hue). */
  railStyle?: React.CSSProperties;
  disabled?: boolean;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioSlider.html) (open the file in a browser).
