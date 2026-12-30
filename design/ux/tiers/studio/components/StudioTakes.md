# StudioTakes

StudioTakes lists the versions AI made from one description, so someone can listen to each, keep the good ones and ask for more.

You provide the `takes`, the `selected` one and the one that is `playing`, and handle `onPlay`, `onKeep`, `onVary` and `onDiscard`.

- A take is one result. Generating makes several, because the first is rarely the best.
- **Listening is the main action.** Each row has a play button; Space plays the selected take. Only one take plays at a time.
- Up and Down move between takes, so comparing is: arrow, Space, arrow, Space.
- **Keep** marks a take as wanted. It is a state, so it is neutral: a pressed button and the word "Kept". More than one take can be kept.
- **More like this** asks for new takes based on one. They join the list with a note saying which take they came from.
- **Discard** removes a take from the list. It can be undone, and nothing is deleted from the service's history until the person leaves.
- Takes are named in order, "Take A", "Take B". Do not show file names or ids here.
- The small waveform is for telling takes apart at a glance: short or long, sharp or soft. A take that is not sound shows a small picture instead (`thumb`, or its `mesh`), has no play button, and shows a fact such as its triangle count in place of its length.
- While more are being made, `generating` shows waiting rows at the end; the takes already there stay usable.
- When there are none, the empty text says what to do next.
- Selection is neutral. Nothing in the list is blue except keyboard focus.

## Props

```ts
export interface StudioTakesProps {
  takes: StudioTake[];
  selected?: string;
  onSelect?: (id: string) => void;
  /** Id of the take that is playing. */
  playing?: string;
  onPlay?: (id: string) => void;
  onKeep?: (id: string) => void;
  /** Ask for more takes like this one. */
  onVary?: (id: string) => void;
  onDiscard?: (id: string) => void;
  /** How many takes are still being made; shown as waiting rows. */
  generating?: number;
  emptyText?: string;
  label?: string;
  className?: string;
}
```

[See it working](../previews/StudioTakes.html) (open the file in a browser).
