# DevOverlay

DevOverlay is the layer the Dev tier draws on, over the running game. It places things in the corners and sets the dev scale for everything inside it.

You provide content for `topLeft`, `topRight`, `bottomLeft` and `bottomRight`, and the `scale`.

- There is one overlay, covering the whole game view. Every other Dev component goes inside it.
- `scale` is the dev scale: 1 on a desk, 1.5 on a handheld, 2 on a television, as starting values. It multiplies every size inside. Never scale one component alone.
- Corners are inset 5% from each edge, inside the safe area. Pass `safe={false}` only when the game runs in a desktop window.
- Passive readouts go in the top corners. Windows go in the bottom corners. `DevMenu` goes in the top right corner, where its collapsed title bar sits, so it opens in place. Nothing goes in the centre.
- `paused` shows "Paused" at the bottom edge whenever the game's clock is stopped, whatever stopped it.
- `fill` is the whole safe area. Only the three profile views may use it, one at a time; while one is shown, hide the corners.
- `opacity` is how solid every Dev surface is, from 40% to 100%, so the game can be played with overlays open. It is one setting in the debug menu and applies to everything inside. Text, blocks, graphs and the focused row stay fully solid.
- It takes no input itself and lets every button through to the game. Only a focused `DevMenu` or `DevWindow` takes input.
- `hints` shows button hints along the bottom edge. Show them while a Dev surface has focus.
- Things in one corner stack with a `space-1` gap and never overlap.
- A published game has no overlay unless the developer chooses to include the Dev tier.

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
  /** The whole safe area. Only the three profile views may use it, one at a time. */
  fill?: React.ReactNode;
  /** How solid Dev surfaces are, 0.4 to 1. Text, blocks and the focused row stay fully solid. Sets `--dv-alpha`. */
  opacity?: number;
  /** Button hints along the bottom edge. */
  hints?: DevHint[];
  /** The game's clock is stopped. Shows "Paused" at the bottom edge, beside the hints. Not shown under `fill`; give `DevProfileTimeHistory` its own `paused`. */
  paused?: boolean;
  device?: DevDevice;
  children?: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/DevOverlay.html) (open the file in a browser).
