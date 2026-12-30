# DevHints

DevHints is a row of button hints: what each button does right now, with glyphs for the device in the hand.

You provide `hints`, each with an `action` (or a literal `key`) and a `label`, and the `device`.

- Show it whenever a Dev surface has focus. On a controller there is no other way to discover what the buttons do.
- List only what works on the focused surface, in the order move, change, confirm, back.
- Labels are one verb: "Move", "Change", "Select", "Close".
- `DevMenu` draws its own hints. `DevOverlay` takes `hints` for the bottom edge of the screen.
- Hints are muted text. They describe; they are not buttons.

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

export interface DevHint { action?: DevAction; key?: string; label: string; }

export interface DevHintsProps {
  device?: DevDevice;
  hints: DevHint[];
  className?: string;
}
```

[See it working](../previews/DevHints.html) (open the file in a browser).
