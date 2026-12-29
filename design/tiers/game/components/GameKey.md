# GameKey

GameKey shows the control a player presses: a key cap on keyboard, a button on a gamepad.

You provide an `action` and the `device`, or the key's text as children.

- Actions are `move`, `change`, `confirm`, `back`, `prev` and `next`. The glyph for each comes from the device, so the same menu shows "Enter" on keyboard and "A" on a gamepad.
- Follow the device the player used last, and switch the moment they use the other one.
- Always pair it with one verb in `game-label`: "A Select". A glyph alone is not a prompt.
- Face buttons are round; keys, shoulder buttons and the D-pad are rounded squares.
- These are neutral glyphs. For a console release, swap in that platform's own button art; its holder's guidelines decide the shapes and colours.
- After remapping, show the player's own binding.

## Props

```ts
export interface GameKeyProps {
  /** Which control glyphs to show. Follow the device the player used last. Default `keyboard`. */
  device?: GameDevice;
  /** Show the glyph for an action on that device. Or pass the key's text as children. */
  action?: GameAction;
  round?: boolean;
  children?: React.ReactNode;
}
```

[See it working](../previews/GameKey.html) (open the file in a browser).
