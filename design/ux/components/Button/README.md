Button runs a command or toggles a tool. It is 24px tall with a `label`-style caption.

You provide the label as children (short, sentence case, verb first: "Add component", "Bake lighting") and an `onClick`.

- `default` for most commands. `primary` for the single main action of a view (Build, Save, Create); never two in one toolbar. `ghost` for header and toolbar actions that should stay quiet until hovered.
- Give `pressed` to make a toggle. Use it for independent on/off states (Grid, Record, Assistant). For one choice among several (Select, Move, Rotate, Scale) use `SegmentedControl`. A pressed button fills with `toggle-on`, a bright neutral: it shows a state that is already on, so it must not look like the `primary` action.
- `danger` for an action that destroys data, in a `Dialog` or beside the thing it removes. It is an ordinary button with its label in `error`, as Apple's destructive style is: red text, not a red fill. A danger button is never `primary`.
- `block` fills the container width: use it for "Add component" at the foot of an inspector.
- Pass an `Icon` as `icon`. With no children the button becomes a 24px square: give it an `aria-label` and wrap it in a `Tooltip`. Use icon-only buttons for tools and commands whose icon is familiar (Play, Move, Add); keep a text label for anything specific to this editor (Bake lighting, Build).
- Do not pair an icon button and a text button so closely that they read as one control.
- Do not use a button for navigation between views; use `TabBar`.
