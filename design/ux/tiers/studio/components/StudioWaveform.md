# StudioWaveform

StudioWaveform draws a sound as its loudness over time, plays it, and lets someone choose the part to keep.

You provide `peaks`, the `duration`, the `position` and whether it is `playing`. Add `onTrim` to make the start and end adjustable.

- Use it wherever a sound is listened to or tidied: a take, a finished asset, a piece of music.
- The play button and Space start and stop it. Clicking the plot moves the playhead; Left and Right move it too.
- **Trimming never destroys.** The two handles choose what to keep; the rest is dimmed, not deleted, and can be brought back at any time. The bar says what is kept in words: "Keeping 0:00.04 to 0:00.19 (0.15 s)".
- Handles can be dragged, or focused and moved with Left and Right (Shift for larger steps). Play starts from the start handle, so the person hears exactly what will be kept.
- Bars are neutral. Played bars are brighter; nothing here is blue, and nothing is coloured by loudness.
- For music, `loop` marks the part that repeats and `markers` name points such as "Intro". Play a loop round its seam so the join can be heard.
- Times are mono. Do not show sample counts, decibels or frequencies here; those belong behind a disclosure for people who want them.
- It shows one sound. To compare takes use `StudioTakes`.

## Props

```ts
export interface StudioWaveformProps {
  /** Loudness over time, each 0 to 1. Any count; about 200 is plenty. */
  peaks: number[];
  /** Length in seconds. */
  duration: number;
  /** Playhead, in seconds. */
  position?: number;
  playing?: boolean;
  /** Adds a play button and the Space shortcut. */
  onPlayToggle?: () => void;
  onSeek?: (seconds: number) => void;
  /** The part to keep, [start, end] in seconds. Outside it is dimmed. */
  trim?: [number, number];
  /** Adds drag handles for the start and end. */
  onTrim?: (trim: [number, number]) => void;
  /** The part that repeats, for music: [start, end] in seconds. */
  loop?: [number, number];
  /** Named points, such as "Intro" and "Outro". */
  markers?: StudioWaveformMarker[];
  label?: string;
  /** Buttons at the right of the bar above the plot. */
  actions?: React.ReactNode;
  height?: number;
  className?: string;
}
```

[See it working](../previews/StudioWaveform.html) (open the file in a browser).
