# Roadmap

What we plan to work on, in order. There are no dates, and the order can change. To suggest something, start a discussion in [Ideas](https://github.com/bottlenoselabs/dna/discussions/categories/ideas).

## Now

- **[Ui](../02-making-a-game/10-ui.md).** DNA's own immediate-mode UI, for tools first, and later for a game's menus and HUD. Next come the design system's components ([#145](https://github.com/bottlenoselabs/dna/issues/145)).
- **[Workers](../02-making-a-game/11-workers.md).** Threads that run parallel systems on all of the CPU's cores. Next come fibers, so a batch can wait for another without holding up its thread.
- **[Entities](../02-making-a-game/12-entities.md).** A game's things, such as animals, with their components, queries and systems.
- **[The in-game editor](../02-making-a-game/13-in-game-editor.md).** A menu bar, a toolbar and windows over a game for the people making it. Next come the log, and images of a game with a window.
- **[Plugins](../02-making-a-game/14-plugins.md).** Parts that a game can go without, such as the in-game editor.
- **[DNA Engine 2D](../02-making-a-game/16-engine-2d.md).** DNA Engine's 2D part, on top of DNA Framework. Next come maps that are made in the in-game editor. The 3D engine comes after it.
- **[planetOS](../03-working-on-dna/05-planetos.md).** A miniature planet: the game that shows what DNA Framework needs next.
- **[arenaOS](../03-working-on-dna/06-arenaos.md).** A 2D arena shooter: the game that DNA Engine 2D is made for. Next come health that the player sees, and enemies that chase the player between platforms.
- **WebAssembly.** [Prototypes](../03-working-on-dna/02-handbook.md#design) that run in a browser ([#160](https://github.com/bottlenoselabs/dna/discussions/160)). The first one is `examples/Bricks`, a small game made with DNA Engine 2D.

## Next

1. **[Assets](../02-making-a-game/09-assets.md).** Assetyard cooks a game's shaders, images, fonts and icons. Next a published game gets its assets in its executable, models are cooked, and assets are named by their [paths](../02-making-a-game/06-files.md#one-form-for-every-path).

## Later

- **Multiplayer.** Networking, and servers without a window or GPU.
- **Testing games.** Tests and AI tools play a game without a person, as CI does. See [runs that repeat](../02-making-a-game/01-game.md#runs-that-repeat) and [recording and replaying](../02-making-a-game/02-input.md#recording-and-replaying).
- **More input.** Typing text, gamepads, and keeping the mouse in the window.
- **Linux.** A window, input and a Vulkan swapchain ([#76](https://github.com/bottlenoselabs/dna/issues/76)).
- **Shaders in C#,** instead of Slang.
