# Foundations

What every tier shares. There is one copy, here; the tiers do not carry their own.

| File | What it is |
|---|---|
| `tokens.json` | Every colour, spacing step, radius and shadow, and the type styles the engine tiers use (Game, Dev, Studio) |
| `BottlenoseTokens.cs` | The same as C# constants, for the engine |
| `tokens.css` | Everything as CSS variables and type classes, including the web tier's `web-` type styles, which exist only here. For the web tier and the previews |
| `fonts/` | IBM Plex Sans and IBM Plex Mono as `.ttf` (engine), `fonts/web/` as `.woff2` (web), and their licence |
| `logo/` | The Bottlenose Labs dolphin |
| `icons/` | The 63 interface icons as SVG |

## What the colours mean

- **Blue is what you can act on next.** `accent` is focus, the one primary action and the highlight under the pointer.
- **Grey is what is already chosen.** `toggle-on` is anything selected or on. A checked checkbox or radio is the one exception and stays blue, following Apple.
- **Status needs a word or an icon.** `success`, `warning` and `error` never appear alone.
- **Numbers are data.** Values are set in mono so digits line up.
- **The logo is the only gradient.** The Bottlenose Labs dolphin keeps its blue gradient (`#2d388a` to `#00aeef`). Nothing else in any tier uses a gradient, and the logo gradient is not reused for buttons, headings or backgrounds. The Logo card under Brand has the sizes and rules; the files are under Assets.

## Using the tokens

- Text is `text` or `text-muted` on any of the three surfaces. On an `accent` fill, text is `on-accent`; on a `toggle-on` fill it is `on-toggle`.
- `divider` separates rows and sections. A control that needs a visible edge uses `border-strong`.
- Focus is a solid `accent` outline.
- Anything selected or on is a `toggle-on` fill. It is a state, not an invitation, so it never uses `accent`.
- The item that will act on confirm (under the pointer, or reached with the arrow keys or a d-pad) is an `accent` fill.
- An action that destroys something has its label in `error`. It is never filled.
- Status colours never appear without a word or icon, and never fill large areas.
- `radius-sm` is for things inside panels, `radius-md` for buttons, tabs and panels, `radius-lg` only for surfaces that float.
- Each tier's own page says how it sizes and spaces things, and adds its own token rules.

## Tokens

Use the tokens by name. Never write a colour, size or radius as a raw value.

Each tier uses its own type styles: Web uses the `web-` styles, Game the `game-` styles, Dev and Studio the Interface styles and `value`. The axis colours are for Studio only.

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
| `frame-target` | `#1f3324` | Dev timeline: the band of time inside the target frame rate. Always labelled in words. |
| `frame-acceptable` | `#22284a` | Dev timeline: the band between the target and the acceptable frame rate. Always labelled in words. |
| `frame-slow` | `#3b1f22` | Dev timeline: the band past the acceptable frame rate. Always labelled in words. |
| `block-1` | `#e76624` | Dev timeline: blocks of the first kind of work. A kind keeps its colour; colours are never reused for a seventeenth kind. |
| `block-2` | `#00a888` | Dev timeline: blocks of the second kind of work. |
| `block-3` | `#d28e05` | Dev timeline: blocks of the third kind of work. |
| `block-4` | `#e24d8b` | Dev timeline: blocks of the fourth kind of work. |
| `block-5` | `#0aac23` | Dev timeline: blocks of the fifth kind of work. |
| `block-6` | `#9887ef` | Dev timeline: blocks of the sixth kind of work. |
| `block-7` | `#9ca81f` | Dev timeline: blocks of the 7th kind of work. |
| `block-8` | `#b167ab` | Dev timeline: blocks of the 8th kind of work. |
| `block-9` | `#b57133` | Dev timeline: blocks of the 9th kind of work. |
| `block-10` | `#27afbc` | Dev timeline: blocks of the 10th kind of work. |
| `block-11` | `#db7f67` | Dev timeline: blocks of the 11th kind of work. |
| `block-12` | `#5a8a3d` | Dev timeline: blocks of the 12th kind of work. |
| `block-13` | `#d472ac` | Dev timeline: blocks of the 13th kind of work. |
| `block-14` | `#059488` | Dev timeline: blocks of the 14th kind of work. |
| `block-15` | `#977e0d` | Dev timeline: blocks of the 15th kind of work. |
| `block-16` | `#c35e74` | Dev timeline: blocks of the 16th kind of work. |
| `block-other` | `#8a909c` | Dev timeline: blocks with no kind, and every kind past the sixteenth. |
| `scrim` | `rgba(10, 11, 13, 0.6)` | The dimming layer behind a modal Dialog. Nothing else. |

### Type

