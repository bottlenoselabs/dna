# Roadmap

What we plan to work on, in order. There are no dates, and the order can change. To suggest something, start a discussion in [Ideas](https://github.com/bottlenoselabs/dna/discussions/categories/ideas).

## Now

- **Graphics & Compute.** Instances, and depth that shaders can read, such as for shadows. See [Graphics & Compute](gpu.md) for what works today.

## Next

1. **A game: a miniature planet.** Its air, climate, plants and animals keep each other going. It's in `src/cs/games/Planet`, and shows what DNA needs next. Today it has land, sea, day and night, seasons with ice and snow, and numbers on the screen. Next come a graph and a view of temperature, then plants and air, then animals.
2. **The engine.** An entity component system (ECS), jobs that run on all of the CPU's cores, and the rest of DNA Engine, which is in [bottlenoselabs/sdk](https://github.com/bottlenoselabs/sdk) for now.
3. **Assets.** The asset pipeline, Assetyard, which is also in bottlenoselabs/sdk for now. It cooks raw assets into formats that suit the game, and reloads them while the game runs. Assets are named by their [paths](files.md), the same on every operating system.

## Later

- **Multiplayer.** Networking, and servers without a window or GPU: `Game.Run` runs the same loop there, on Linux too, and stops when the server is asked to.
- **Testing games.** Tests and AI tools play a game without a person: they can already run it [without a window](game.md#without-a-window), look at its pictures, or [have it write them to files](game.md#pictures-of-the-frames), and send it [fake input](input.md#fake-input). They can also choose [how long each frame takes and how many frames it runs](game.md#runs-that-repeat), so that a game plays the same each time. They can run it [without a GPU](gpu.md#where-it-runs), on Windows and Linux too. They can [record a game's input and replay it](input.md#recording-and-replaying), and [stop it with Ctrl+C](game.md#stopping-with-ctrlc) on macOS and Windows. Every game reads these from its [command line](game.md#runs-that-repeat). CI plays every example and the Planet game that way, on Windows, macOS and Linux, and replays what it recorded.
- **More input.** Typing text, gamepads, and keeping the mouse in the window.
- **Windows and Linux.** Windows, input and rendering, with Vulkan 1.3. Vulkan already renders without a window; only macOS can open one today. Windows also slows down programs that the player can't see, and `Game.IsRunningWhileHidden` has to prevent that there too.
- **Shaders in C#,** instead of Slang.
