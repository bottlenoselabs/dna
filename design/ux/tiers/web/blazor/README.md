# Blazor with MudBlazor

The web tier in Blazor is built from MudBlazor, in C# only. You write no TypeScript or JavaScript; MudBlazor ships the little script it needs itself.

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

`BottlenoseTheme.cs` and `bottlenose.css` are in this folder. The theme is written against the MudBlazor 8 theme API. The typography class names changed in version 7, so check them against the version you install. The two `.mud-nav-link` selectors in the CSS reach into MudBlazor's own class names; check them after an upgrade.

## Which MudBlazor component

Build one Razor component per `Web…` component, with the same name, wrapping the MudBlazor component beside it. Each component's file in `../components/` ends with the exact parameters to use.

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
