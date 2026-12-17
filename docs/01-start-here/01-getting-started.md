# Getting started

DNA isn't a package you install. You clone or fork the repository and build your game next to its source. This has a number of advantages. First, you and your tools can read, step into, and change any part of DNA. Second, you can easily submit patches upstream if you encounter a bug or want to contribute back.

## What you need

- The .NET SDK whose version is in [`global.json`](../../global.json), from [dot.net](https://dotnet.microsoft.com/download/dotnet).
- Git.
- To cook shaders for a GPU, or publish a game with one: `slangc`, the [Slang](https://shader-slang.org) shader compiler, on the `PATH`, for [Assetyard](../02-making-a-game/09-assets.md) to cook shaders with. Get it from [Slang's releases](https://github.com/shader-slang/slang/releases): Homebrew's `slang` is a different program.
- To render: a Mac with Apple silicon and macOS 27 or newer, or a Windows PC whose GPU driver has Vulkan 1.3. The rest builds on Linux too.
- To publish on Windows: the [Vulkan SDK](https://vulkan.lunarg.com), whose `vulkan-1.lib` the game links.

## Run the triangle

Clone the repository, cook the triangle's shader with [Assetyard](../02-making-a-game/09-assets.md), and run the triangle example:

```bash
git clone https://github.com/bottlenoselabs/dna.git
cd dna
dotnet run --project src/cs/tools/Assetyard -- cook src/cs/examples/Triangle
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

`build/Game` references DNA Framework as a project, so a change to DNA's source is in your game's next build. It also turns on the [game code rules](../03-working-on-dna/01-compiler-rules.md#game-code-rules). To publish a native program:

```bash
dotnet publish games/MyGame -c Release
```

For x64, it's published for CPUs with AVX2, from about 2013 for Intel and 2015 for AMD, so that its math is the same as .NET's on them and [a recording replays the same](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same). It doesn't start on older ones.

To also put it in a `.app` on macOS, or an AppDir on Linux, with its name and icon:

```bash
dotnet publish games/MyGame -c Release -p:IsEnabledPlatformPackaging=true
```

To build and test as CI does, before you send a change upstream, see [Testing](../../CONTRIBUTING.md#testing).
