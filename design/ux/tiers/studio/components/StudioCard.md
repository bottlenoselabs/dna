# StudioCard

StudioCard is a raised block that holds one self-contained thing inside a panel: a message in a conversation, a result, a summary of an asset.

You provide the content as children, and optionally a `title`, an `icon`, a `tag`, `actions` and a `footer`.

- Use it when several separate things of the same kind sit in a column and each needs to read as one unit. The assistant's messages and notes are cards.
- **Not for layout.** Sections of a panel are separated with `StudioSeparator` or a `StudioForm` section title, not boxed. A panel made of cards has too many edges.
- **Never put a card inside a card.**
- It is `bg-raised` on a `bg-panel` surface, with `radius-md` and no shadow. Depth is lightness, as everywhere in Studio. On a `bg-raised` surface, use a different grouping.
- `title` is one line in sentence case. `tag` is a short label after it, such as "AI" on anything an assistant wrote.
- `actions` are one to three small buttons that act on this card: copy, undo, open.
- `footer` is one muted line: who, when, a count.
- With `onClick` the whole card is one button, and `selected` marks the chosen one in neutral `toggle-on`, never blue. Then it holds no other buttons.
- `status` outlines the card in `warning` or `error`. The content must still say what is wrong in words.
- A plain read-only label is a `StudioChip`, not a card. In code a "tag" is a chip with no `onClick`.

## Props

```ts
export interface StudioCardProps {
  title?: React.ReactNode;
  icon?: React.ReactNode;
  /** Short mono label after the title, such as "AI". */
  tag?: string;
  /** Small buttons at the right of the title. */
  actions?: React.ReactNode;
  /** Muted line under the content: when, who, a count. */
  footer?: React.ReactNode;
  /** Makes the whole card one button. Do not put other buttons inside it. */
  onClick?: () => void;
  selected?: boolean;
  /** Outlines the card. Say what is wrong in words inside it. */
  status?: 'warning' | 'error';
  className?: string;
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioCard.html) (open the file in a browser).
