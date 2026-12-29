# StudioListBox

StudioListBox shows a scrolling list of rows to pick from: scenes, layers, presets.

You provide `options` (`value`, `label`, and optionally `icon`, `trailing`, `disabled`), the `value` with `onChange` (or a `defaultValue`), and a `label`. Set `rows` to fix how many rows show before it scrolls.

- The selected row fills with `toggle-on`, the same neutral fill as a pressed Button or the chosen segment. It marks what is chosen, so it never uses `accent`.
- `multiple` lets several rows be on at once: each shows a checkmark, `value` is an array, and Space toggles the focused row. Shift-click, or Shift with Up and Down, selects a run of rows.
- Use a list when the options are data people recognise by name and there may be many. For up to about a dozen fixed options use `StudioDropdown`.
- Up and Down move, Home and End jump. In a single list moving also selects.

## Props

```ts
export interface StudioListBoxProps {
  options: ListBoxOption[];
  /** One value, or an array when `multiple`. */
  value?: string | number | Array<string | number>;
  defaultValue?: string | number | Array<string | number>;
  onChange?: (value: any) => void;
  multiple?: boolean;
  /** Rows shown before the list scrolls. */
  rows?: number;
  /** Accessible name. */
  label?: string;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioListBox.html) (open the file in a browser).
