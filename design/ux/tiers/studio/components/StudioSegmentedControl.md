# StudioSegmentedControl

StudioSegmentedControl picks one of a few closely related options that sit side by side: the active tool, a coordinate space, a shading mode.

You provide `options` (`value`, `label`, and optionally `icon`, `shortcut`, `disabled`), the `value` with `onChange` (or a `defaultValue`), and a `label` naming the group.

- Two to five segments. More than that is a `StudioDropdown`.
- All segments are the same kind of thing and exactly one is on. For independent on/off options use separate `pressed` Buttons or Checkboxes.
- The segment that is on fills with `toggle-on`, the same as a pressed Button. It is a state, so it never uses `accent`.
- Use either text in every segment or an icon in every segment, never a mix. With `iconOnly`, each segment's `label` becomes its accessible name and tooltip, with its `shortcut`.
- Labels are one word where possible, sentence case.
- It is one Tab stop. Left and Right move and select.

## Props

```ts
export interface StudioSegmentedControlProps {
  options: SegmentOption[];
  value?: string | number;
  defaultValue?: string | number;
  onChange?: (value: string | number) => void;
  /** Accessible name of the group. */
  label?: string;
  /** Show icons only; each label becomes the accessible name and tooltip. */
  iconOnly?: boolean;
  disabled?: boolean;
  className?: string;
}
```

[See it working](../previews/StudioSegmentedControl.html) (open the file in a browser).
