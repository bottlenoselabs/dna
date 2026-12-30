# StudioSteps

StudioSteps shows where someone is in a short, ordered job: which steps are done, which one they are on, and what comes next.

You provide the `steps` in order and the id of the `current` one.

- Use it for a job with a fixed order and a clear end, such as making an asset with AI: Describe, Listen, Tidy up, Add to game. For places to move between freely use `StudioTabBar`.
- Three to five steps, each named with one or two plain words that say what the person does there.
- The current step is a state, so it is neutral: a `toggle-on` number and bold label. It is never blue.
- Finished steps show a check. With `onSelect` they are buttons, so the person can go back. Steps ahead cannot be clicked: the way forward is the primary button of the current step.
- Going back never throws work away. Takes, edits and the description are still there.
- `note` holds a short fact about a step, such as "4 takes".
- It does not animate when the step changes.

## Props

```ts
export interface StudioStepsProps {
  steps: StudioStep[];
  /** Id of the step the person is on. Steps before it show as done. */
  current: string;
  /** Lets the person go back to a finished step. Steps ahead can never be clicked. */
  onSelect?: (id: string) => void;
  label?: string;
  className?: string;
}
```

[See it working](../previews/StudioSteps.html) (open the file in a browser).
