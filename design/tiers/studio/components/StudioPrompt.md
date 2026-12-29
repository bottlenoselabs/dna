# StudioPrompt

StudioPrompt is where someone describes, in their own words, what they want AI to make, and starts it.

You provide the `value`, the `cost` in plain words, and `onGenerate`. Settings for the kind of asset go in `settings`.

- Use it as the first step of making any asset with AI. To talk to the coding assistant use `StudioAssistant`.
- **Nothing is made, sent or spent until Generate is pressed.** Typing costs nothing.
- **Say the cost before, in plain words:** "4 takes, about 40 credits". Never show a price only after the fact.
- It is always marked "Made by AI", with the name of the `service` when there is one.
- The label says what to describe: "Describe the sound". The placeholder is an example of a good description, not an instruction.
- `suggestions` are short phrases people often need and do not think of, such as "no reverb". One click adds one; a phrase already in the description shows a check.
- Keep `settings` to the two or three that change the result most (length, how many takes). Put the rest behind a disclosure. Label them in plain words: "Follow the description: loosely to closely", not "prompt influence".
- While `generating`, the description locks and Generate becomes a progress bar with Cancel. Cancel stops the work and says whether anything was spent.
- An `error` says what went wrong and what to do: "The service is busy. Nothing was spent. Try again in a minute." No error codes in the first line.
- Generate is the primary button while describing and reviewing. Once a later button becomes the next step, such as "Add to game", pass `primary={false}` so there is still only one. Ctrl+Enter presses it. It is disabled while the description is empty or too long, and the count says which.
- The description is kept with whatever it makes; see `StudioProvenance`.

## Props

```ts
export interface StudioPromptProps {
  value?: string;
  onChange?: (value: string) => void;
  /** What is being described: "Describe the sound". */
  label?: string;
  placeholder?: string;
  /** Short phrases the person can add with one click, such as "no reverb". */
  suggestions?: string[];
  /** Longest description the service accepts. Default 450. */
  maxLength?: number;
  rows?: number;
  /** Name of the service that will make it. Shown beside "Made by AI". */
  service?: string;
  /** Controls for this kind of asset (length, how many takes), usually `StudioField` rows. */
  settings?: React.ReactNode;
  /** What pressing Generate will spend, in plain words: "4 takes, about 40 credits". */
  cost?: string;
  onGenerate?: () => void;
  generateLabel?: string;
  /** Generate is the primary button. Pass false once another button on screen has become the next step, such as "Add to game". Default true. */
  primary?: boolean;
  /** Work is under way: the description locks and Generate becomes a progress bar with Cancel. */
  generating?: boolean;
  /** 0 to 1. Leave out when the service does not report progress. */
  progress?: number;
  progressLabel?: string;
  onCancel?: () => void;
  /** Why the last attempt failed and what to do, in plain words. */
  error?: string;
  disabled?: boolean;
  className?: string;
}
```

[See it working](../previews/StudioPrompt.html) (open the file in a browser).
