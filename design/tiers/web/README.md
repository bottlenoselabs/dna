# Web tier (React and MudBlazor)

> **For:** Anyone visiting a site or using a web app. **Components:** 13, all named `Web…`. **Shared rules and tokens:** [foundations](../../foundations/README.md).

## In this folder

| Path | What it holds |
|---|---|
| `README.md` | This page: the tier's rules |
| `components/` | One file per component: when to use it, the rules, its props |
| `previews/` | Every component and the mockup, working. Open `previews/index.html` in a browser |
| [`react/`](react/README.md) | The components as working React, with styles and types |
| [`blazor/`](blazor/README.md) | The MudBlazor theme in C#, its CSS, and the component map |
| [`coming-from-mudblazor.md`](coming-from-mudblazor.md) | Every MudBlazor component beside what this system offers |

## Components, in build order

1. [`WebPage`](components/WebPage.md)
2. [`WebButton`](components/WebButton.md)
3. [`WebAppBar`](components/WebAppBar.md)
4. [`WebFooter`](components/WebFooter.md)
5. [`WebHero`](components/WebHero.md)
6. [`WebSection`](components/WebSection.md)
7. [`WebCard`](components/WebCard.md)
8. [`WebChip`](components/WebChip.md)
9. [`WebStatus`](components/WebStatus.md)
10. [`WebTable`](components/WebTable.md)
11. [`WebAlert`](components/WebAlert.md)
12. [`WebCode`](components/WebCode.md)
13. [`WebTextField`](components/WebTextField.md)

Mockup: `previews/WebMockup.html`.

---

Websites and web apps are built from the `Web…` components. There are two ways to use them. In React, the components in this system are the implementation. In Blazor, they are built from MudBlazor in C# only: you write no TypeScript or JavaScript, MudBlazor ships the little script it needs itself, and everything from Set up onward on this page is C#, Razor and CSS.

The web tier keeps the colours, the colour meanings, the two typefaces and the icons. It gives up Studio's density: text is larger, rows are taller, and pages scroll.

## Set up

1. Add the `MudBlazor` package and its services (`builder.Services.AddMudServices()`).
2. Copy the IBM Plex Sans (400, 600) and IBM Plex Mono (400, 500) `.woff2` files into `wwwroot/fonts`, with IBM's `LICENSE.txt`.
3. Add `BottlenoseTheme.cs` and the CSS below.
4. In `MainLayout.razor`, fix the theme to dark:

```razor
<MudThemeProvider Theme="BottlenoseTheme.Theme" IsDarkMode="true" />
<MudPopoverProvider />
<MudDialogProvider />
```

There is no light theme, so do not add a dark-mode toggle.

## The theme

Written against the MudBlazor 8 theme API. The typography class names (`DefaultTypography`, `H1Typography` and so on) changed in version 7, so check them against the version you install.

