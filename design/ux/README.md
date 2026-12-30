# Bottlenose Labs UI/UX

Bottlenose Labs UI/UX is the design system for everything Bottlenose Labs draws on a screen: websites and web apps, the interface players see in a game, the developer overlays drawn inside a running game, and Studio, the desktop app the whole team uses to build the game. It is dark and quiet, so the thing being made or played is always the brightest and most colourful thing on screen.

> This folder is generated from the Bottlenose Labs UI/UX design system (version `1798651612-7294`, 2026-12-30). Do not edit it by hand: change the design system, then replace this folder whole.

## Map

```
design/ux/
  README.md            this page
  AGENTS.md            rules for AI coding agents working on UI
  previews.html        open in a browser: every tier's working previews
  foundations/         shared by every tier: tokens, fonts, logo, icons, colour meanings, voice
  tiers/
    web/               websites and web apps            (Web… components)
    game/              what players see                 (Game… components)
    dev/               developer overlays in the game   (Dev… components)
    studio/            the Studio desktop app           (Studio… components)
  previews-shared/     what the preview pages load; not design
```

Every tier folder has the same shape: `README.md` (the rules), `components/` (one file each), `previews/` (working examples), and its code (`reference/`, or `react/` and `blazor/` for web).

## Where to start

| You want to | Read |
|---|---|
| Understand the system | This page, then [foundations](foundations/README.md) |
| Build or change UI in one tier | That tier's `README.md`, then the component's file in its `components/` |
| See something working | [previews.html](previews.html), or `tiers/<tier>/previews/index.html` |
| Use a colour, size or font | [foundations](foundations/README.md): `tokens.json`, `BottlenoseTokens.cs`, `tokens.css` |
| Point an AI agent at this | [AGENTS.md](AGENTS.md) |

## One system, four tiers

| | Web | Game | Dev | Studio |
|---|---|---|---|---|
| For | Anyone visiting a site or using a web app | Players of a shipped game | Programmers and technical artists, inside the running game | Everyone making the game, on the desktop: programmers, designers, artists, product owners, managers. Many are not technical |
| What it is | Websites and web apps | Menus, HUD and diegetic UI | Overlays on the game: profiler, stats, debug menu, console | A desktop app for building the game with AI help, and for creating and changing assets |
| Input | Mouse, touch, keyboard | Controller first, then keyboard and mouse | Controller, keyboard or mouse; on a console there may be no mouse or keyboard | Mouse and keyboard |
| Drawn by | React, or Blazor with MudBlazor in C# only | The engine | The engine, over the game | The engine |
| Density | 16px text, pages that scroll | 24px text and 48px targets at 1080p | 24px rows and 12px text, times a scale for the screen | 24px rows on a 4px grid |
| Motion | MudBlazor's defaults | Short and skippable | None; only live data changes | None |
| Ships to players | Yes | Yes | Only if the developer includes it. Off by default, and closed until a chord is pressed | No. A separate app |
| Prefix | `Web…` | `Game…` | `Dev…` | `Studio…` |
| Rules | [tiers/web](tiers/web/README.md) | [tiers/game](tiers/game/README.md) | [tiers/dev](tiers/dev/README.md) | [tiers/studio](tiers/studio/README.md) |

All four share the colours and what each colour means, IBM Plex Sans and IBM Plex Mono, and the voice.

## Which tier

- People who are not developers will see it in a browser: **Web**.
- Players will see it in the game: **Game**.
- A programmer or technical artist looks at it while the game runs, on the game's own screen, possibly holding only a controller: **Dev**. It shows and toggles; it does not edit. It may assume technical knowledge.
- Anyone on the team creates or changes something (an asset, a scene, a level, code through the assistant): **Studio**. It may not assume technical knowledge: a designer, a product owner or a manager must be able to use it.

A component belongs to exactly one tier, and one tier's components are never used in another. The Assistant and the Annotator belong to Studio. Dev has no text-heavy or pointer-only tools, because a console devkit may have neither a keyboard nor a mouse.

## Shared rules

- **Blue is what you can act on next.** `accent` is focus, the one primary action and the highlight under the pointer.
- **Grey is what is already chosen.** `toggle-on` is anything selected or on. A checked checkbox or radio is the one exception and stays blue, following Apple.
- **Status needs a word or an icon.** `success`, `warning` and `error` never appear alone.
- **Numbers are data.** Values are set in mono so digits line up.
- **The logo is the only gradient.** The Bottlenose Labs dolphin keeps its blue gradient (`#2d388a` to `#00aeef`). Nothing else in any tier uses a gradient, and the logo gradient is not reused for buttons, headings or backgrounds. The Logo card under Brand has the sizes and rules; the files are under Assets.

The full shared rules, the token tables, the fonts, the logo and the voice are in [foundations](foundations/README.md).
