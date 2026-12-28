# Foundations

These are the parts of the Bottlenose Labs UI/UX system that every product shares. Both the editor and the player-facing interface are built on them.

## What the colours mean

- **Blue is what you can act on next.** `accent` is focus, the one primary action and the highlight under the pointer.
- **Grey is what is already chosen.** `toggle-on` is anything selected or on. A checked checkbox or radio is the one exception and stays blue, following Apple.
- **Status needs a word or an icon.** `success`, `warning` and `error` never appear alone.
- **Numbers are data.** Values are set in mono so digits line up.
- **The logo is the only gradient.** The Bottlenose Labs dolphin keeps its blue gradient (`#2d388a` to `#00aeef`). Nothing else in any tier uses a gradient, and the logo gradient is not reused for buttons, headings or backgrounds. The Logo card under Brand has the sizes and rules; the files are under Assets.

## Using the tokens

- Text is `text` or `text-muted` on any of the three surfaces. On an `accent` fill, text is `on-accent`.
- `divider` separates rows and sections. A control that needs a visible edge uses `border-strong`.
- Focus is a solid `accent` outline. On a `toggle-on` fill the focus outline is `bg-viewport`; on an `accent` fill it is `text`.
- Anything selected or on is a `toggle-on` fill with `on-toggle` content: selected rows in trees, lists and tables, the chosen segment, a pressed toggle button, a filter chip, the chosen day. It is a state, not an invitation, so it never uses `accent`.
- The item under the pointer in a menu or suggestion list is an `accent` fill: it is what will happen on click or Enter.
- An action that destroys data is a `danger` Button: an ordinary button with its label in `error`. It is never filled and never `primary`.
- A field with an invalid value is outlined in `error`, with the reason beneath it.
- A `EditorBadge` is the only place a status colour fills a shape, with `on-status` text.
- Axis colours never appear without their letter: write "X", "Y", "Z" beside the colour so the axis is readable without colour vision.
- A count that belongs to a status takes that status's colour: the error count on a filter chip or tab is an `error` badge, warnings a `warning` badge. Info and everything else stay neutral.
- Status colours never appear without a word or icon: "OK", "WARN", "ERROR" in the console, a count beside a mark in the status bar. Do not fill large areas with them.
- `radius-sm` for things inside panels, `radius-md` for buttons, tabs and panels, `radius-lg` only for surfaces that float.

## Tokens

Use the tokens by name. Never write a colour, size or radius as a raw value. `BottlenoseTokens.cs` has them as C# constants, `tokens.json` is the same data, and `tokens.css` is what the previews use.

Sizes are pixels at 1x for the editor. For the player tier they are pixels at a 1080p reference and scale with the output height.

### Colour

| Token | Value | Use |
|---|---|---|
| `bg-viewport` | `#141518` | Deepest surface: the 3D viewport, gutters between docked panels, the strip behind tab bars, and the inset fill of text and number fields. |
| `bg-panel` | `#1e2024` | Default panel background: hierarchy, inspector, asset browser, console. |
| `bg-raised` | `#2a2d33` | Panel headers, tab bars, toolbars, hovered rows, buttons at rest. |
| `divider` | `#3a3e46` | Hairlines between rows and sections inside a panel. Decorative only: never the sole boundary of a control. |
| `border-strong` | `#6b7280` | Control outlines (inputs, checkboxes, dropdowns) on bg-panel and bg-raised, where a 3:1 boundary is needed. |
| `text` | `#e6e8eb` | Primary text and icons on bg-viewport, bg-panel and bg-raised. |
| `text-muted` | `#9aa1ac` | Property labels, units, placeholder and disabled-adjacent text on bg-panel and bg-raised. |
| `accent` | `#4c9dff` | Focus rings, the one primary button, the highlight that follows the pointer or arrow keys in menus and suggestion lists, the active tab marker, checked boxes and radios, the timeline playhead, links on bg-panel. Text on an accent fill uses on-accent. Not used for something that is already selected or on: that is toggle-on. |
| `on-accent` | `#141518` | Text and icons on an accent fill: the primary button and the highlighted menu item. |
| `toggle-on` | `#c5cad3` | Fill of anything that is selected or on: a pressed toggle button, the chosen segment, a filter chip, the selected row in a tree, list or table, the chosen day in a calendar. A bright neutral, so a state is never mistaken for the primary action. |
| `on-toggle` | `#141518` | Text and icons on a toggle-on fill. |
| `axis-x` | `#ff5c6c` | X axis: gizmo handle, grid line, and the X field marker in vector inputs. Always paired with the letter X. |
| `axis-y` | `#9bdb4d` | Y axis: gizmo handle, grid line, and the Y field marker in vector inputs. Always paired with the letter Y. |
| `axis-z` | `#3d8bff` | Z axis: gizmo handle, grid line, and the Z field marker in vector inputs. Always paired with the letter Z. |
| `success` | `#35c9b0` | Status text and marks on bg-viewport, bg-panel and bg-raised: build passed, import finished, connected. A blue-leaning green so it is not told from error by red against green alone. Always paired with a word or icon. |
| `warning` | `#f5c04a` | Status text and marks on bg-viewport, bg-panel and bg-raised: stale lightmaps, deprecated API, unsaved risk. Always paired with a word or icon. |
| `error` | `#f4706a` | Status text and marks on bg-viewport, bg-panel and bg-raised: compile errors, missing references, failed builds, always paired with a word or icon. Also the label of a danger Button, the edge of an invalid field, and the fill of an error Badge. Never used for an axis. |
| `on-status` | `#141518` | Text on a success, warning or error fill. Only a Badge fills with a status colour. |
| `scrim` | `rgba(10, 11, 13, 0.6)` | The dimming layer behind a modal Dialog. Nothing else. |

