# Dev tier

> **For:** Programmers and technical artists, inside the running game. **Components:** 12, all named `Dev…`. **Shared rules and tokens:** [foundations](../../foundations/README.md).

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
8. [`DevProfileTimeHistory`](components/DevProfileTimeHistory.md)
9. [`DevProfileStatistics`](components/DevProfileStatistics.md)
10. [`DevProfileMemoryBudgets`](components/DevProfileMemoryBudgets.md)
11. [`DevProfileMemoryHistory`](components/DevProfileMemoryHistory.md)
12. [`DevConsole`](components/DevConsole.md)

Mockup: `previews/DevMockup.html`.

---

The Dev tier is what a programmer or technical artist sees inside the running game: a frame-time graph in a corner, a profiler, a debug menu, a log. It is drawn by the engine over the game. A published game has it only if the developer includes it: see Shipping. Its components are all named `Dev…`.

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
- **Opening is a deliberate chord.** The debug menu opens with `` ` `` on a keyboard, or a controller chord a player would not press by accident (both sticks pressed, for now). The same chord closes it.
- **The menu switches, a window shows.** There is one `DevMenu`. A `DevWindow` holds one tool's output and is opened by a row in the menu. A menu never goes in a window: rows that toggle, such as cheats, are a submenu.
- **Everything is reached from the debug menu.** Each overlay is a row in `DevMenu`, and each profile view is its own row under Profile. Nothing else has its own key, and no surface has a button that switches it to another.
- **The same keys everywhere.** In a profile view, back closes the view and opens the debug menu on Profile, with that view's row focused. `` ` ``, or the chord on a controller, closes the view and gives input back to the game. Neither changes whether the game is paused. On a controller the Menu button pauses and resumes, and the View button captures.
- **An open profile view always has the focus.** A view and the debug menu are never open together, so there is no view waiting for its focus back.
- **In `DevConsole` and `DevWindow`, back gives input back to the game** and the window stays open.
- **A closed menu collapses to its title bar.** The bar sits in the top right corner, where the menu opens, with the frame time, the frame rate and the key that opens the menu, so the essentials stay in view while playing. A row in the menu hides the bar too.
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

- **Cover as little as possible.** Passive readouts go in a corner. A window is opened on purpose and closed when done. Nothing sits over the centre of the screen: the debug menu opens in the top right corner.
- **One exception: a profile view may fill the screen.** `DevProfileTimeHistory`, `DevProfileStatistics`, `DevProfileMemoryBudgets` and `DevProfileMemoryHistory` need the width. One is open at a time; it uses the whole safe area and hides the corners while it is open.
- **Stay inside the safe area.** Corners are inset 5% from each edge, like the game's HUD.
- **See-through surfaces, solid content.** Every Dev surface has one opacity, set in the debug menu, from 40% to 100%. It starts at 80%, so the game can be played with overlays open, the time history included. Text, blocks, graphs, outlines and the focused row are always fully solid. Never blur what is behind.
- **Check the lightest scene.** At the lowest opacity, text must still read over the brightest frame the game draws. If it does not, raise the lowest allowed opacity for that game.
- **No motion.** Nothing animates. Numbers and graphs change because the data changes.
- **Readable numbers.** Text readouts update a few times a second, not every frame, so digits can be read. Graphs update every frame.
- **Do not pause the game** unless asked. Watching must not change what is being watched. The one automatic pause is the profile trap, which the developer turns on.
- **Say when the game is paused.** "Paused" shows at the bottom edge, or in a profile view's header, whenever the game's clock is stopped, whatever stopped it.

## The game's clock

Three rows in the debug menu control the game's clock. `DevProfileTimeHistory` can pause and resume it too, with P or the Menu button. A player who joined someone else's game can't pause it, so their hint is hidden. The Dev tier, the camera and drawing keep running while it is stopped.

| Row | What it does |
|---|---|
| Pause game | Stops the game's clock. Off by default: opening the menu does not pause |
| Step one frame | Runs one frame, then stops again. Enabled only while paused |
| Time scale | How fast the game's clock runs, from 0.1x to 2x. It resets to 1x when the game starts |

## Frame-rate targets

A game has two frame-rate targets, set under Profile in the debug menu. They are developer settings; they are not in the player's settings.

