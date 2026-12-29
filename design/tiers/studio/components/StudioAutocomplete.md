# StudioAutocomplete

StudioAutocomplete is a text field that suggests matches as you type and commits to one of them: pick an asset, a component or a script by name.

You provide `options` (`value`, `label`, and optionally `detail`, `icon`), the `value` with `onChange` (or a `defaultValue`), and a `label`.

- Use it when there are too many options to scan, and people know part of the name. For a dozen fixed options use `StudioDropdown`.
- `multiple` holds several values: each shows as a removable `StudioChip` in the field, the list stays open with checkmarks, and Backspace in an empty field removes the last one. `value` is an array.
- `dropType` lets a matching item be dragged onto the field instead of typed: an asset from the `StudioAssetBrowser` onto a Material field. The dropped item must be one of the options.
- The value is always one of the options. Text that matches nothing is discarded when the field loses focus.
- `detail` shows on the right in mono: the folder, the type. Matching looks at the label and the detail.
- Up to eight suggestions show; type more to narrow. "No matches" shows when nothing fits; change it with `emptyText`.
- Down opens the list, Up and Down move, Enter chooses, Escape closes and keeps the old value.

## Props

```ts
export interface StudioAutocompleteProps {
  options: AutocompleteOption[];
  /** One value, or an array with `multiple`. */
  value?: string | number | Array<string | number>;
  defaultValue?: string | number | Array<string | number>;
  onChange?: (value: any, option: AutocompleteOption | null) => void;
  /** Hold several values, shown as removable chips. */
  multiple?: boolean;
  /** Accept a dragged item of this type whose value, name or id matches an option. */
  dropType?: string | string[];
  /** Accessible name. */
  label?: string;
  placeholder?: string;
  /** Shown at the left when nothing is chosen, such as `search`. */
  icon?: React.ReactNode;
  /** Most suggestions shown at once. Default 8. */
  maxRows?: number;
  /** Default "No matches". */
  emptyText?: string;
  invalid?: boolean;
  disabled?: boolean;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioAutocomplete.html) (open the file in a browser).
