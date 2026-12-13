# Roadmap

What we plan to work on, in order. There are no dates, and the order can change. To suggest something, start a discussion in [Ideas](https://github.com/bottlenoselabs/dna/discussions/categories/ideas).

## Now

- **Collections.** Arrays, a queue, a hash map and a hash set that keep their items in the game's own memory, for use instead of .NET's collections, which the garbage collector manages.

## Next

1. **Logging.** Games write to the log with UTF-8 text and without making garbage. Levels that are turned off are left out of the build.
2. **Input.** Keyboard and mouse.
3. **Graphics & Compute.** Textures that shaders sample, depth, indexed draws and compute shaders. See [Graphics & Compute](gpu.md) for what works today.
4. **A small game.** An example that's made with DNA alone, to try all of the above together.
5. **The engine.** An entity component system (ECS), jobs that run on all of the CPU's cores, and the rest of DNA Engine, which is in [bottlenoselabs/sdk](https://github.com/bottlenoselabs/sdk) for now.
6. **Assets.** The asset pipeline, Assetyard, which is also in bottlenoselabs/sdk for now. It cooks raw assets into formats that suit the game, and reloads them while the game runs.

## Later

- **Windows and Linux.** Windows, input and rendering, with Vulkan 1.4. Today, only macOS can open a window and render.
- **Shaders in C#,** instead of Metal Shading Language.
