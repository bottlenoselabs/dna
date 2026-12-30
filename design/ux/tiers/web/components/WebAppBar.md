# WebAppBar

WebAppBar is the bar across the top of every page: the logo and site name, the main links, and one or two actions.

You provide `brand`, the `logo`, `links` and `actions`.

- 56px tall on `bg-panel`, with a divider under it and no shadow.
- The link for the current page is marked with `current`. It gets a neutral `bg-raised` fill, not blue: it shows where you are, not something to click.
- At most six links. Under 720px wide they are hidden; put them in a menu.
- Actions on the right are `WebButton`s, `text` or `default`. The primary action belongs in the page, not the bar.
- The logo is the Bottlenose Labs mark at 32 to 40px wide, as drawn.
- **Blazor:** `MudAppBar` with `Elevation="0"`, holding `MudButton`s or `MudNavLink`s. The current link needs the CSS override in the Web tier page so it is neutral.

## Props

```ts
export interface WebAppBarProps {
  /** The site's name. */
  brand: React.ReactNode;
  /** The logo mark, 32 to 40px wide. */
  logo?: React.ReactNode;
  href?: string;
  /** At most six. */
  links?: WebAppBarLink[];
  onNavigate?: (id: string) => void;
  navLabel?: string;
  /** Right side: one or two `WebButton`s. */
  actions?: React.ReactNode;
  className?: string;
}
```

[See it working](../previews/WebAppBar.html) (open the file in a browser).
