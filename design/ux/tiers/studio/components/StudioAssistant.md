# StudioAssistant

StudioAssistant is the in-game channel to an AI coding agent: capture the frame, say what is wrong, and the agent edits the project while you keep playing.

You provide `messages`, the current `shot` (the captured frame as a thumbnail), the `context` list, and the callbacks. Put it in a `StudioWindow` over the game, or a docked `StudioPanel`.

- **Pause, capture, then open.** The capture shortcut pauses the game and takes the screenshot before the assistant appears, so the assistant is never in the shot and the moment is held. `paused` shows where it stopped ("Paused at frame 1,482 · 61.75 s") with Resume beside it; `onCapture` retakes the shot.
- **Send the whole situation.** `context` lists everything that goes with a note, each with a checkbox and its value: frame and time, random seed, scene and camera, build commit, recent logs, and the input replay. Nothing leaves that is not listed, and each sent note shows what went with it.
- **Replay is the reproduction.** When input recording is on, the note carries the recorded events up to the paused frame, so the agent (or QA) can replay exactly what happened instead of guessing. The agent says when it has reproduced the problem, and at which frame.
- **Say it is AI.** Agent messages carry an "AI" tag and the footer says it can be wrong. Never present agent text as a teammate's.
- **Name the step.** While working, `activity` says what the agent is doing ("Reading UI/MenuPanel.cs"), not "Processing". `onStop` cancels.
- **Every change can be undone.** A finished message lists the files it changed with line counts and the commit it made, with "Roll back" beside it and "Retry" to try again. Rolling back is one step and is reflected at once.
- **Queue during a playtest.** "Queue" holds notes; "Send all" sends them together at the end, so the game is not changing under the tester.
- **Typing is optional.** `onVoice` adds a record button; marks on the screenshot (`onAnnotate`, with `StudioAnnotator`) often say enough.
- **Failure is plain.** A failed message says what went wrong and what to do next, with Retry.
- The agent never does anything it cannot undo without asking first; use a `StudioDialog` for that.
- It lives in Studio, on the developer's desktop. It is never part of a game build.

A message is `{ id, role: 'note' | 'agent', time, text }`. Notes add `shot`, `marks`, `context` (labels) and `status: 'queued'`. Agent messages add `status` (`working`, `done`, `failed`, `reverted`), `activity`, `changes` (`file`, `added`, `removed`) and `commit`.

## Props

```ts
export interface StudioAssistantProps {
  messages: AssistantMessage[];
  /** The captured frame for the note being written, as a thumbnail. */
  shot?: React.ReactNode;
  /** Marks on that frame. */
  marks?: number;
  /** Everything that will be sent with the note, each with a checkbox. */
  context?: AssistantContext[];
  onToggleContext?: (id: string, on: boolean) => void;
  onSend?: (text: string) => void;
  /** Give this to show the Queue button. */
  onQueue?: (text: string) => void;
  /** Number of queued notes. */
  queued?: number;
  onSendQueue?: () => void;
  /** Shown while the game is held for a capture: "Paused at frame 1,482 · 61.75 s". */
  paused?: React.ReactNode;
  /** Give this to show Resume beside the paused line. */
  onResume?: () => void;
  /** Capture, or retake, the frame. */
  onCapture?: () => void;
  onAnnotate?: () => void;
  onRemoveShot?: () => void;
  /** Give this to show the record button. */
  onVoice?: () => void;
  recording?: boolean;
  onStop?: (id: string | number) => void;
  onRevert?: (id: string | number) => void;
  onRetry?: (id: string | number) => void;
  placeholder?: string;
  /** Shown when there are no messages. */
  empty?: React.ReactNode;
  /** Replaces the default AI notice under the composer. */
  disclaimer?: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioAssistant.html) (open the file in a browser).
