# DevStat

DevStat is one live number with its name: frames per second, frame time, draw calls, memory.

You provide a `label`, a `value` and a `unit`. Put several in a `DevStat.Group`.

- Use it for a number read at a glance while playing. For a number over time use `DevGraph`; for what a frame was spent on use `DevProfileTimeline`.
- Values are mono and right-aligned so digits do not jump. Keep a fixed number of decimals.
- Update the text a few times a second, not every frame, so it can be read.
- Inside its budget a value is plain text. Over budget, set `status` to `warning`, or `error` when far over. The words "over budget" appear beside it; colour is never the only sign.
- Give `of` when the number has a budget, such as memory: "119.9 of 120 MB". For every allocator at once use `DevProfileMemoryBudgets`.
- A group is a column by default. Use `row` for a single strip along an edge.
- It is passive: it never takes focus and never needs a button.
- Keep a group to six stats or fewer. More than that belongs in a `DevWindow`.

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

export interface DevStatProps {
  label: string;
  value: React.ReactNode;
  /** The budget, in the same unit: "119.9 of 120 MB". */
  of?: string;
  unit?: string;
  /** Over budget (`warning`) or far over (`error`). Always shown with words. */
  status?: 'warning' | 'error';
  /** Words shown beside a status. Defaults to "over budget" or "far over budget". */
  note?: string;
  className?: string;
}

export interface DevStatGroupProps {
  /** Lay the stats out in a row instead of a column. */
  row?: boolean;
  /** Accessible name for the group. */
  label?: string;
  children?: React.ReactNode;
  className?: string;
}
```

[See it working](../previews/DevStat.html) (open the file in a browser).
