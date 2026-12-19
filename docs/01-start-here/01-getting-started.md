# Getting started

DNA isn't a package you install. You clone or fork the repository and build your game next to its source. This has a number of advantages. First, you and your tools can read, step into, and change any part of DNA. Second, you can easily submit patches upstream if you encounter a bug or want to contribute back.

## What you need

- [.NET SDK](https://dotnet.microsoft.com/download/dotnet), the version in [`global.json`](../../global.json)
- [Git](https://git-scm.com)
- [Slang](https://github.com/shader-slang/slang/releases)'s `slangc` on the `PATH`, to cook shaders
- To render: a Mac with Apple silicon and macOS 27 or newer, or Windows with a Vulkan 1.3 driver. Linux renders with a Vulkan 1.3 driver too, but without a window for now ([#76](https://github.com/bottlenoselabs/dna/issues/76)). Without a Vulkan driver, build with `-p:GpuApi=None`
- [Vulkan SDK](https://vulkan.lunarg.com), to publish on Windows

## Run the triangle

Clone the repository, cook the triangle's shader with [Assetyard](../02-making-a-game/09-assets.md), and run the triangle example:

```bash
git clone https://github.com/bottlenoselabs/dna.git
cd dna
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs/examples/Triangle
dotnet run --project src/cs/examples/Triangle
```

Building a game doesn't cook its assets: run `cook` again after you change one, or keep `watch` running instead, and the game [reloads what it cooks](../02-making-a-game/09-assets.md#watching-while-a-game-runs).

A window opens with a triangle in red, green and blue. Close it or press Escape to quit.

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

`build/Game` references DNA Framework as a project, so a change to DNA's source is in your game's next build. It also turns on the [game code rules](../03-working-on-dna/03-compiler-rules.md#game-code-rules). To publish a native program, which `dotnet publish` compiles with [Zero C#](https://onurgumus.github.io/zero-csharp/):

```bash
dotnet publish games/MyGame -c Release
```

For x64, it's published for CPUs with AVX2, from about 2013 for Intel and 2015 for AMD, so that its math is the same as .NET's on them and [a recording replays the same](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same). It doesn't start on older ones.

To make it ready for players, named with its `GameDisplayName`: a `.app` with its icon on macOS, an AppDir on Linux, and on Windows a program that opens no console window:

```bash
dotnet publish games/MyGame -c Release -p:IsEnabledPlatformPackaging=true
```

It's published for the platform that `ZeroTarget` names, such as `-p:ZeroTarget=win-x64`, or for the computer that builds it.

To build and test as CI does, before you send a change upstream, see [Testing](../03-working-on-dna/02-handbook.md#testing) in the handbook.

## Framework and engine

"Framework" means two things in games. In one, the framework owns the game's loop, and the game fills it in with functions that the framework calls. In the other, the framework is the parts that a game and its tools share, underneath them both. DNA Framework is the second, and never the first: the game owns its loop, and calls DNA when it's ready, so it knows what runs and on which thread.

DNA Engine is built on DNA Framework. It's where a game's things are described in data, not in code that each game writes: entities with components that the engine draws and moves, and assets that Assetyard cooks. Its 2D engine comes first. See the [roadmap](02-roadmap.md#next).

Each level is built on the ones under it. The game is at the top: it calls DNA, and nothing in DNA calls it.

```mermaid
flowchart TB
    subgraph games[" "]
        direction LR
        Game["The game"]
        Editor["In-game editor"]
    end
    subgraph engine[" "]
        direction LR
        Engine2D["DNA Engine 2D (next)"]
        Assetyard["Assetyard"]
    end
    subgraph framework[" "]
        Framework["DNA Framework"]
    end
    subgraph api[" "]
        direction LR
        Metal["Metal"]
        Vulkan["Vulkan"]
    end
    subgraph os[" "]
        direction LR
        MacOS["macOS"]
        Windows["Windows"]
        Linux["Linux"]
    end
    subgraph drivers[" "]
        Drivers["Drivers"]
    end
    subgraph hardware[" "]
        direction LR
        Cpu["CPU"]
        Gpu["GPU"]
    end

    games ~~~ engine ~~~ framework ~~~ api ~~~ os ~~~ drivers ~~~ hardware

    classDef box fill:#fff,stroke:#000,color:#000
    class Game,Editor,Engine2D,Assetyard,Framework,Metal,Vulkan,MacOS,Windows,Linux,Drivers,Cpu,Gpu box
    style games fill:none,stroke:#888,stroke-dasharray:5 5
    style engine fill:none,stroke:#888,stroke-dasharray:5 5
    style framework fill:none,stroke:#888,stroke-dasharray:5 5
    style api fill:none,stroke:#888,stroke-dasharray:5 5
    style os fill:none,stroke:#888,stroke-dasharray:5 5
    style drivers fill:none,stroke:#888,stroke-dasharray:5 5
    style hardware fill:none,stroke:#888,stroke-dasharray:5 5
```
