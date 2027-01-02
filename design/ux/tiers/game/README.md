# Game tier (HUD, menus, diegetic UI)

> **For:** Players of a shipped game. **Components:** 7, all named `Game…`. **Shared rules and tokens:** [foundations](../../foundations/README.md).

## In this folder

| Path | What it holds |
|---|---|
| `README.md` | This page: the tier's rules |
| `components/` | One file per component: when to use it, the rules, its props |
| `previews/` | Every component and the mockup, working. Open `previews/index.html` in a browser |
| [`reference/`](reference/README.md) | The components as working React. For behaviour and measurements only; the engine draws the real thing |

## Components, in build order

1. [`GameKey`](components/GameKey.md)
2. [`GameMenu`](components/GameMenu.md)
3. [`GameScreen`](components/GameScreen.md)
4. [`GameDialog`](components/GameDialog.md)
5. [`GameMenuDialog`](components/GameMenuDialog.md)
6. [`GameMainMenu`](components/GameMainMenu.md)
7. [`GameSettings`](components/GameSettings.md)

Mockups: `previews/GameMenus.html`, `previews/GameMockup.html`.

---

This is the interface players see in a shipped game. It shares the colours, the colour meanings, the typefaces and the icons with every other tier, and almost nothing else: it is read from a couch, driven by a controller, and it is allowed to move.

Everything here is specified at a **1080p reference** and scaled with the output height. A 24px size is 16px at 720p and 48px at 4K.

## What changes from Studio

| | Studio | Game tier |
|---|---|---|
| Who sees it | Developers | Players |
| Smallest text | 11px | 24px (`game-body`) |
| Smallest target | 24px | 48px |
| Input | Mouse and keyboard | Controller first, then mouse, keyboard and touch |
| Surfaces | Opaque | Plates on `scrim` over the game; menus opaque |
| Motion | None | Yes, short and skippable |
| Grid | 4px | 8px |

## What stays the same

- **Blue is where you are, grey is what is chosen.** `accent` marks focus: the row the controller is on. `toggle-on` marks the current value: the tab you are in, the difficulty already picked. A row can be both.
- **Status needs a word or an icon.** Low health is `error` plus a shape change, never colour alone.
- **Numbers are mono.** Ammo, timers, distance and currency use `game-value` so digits do not jitter as they change.
- **One primary action per screen.**

## HUD

- **Safe area.** By default every HUD element and every menu stays 96px from the left and right edges and 54px from the top and bottom (5% of 1080p). The player can change this; see "The player adjusts the HUD" below.
- **Corners have jobs.** By default, top left: objective. Top right: compass or minimap. Bottom left: the player's state (health, stamina). Bottom right: what is in hand (ammo, item). Bottom centre: prompts and subtitles. The middle of the screen stays empty. The corners are defaults; the player can move things between them.
- **Plates, not outlines.** HUD text sits on a `scrim` plate with `radius-md` corners and 16px of padding. No text shadows, no outlined text.
- **Show on change.** Anything that has not changed for 5 seconds may fade to 40% opacity. Health below 30% and an active objective never fade.
- **Prompts name the control and the verb.** A button glyph, then one verb in `game-label`: "E Open". The glyph follows the device last used.
- **Scale.** A HUD scale setting from 80% to 150%. Lay out with that range in mind.

**The player adjusts the HUD**

The defaults above suit most players on most screens. They are defaults, not fixed: a player with a screen that crops its edges, low vision, one usable hand, or a habit from another game must be able to change them. Every value here is a starting point to tune.

| Setting | Where | Kind | Default | Range |
|---|---|---|---|---|
| Safe area | Display | Slider | 5% | 0% to 10%, in steps of 1% |
| HUD scale | HUD | Slider | 100% | 80% to 150% |
| HUD opacity | HUD | Slider | 100% | 40% to 100% |
| Fade when idle | HUD | Toggle | On | |
| Minimap position | HUD | Option | Top right | Any corner |
| Objective position | HUD | Option | Top left | Top left, top right |
| Mirror HUD | HUD | Toggle | Off | |

