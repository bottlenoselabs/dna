# Roadmap

What we plan to work on, in order. There are no dates, and the order can change. To suggest something, start a discussion in [Ideas](https://github.com/bottlenoselabs/dna/discussions/categories/ideas).

The lowest [level](01-getting-started.md#runtime-framework-and-engine) comes first, because the rest is built on it: `Dna.Runtime`, then DNA Framework, then DNA Engine. arenaOS or planetOS uses each part as it's made.

## Now

**`Dna.Runtime`,** for any program ([#326](https://github.com/bottlenoselabs/dna/issues/326)):

1. **Memory.** DNA and its games use [arrays with a set size](../02-making-a-game/05-collections.md) in place of ones that grow. Then an analyzer finds a `ref` that's used after its item is gone. After that, `ArrayFrozen` and the entities' tables go on [stacks](../02-making-a-game/05-collections.md#arrays-on-a-stack), and then queues, maps and text.
2. **Jobs and fibers.** Jobs, which run on [workers](../02-making-a-game/11-workers.md), move to `Dna.Runtime`. Then a batch of work waits for another without holding up its thread ([#115](https://github.com/bottlenoselabs/dna/issues/115)).
3. **Logs.** A log that says why a published game stopped ([#403](https://github.com/bottlenoselabs/dna/issues/403)).
4. **Maths.** The same input gives the same game, checked between compilers and operating systems ([#418](https://github.com/bottlenoselabs/dna/issues/418)), and what 3D needs ([#412](https://github.com/bottlenoselabs/dna/issues/412)).

The games that use it:

- **[arenaOS](../03-working-on-dna/06-arenaos.md).** A 2D arena shooter: the game that DNA Engine 2D is made for. Next it becomes a whole game, with rounds ([#407](https://github.com/bottlenoselabs/dna/issues/407)).
- **[planetOS](../03-working-on-dna/05-planetos.md).** A miniature planet: the game that shows what DNA Framework needs next, and that the 3D engine is for.

## Next

**DNA Framework,** for any game:

1. **Audio.** Sound effects, first in arenaOS ([#405](https://github.com/bottlenoselabs/dna/issues/405)), then music ([#431](https://github.com/bottlenoselabs/dna/issues/431)).
2. **Full screen** ([#423](https://github.com/bottlenoselabs/dna/issues/423)), which a player's settings keep.
3. **[Assets](../02-making-a-game/09-assets.md).** Bundles [load in the background](https://github.com/bottlenoselabs/dna/issues/119), and models are cooked ([#120](https://github.com/bottlenoselabs/dna/issues/120)).
4. **More input.** Gamepads, keeping the mouse in the window ([#114](https://github.com/bottlenoselabs/dna/issues/114)), and players choosing their own keys ([#409](https://github.com/bottlenoselabs/dna/issues/409)).
5. **[Ui](../02-making-a-game/10-ui.md) and [the in-game editor](../02-making-a-game/13-in-game-editor.md).** The design system's components ([#145](https://github.com/bottlenoselabs/dna/issues/145)), selecting an entity on the screen ([#430](https://github.com/bottlenoselabs/dna/issues/430)), and images of a game with a window ([#130](https://github.com/bottlenoselabs/dna/issues/130)).
6. **[Graphics & Compute](../02-making-a-game/08-gpu.md).** What a 3D engine needs ([#411](https://github.com/bottlenoselabs/dna/issues/411)).

**DNA Engine,** for one kind of game:

1. **[DNA Engine 2D](../02-making-a-game/16-engine-2d.md).** Drawing between steps, so that movement looks smooth ([#404](https://github.com/bottlenoselabs/dna/issues/404)).
2. **DNA Engine 3D,** for planetOS, after the 2D engine or at the same time ([#435](https://github.com/bottlenoselabs/dna/issues/435)).

## Later

- **Multiplayer.** Two players in one arena ([#432](https://github.com/bottlenoselabs/dna/issues/432)), and servers without a window or GPU ([#117](https://github.com/bottlenoselabs/dna/issues/117)).
- **Saved games.** A world that's saved and loaded, such as planetOS's planet ([#408](https://github.com/bottlenoselabs/dna/issues/408)).
- **Testing games.** Tests and AI tools play a game without a person, as CI does. See [runs that repeat](../02-making-a-game/01-game.md#runs-that-repeat) and [recording and replaying](../02-making-a-game/02-input.md#recording-and-replaying).
- **Linux.** A window, input and a Vulkan swapchain ([#76](https://github.com/bottlenoselabs/dna/issues/76)).
- **More of WebAssembly.** [Prototypes](../03-working-on-dna/02-handbook.md#design) already run in a browser. What they lack, such as typing text, comes when one needs it ([#160](https://github.com/bottlenoselabs/dna/discussions/160)).
- **Assetyard on `Dna.Runtime`,** built with Zero C#, when `Dna.Runtime` is done. Then a tool uses it too, not only games.
- **Shaders in C#,** instead of Slang.
