# StudioColorField

StudioColorField shows a colour as a swatch with its hex value, and opens a picker to change it.

You provide the `value` as a hex string with `onChange` (or a `defaultValue`), and a `label` naming the property.

- The picker has a saturation and brightness square, a hue slider and a hex field. Changes apply live so the result shows in the scene while dragging.
- The swatch always has a `border-strong` edge so dark colours stay visible on dark surfaces.
- The hex text is part of the control: never show a swatch alone.
- In the square, arrow keys change saturation and brightness; Shift moves faster. Escape closes the picker.
- `alpha` adds an opacity slider and makes the value eight digits (`#4c6a8f99`). The swatch then shows the solid colour on its left half and the colour at its opacity over a checker on its right.
- `hdr` adds an Intensity field in stops, for colours brighter than the screen's white (emissive surfaces, lights, bloom). Each stop doubles the brightness; the button shows it after the hex, as `#FFD9A0 +2.0`. Read it with `onIntensity`. The swatch and picker still show the base colour, since a screen cannot show the brighter one.

## Props

```ts
export interface StudioColorFieldProps {
  /** Hex string: "#ffd9a0", or eight digits with `alpha`. */
  value?: string;
  /** Add an opacity slider. */
  alpha?: boolean;
  /** Add an intensity field in stops, for colours brighter than white. */
  hdr?: boolean;
  intensity?: number;
  defaultIntensity?: number;
  onIntensity?: (stops: number) => void;
  defaultValue?: string;
  onChange?: (hex: string) => void;
  /** The property name, for assistive tech. */
  label?: string;
  disabled?: boolean;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioColorField.html) (open the file in a browser).
