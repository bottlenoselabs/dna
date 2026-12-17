# Roadmap

What we plan to work on, in order. There are no dates, and the order can change. To suggest something, start a discussion in [Ideas](https://github.com/bottlenoselabs/dna/discussions/categories/ideas).

## Now

- **Graphics & Compute.** Instances, and depth that shaders can read, such as for shadows. See [Graphics & Compute](../02-making-a-game/08-gpu.md) for what works today.

## Next

1. **A game: a miniature planet.** Its air, climate, plants and animals keep each other going. It's in `src/cs/games/Planet`, and shows what DNA needs next. Today it has land, sea, day and night, seasons with ice and snow, and numbers on the screen. Next come a graph and a view of temperature, then plants and air, then animals.
2. **The engine.** An entity component system (ECS), jobs that run on all of the CPU's cores, and the rest of DNA Engine, which is in [bottlenoselabs/sdk](https://github.com/bottlenoselabs/sdk) for now.
3. **Assets.** [Assetyard](../02-making-a-game/09-assets.md) cooks shaders today, and a game reloads them while it runs. Next a published game gets its assets in its executable, and fonts, pictures and models are cooked from bottlenoselabs/sdk's cookers. Assets are named by their [paths](../02-making-a-game/06-files.md), the same on every operating system.

## Later

- **Multiplayer.** Networking, and servers without a window or GPU: `Game.Run` runs the same loop there, on Linux too, and stops when the server is asked to.
- **Testing games.** Tests and AI tools play a game without a person: they can already run it [without a window](../02-making-a-game/01-game.md#without-a-window), look at its pictures, or [have it write them to files](../02-making-a-game/01-game.md#pictures-of-the-frames), and send it [fake input](../02-making-a-game/02-input.md#fake-input). They can also choose [how long each frame takes and how many frames it runs](../02-making-a-game/01-game.md#runs-that-repeat), so that a game plays the same each time. They can run it [without a GPU](../02-making-a-game/08-gpu.md#where-it-runs), on Windows and Linux too. They can [record a game's input and replay it](../02-making-a-game/02-input.md#recording-and-replaying), and [stop it with Ctrl+C](../02-making-a-game/01-game.md#stopping-with-ctrlc) on macOS and Windows. Every game reads these from its [command line](../02-making-a-game/01-game.md#runs-that-repeat). CI plays every example and the Planet game that way, on Windows and Linux, and replays what it recorded; on macOS, so does a Mac before each push.
- **More input.** Typing text, gamepads, and keeping the mouse in the window.
- **Linux.** Windows and input, for Vulkan 1.3 to draw in. Vulkan already renders without a window there. Windows has its window, input and Vulkan swapchain.
- **Shaders in C#,** instead of Slang.
