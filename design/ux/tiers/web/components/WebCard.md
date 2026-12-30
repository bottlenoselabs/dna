# WebCard

WebCard is one item in a set of things to choose between: a title, a sentence or two, and one action.

You provide a `title`, the text as children, and an `action`. Put cards in a `WebCard.Grid`.

- `bg-panel` with a `divider` border and no shadow. Depth comes from lightness.
- 24px of padding, and 24px between cards.
- One action per card, a `default` `WebButton`. If every card needs two, it is not a card.
- Keep cards in a set the same shape: all with an action or none.
- `WebCard.Grid` fits as many columns as there is room for; pass `columns` to fix the number.
- **Blazor:** `MudCard` with `Elevation="0"` and `Outlined="true"`, in a `MudGrid Spacing="6"`.

## Props

```ts
export interface WebCardProps { title?: React.ReactNode; /** One or two sentences. */ children?: React.ReactNode; /** One `WebButton`. */ action?: React.ReactNode; className?: string; }
```

[See it working](../previews/WebCard.html) (open the file in a browser).
