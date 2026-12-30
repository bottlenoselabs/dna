# StudioIcon

StudioIcon draws one of the 63 interface icons in the current text colour.

You provide a `name` (see `Icon.names`, or the Icons asset group) and, when the icon stands alone, a `label`.

- Icons are 16px, drawn on a 16px canvas with a 1.25px round stroke so their weight matches `label` text beside them. Do not scale them up or down to add emphasis; 12px is only for disclosure chevrons.
- The icon takes the colour of its parent: `text` or `text-muted` at rest, `on-accent` inside a primary button or highlighted menu item, `on-toggle` inside anything selected or pressed. Colour it `success`, `warning` or `error` only for the four status icons, and always with a word or count beside it.
- There are no selected or filled variants. Selection is shown by the control (an `accent` fill), never by swapping the icon.
- An icon that carries meaning without visible text needs a `label`, or an `aria-label` on the button that holds it. An icon beside its own text label stays unlabelled so it is not read twice.
- One meaning per icon across all of Studio: `refresh` is always reimport or reload, `check` is always done or saved. If no icon clearly fits a command, use a text label instead.
- Do not mirror icons for right-to-left layouts except `chevron-right`, `undo` and `redo`, which show direction.

## Props

```ts
export interface StudioIconProps {
  /** Which icon to draw. */
  name: IconName;
  /** Pixel size of the square. Default 16; use 12 only for disclosure chevrons. */
  size?: number;
  /** Accessible name. Give it when the icon stands alone and carries meaning; omit it when a text label or the parent control's aria-label already says it. */
  label?: string;
  className?: string;
}
```

[See it working](../previews/StudioIcon.html) (open the file in a browser).
