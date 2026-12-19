Dropdown picks one value from a short list of mutually exclusive options: light type, shadow mode, quality level.

You provide `options` (`value`, `label`), the `value` with `onChange` (or a `defaultValue`), and a `label` naming the property. Its width comes from its container or `style`.

- The button always shows the current value. Do not use a dropdown to run commands; put commands in a `Menu`.
- Option labels are nouns or short phrases in sentence case: "Two sided", "Shadows only".
- Two options that are opposites ("On" / "Off") are a `Checkbox`. More than about twelve options need a searchable list instead.
- The open list marks the current value with a checkmark and can extend outside its panel.
- Down arrow opens the list; Up and Down move; Enter chooses; Escape closes and keeps the old value.
