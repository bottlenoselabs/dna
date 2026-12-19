Plot draws a small series of numbers as a line or as bars: frame time, memory, network.

You provide `values`, a `label`, and usually an `overlay` with the latest reading. Fix `min` and `max` when the scale should not jump as data arrives.

- It is a glance, not a chart: one series, no axes, the latest value as text in the corner.
- `threshold` draws a dashed `warning` line; always give `thresholdLabel` so the line is named, not just coloured.
- `type="bars"` for counts and histograms, the default line for anything continuous.
- Give `unit` so the spoken summary (latest, lowest, highest) reads properly.
- The plot does not animate. Push new values in and it redraws.
