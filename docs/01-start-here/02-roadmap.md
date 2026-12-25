# Roadmap

What we plan to work on, in order. There are no dates, and the order can change. To suggest something, start a discussion in [Ideas](https://github.com/bottlenoselabs/dna/discussions/categories/ideas).

## Now

- **[Ui](../02-making-a-game/10-ui.md).** DNA's own immediate-mode UI, for tools first, and later for a game's menus and HUD. Next come the design system's components ([#145](https://github.com/bottlenoselabs/dna/issues/145)).
- **[Workers](../02-making-a-game/11-workers.md).** Threads that run parallel systems on all of the CPU's cores.
- **[Entities](../02-making-a-game/12-entities.md).** A game's things, such as animals, with their components, queries and systems.
- **[The in-game editor](../02-making-a-game/13-in-game-editor.md).** A menu bar, a toolbar and windows over a game for the people making it. Next come selecting an entity on the screen ([#430](https://github.com/bottlenoselabs/dna/issues/430)), and images of a game with a window ([#130](https://github.com/bottlenoselabs/dna/issues/130)).
- **[Plugins](../02-making-a-game/14-plugins.md).** Parts that a game can go without, such as the in-game editor.
- **[DNA Engine 2D](../02-making-a-game/16-engine-2d.md).** DNA Engine's 2D part, on top of DNA Framework. Next comes drawing between steps, so that movement looks smooth ([#404](https://github.com/bottlenoselabs/dna/issues/404)). The 3D engine, for planetOS, comes after it or at the same time ([#411](https://github.com/bottlenoselabs/dna/issues/411)).
- **[planetOS](../03-working-on-dna/05-planetos.md).** A miniature planet: the game that shows what DNA Framework needs next.
- **[arenaOS](../03-working-on-dna/06-arenaos.md).** A 2D arena shooter: the game that DNA Engine 2D is made for. Next it becomes a whole game, with rounds ([#407](https://github.com/bottlenoselabs/dna/issues/407)).

## Next

1. **Replays on every computer.** The same input gives the same game, checked between compilers and operating systems ([#418](https://github.com/bottlenoselabs/dna/issues/418)).
2. **Settings and logs.** A folder for what belongs to a player ([#402](https://github.com/bottlenoselabs/dna/issues/402)), and a log that says why a published game stopped ([#403](https://github.com/bottlenoselabs/dna/issues/403)). Then full screen ([#423](https://github.com/bottlenoselabs/dna/issues/423)), which the settings keep.
3. **Audio.** Sound effects ([#405](https://github.com/bottlenoselabs/dna/issues/405)), then music ([#431](https://github.com/bottlenoselabs/dna/issues/431)).
4. **[Assets](../02-making-a-game/09-assets.md).** Assetyard cooks a game's shaders, images, fonts and icons. A game loads and unloads them in [bundles](../02-making-a-game/09-assets.md#bundles). Next bundles [load in the background](https://github.com/bottlenoselabs/dna/issues/119), and models are cooked ([#120](https://github.com/bottlenoselabs/dna/issues/120)).
5. **More input.** Gamepads, keeping the mouse in the window ([#114](https://github.com/bottlenoselabs/dna/issues/114)), and players choosing their own keys ([#409](https://github.com/bottlenoselabs/dna/issues/409)).

## Later

- **Multiplayer.** Two players in one arena ([#432](https://github.com/bottlenoselabs/dna/issues/432)), and servers without a window or GPU ([#117](https://github.com/bottlenoselabs/dna/issues/117)).
- **Saved games.** A world that's saved and loaded, such as planetOS's planet ([#408](https://github.com/bottlenoselabs/dna/issues/408)).
- **Testing games.** Tests and AI tools play a game without a person, as CI does. See [runs that repeat](../02-making-a-game/01-game.md#runs-that-repeat) and [recording and replaying](../02-making-a-game/02-input.md#recording-and-replaying).
- **Fibers.** A batch of work waits for another without holding up its thread ([#115](https://github.com/bottlenoselabs/dna/issues/115)).
- **Linux.** A window, input and a Vulkan swapchain ([#76](https://github.com/bottlenoselabs/dna/issues/76)).
- **More of WebAssembly.** [Prototypes](../03-working-on-dna/02-handbook.md#design) already run in a browser. What they lack, such as typing text, comes when one needs it ([#160](https://github.com/bottlenoselabs/dna/discussions/160)).
- **Shaders in C#,** instead of Slang.
