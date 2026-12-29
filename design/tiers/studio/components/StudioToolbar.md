# StudioToolbar

StudioToolbar is the 32px bar under the menu bar: the short list of commands people use constantly, in three zones.

You provide `leading`, `center` and `trailing` content, using `StudioToolbar.Group` to cluster related Buttons and `StudioToolbar.Title` for the title.

- Leading: the sidebar toggle, then the title. The title names the open scene or document in under 15 characters ("Harbor"), never Studio itself.
- Centre: the controls used most, in at most three groups by function (tools, playback). Order groups by how often they are used.
- Trailing: search, then the one `primary` Button for the view (Build). Never two primary buttons.
- Prefer icon-only Buttons with a tooltip for familiar commands. Use a text label where no icon is clear, and keep a text-labelled button apart from icon buttons so the two do not read as one control.
- Do not crowd it. If something is used weekly rather than hourly, it lives in the menu bar only. Everything in the toolbar is also in the menu bar.
- The bar is neutral `bg-raised`. Only the primary action takes `accent`. A pressed tool takes `toggle-on`, so "this is on" and "press this next" never look alike.

## Props

```ts
export interface StudioToolbarProps {
  /** Left zone: sidebar toggle, then the title of the open scene or document. Always visible. */
  leading?: React.ReactNode;
  /** Centre zone: the tools and controls used most. */
  center?: React.ReactNode;
  /** Right zone: search, then the one primary action. Always visible. */
  trailing?: React.ReactNode;
  /** Accessible name. */
  label?: string;
  className?: string;
}
```

[See it working](../previews/StudioToolbar.html) (open the file in a browser).