| Setting | Meaning | Starts at |
|---|---|---|
| Target frame rate | What the game aims for | 60 FPS |
| Acceptable frame rate | The slowest that is still all right. It can never be faster than the target | 30 FPS |
| Profile trap | Catches the first frame slower than the frame rate it is set to, the target or the acceptable one: the game pauses and `DevProfileTimeHistory` opens on that frame, so what made it slow can be read. Its values read "Off", "Below 60 FPS" and "Below 30 FPS", with the rates that are set | Off |

Every Dev component that shows frame time uses the same two targets, so a frame is judged the same way everywhere:

| A frame is | Text | In `DevGraph` | In `DevProfileTimeHistory` |
|---|---|---|---|
| Inside the target | Plain | Neutral bar | `frame-target` band |
| Between the two | `warning`, "below 60 FPS" | `warning` bar | `frame-acceptable` band |
| Slower than acceptable | `error`, "below 30 FPS" | `error` bar | `frame-slow` band |

The words use the frame rates the developer set, not fixed numbers.

## Colour

The shared rules hold. In addition:

- A value against the targets is coloured as in the table above, and always says in words where it stands.
- **Bands are the one place a tinted area is allowed.** `frame-target`, `frame-acceptable` and `frame-slow` are dark tints used only behind the time history, each named in words at its start. They are not status colours and are used nowhere else.
- **Blocks are coloured by kind of work,** with `block-1` to `block-16` and `block-other`. A game declares at most sixteen kinds, in a fixed order, and a kind keeps its colour.
- **Sixteen colours cannot all be told apart.** The first six were checked for colour blindness as neighbours in their order and pass. From the seventh on, some neighbours are hard to tell apart for a colour-blind person, and across the whole set some pairs are hard for anyone. So give the first six to the kinds that matter most, and a block's name is always available in words.
- No block colour is blue. Blue is the selection.
- The focused row in `DevMenu` is an `accent` fill. A setting that is on reads "On" in `toggle-on`, never blue.
- The axis colours are not used here.

## Type

Dev text is 12px (11px for mono captions), times the dev scale. The one smaller size is `block-label`, 10px, for a name inside a block of the time history, because a block is 11px tall. Use it nowhere else.

## Memory

Memory is shown against a budget, like frame time. Anything with a budget in bytes, in `DevStat` too, is `warning` from 90% and says "nearly full"; past the budget it is `error` and says "over budget". One number with its budget is a `DevStat` with `of`. Every allocator at once is `DevProfileMemoryBudgets`, and memory since the game started is `DevProfileMemoryHistory`.

## Capture now, analyse later

The Dev tier shows what is happening now. Looking closely is done later, in DNA Studio, from a file.

- **Every profile view can capture.** One button, C or View on a controller, saves what the view shows: the recorded frames, the statistics, or a memory snapshot.
- **The debug menu can capture too,** with "Capture frames" and "Take memory snapshot" under Profile, so nothing has to be open.
- **Say that it was saved,** in one line, in plain words: "Snapshot 3 saved. Open it in DNA Studio." In a view it is the `notice`; in the menu it is the row's hint. Never show a file path a person has to type.
- **A capture never pauses the game** and never opens anything.
- Memory snapshots are read in Studio with `StudioMemorySnapshots`. There is no Studio component for captured frames yet.

## Menus

- A menu has at most 30 rows, shows 16 at once and scrolls. Past 30, group rows behind a submenu.
- Submenus go at most three levels deep, and the title bar says where you are.

## What the Dev tier measures

The overlay is part of the frame it measures. Keep it cheap: no layout when hidden, no allocations per frame, and show its own cost as blocks in `DevProfileTimeHistory`.

## Shipping

The Dev tier is off in a published game unless the developer chooses to include it. When it is included, it is still closed until the chord is pressed, it is never mentioned in the player's menus, and nothing a player needs may depend on it.

## What is built

`DevOverlay`, `DevWindow`, `DevMenu`, `DevStat`, `DevGraph`, `DevProfileTimeHistory`, `DevProfileStatistics`, `DevProfileMemoryBudgets`, `DevProfileMemoryHistory`, `DevConsole`, `DevKey` and `DevHints`, and the `DevMockup` page. In the previews, arrow keys, Enter and Escape stand in for the d-pad, confirm and back; a real controller is not wired up.
