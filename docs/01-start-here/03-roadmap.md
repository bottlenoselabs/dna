# Roadmap

What we plan to work on, in order. There are no dates, and the order can change. To suggest something, start a discussion in [Ideas](https://github.com/bottlenoselabs/dna/discussions/categories/ideas).

## Now

- **Ui.** DNA's own immediate-mode UI, with ImGui's ideas, in C#, for tools such as a debug menu, and later for a game's own menus and HUD. Today it has windows, text, buttons, checkboxes, sliders, collapsing headers and line plots. See [Ui](../02-making-a-game/10-ui.md).
- **Jobs.** Work that runs on all of the CPU's cores, with workers that sleep when there's none. The Planet's air, climate and plants step their cells with them, a job can wait for more than one, and a job can give a result, such as a total, that's the same however many workers there are. Next come fibers underneath, so a job can wait for another without holding up its thread. See [Jobs](../02-making-a-game/11-jobs.md).
- **A game: a miniature planet.** Its air, climate, plants and animals keep each other going. It's in `src/cs/games/Planet`, and shows what DNA needs next. Today it has land, sea, day and night, seasons with ice and snow, air that carries water from the sea and rains it on the land, plants that grow where it's warm and wet and make the land darker, carbon that the plants take from the air as carbon dioxide and give back as they die, thin air, a two-hundredth of Earth's, in which the plants' oxygen counts, in two layers that keep heat in, as blankets of carbon dioxide and water vapour, wind that blows by latitude, in bands that follow the sun through the seasons, and toward where it's warmer than the rest of its latitude, turned by the planet's spin and slowed by the ground, clouds where the air is nearly full, which reflect sunlight, keep heat in and drift with the wind, and windows with its numbers, graphs of its last two years, a view of temperature (T), clouds that can be hidden (C), and arrows of the wind (W). Next come animals.

## Next

1. **The engine.** An entity component system (ECS) on top of the jobs, and the rest of DNA Engine, which is in [bottlenoselabs/sdk](https://github.com/bottlenoselabs/sdk) for now.
2. **Assets.** [Assetyard](../02-making-a-game/09-assets.md) cooks shaders and bitmap fonts today, and a game reloads them while it runs. Next a published game gets its assets in its executable, and pictures and models are cooked from bottlenoselabs/sdk's cookers. Assets are named by their [paths](../02-making-a-game/06-files.md), the same on every operating system.

## Later

- **Multiplayer.** Networking, and servers without a window or GPU: `Game.Run` runs the same loop there, on Linux too, and stops when the server is asked to.
- **Testing games.** Tests and AI tools play a game without a person: they can already run it [without a window](../02-making-a-game/01-game.md#without-a-window), look at its pictures, or [have it write them to files](../02-making-a-game/01-game.md#pictures-of-the-frames), and send it [fake input](../02-making-a-game/02-input.md#fake-input). They can also choose [how long each frame takes and how many frames it runs](../02-making-a-game/01-game.md#runs-that-repeat), so that a game plays the same each time. They can run it [without a GPU](../02-making-a-game/08-gpu.md#where-it-runs), on Windows and Linux too. They can [record a game's input and replay it](../02-making-a-game/02-input.md#recording-and-replaying), and [stop it with Ctrl+C](../02-making-a-game/01-game.md#stopping-with-ctrlc) on macOS and Windows. Every game reads these from its [command line](../02-making-a-game/01-game.md#runs-that-repeat). CI plays every example and the Planet game that way, on Windows and Linux, and replays what it recorded; on macOS, so does a Mac before each push.
- **More input.** Typing text, gamepads, and keeping the mouse in the window.
- **Linux.** A window, input and a Vulkan swapchain ([#76](https://github.com/bottlenoselabs/dna/issues/76)). Vulkan already renders without a window there.
- **Shaders in C#,** instead of Slang.
