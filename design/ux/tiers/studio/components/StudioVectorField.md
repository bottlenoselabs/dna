# StudioVectorField

StudioVectorField is a labelled row of NumberScrubbers, one per axis, for position, rotation, scale and any other vector property.

You provide the `label`, a `value` array with one number per axis and `onChange` (or a `defaultValue`), and a container at least 240px wide.

- The label column is 72px in `text-muted`; the fields share the rest equally.
- Each field shows its axis letter in its axis colour, so the axis is readable without colour.
- Pass `axes={['x','y']}` for 2D vectors.
- Use `step` 0.1 for position and scale, 1 with `precision` 1 for rotation in degrees.
- Stack several VectorFields `space-1` apart so their columns line up.

## Props

```ts
export interface StudioVectorFieldProps {
  /** The property name: "Position", "Rotation", "Scale". */
  label?: string;
  /** Controlled value, one number per axis. Give `defaultValue` instead to let the field keep its own state. */
  value?: number[];
  defaultValue?: number[];
  onChange?: (value: number[]) => void;
  /** Which axes to show. Default `['x','y','z']`. */
  axes?: Array<'x' | 'y' | 'z'>;
  step?: number;
  precision?: number;
  disabled?: boolean;
  className?: string;
}
```

[See it working](../previews/StudioVectorField.html) (open the file in a browser).
