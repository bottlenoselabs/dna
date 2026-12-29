# StudioBreadcrumbs

StudioBreadcrumbs shows where you are in a hierarchy and lets you jump back up it: a folder path in the asset browser, a prefab nested inside prefabs.

You provide `items` from the root to the current place (`id`, `label`, optional `icon`) and handle `onSelect(id)`.

- The last item is the current place. It is plain text, not a link.
- When there are more than `max` items (default 4), the middle ones fold into a "more" menu; the root and the last ones stay visible.
- Give an icon to the root and the current item at most.
- It shows location, not history. Do not use it as a back button.

## Props

```ts
export interface StudioBreadcrumbsProps {
  /** From the root to the current place. */
  items: BreadcrumbItem[];
  onSelect?: (id: string | number) => void;
  /** Items shown before the middle folds into a menu. Default 4. */
  max?: number;
  /** Accessible name. Default "Path". */
  label?: string;
  className?: string;
}
```

[See it working](../previews/StudioBreadcrumbs.html) (open the file in a browser).
