# StudioFrame

StudioFrame shows the picture of a running game or app inside Studio: live, paused on one frame, or captured, with what it is and what state it is in.

You provide the picture as children (the engine's surface, or an image), the `title` and the `state`.

- Use it for every picture of the game or an app in Studio: the game view, a captured frame sent to the assistant, a screenshot in a note. One frame, one look, so people always know what they are looking at.
- **The state is always stated in words,** with a small mark beside it: "Live", "Paused", "Captured", "Not running". A captured frame looks like the live game, so the word is what tells them apart.
  - Live: the game is running and the picture is changing.
  - Paused: stopped on a frame; it can resume.
  - Captured: a saved picture of one moment. It will never change. Say when it was taken in `stateNote`.
  - Not running: there is no picture. Say so and offer the way to start it.
- The picture keeps its shape. It is never stretched or cropped; `fill` fits it inside the space with `bg-viewport` bars where it does not reach.
- `meta` holds facts in mono for those who want them, such as the size in pixels. Keep it short.
- `actions` are the few things done to this picture: Pause or Resume, Capture. Editing tools belong in a toolbar, not here.
- **When keys and the mouse go to the game,** set `active`. The frame gets the `accent` outline and a line saying how to give them back to Studio. Nobody should have to guess why a shortcut did not work.
- `overlay` draws over the picture without taking input, such as the player's safe area.
- To mark up a captured frame, put a `StudioAnnotator` inside it as the picture.
- It does not animate, and it adds nothing over the picture by itself.

## Props

```ts
export interface StudioFrameProps {
  /** What is running: the game's or app's name, and the scene or screen if that helps. */
  title?: string;
  /** `live`: running now. `paused`: stopped on a frame, can resume. `captured`: a saved picture of one moment. `offline`: nothing is running. */
  state?: 'live' | 'paused' | 'captured' | 'offline';
  /** Short muted text after the state, such as "12:04:11". */
  stateNote?: string;
  /** Short mono facts, such as "1920 × 1080". */
  meta?: string;
  /** Buttons at the right of the bar: Pause, Capture. */
  actions?: React.ReactNode;
  /** Width divided by height of the picture. Default 16 / 9. */
  aspect?: number;
  /** Fill the space the parent gives and fit the picture inside it, with bars where it does not reach. Without it the frame is as wide as its parent and as tall as the picture needs. */
  fill?: boolean;
  /** Keys and the mouse are going to the game, not Studio. Draws the accent outline and says how to get them back. */
  active?: boolean;
  activeNote?: string;
  /** Drawn over the picture and never takes input, such as safe-area guides. */
  overlay?: React.ReactNode;
  /** Shown when `offline`. */
  emptyText?: string;
  emptyAction?: React.ReactNode;
  /** The picture: the engine's surface, an image, or a `StudioAnnotator` holding one. */
  children?: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioFrame.html) (open the file in a browser).
