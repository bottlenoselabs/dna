# StudioButton

StudioButton runs a command or toggles a tool. It is 24px tall with a `label`-style caption.

You provide the label as children (short, sentence case, verb first: "Add component", "Bake lighting") and an `onClick`.

- `default` for most commands. `primary` for the single main action of a view (Build, Save, Create); never two in one toolbar. `ghost` for header and toolbar actions that should stay quiet until hovered.
- Give `pressed` to make a toggle. Use it for independent on/off states (Grid, Record, Assistant). For one choice among several (Select, Move, Rotate, Scale) use `StudioSegmentedControl`. A pressed button fills with `toggle-on`, a bright neutral: it shows a state that is already on, so it must not look like the `primary` action.
- `danger` for an action that destroys data, in a `StudioDialog` or beside the thing it removes. It is an ordinary button with its label in `error`, as Apple's destructive style is: red text, not a red fill. A danger button is never `primary`.
- `block` fills the container width: use it for "Add component" at the foot of an inspector.
- Pass a `StudioIcon` as `icon`. With no children the button becomes a 24px square: give it an `aria-label` and wrap it in a `StudioTooltip`. Use icon-only buttons for tools and commands whose icon is familiar (Play, Move, Add); keep a text label for anything specific to Studio (Bake lighting, Build).
- Do not pair an icon button and a text button so closely that they read as one control.
- Do not use a button for navigation between views; use `StudioTabBar`.

## Props

```ts
export interface StudioButtonProps {
  /** Visual weight. `primary` is the one main action of a view; `ghost` has no outline until hovered; `danger` marks an action that destroys data. Default `default`. */
  variant?: 'default' | 'primary' | 'ghost' | 'danger';
  /** In a Dialog, start keyboard focus on this button. */
  autoFocus?: boolean;
  /** Makes the button a toggle and sets its state (tool buttons: Move, Rotate, Scale). */
  pressed?: boolean;
  /** Fill the container's width. */
  block?: boolean;
  disabled?: boolean;
  /** An `Icon` placed before the label. With no children the button is a 24px square and needs an `aria-label`. */
  icon?: React.ReactNode;
  title?: string;
  'aria-label'?: string;
  type?: 'button' | 'submit';
  onClick?: (e: React.MouseEvent) => void;
  /** The label: short, sentence case. */
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioButton.html) (open the file in a browser).