| Style | Font | Size / line | Weight | Use |
|---|---|---|---|---|
| `display` | IBM Plex Sans | 28px / 32px | 600 | Splash, project picker and empty-state titles. Never inside a docked panel. |
| `heading` | IBM Plex Sans | 16px / 24px | 600 | Dialog and settings-page titles. |
| `body` | IBM Plex Sans | 13px / 20px | 400 | Dialog copy, tooltips, console messages. |
| `label` | IBM Plex Sans | 12px / 16px | 400 | The workhorse: property labels, tree rows, menu items, buttons. |
| `panel-title` | IBM Plex Sans | 11px / 16px | 600 | Panel and section headers, set in uppercase. |
| `block-label` | IBM Plex Sans | 10px / 12px | 600 | Dev timeline only: the name inside a block. The one text size under 11px, used because a block is 11px tall. |
| `value` | IBM Plex Mono | 12px / 16px | 400 | Numeric fields, vectors, timecodes, asset paths, log timestamps. Digits must align in columns. |
| `game-value` | IBM Plex Mono | 24px / 32px | 400 | Game tier. HUD numbers: ammo, timers, distance, currency. Also the default face for diegetic screens. |
| `web-display` | IBM Plex Sans | 40px / 48px | 600 | Web tier. One page title per page: landing hero, docs home. |
| `web-title` | IBM Plex Sans | 24px / 32px | 600 | Web tier. Section titles and card titles on wide layouts. |
| `web-subtitle` | IBM Plex Sans | 18px / 28px | 600 | Web tier. Sub-sections, dialog titles, app bar title. |
| `web-body` | IBM Plex Sans | 16px / 24px | 400 | Web tier. Running text in docs, landing pages and forms. |
| `web-small` | IBM Plex Sans | 14px / 20px | 400 | Web tier. Table cells, captions, helper text, navigation links. |
| `game-display` | IBM Plex Sans | 64px / 72px | 600 | Game tier, at the 1080p reference. Title screen and results. |
| `game-title` | IBM Plex Sans | 40px / 48px | 600 | Game tier. Menu screen titles. |
| `game-body` | IBM Plex Sans | 24px / 32px | 400 | Game tier. The smallest running text a player is asked to read: menu rows, subtitles, objectives. |
| `game-label` | IBM Plex Sans | 20px / 24px | 600 | Game tier. HUD captions and button prompts, set in uppercase. Never for sentences. |

### Spacing

| Token | Value | Use |
|---|---|---|
| `space-1` | `4px` | The base grid unit. Gap between docked panels, icon-to-label gap, tight control padding. |
| `space-2` | `8px` | Row padding inside panels, gap between fields of a vector input. |
| `space-3` | `12px` | Panel content inset, gap between property groups. |
| `space-4` | `16px` | Dialog padding, tree indent per level. |
| `space-6` | `24px` | Web and game tiers. Card padding, gap between form rows, HUD plate padding. |
| `space-8` | `32px` | Web and game tiers. Gap between page sections on small screens, menu row height step. |
| `space-12` | `48px` | Web and game tiers. Gap between page sections; the smallest game-tier target is 48px tall. |
| `space-16` | `64px` | Web and game tiers. Hero padding; the game-tier safe-area inset at 1080p is one and a half of these (96px). |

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

IBM Plex Sans for interface text and IBM Plex Mono for values and code. The files are in `fonts/` with IBM's licence, the SIL Open Font License 1.1. Ship `LICENSE.txt` with the fonts, and do not rename or modify the font files.

| File | Used for |
|---|---|
| IBM Plex Sans Regular (400) | Text |
| IBM Plex Sans SemiBold (600) | Headings, button labels, emphasis |
| IBM Plex Mono Regular (400) | Numbers, values, code |
| IBM Plex Mono Medium (500) | Key caps and emphasised values |

## Logo

The Bottlenose Labs dolphin, in `logo/bottlenose-mark.svg`.

- Use it as drawn. Do not redraw, recolour, outline, rotate or add effects.
- Its gradient (`#2d388a` to `#00aeef`) is the only gradient anywhere. Do not reuse it for buttons, headings or backgrounds.
- Dark surfaces only: `bg-viewport`, `bg-panel`, `bg-raised`.
- Keep clear space of one eighth of its width on every side.
- Smallest size is 24px wide. Below 48px the dashed detail starts to close up.

## Voice

Labels are short and sentence case: "Cast shadows", "Bake lighting", "Add component". Menu items are the exception and use title-style capitalization. Panel titles are uppercase in `panel-title`. Name the thing and the action, not the mechanism: "Reimport 3 assets", not "Process pending queue". Errors say what failed and what to do next: "Crane_01: material slot 2 is empty. Assign a material or remove the slot."
