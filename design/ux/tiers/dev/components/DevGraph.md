# DevGraph

DevGraph draws one number over the last few seconds as bars, with its budget as a dashed line: frame time, memory, network.

You provide a `label`, the `values` (newest last), a `budget` and a `unit`.

- Use it when the shape over time matters: spikes, hitches, a slow climb. For the number alone use `DevStat`.
- Always give a `budget` when there is one: for frame time, the target. Bars above it turn `warning`, and the current value reads "over budget" in words.
- Give `limit` too when there is a second line that must not be crossed: for frame time, the acceptable frame rate. Bars above it turn `error` and the value reads "too slow".
- Fix `max` (twice the budget by default) so the scale does not jump while watching.
- Give `samples` so new bars arrive from the right at a steady width.
- It redraws every frame; the number in its header updates a few times a second.
- It is passive: it never takes focus.
- One graph per number. Do not overlay two series; put two graphs side by side.

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

export interface DevGraphProps {
  label: string;
  /** Newest value last. */
  values: number[];
  /** How many samples fit across. Defaults to the number of values. */
  samples?: number;
  /** The target, drawn as a dashed line; bars above it turn `warning`. */
  budget?: number;
  /** The acceptable limit, drawn as a second dashed line; bars above it turn `error` and the value reads "too slow". */
  limit?: number;
  /** Top of the scale. Defaults to twice the budget. */
  max?: number;
  unit?: string;
  format?: (v: number) => string;
  /** Size in pixels at dev scale 1. */
  width?: number;
  height?: number;
  className?: string;
}
```

[See it working](../previews/DevGraph.html) (open the file in a browser).