- **HUD is its own screen.** A "HUD" row in Display opens it, and the same row appears in Accessibility. It is one screen reached from two places, not two copies.
- **Safe area applies to everything:** the HUD, menus, subtitles and prompts. While the setting has focus, four corner marks show where the area ends and the hint says to raise it until all four are fully visible. Offer it on first launch on platforms where screens crop.
- **Moving is by slot, not by pixel.** An element is offered only the corners that suit it. Free dragging is not offered: it cannot be done with a controller alone and produces layouts nobody tested.
- **Two things in one corner stack.** When the player moves the minimap to the top left, the objective stays and sits below it. Elements never overlap, and never leave the safe area.
- **Some places do not move.** The centre stays empty. Bottom centre stays prompts and subtitles, because the eye returns there to read.
- **Mirror HUD** swaps left and right for the whole HUD in one step, for players who find one side easier to see or reach.
- **Opacity changes the plates, not the text.** Text stays fully opaque so it keeps its contrast. Below 100%, check the lightest scene in the game still reads.
- **"Fade when idle" off** means nothing ever fades.
- **Every one of these shows its result.** They are marked `preview`, so the dim lightens and the player sees the HUD change behind the menu.
- **Design and test at the extremes:** safe area 10% with HUD scale 150%, and safe area 0% with scale 80%. If a layout breaks there, it is the layout that is wrong.
- Add a position setting for any other element players commonly move, in the same way. Do not add one for everything.

## Menus

Player menus are seven components. Two are finished screens: `GameMainMenu` for the title screen and `GameSettings` for settings. Five are the building blocks they are made from, also used for every other screen: `GameScreen`, `GameMenu`, `GameDialog`, `GameMenuDialog` and `GameKey`. The Game menus page shows them working together as a title screen, a pause menu, settings and a confirmation.

**Player menus are not Studio menus**

| | Studio: `StudioMenuBar`, `StudioMenu`, `StudioContextMenu` | Player: `GameScreen`, `GameMenu` |
|---|---|---|
| Who uses it | Developers | Players |
| What it is | A list of commands that pops up and goes away | A full screen the player moves through |
| Driven by | Pointer first, then keyboard shortcuts | Controller first, then keyboard and pointer |
| Row height | 24px | 64px at 1080p |
| Text | 12px, title-style capitalisation, shortcuts on the right | 24px at 1080p, sentence case, no shortcuts |
| Where you are | The highlight under the pointer | Focus: a blue bar that is always visible |
| Settings | Open a panel or dialog | Changed in the row with left and right |
| Controls shown | In the menu, as shortcuts | In a footer, as glyphs for the device in use |
| Motion | None | 120ms focus moves, skippable |

Never use one tier's menus in the other. A developer cheat menu belongs to the Dev tier (`DevMenu`); a photo mode belongs to the game tier.

**Screens**

- **Title:** `GameMainMenu`. Continue, New game, Load game, Settings, Credits, Quit to desktop. Continue is first and focused when a save exists. New game asks first if it would replace a save. Quit to desktop is left out on consoles and the web.
- **Pause:** a `GameMenuDialog` when it is a few actions and the player should keep seeing where they are, or a `GameScreen` with a `GameMenu` when it carries more (a map, objectives, a long list). Resume, Settings, Restart from checkpoint, Quit to title. Resume is first; Back also resumes.
- **A choice with more than two answers:** `GameMenuDialog`, such as "Keep playing", "Save and leave", "Leave without saving". Two answers stay a `GameDialog`.
- **Settings:** `GameSettings`. Categories as tabs (Gameplay, Display, Graphics, Audio, Controls, Accessibility), each a list of settings that apply at once. Display is how the picture is shown and laid out: window mode, brightness, field of view, safe area, and the way into the HUD screen. Graphics is quality against speed: a quality preset and what it sets, frame rate limit, vertical sync. Leave Graphics out on a platform with nothing to choose; if a console offers only a performance or quality mode, that one setting goes in Display.
- **Controls:** a category of `GameSettings`. Each action is a row with its key or button. Confirm, then press the new one. It shows the controls of the device in use, says in words what changed, and never leaves an action without a control.
- **HUD:** a second `GameSettings` with one category, opened from the HUD row. Back returns to the row it was opened from.
- At most three levels deep. Back always goes up exactly one level.

**The game behind the menu**

- **Pause freezes and dims.** The game stops on the frame it was on and is covered with `scrim` (60% dark). The HUD is hidden. The player can still see where they are.
- **Do not blur, fade out or desaturate.** A blur hides the scene the player uses to get their bearings, costs extra rendering passes on every platform, and makes the menu feel detached from the game. Legibility comes from the scrim and from the opaque panel behind the rows, not from softening the picture.
- **Lighter when the game is still running.** In an online match the game cannot pause. Use the light dim (30%), keep the game moving behind, and say so on screen: "The match is still running".
- **Lighter when the setting changes the picture.** While brightness, field of view, HUD scale or a colour filter has focus, use the light dim so the player sees the result as they change it.
- **Title screen.** Title art or a slow scene behind, with the full dim. Nothing behind a title menu should need the player's attention.
- **The change is a 200ms fade**, or a cut with Reduce motion. Sound follows: music ducks, effects stop.
- **Dialogs dim once.** A `GameDialog` adds its own scrim over the menu; the game behind does not get darker again by more than that.

