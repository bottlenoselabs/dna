# WebButton

WebButton runs an action or goes somewhere. It is 36px tall with a 14px semibold label.

You provide the label as children and an `onClick`, or an `href` to make it a link.

- `primary` is the one main action on a view: filled in `accent`. Never two side by side.
- `default` is any other action: outlined.
- `text` is quiet, for app bars and for the action inside a `WebAlert`.
- `danger` is destructive: red text, never filled, never the default action. Confirm before it acts.
- Labels are sentence case and start with a verb: "Get started", "Read the docs".
- A button that only navigates takes `href`, so it is a real link.
- **Blazor:** `MudButton`. Primary is `Variant.Filled` with `Color.Primary`; default is `Variant.Outlined`; text is `Variant.Text`; danger is `Variant.Text` with `Color.Error`.

## Props

```ts
export interface WebButtonProps {
  /** `primary`: the one main action on a view. `default`: any other action. `text`: quiet, for toolbars and app bars. `danger`: destructive, red text, never filled. */
  variant?: 'default' | 'primary' | 'text' | 'danger';
  /** Renders a link that looks like a button. */
  href?: string;
  type?: 'button' | 'submit';
  disabled?: boolean;
  onClick?: (e: React.MouseEvent) => void;
  'aria-label'?: string;
  /** Sentence case, verb first: "Get started". */
  children?: React.ReactNode;
  className?: string;
}
```

[See it working](../previews/WebButton.html) (open the file in a browser).
