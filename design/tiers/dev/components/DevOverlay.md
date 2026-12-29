# DevOverlay

DevOverlay is the layer the Dev tier draws on, over the running game. It places things in the corners and sets the dev scale for everything inside it.

You provide content for `topLeft`, `topRight`, `bottomLeft`, `bottomRight` and `center`, and the `scale`.

- There is one overlay, covering the whole game view. Every other Dev component goes inside it.
- `scale` is the dev scale: 1 on a desk, 1.5 on a handheld, 2 on a television, as starting values. It multiplies every size inside. Never scale one component alone.
- Corners are inset 5% from each edge, inside the safe area. Pass `safe={false}` only when the game runs in a desktop window.
- Passive readouts go in the top corners. Windows go in the bottom corners. The centre is for `DevMenu` only.
- It takes no input itself and lets every button through to the game. Only a focused `DevMenu` or `DevWindow` takes input.
- `hints` shows button hints along the bottom edge. Show them while a Dev surface has focus.
- Things in one corner stack with a `space-1` gap and never overlap.
- The whole overlay is compiled out of shipping builds.

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

export interface DevHint { action?: DevAction; key?: string; label: string; }

export interface DevOverlayProps {
  /** The dev scale: 1 on a desk, 1.5 on a handheld, 2 on a television. Sets `--ds` for everything inside. */
  scale?: number;
  /** Keep the corners inside the 5% safe area. Default true. Pass false only on a desktop window. */
  safe?: boolean;
  topLeft?: React.ReactNode;
  topRight?: React.ReactNode;
  bottomLeft?: React.ReactNode;
  bottomRight?: React.ReactNode;
  /** The centre is for the debug menu only. */
  center?: React.ReactNode;
  /** Button hints along the bottom edge. */
  hints?: DevHint[];
  device?: DevDevice;
  children?: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/DevOverlay.html) (open the file in a browser).