**Rules**

- Rows are 64px tall with `game-body` text. A screen title is `game-title`. A menu shows at most 8 rows before it scrolls.
- Focus is a 4px `accent` bar on the row's leading edge plus a `bg-raised` fill. Focus is always visible, wraps top to bottom, skips disabled rows, and is remembered when you come back to a screen.
- The current value of a setting sits on the right of its row in `toggle-on` or plain text. Left and right change it at once; there is no separate "apply" unless the change can break the display.
- Every setting has a one-sentence description, shown while it has focus.
- Every screen shows its controls in a footer: move, select or change, and back.
- Back never destroys. Leaving a game in progress asks first with a `GameDialog`: the safe choice on the left and focused, the destructive action on the right in `error` text.
- The pointer works everywhere: hovering a row focuses it and clicking it selects it.

## Nested tooltips

Games with deep rules explain themselves through tooltips inside tooltips: rest on a stat, read where it comes from, rest on a term in that explanation, and go deeper. Studio's rich `StudioTooltip` is the reference for the behaviour.

- **A countdown locks it.** When a tooltip opens, a bar fills over about 1.2 seconds. Before it fills, moving away closes the tooltip. Once it fills, the tooltip is locked: it stays put and the player can move into it.
- **Terms open their own tooltip.** A term is marked with a dotted underline. Each nested tooltip has its own countdown.
- **Leaving unwinds one level at a time.** Moving out of the innermost tooltip closes only that one. Back closes the innermost; holding Back closes them all.
- **Controller.** Focus plays the role of the pointer. Holding the confirm button skips the countdown and locks at once; the stick or D-pad then moves between terms.
- **Settings.** Offer the lock delay as a setting (off, short, default, long) and an option to lock with a button press only.
- **Three levels at most**, `game-body` text, at most 60 characters wide.

## Motion

- 120ms for focus moves, 200ms for a screen change, ease-out, no bounce.
- Nothing a player needs waits behind an animation: input during a transition skips it.
- A "Reduce motion" setting turns transitions into cuts and stops HUD shake and parallax.

## Diegetic UI

Diegetic UI exists inside the game world: a screen on a wall, a gauge on a vehicle, a readout on the character's wrist. Characters can see it. Use this vocabulary when planning a screen:

| Kind | In the world? | In the story? | Example |
|---|---|---|---|
| Diegetic | Yes | Yes | A terminal the character reads |
| Spatial | Yes | No | A waypoint marker floating over a door |
| Meta | No | Yes | Rain on the lens, a cracked visor |
| Non-diegetic | No | No | The HUD and menus above |

Rules for diegetic and spatial surfaces:

- **It is a light source.** Diegetic screens are emissive: text in `accent` or `text` on `bg-viewport`, with brightness set as HDR intensity so they bloom like other lights. They are lit and fogged by the scene and can be occluded.
- **Mono by default.** In-world screens use IBM Plex Mono, uppercase `game-label` for captions. It reads as equipment and survives perspective better than the sans.
- **Legible at its distance.** Text on a diegetic surface must be at least as tall on screen as `game-body` at the distance it is meant to be read from. If it cannot be, it is decoration: never put needed information there.
- **Face the reader.** A surface the player must read is never more than 30° off the camera axis when read. Either place it that way or turn the camera on interact.
- **Always a fallback.** Anything a player needs from a diegetic surface is also available without it: interacting brings the screen up flat, or the same value appears in the HUD. A "Simplified interface" setting forces the flat version everywhere.
- **Same colour meanings.** A red light in the world means what `error` means in the HUD. Do not use `accent` blue as set dressing next to something interactive.
- **Spatial markers clamp.** A waypoint shows an icon and a distance in `game-value`. Off screen it clamps to the safe-area edge with an arrow; closer than 3 metres it hides.

## Accessibility

- Subtitles on by default, `game-body` on a `scrim` plate, at most two lines, with a speaker name.
- Every hold has a toggle. Every timed prompt has a setting to extend it.
- Full remapping, in the Controls category of `GameSettings`. Glyphs everywhere update to match.
- Nothing is conveyed by colour, sound or vibration alone.
- The player sets the safe area, the HUD's size, its opacity and where its parts sit. These are reachable from Accessibility as well as Display, and before the game starts.

## What is built

The menu components (`GameMainMenu`, `GameSettings`, `GameScreen`, `GameMenu`, `GameDialog`, `GameMenuDialog`, `GameKey`) are in the bundle and shown on the Game menus page. The HUD, subtitles, nested tooltips and diegetic surfaces are rules and the Game mockup only. All of them will be drawn by the engine in a shipped game; the web versions are the reference for behaviour and measurements.
