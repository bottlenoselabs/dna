# Roadmap

What we plan to work on, in order. There are no dates, and the order can change. To suggest something, start a discussion in [Ideas](https://github.com/bottlenoselabs/dna/discussions/categories/ideas).

## Now

- **Input and the main thread.** Keyboard and mouse. macOS keeps the main thread while the player resizes the window, which stops the game, and that would disconnect a multiplayer game. So the game gets a thread of its own, and the main thread only handles windows and input.

## Next

1. **Graphics & Compute.** Textures that shaders sample, depth, indexed draws and compute shaders. See [Graphics & Compute](gpu.md) for what works today.
2. **A small game.** An example that's made with DNA alone, to try all of the above together.
3. **The engine.** An entity component system (ECS), jobs that run on all of the CPU's cores, and the rest of DNA Engine, which is in [bottlenoselabs/sdk](https://github.com/bottlenoselabs/sdk) for now.
4. **Assets.** The asset pipeline, Assetyard, which is also in bottlenoselabs/sdk for now. It cooks raw assets into formats that suit the game, and reloads them while the game runs.

## Later

- **Windows and Linux.** Windows, input and rendering, with Vulkan 1.4. Today, only macOS can open a window and render. Windows also slows down programs that the player can't see, and `Game.IsRunningWhileHidden` has to prevent that there too.
- **Shaders in C#,** instead of Metal Shading Language.
