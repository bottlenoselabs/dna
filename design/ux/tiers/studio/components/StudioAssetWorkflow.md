# StudioAssetWorkflow

StudioAssetWorkflow is the whole job of making one asset with AI, from describing it to adding it to the game. It is the same for every kind of asset.

You provide the `kind` (`sound`, `music` or `model`), what the game `need`s, the `prompt`, the `takes`, and handlers for generating, changing a take and adding it.

- Use it whenever someone makes an asset with AI. Do not rebuild the flow from its parts for one kind; add the kind here, so every kind works the same way.
- It is built from `StudioSteps`, `StudioPrompt`, `StudioTakes`, `StudioProvenance`, and a view for the kind: `StudioWaveform` for sound and music, `StudioModelView` for a model. Their rules all apply.
- **Four steps, always:** Describe, Listen (or Look), Tidy up, Add to game. The step shown follows what has been done: takes exist, one is kept, one is in the game. It is never set by hand.
- **Left: say what you want and choose.** The description, its settings, the cost, Generate, then the takes.
- **Right: the selected take.** See or hear it, tidy it, name it, try it, add it, and how it was made.
- **What changes with the kind:**

| | Sound | Music | Model |
|---|---|---|---|
| Second step | Listen | Listen | Look |
| Settings | Length, takes, follow the description | The same, with longer lengths | Takes, follow the description |
| View | Waveform | Waveform with the loop and sections | Model to turn around |
| Tidy up | Trim silence, match loudness | The same, and "Hear the loop" | Size in the game, detail, set on the ground |
| Used when | "Plays when…" | "Plays when…" | "Used for…" |

- **The need comes first.** The header names what the game needs in the team's words, with the file name in muted mono.
- **One primary button at a time.** It is Generate until a take is kept, then "Add to game". When another take is already in the game it reads "Use this take instead".
- **Only a kept take can be added.** The note under the button says why it is disabled.
- **Tidying is plain.** Each control says what it does to the game: "Size in the game: how tall it stands", "Lower detail lets the game show more of them at once".
- **Licence defaults to "Not checked".** Pass `licence` only when someone has checked the service's terms.
- It holds no state of its own. The takes, the description and what is in the game live in Studio, so leaving and coming back loses nothing.
- To add a kind (image, texture, animation), give it a view, its tidy-up controls and its words; the steps and the rules stay.

## Props

```ts
export interface StudioAssetWorkflowProps {
  kind: 'sound' | 'music' | 'model';
  /** What the game needs, in the team's words: its name, the file it is saved as, and when it is used. */
  need?: { name: string; file?: string; use?: string };
  prompt?: string;
  onPromptChange?: (value: string) => void;
  /** Phrases offered under the description. Each kind has its own defaults. */
  suggestions?: string[];
  settings?: { length?: number; takes?: number; closeness?: number };
  onSettings?: (patch: { length?: number; takes?: number; closeness?: number }) => void;
  /** What Generate will spend, in plain words. */
  cost?: string;
  service?: string;
  error?: string;
  /** Set while takes are being made. */
  generating?: { done: number; total: number } | null;
  /** Called with null for new takes, or with a take's id for "More like this". */
  onGenerate?: (fromTakeId: string | null) => void;
  onCancel?: () => void;
  takes?: StudioAssetTake[];
  selected?: string;
  onSelect?: (id: string) => void;
  /** Keeping, trimming, matching loudness, resizing: every change to a take. */
  onTakeChange?: (id: string, patch: Partial<StudioAssetTake>) => void;
  onDiscard?: (id: string) => void;
  /** Sound and music. */
  playing?: string;
  position?: number;
  onPlay?: (id: string, options?: { loop?: boolean }) => void;
  onTrimSilence?: (id: string) => void;
  name?: string;
  onName?: (name: string) => void;
  /** Id of the take that is in the game. */
  added?: string | null;
  onAdd?: (id: string) => void;
  onRemove?: (id: string) => void;
  onTry?: (id: string) => void;
  /** For "How this was made". Without `licence` it reads "Not checked". */
  by?: string;
  takeCost?: string;
  licence?: string;
  onReuse?: () => void;
  className?: string;
}
```

[See it working](../previews/StudioAssetWorkflow.html) (open the file in a browser).
