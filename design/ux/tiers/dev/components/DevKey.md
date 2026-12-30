# DevKey

DevKey shows a button a developer presses in the Dev tier: a key cap on keyboard, a button on a controller.

You provide an `action` and the `device`, or the key's text as children.

- Actions are `move`, `change`, `confirm`, `back`, `open` and `next`. The glyph comes from the device, so the same hint reads "Enter" on keyboard and "A" on a controller.
- Follow the device used last, and switch the moment the other one is used.
- Pair it with one verb. Use `DevHints` for a row of them.
- `open` is the chord that opens the debug menu: `` ` `` on keyboard and both sticks pressed on a controller, for now.
- It scales with the dev scale like everything else in the Dev tier.
- This is a Dev-tier component. In player menus use `GameKey`.

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

export interface DevKeyProps {
  device?: DevDevice;
  /** Draws the glyph for this action on the current device. */
  action?: DevAction;
  /** Forces a round cap, as for a controller face button. */
  round?: boolean;
  /** A literal key, when no action is given. */
  children?: React.ReactNode;
  className?: string;
}
```

[See it working](../previews/DevKey.html) (open the file in a browser).
