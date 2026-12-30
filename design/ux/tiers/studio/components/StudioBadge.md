# StudioBadge

StudioBadge is a small count or dot that draws attention to something waiting: errors in the console, queued notes, new assets.

You provide a `count` (or `dot`) and a `label` that says what is being counted. Wrap a Button to pin the badge to its corner, or use it alone inside a tab or row.

- Always give `label` with the number and the noun: "3 errors". The badge is too small to explain itself.
- The default badge is neutral. `status` colours it `error`, `warning` or `success`; this is the only place a status colour fills a shape, and it always sits beside a named tab or button.
- A count of zero shows nothing. Above `max` (default 99) it shows "99+".
- `dot` means "something here changed" when the number does not matter.
- One badge per control. Do not badge things people cannot act on.

## Props

```ts
export interface StudioBadgeProps {
  /** Nothing shows for zero. */
  count?: number;
  /** Above this the badge shows "99+". Default 99. */
  max?: number;
  /** A dot with no number. */
  dot?: boolean;
  status?: 'error' | 'warning' | 'success';
  /** The number and the noun, for assistive tech: "3 errors". */
  label?: string;
  /** A control to pin the badge to. Omit to use the badge inline. */
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioBadge.html) (open the file in a browser).
