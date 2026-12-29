# DevProfiler

DevProfiler breaks one frame down into named scopes: how many milliseconds each took and its share of the frame.

You provide `rows`, each with an `id`, a `name`, `ms` and a `depth`, and the frame `budget`.

- Use it to answer "where did the frame go". For the frame time alone use `DevGraph`.
- Rows are ordered as the frame ran, and children follow their parent. Do not re-sort every frame; rows that jump cannot be read.
- Up and down move focus. Right opens a scope, left closes it, confirm toggles it. Back returns input to the game.
- The focused row is an `accent` fill. Bars are neutral; a bar is a share of the frame, not a status.
- The header shows the whole frame against its budget. Over budget it turns `warning` and says "over budget".
- Numbers update a few times a second and are averaged over those frames, so they can be read.
- Include a row for the Dev overlay itself, so its own cost is visible.
- Put it in a `DevWindow`. It shows a frame; it does not record or export one. Capturing and comparing frames belongs in Studio.

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

export interface DevProfilerRow {
  id: string;
  name: string;
  /** Time in milliseconds this frame. */
  ms: number;
  /** Nesting level, 0 for top-level scopes. Children follow their parent. */
  depth?: number;
}

export interface DevProfilerProps {
  rows: DevProfilerRow[];
  /** Whole frame in milliseconds. Defaults to the sum of top-level rows. */
  total?: number;
  budget?: number;
  focus?: string;
  defaultFocus?: string;
  onFocus?: (id: string) => void;
  /** Ids of parent rows that start closed. */
  defaultCollapsed?: string[];
  onBack?: () => void;
  autoFocus?: boolean;
  label?: string;
  className?: string;
}
```

[See it working](../previews/DevProfiler.html) (open the file in a browser).