### Type

| Style | Font | Size / line | Weight | Use |
|---|---|---|---|---|
| `display` | IBM Plex Sans | 28px / 32px | 600 | Splash, project picker and empty-state titles. Never inside a docked panel. |
| `heading` | IBM Plex Sans | 16px / 24px | 600 | Dialog and settings-page titles. |
| `body` | IBM Plex Sans | 13px / 20px | 400 | Dialog copy, tooltips, console messages. |
| `label` | IBM Plex Sans | 12px / 16px | 400 | The workhorse: property labels, tree rows, menu items, buttons. |
| `panel-title` | IBM Plex Sans | 11px / 16px | 600 | Panel and section headers, set in uppercase. |
| `value` | IBM Plex Mono | 12px / 16px | 400 | Numeric fields, vectors, timecodes, asset paths, log timestamps. Digits must align in columns. |
| `game-value` | IBM Plex Mono | 24px / 32px | 400 | Player tier. HUD numbers: ammo, timers, distance, currency. Also the default face for diegetic screens. |
| `game-display` | IBM Plex Sans | 64px / 72px | 600 | Player tier, at the 1080p reference. Title screen and results. |
| `game-title` | IBM Plex Sans | 40px / 48px | 600 | Player tier. Menu screen titles. |
| `game-body` | IBM Plex Sans | 24px / 32px | 400 | Player tier. The smallest running text a player is asked to read: menu rows, subtitles, objectives. |
| `game-label` | IBM Plex Sans | 20px / 24px | 600 | Player tier. HUD captions and button prompts, set in uppercase. Never for sentences. |

### Spacing

| Token | Value | Use |
|---|---|---|
| `space-1` | `4px` | The base grid unit. Gap between docked panels, icon-to-label gap, tight control padding. |
| `space-2` | `8px` | Row padding inside panels, gap between fields of a vector input. |
| `space-3` | `12px` | Panel content inset, gap between property groups. |
| `space-4` | `16px` | Dialog padding, tree indent per level. |
| `space-6` | `24px` | Web and player tiers. Card padding, gap between form rows, HUD plate padding. |
| `space-8` | `32px` | Web and player tiers. Gap between page sections on small screens, menu row height step. |
| `space-12` | `48px` | Web and player tiers. Gap between page sections; the smallest player-tier target is 48px tall. |
| `space-16` | `64px` | Web and player tiers. Hero padding; the player-tier safe-area inset at 1080p is one and a half of these (96px). |

### Radius

| Token | Value | Use |
|---|---|---|
| `radius-sm` | `2px` | Inputs, checkboxes, tree-row selection, tags. |
| `radius-md` | `4px` | Buttons, tabs, docked panel corners. |
| `radius-lg` | `8px` | Floating surfaces only: dialogs, menus, popovers. |

### Shadow

| Token | Value | Use |
|---|---|---|
| `shadow-float` | `0 8px 24px rgba(0, 0, 0, 0.5)` | Floating surfaces only: menus, dropdown lists, dialogs, popovers. Never on docked panels or controls. |


## Fonts

IBM Plex Sans for interface text and IBM Plex Mono for values and code. The files are in `foundations/fonts/` with IBM's licence, the SIL Open Font License 1.1. Ship `LICENSE.txt` with the fonts, and do not rename or modify the font files.

| File | Used for |
|---|---|
| IBM Plex Sans Regular (400) | Text |
| IBM Plex Sans SemiBold (600) | Headings, button labels, emphasis |
| IBM Plex Mono Regular (400) | Numbers, values, code |
| IBM Plex Mono Medium (500) | Key caps and emphasised values |

For the engine, the files are `.ttf`. Bake both families into the font atlas at the sizes in the type table.

## Logo

The Bottlenose Labs dolphin, in `foundations/logo/bottlenose-mark.svg`.

- Use it as drawn. Do not redraw, recolour, outline, rotate or add effects.
- Its gradient (`#2d388a` to `#00aeef`) is the only gradient anywhere. Do not reuse it for buttons, headings or backgrounds.
- Dark surfaces only: `bg-viewport`, `bg-panel`, `bg-raised`.
- Keep clear space of one eighth of its width on every side.
- Smallest size is 24px wide. Below 48px the dashed detail starts to close up.

## Voice

Labels are short and sentence case: "Cast shadows", "Bake lighting", "Add component". Menu items are the exception and use title-style capitalization. Panel titles are uppercase in `panel-title`. Name the thing and the action, not the mechanism: "Reimport 3 assets", not "Process pending queue". Errors say what failed and what to do next: "Crane_01: material slot 2 is empty. Assign a material or remove the slot."
