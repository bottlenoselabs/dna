# StudioDateField

StudioDateField enters a date, or a date and time, by typing or from a calendar: filtering builds, logs or recordings by when they happened.

You provide the `value` as `YYYY-MM-DD` (or `YYYY-MM-DDTHH:MM` with `time`, or a pair with `range`) with `onChange`, or a `defaultValue`, and a `label`.

- Dates are shown and typed as year-month-day in mono, which sorts correctly and reads the same everywhere.
- The calendar button opens a month grid; the current day is outlined and the chosen day is `toggle-on`. Choosing a day closes it unless `time` is on.
- `range` picks two dates: `value` is `[start, end]`, the first click sets the start, the second the end, and the days between are shaded. Type a range as `2026-12-07 to 2026-12-18`.
- With `time`, hour and minute are `StudioNumberScrubber`s under the grid, in 24-hour time.
- Typed text that is not a valid date is discarded when the field loses focus.
- Weeks start on Monday; change it with `weekStart` (0 is Sunday).
- In the grid, arrow keys move by day and week. Escape closes.

## Props

```ts
export interface StudioDateFieldProps {
  /** `YYYY-MM-DD`, `YYYY-MM-DDTHH:MM` with `time`, or `[start, end]` with `range`. */
  value?: string | [string, string];
  defaultValue?: string | [string, string];
  onChange?: (value: any) => void;
  /** Pick a start and an end date. */
  range?: boolean;
  /** Also choose hour and minute. */
  time?: boolean;
  /** First day of the week, 0 for Sunday. Default 1. */
  weekStart?: number;
  /** Accessible name. */
  label?: string;
  invalid?: boolean;
  disabled?: boolean;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioDateField.html) (open the file in a browser).
