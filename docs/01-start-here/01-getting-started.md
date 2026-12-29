# Getting started

DNA isn't a package you install. You clone or fork the repository and build your game next to its source. So you and your tools can read, step into and change any part of DNA.

## What you need

- [Git](https://git-scm.com)
- [.NET SDK](https://dotnet.microsoft.com/download/dotnet), the version in [`global.json`](../../global.json)
- [Slang](https://github.com/shader-slang/slang/releases)'s `slangc` on the `PATH`, to cook shaders
- [Vulkan SDK](https://vulkan.lunarg.com), to publish on Windows
- Hardware:
  - **Windows:** a Vulkan 1.3 driver
  - **macOS:** a Mac with Apple silicon, and macOS 27 or newer
  - **Linux:** a Vulkan 1.3 driver. It renders without a window ([#76](https://github.com/bottlenoselabs/dna/issues/76))

## Run the triangle

Clone the repository, cook the triangle's shader with [Assetyard](../02-making-a-game/09-assets.md), and run the triangle example:

```bash
git clone https://github.com/bottlenoselabs/dna.git
cd dna
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs/examples/Triangle
dotnet run --project src/cs/examples/Triangle
```

A window opens with a triangle in red, green and blue. Close it or press Escape to quit.

Building a game doesn't cook its assets: run `cook` again after you change one, or keep [`watch`](../02-making-a-game/09-assets.md#watching-while-a-game-runs) running.

## Fork it

To keep your changes, or to contribute back, fork [bottlenoselabs/dna](https://github.com/bottlenoselabs/dna) on GitHub and clone your fork instead:

```bash
git clone https://github.com/<you>/dna.git
```

## Start a game

Copy `src/cs/examples/Triangle` to a folder of its own, such as `games/MyGame` at the root of the repository, and rename `Examples.Triangle.csproj` to `MyGame.csproj`. Its project file imports DNA's build settings by relative path, so change the two paths to point at `src/cs/build/Game` from where it is now:

```xml
<Project>

  <Import Project="../../src/cs/build/Game/Sdk.props" />

  <PropertyGroup>
    <RootNamespace>MyGame</RootNamespace>
  </PropertyGroup>

  <Import Project="../../src/cs/build/Game/Sdk.targets" />

</Project>
```

`build/Game` references DNA Framework as a project, so a change to DNA's source is in your game's next build. It also turns on the [game code rules](../03-working-on-dna/03-compiler-rules.md#game-code-rules).

To publish a native program, which `dotnet publish` compiles with [Zero C#](https://onurgumus.github.io/zero-csharp/):

```bash
dotnet publish games/MyGame -c Release
```

It's published for the platform that `ZeroTarget` names, such as `-p:ZeroTarget=win-x64`, or for the computer that builds it. On x64, it needs a CPU with AVX2, from about 2013 for Intel and 2015 for AMD.

To make it ready for players, named with its `GameDisplayName`:

```bash
dotnet publish games/MyGame -c Release -p:IsEnabledPlatformPackaging=true
```

- **Windows:** a program that opens no console window
- **macOS:** a `.app` with its icon
- **Linux:** an AppDir

To try a [prototype](../03-working-on-dna/02-handbook.md#design) in a browser, publish it for one and serve its folder. It needs Slang's `slangc`, on a Mac also Docker, and a browser such as the latest Chrome:

```bash
dotnet publish games/MyGame -c Release -p:ZeroTarget=wasm
python3 -m http.server -d artifacts/zero-cs/webgpu/publish/MyGame/release
```

A game in a browser draws with only [a part of the GPU](../02-making-a-game/08-gpu.md#where-it-runs).

To build and test as CI does, before you send a change upstream, see [Testing](../03-working-on-dna/02-handbook.md#testing) in the handbook.

## Limitations

| | Windows, macOS and Linux | A browser |
|---|---|---|
| The game | A 64-bit program. A 32-bit one doesn't start | WebAssembly |
| Its memory | What the computer has | At most 4 GB |
| One `ArrayDynamic`, or all arrays on one [stack](../02-making-a-game/05-collections.md#arrays-on-a-stack) | At most 2 GB, or what `MemoryOptions.MaximumStackBytes` says | At most 16 MB, or what that says. It's all taken at once |

## Runtime, framework and engine

DNA has three levels:

- **`Dna.Runtime` is for any program:** a game, an app or a tool. It has memory, threads, files, UDP sockets, text and maths, such as `Sin` and vectors.
- **DNA Framework is for any game,** in 2D or 3D. It has entities, the GPU, input, the Ui and plugins. The game owns its loop, and calls DNA when it's ready, so it knows what runs and on which thread.
- **DNA Engine is for one kind of game,** and makes the choices for it. [DNA Engine 2D](../02-making-a-game/16-engine-2d.md) has 2D collisions and rendering. DNA Engine 3D comes later: see the [roadmap](02-roadmap.md#next).

Each level is built on the ones under it, and each solid arrow goes from what calls to what's called. The dashed arrow says that the in-game editor runs in the game: the game [loads it](../02-making-a-game/14-plugins.md#loading-them) as a plugin.

![DNA's levels, from the top: the game and the in-game editor, a plugin that runs in the game; DNA Engine 2D, now, and DNA Engine 3D, later; DNA Framework; Dna.Runtime; and the operating system and drivers on the hardware, now, next to consoles, later. The game calls both engines and DNA Framework, the in-game editor and both engines call DNA Framework, DNA Framework calls Dna.Runtime, and Dna.Runtime calls the operating system and drivers, and later consoles.](framework-and-engine.svg)