```csharp
using MudBlazor;

public static class BottlenoseTheme
{
    private static readonly string[] Sans = ["IBM Plex Sans", "system-ui", "sans-serif"];

    public static readonly MudTheme Theme = new()
    {
        PaletteDark = new PaletteDark
        {
            Black = "#141518",                      // bg-viewport
            White = "#e6e8eb",                      // text
            Primary = "#4c9dff",                    // accent: what you can act on next
            PrimaryContrastText = "#141518",        // on-accent
            Secondary = "#c5cad3",                  // toggle-on: what is already selected
            SecondaryContrastText = "#141518",      // on-toggle
            Tertiary = "#9aa1ac",                   // text-muted
            TertiaryContrastText = "#141518",
            Info = "#9aa1ac",                       // neutral: information is not a status colour
            InfoContrastText = "#141518",
            Success = "#35c9b0", SuccessContrastText = "#141518",
            Warning = "#f5c04a", WarningContrastText = "#141518",
            Error = "#f4706a", ErrorContrastText = "#141518",
            Dark = "#2a2d33",                       // bg-raised
            DarkContrastText = "#e6e8eb",
            TextPrimary = "#e6e8eb",
            TextSecondary = "#9aa1ac",
            TextDisabled = "rgba(230,232,235,0.38)",
            ActionDefault = "#9aa1ac",
            ActionDisabled = "rgba(230,232,235,0.26)",
            ActionDisabledBackground = "rgba(230,232,235,0.12)",
            Background = "#141518",
            BackgroundGray = "#1e2024",
            Surface = "#1e2024",                    // bg-panel
            DrawerBackground = "#1e2024",
            DrawerText = "#9aa1ac",
            DrawerIcon = "#9aa1ac",
            AppbarBackground = "#1e2024",
            AppbarText = "#e6e8eb",
            LinesDefault = "#3a3e46",               // divider
            LinesInputs = "#6b7280",                // border-strong
            TableLines = "#3a3e46",
            TableStriped = "rgba(230,232,235,0.03)",
            TableHover = "rgba(230,232,235,0.06)",
            Divider = "#3a3e46",
            DividerLight = "#2a2d33",
            Skeleton = "#2a2d33",
            OverlayDark = "rgba(10,11,13,0.6)",     // scrim
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "4px",            // radius-md
            DrawerWidthLeft = "256px",
            AppbarHeight = "56px",
        },
        Typography = new Typography
        {
            Default   = new DefaultTypography   { FontFamily = Sans, FontSize = "1rem",     FontWeight = "400", LineHeight = "1.5",   LetterSpacing = "normal" },
            H1        = new H1Typography        { FontFamily = Sans, FontSize = "2.5rem",   FontWeight = "600", LineHeight = "1.2",   LetterSpacing = "-0.02em" }, // web-display
            H2        = new H2Typography        { FontFamily = Sans, FontSize = "1.5rem",   FontWeight = "600", LineHeight = "1.333", LetterSpacing = "normal" },  // web-title
            H3        = new H3Typography        { FontFamily = Sans, FontSize = "1.125rem", FontWeight = "600", LineHeight = "1.556", LetterSpacing = "normal" },  // web-subtitle
            H4        = new H4Typography        { FontFamily = Sans, FontSize = "1rem",     FontWeight = "600", LineHeight = "1.5",   LetterSpacing = "normal" },
            H5        = new H5Typography        { FontFamily = Sans, FontSize = "1rem",     FontWeight = "600", LineHeight = "1.5",   LetterSpacing = "normal" },
            H6        = new H6Typography        { FontFamily = Sans, FontSize = "1rem",     FontWeight = "600", LineHeight = "1.5",   LetterSpacing = "normal" },
            Subtitle1 = new Subtitle1Typography { FontFamily = Sans, FontSize = "1rem",     FontWeight = "600", LineHeight = "1.5",   LetterSpacing = "normal" },
            Subtitle2 = new Subtitle2Typography { FontFamily = Sans, FontSize = "0.875rem", FontWeight = "600", LineHeight = "1.43",  LetterSpacing = "normal" },
            Body1     = new Body1Typography     { FontFamily = Sans, FontSize = "1rem",     FontWeight = "400", LineHeight = "1.5",   LetterSpacing = "normal" },  // web-body
            Body2     = new Body2Typography     { FontFamily = Sans, FontSize = "0.875rem", FontWeight = "400", LineHeight = "1.43",  LetterSpacing = "normal" },  // web-small
            Button    = new ButtonTypography    { FontFamily = Sans, FontSize = "0.875rem", FontWeight = "600", LineHeight = "1.43",  LetterSpacing = "normal", TextTransform = "none" },
            Caption   = new CaptionTypography   { FontFamily = Sans, FontSize = "0.75rem",  FontWeight = "400", LineHeight = "1.333", LetterSpacing = "normal" },
            Overline  = new OverlineTypography  { FontFamily = Sans, FontSize = "0.6875rem", FontWeight = "600", LineHeight = "1.455", LetterSpacing = "0.06em", TextTransform = "uppercase" }, // panel-title
        },
        Shadows = FlatShadows(),
    };

    // Depth by lightness: nothing casts a shadow except surfaces that float (menus, popovers, dialogs).
    private static Shadows FlatShadows()
    {
        var shadows = new Shadows();
        for (var i = 0; i < shadows.Elevation.Length; i++)
            shadows.Elevation[i] = i >= 8 ? "0 8px 24px rgba(0,0,0,0.5)" : "none";
        return shadows;
    }
}
```

## The CSS MudBlazor has no slot for

