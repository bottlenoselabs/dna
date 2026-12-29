# WebChip

WebChip is a filter: a small pill that is on or off.

You provide the label, `pressed`, and `onClick`. Put chips in a `WebChip.Group` with a `label`.

- A chip that is on fills with neutral `toggle-on`. It is never blue: blue means "act next", and this is already chosen.
- Use chips to filter a list or table that is on the same page. For navigation use links.
- Labels are one or two words.
- **Blazor:** `MudChip` inside a `MudChipSet` with `SelectedColor="Color.Secondary"`.

## Props

```ts
export interface WebChipProps { /** On. Shown in neutral `toggle-on`, never blue. */ pressed?: boolean; onClick?: () => void; children?: React.ReactNode; className?: string; }
```

[See it working](../previews/WebChip.html) (open the file in a browser).
