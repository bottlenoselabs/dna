# GameKey

GameKey shows the control a player presses: a key cap on keyboard, a button on a gamepad.

You provide an `action` and the `device`, or the control's name as children.

- Actions are `move`, `change`, `confirm`, `back`, `prev` and `next`. The glyph for each comes from the device, so the same menu shows "Enter" on keyboard and "A" on a gamepad.
- Follow the device the player used last, and switch the moment they use the other one.
- Always pair it with one verb in `game-label`: "A Select". A glyph alone is not a prompt.
- Face buttons are round; keys, shoulder buttons and the D-pad are rounded squares.
- These are neutral glyphs. For a console release, swap in that platform's own button art; its holder's guidelines decide the shapes and colours.
- **A name is written in full, in sentence case:** "Right Shift", "Keypad Enter", "Left mouse button", "Right trigger". The cap grows to fit its name. A name never wraps, is never shortened and is never cut off.
- After a player changes a control, show their own control everywhere it appears: in `GameSettings`, in prompts and in tutorials.

## Props

```ts
export interface GameKeyProps {
  /** Which control glyphs to show. Follow the device the player used last. Default `keyboard`. */
  device?: GameDevice;
  /** Show the glyph for an action on that device. Or pass the control's name as children: "W", "Right Shift", "Left mouse button". */
  action?: GameAction;
  /** A gamepad's face button. */
  round?: boolean;
  children?: React.ReactNode;
}
```

[See it working](../previews/GameKey.html) (open the file in a browser).
