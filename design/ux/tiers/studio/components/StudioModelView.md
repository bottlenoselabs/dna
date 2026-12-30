# StudioModelView

StudioModelView shows a 3D model so someone can turn it around and judge it.

You provide the `mesh`. In Studio the engine draws the model; this component is the frame, the controls and the rules around it.

- Use it wherever a model is looked at: a take, a finished asset. For placing a model in a scene use the game view.
- Drag, or press Left and Right, to turn it. The turn button spins it slowly so both hands are free; it stops when pressed again.
- It turns only around the upright axis, seen from slightly above. That is enough to judge a shape, and it cannot get lost. There is no zoom, pan or free orbit here.
- The model is neutral: flat shading in greys on `bg-viewport`, so its shape reads before its colour. Show its real materials in the game, with "Try in game".
- `grounded` draws the ground under it, so it is clear where it will stand.
- `info` holds one fact in mono, such as the triangle count. Say what it means for the game near it in plain words.
- `bare` is a small still picture with no controls, for lists such as `StudioTakes`.
- `wireframe` is for people who want to see the triangles. It is off by default.

## Props

```ts
export interface StudioModelViewProps {
  /** The model's triangles. In Studio the engine draws the model; this is what the reference draws. */
  mesh: StudioMesh;
  /** Turn, in degrees. Leave out to let the view keep it. */
  rotation?: number;
  defaultRotation?: number;
  onRotate?: (degrees: number) => void;
  /** Draws the ground under it. */
  grounded?: boolean;
  /** 0 to 1: how much of the view it fills. */
  scale?: number;
  wireframe?: boolean;
  label?: string;
  /** Short mono fact, such as "1,240 triangles". */
  info?: string;
  actions?: React.ReactNode;
  height?: number;
  width?: number;
  /** A small still picture with no controls, for a list. */
  bare?: boolean;
  className?: string;
}
```

[See it working](../previews/StudioModelView.html) (open the file in a browser).
