# Dev tier

> **For:** Programmers and technical artists, inside the running game. **Components:** 9, all named `Dev…`. **Shared rules and tokens:** [foundations](../../foundations/README.md).

## In this folder

| Path | What it holds |
|---|---|
| `README.md` | This page: the tier's rules |
| `components/` | One file per component: when to use it, the rules, its props |
| `previews/` | Every component and the mockup, working. Open `previews/index.html` in a browser |
| [`reference/`](reference/README.md) | The components as working React. For behaviour and measurements only; the engine draws the real thing |
| [`coming-from-dear-imgui.md`](coming-from-dear-imgui.md) | Which Dev component replaces which Dear ImGui overlay widget |

## Components, in build order

1. [`DevKey`](components/DevKey.md)
2. [`DevHints`](components/DevHints.md)
3. [`DevOverlay`](components/DevOverlay.md)
4. [`DevStat`](components/DevStat.md)
5. [`DevGraph`](components/DevGraph.md)
6. [`DevWindow`](components/DevWindow.md)
7. [`DevMenu`](components/DevMenu.md)
8. [`DevProfiler`](components/DevProfiler.md)
9. [`DevConsole`](components/DevConsole.md)

Mockup: `previews/DevMockup.html`.

---

The Dev tier is what a programmer or technical artist sees inside the running game: a frame-time graph in a corner, a profiler, a debug menu, a log. It is drawn by the engine over the game, in development builds only. Its components are all named `Dev…`.

It is for looking and toggling. Creating and changing things (assets, scenes, code through the assistant) happens in [Studio](../studio/README.md). Dev may assume technical knowledge; Studio may not, because designers, product owners and managers use it too.

## What changes from Studio

| | Studio | Dev |
|---|---|---|
| Where | A desktop app beside the game | Over the game, on the game's screen |
| Input | Mouse and keyboard | Controller, keyboard or mouse. Any one of them alone must be enough |
| Job | Create and change | Watch and toggle |
| Size | Fixed, 1x | Scaled for the screen it is on |
| Covers the game | No | As little as possible |

## Input: a controller must be enough

On a console devkit there may be no mouse and no keyboard. So:

- **Everything works with a d-pad, confirm and back.** Up and down move focus, left and right change a value, confirm acts, back closes or goes up a level.
- **Nothing needs a pointer.** No hover, no tooltips that hold information, no drag, no right-click, no scrubbing. A mouse may be used where there is one, and it does the same things.
- **Nothing needs typing.** `DevConsole` takes typed commands when there is a keyboard and offers a list of pinned and recent commands when there is not. Anything that needs real text entry belongs in Studio.
- **One thing has focus.** At most one Dev surface takes input, and it shows a 2px `accent` outline. Stats and graphs are passive: they never take focus.
- **Opening is a deliberate chord.** The debug menu opens with a key (`` ` `` for now) or a controller chord a player would not press by accident (both sticks pressed, for now). The same chord closes it.
- **The game keeps its input.** While nothing in the Dev tier has focus, every button goes to the game. While the debug menu is open, input goes to it and the game either pauses or ignores input; say which in the menu.
- **Show the buttons.** `DevHints` lists what the buttons do, with glyphs for the device in the hand. Switch glyphs when the device changes.

## Size

Dev components are specified at the same sizes as Studio: 24px rows, 12px text, a 4px grid. Everything is then multiplied by one **dev scale**, because the same overlay is read from a desk and from a couch.

| Screen | Dev scale |
|---|---|
| Desktop monitor | 1 |
| Handheld | 1.5 |
| Television | 2 |

These are starting values. The scale is one setting in the debug menu, and the engine picks a default from the platform. Never scale one component alone.

## Over the game

- **Cover as little as possible.** Passive readouts go in a corner. A window is opened on purpose and closed when done. Nothing sits over the centre of the screen except the debug menu.
- **Stay inside the safe area.** Corners are inset 5% from each edge, like the game's HUD.
- **Opaque.** Every Dev surface is a solid colour, so text reads over any frame. Keep surfaces small instead of making them see-through.
- **No motion.** Nothing animates. Numbers and graphs change because the data changes.
- **Readable numbers.** Text readouts update a few times a second, not every frame, so digits can be read. Graphs update every frame.
- **Do not pause the game** unless asked. Watching must not change what is being watched.

## Colour

The shared rules hold. In addition:

- A value inside its budget is plain `text`. Over budget it is `warning`; far over, `error`. The words "over budget" appear beside it, and the budget is drawn on the graph.
- The focused row in `DevMenu` and `DevProfiler` is an `accent` fill. A setting that is on reads "On" in `toggle-on`, never blue.
- The axis colours are not used here.

## What the Dev tier measures

The overlay is part of the frame it measures. Keep it cheap: no layout when hidden, no allocations per frame, and show its own cost as a row in `DevProfiler`.

## Shipping

The whole Dev tier is compiled out of shipping builds. Nothing in it needs a "dev" label, and nothing a player needs may depend on it.

## What is built

`DevOverlay`, `DevWindow`, `DevMenu`, `DevStat`, `DevGraph`, `DevProfiler`, `DevConsole`, `DevKey` and `DevHints`, and the `DevMockup` page. In the previews, arrow keys, Enter and Escape stand in for the d-pad, confirm and back; a real controller is not wired up.
