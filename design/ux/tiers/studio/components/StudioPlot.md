# StudioPlot

StudioPlot draws a small series of numbers as a line or as bars: frame time, memory, network.

You provide `values`, a `label`, and usually an `overlay` with the latest reading. Fix `min` and `max` when the scale should not jump as data arrives.

- It is a glance, not a chart: one series, no axes, the latest value as text in the corner.
- `threshold` draws a dashed `warning` line; always give `thresholdLabel` so the line is named, not just coloured.
- `type="bars"` for counts and histograms, the default line for anything continuous.
- Give `unit` so the spoken summary (latest, lowest, highest) reads properly.
- The plot does not animate. Push new values in and it redraws.

## Props

```ts
export interface StudioPlotProps {
  values: number[];
  /** Default `line`. */
  type?: 'line' | 'bars';
  /** Fix the scale. Defaults to the data's range, from zero. */
  min?: number;
  max?: number;
  /** Height in px. Default 48. */
  height?: number;
  /** Name of the series, top left. */
  label?: string;
  /** Latest reading as text, top right: "4.2 ms". */
  overlay?: React.ReactNode;
  unit?: string;
  precision?: number;
  /** Draws a dashed limit line at this value. */
  threshold?: number;
  /** Names the limit line. Required with `threshold`. */
  thresholdLabel?: string;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioPlot.html) (open the file in a browser).
