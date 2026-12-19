Assistant is the in-game channel to an AI coding agent: capture the frame, say what is wrong, and the agent edits the project while you keep playing.

You provide `messages`, the current `shot` (the captured frame as a thumbnail), the `context` list, and the callbacks. Put it in a `Window` over the game, or a docked `Panel`.

- **Pause, capture, then open.** The capture shortcut pauses the game and takes the screenshot before the assistant appears, so the assistant is never in the shot and the moment is held. `paused` shows where it stopped ("Paused at frame 1,482 · 61.75 s") with Resume beside it; `onCapture` retakes the shot.
- **Send the whole situation.** `context` lists everything that goes with a note, each with a checkbox and its value: frame and time, random seed, scene and camera, build commit, recent logs, and the input replay. Nothing leaves that is not listed, and each sent note shows what went with it.
- **Replay is the reproduction.** When input recording is on, the note carries the recorded events up to the paused frame, so the agent (or QA) can replay exactly what happened instead of guessing. The agent says when it has reproduced the problem, and at which frame.
- **Say it is AI.** Agent messages carry an "AI" tag and the footer says it can be wrong. Never present agent text as a teammate's.
- **Name the step.** While working, `activity` says what the agent is doing ("Reading UI/MenuPanel.cs"), not "Processing". `onStop` cancels.
- **Every change can be undone.** A finished message lists the files it changed with line counts and the commit it made, with "Roll back" beside it and "Retry" to try again. Rolling back is one step and is reflected at once.
- **Queue during a playtest.** "Queue" holds notes; "Send all" sends them together at the end, so the game is not changing under the tester.
- **Typing is optional.** `onVoice` adds a record button; marks on the screenshot (`onAnnotate`, with `Annotator`) often say enough.
- **Failure is plain.** A failed message says what went wrong and what to do next, with Retry.
- The agent never does anything it cannot undo without asking first; use a `Dialog` for that.
- Like the rest of the editor, it exists in development builds only.

A message is `{ id, role: 'note' | 'agent', time, text }`. Notes add `shot`, `marks`, `context` (labels) and `status: 'queued'`. Agent messages add `status` (`working`, `done`, `failed`, `reverted`), `activity`, `changes` (`file`, `added`, `removed`) and `commit`.
