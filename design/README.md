# Bottlenose Labs UI/UX: games

This is the games part of the Bottlenose Labs design system: everything needed to build the in-game editor that developers use and the menus that players see, and nothing else.

It is generated from the main design system. Make changes there and regenerate; do not edit this package and expect the change to flow back.

## Two tiers, never mixed

| | Editor (`Editor…`) | Player (`Game…`) |
|---|---|---|
| For | Developers, in development builds only | Players of a shipped game |
| Driven by | Mouse and keyboard | Controller first, then keyboard and mouse |
| Density | 24px rows on a 4px grid, 12px text | 64px rows and 24px text at 1080p |
| Motion | None | Short and skippable |
| Rules | `editor/editor.md` | `game/game.md` |

An editor component is never used in a player menu, and a player component is never used in the editor.

## What is here

| Folder | What it holds |
|---|---|
| `foundations/` | The shared rules, the tokens (C#, JSON, CSS), the fonts (`.ttf`), the logo and the 63 icons |
| `editor/` | The editor's rules, and one file per `Editor…` component: when to use it, the rules, its props |
| `game/` | The player tier's rules (HUD, menus, diegetic UI), and one file per `Game…` component |
| `reference/` | Every component as working React. A reference for behaviour, not code to ship |
| `previews/` | Every component and three full mockups, working. Open `previews/index.html` |
| `CLAUDE.md` | Instructions for Claude Code. Copy it to the root of the engine project |

## Build order

Foundations first: tokens as constants, the two fonts in an atlas, the icons, and the drawing primitives (rectangle, text, clip, focus).

Then the 47 editor components, group by group. Later groups use earlier ones.

1. **Foundations:** `EditorIcon`
2. **Actions:** `EditorButton`, `EditorSegmentedControl`
3. **Inputs:** `EditorCheckbox`, `EditorRadioGroup`, `EditorTextField`, `EditorNumberScrubber`, `EditorVectorField`, `EditorSlider`, `EditorDropdown`, `EditorAutocomplete`, `EditorListBox`, `EditorColorField`, `EditorDateField`, `EditorDropZone`
4. **Layout:** `EditorForm`, `EditorField`, `EditorSeparator`, `EditorToolbar`, `EditorDockLayout`, `EditorPanel`, `EditorWindow`, `EditorTabBar`, `EditorBreadcrumbs`
5. **Menus:** `EditorMenu`, `EditorMenuBar`, `EditorContextMenu`, `EditorPopover`
6. **Data:** `EditorTreeRow`, `EditorTable`, `EditorTimeline`, `EditorPlot`, `EditorChip`
7. **Feedback:** `EditorHotReload`, `EditorProgressBar`, `EditorSpinner`, `EditorBadge`, `EditorNotice`, `EditorTooltip`, `EditorDialog`
8. **Drag and drop:** `EditorDragSource`, `EditorDropTarget`
9. **Editor panels:** `EditorConsole`, `EditorDiagnostics`, `EditorAssetBrowser`
10. **Assistant:** `EditorAssistant`, `EditorAnnotator`

Then the 6 player components: `GameKey`, `GameMenu`, `GameScreen`, `GameDialog`, then the two finished screens, `GameMainMenu` and `GameSettings`.

## The five rules that matter most

1. **Tokens only.** Every colour, size and radius comes from `foundations/BottlenoseTokens.cs`. No raw values.
2. **Blue means "act next".** `accent` is focus, the one primary action, and the highlight under the pointer.
3. **Grey means "already chosen".** Anything selected or on is neutral `toggle-on`. The one exception is a checked checkbox or radio, which stays blue.
4. **Status needs words.** `success`, `warning` and `error` never appear without a word or an icon.
5. **The game is the brightest thing on screen.** The interface is dark, flat and quiet. The logo is the only gradient.

## What is not here

The web components (`Web…`), the MudBlazor theme and the web layout rules. They belong to the web package.
