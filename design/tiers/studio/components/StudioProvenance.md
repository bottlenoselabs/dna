# StudioProvenance

StudioProvenance says how an asset was made: that AI made it, from which description, with which service, by whom, when, what it cost and under what licence.

You provide the `prompt` and `rows` of plain facts.

- Show it for every asset made with AI, while it is being made and for as long as it is in the game. It travels with the asset.
- It is always headed "How this was made" and marked as AI. Nobody should have to guess whether a sound was recorded, bought or generated.
- The description is shown word for word, so anyone can see why it sounds as it does and make another like it.
- Rows are facts in plain words: "Made with", "By", "On", "Cost", "Licence", "Changes" (trimmed, loudness matched). Use `mono` only for values someone might copy, such as a file name.
- **Licence is not optional.** Say what the service's terms allow for a shipped game, or say "Not checked" in `warning` with a `StudioBadge`. A product owner reads this row.
- "Use this description again" puts the description back into `StudioPrompt`. It does not generate by itself.
- It is read-only. To change the asset, go back through the steps.

## Props

```ts
export interface StudioProvenanceProps {
  title?: string;
  /** The description that made it, word for word. */
  prompt?: string;
  /** Facts in plain words: service, when, who, cost, licence. */
  rows?: StudioProvenanceRow[];
  /** Puts the description back in the prompt to generate again. */
  onReuse?: () => void;
  actions?: React.ReactNode;
  className?: string;
}
```

[See it working](../previews/StudioProvenance.html) (open the file in a browser).
