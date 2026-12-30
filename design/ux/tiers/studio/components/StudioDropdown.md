# StudioDropdown

StudioDropdown picks one value from a short list of mutually exclusive options: light type, shadow mode, quality level.

You provide `options` (`value`, `label`), the `value` with `onChange` (or a `defaultValue`), and a `label` naming the property. Its width comes from its container or `style`.

- The button always shows the current value. Do not use a dropdown to run commands; put commands in a `StudioMenu`.
- Option labels are nouns or short phrases in sentence case: "Two sided", "Shadows only".
- Two options that are opposites ("On" / "Off") are a `StudioCheckbox`. More than about twelve options need a searchable list instead.
- The open list marks the current value with a checkmark and can extend outside its panel.
- Down arrow opens the list; Up and Down move; Enter chooses; Escape closes and keeps the old value.

## Props

```ts
export interface StudioDropdownProps {
  options: DropdownOption[];
  /** Controlled value. Give `defaultValue` instead to let the control keep its own state. */
  value?: string | number;
  defaultValue?: string | number;
  onChange?: (value: string | number) => void;
  /** The property name, for assistive tech: "Light type". */
  label?: string;
  /** Outline the control in `error`. */
  invalid?: boolean;
  placeholder?: string;
  disabled?: boolean;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioDropdown.html) (open the file in a browser).
