Checkbox turns one independent option on or off: "Cast shadows", "Static", "Loop".

You provide the label as children and `checked` with `onChange` (or `defaultChecked`).

- Label the option, not the action: "Receive shadows", not "Enable shadow receiving". Sentence case, no full stop.
- The change applies at once. Do not pair a checkbox with an Apply button inside a panel.
- Use `indeterminate` when several objects are selected and they disagree. Clicking it turns the option on for all.
- For a choice between more than two named values use `Dropdown`. For a tool or view mode in a toolbar use a `pressed` Button.
- A checkbox with no visible label needs an `aria-label`.
