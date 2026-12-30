# StudioRadioGroup

StudioRadioGroup picks one of two to five mutually exclusive options that are all worth seeing at once: pivot mode, coordinate space.

You provide `options` (`value`, `label`), the `value` with `onChange` (or a `defaultValue`), and a `label` naming the group.

- Use radios when seeing every option helps the choice. More than five options, or little room, is a `StudioDropdown`. Options that can combine are `StudioCheckbox`es.
- One option is always selected. Do not start with none.
- Labels are nouns in sentence case: "Local", "World".
- `direction="horizontal"` only for two or three short labels.
- Arrow keys move the selection inside the group; Tab leaves it.

## Props

```ts
export interface StudioRadioGroupProps {
  options: RadioOption[];
  value?: string | number;
  defaultValue?: string | number;
  onChange?: (value: string | number) => void;
  /** Accessible name of the group. */
  label?: string;
  /** Default `vertical`. */
  direction?: 'vertical' | 'horizontal';
  disabled?: boolean;
  name?: string;
  className?: string;
}
```

[See it working](../previews/StudioRadioGroup.html) (open the file in a browser).
