Timeline shows animation tracks against frames: a label column, a ruler, a lane of keyframes per track, and a playhead.

You provide `tracks` (`id`, `label`, `keys` as frame numbers), the `length` in frames and `fps`, and the current frame with `onScrub` (or `defaultCurrent`). You own playback: transport buttons live in the dock's header or the `Toolbar` and move `current`.

- Drag anywhere on the ruler or lanes to scrub. With the ruler focused, Left and Right move one frame, Shift moves ten, Home and End jump to the ends.
- Give a track `axis` to colour its keys with the axis colour, and name the axis in its label ("Position X") so it reads without colour.
- A parent track sets `summary` so its keys, which only mirror its children, are drawn in `text-muted`. Use `depth` and `expanded` as in `TreeRow`.
- Keys are selected with `selectedKey` and `onSelectKey`. A selected key is `accent` with a ring; the playhead is the only other `accent` mark.
- The frame readout at the top left is mono: current frame, length, and time in seconds.
- Ruler labels thin out as the timeline narrows, so they never collide. Below about 480px wide, shorten the label column with `labelWidth`.
- Rows are 24px. Let the dock scroll vertically when there are more tracks than fit; keep the ruler in view.
- The timeline itself never animates. If you move the playhead from a timer, stop when the system asks for reduced motion.