```css
@font-face { font-family: "IBM Plex Sans"; font-weight: 400; src: url("fonts/IBMPlexSans-Regular.woff2") format("woff2"); font-display: swap; }
@font-face { font-family: "IBM Plex Sans"; font-weight: 600; src: url("fonts/IBMPlexSans-SemiBold.woff2") format("woff2"); font-display: swap; }
@font-face { font-family: "IBM Plex Mono"; font-weight: 400; src: url("fonts/IBMPlexMono-Regular.woff2") format("woff2"); font-display: swap; }
@font-face { font-family: "IBM Plex Mono"; font-weight: 500; src: url("fonts/IBMPlexMono-Medium.woff2") format("woff2"); font-display: swap; }

:root {
  --bn-font-mono: "IBM Plex Mono", ui-monospace, monospace;
  --bn-axis-x: #ff5c6c;
  --bn-axis-y: #9bdb4d;
  --bn-axis-z: #3d8bff;
}

/* Numbers are data. */
code, kbd, pre, .bn-value { font-family: var(--bn-font-mono); font-variant-numeric: tabular-nums; }

/* The current page is "selected", so it is neutral, not blue. */
.mud-nav-link.active:not(.mud-nav-link-disabled) {
  color: var(--mud-palette-text-primary);
  background-color: var(--mud-palette-dark);
}
.mud-nav-link.active:not(.mud-nav-link-disabled) .mud-nav-link-icon { color: inherit; }

/* Blue is the focus ring everywhere. */
:focus-visible { outline: 2px solid var(--mud-palette-primary); outline-offset: 2px; }
```

The two `.mud-nav-link` selectors reach into MudBlazor's own class names, which can change between versions. Check them after an upgrade.

## Rules for MudBlazor parameters

| Meaning | Use | Not |
|---|---|---|
| The one primary action on a view | `Variant.Filled` with `Color.Primary` | Two filled buttons side by side |
| Any other action | `Variant.Outlined` or `Variant.Text` with `Color.Default` | `Color.Primary` text buttons everywhere |
| Destructive action | `Variant.Text` with `Color.Error`, never the default button | `Variant.Filled` with `Color.Error` |
| Something already selected or on | `Color.Secondary`: `MudToggleGroup`, `MudChipSet SelectedColor`, selected table rows | `Color.Primary` |
| Checked checkbox, radio, switch | `Color.Primary` (Apple's convention, as in Studio) | |
| The active tab marker | `MudTabs` with the default primary slider | Filling the whole tab |
| Status | `Color.Success`, `Color.Warning`, `Color.Error`, always with a word or icon | Colour alone |
| Surfaces | `Elevation="0"`, stepping `Background` → `Surface` → `Dark` | Shadows on cards and app bars |
| Text fields and selects | `Variant.Outlined`, `Margin.Dense` | `Variant.Filled` |
| Result of an action | `MudAlert` in the page, next to what it is about | `MudSnackbar` for anything a person must not miss |

`MudSwitch` is fine on the web for a setting that applies the moment it is flipped. Studio has no switch because a 24px row has no room for one.

## Layout

- Content sits in `MudContainer MaxWidth="MaxWidth.Large"`; running text is at most 72 characters wide.
- `MudGrid Spacing="6"` (24px) between cards; 48px between page sections; 64px of padding in a hero.
- One `web-display` title per page. Section titles are `web-title`.
- Tools and dashboards may go denser: `Dense="true"` on `MudTable`, `MudList` and `MudDataGrid`, with `web-small` text. Never below 14px on the web.
- App bar 56px, navigation drawer 256px. Under the `Md` breakpoint the drawer becomes temporary.

## Components

The web tier has 13 components, all named `Web…`. In React, use them as they are. In Blazor, build each one from the MudBlazor component beside it, with the parameters in that component's guidelines.

| Web component | In Blazor |
|---|---|
| `WebButton` | MudButton |
| `WebAppBar` | MudAppBar |
| `WebHero` | MudGrid + MudText |
| `WebSection` | MudText Typo.h2 |
| `WebCard` | MudCard |
| `WebChip` | MudChip |
| `WebStatus` | MudChip (dot) or MudBadge |
| `WebTable` | MudTable |
| `WebAlert` | MudAlert |
| `WebCode` | MudPaper + code |
| `WebTextField` | MudTextField |
| `WebFooter` | footer + MudLink |
| `WebPage` | MudContainer |

For anything a site needs that is not in this list, use the MudBlazor component with the rules above. The [Coming from MudBlazor](coming-from-mudblazor.md) page lists every MudBlazor component beside its Studio twin, which shows how the same idea is handled in Studio. Three editor ideas have no place on the web and stay editor-only: `StudioNumberScrubber`, `StudioVectorField` and `StudioDockLayout`.

## Logo on the web

The logo gradient is the only gradient on a page. Do not echo it in buttons, headings or backgrounds.
