# Build and CI

How DNA's build works, and what CI runs. The [handbook](02-handbook.md) has the rules; this page has the details behind them.

## Projects and settings

Every project in `src/cs` gets `build/Dna.props` and `build/Dna.targets` through `src/cs/Directory.Build.props` and `src/cs/Directory.Build.targets`, and references the other projects it needs by path. Test projects, those named `*.Tests`, also get the test settings, through `src/cs/tests/Directory.Build.props`.

A game imports `build/Game/Sdk.props` at the top of its project file and `build/Game/Sdk.targets` at the bottom, as `examples/Triangle` does. They wrap `Microsoft.NET.Sdk`, reference DNA Framework, and turn on the game code rules. The `Directory.Build.props` and `Directory.Build.targets` in `examples/`, `games/` and `benchmarks/` stop their projects from getting the settings twice.

This repository sets its own company, authors and file header in `src/cs/Directory.Build.props` and `.editorconfig`. The game settings set none.

## Zero C#

With `-p:IsZeroCSharp=true`, a game and DNA Framework wrap `ZeroCSharp.Sdk`, whose version is in the repository's `global.json`, in place of `Microsoft.NET.Sdk`, and the build goes to `artifacts/zero-cs`.

Publishing always uses Zero C#. `dotnet publish` sets `_IsPublishing`, and `build/ZeroCSharp/ZeroCSharp.props` turns `IsZeroCSharp` on from it, before the SDK is chosen: in a game's `Sdk.props`, and in DNA Framework's and DNA Editor's project files. A published game has its executable, its cooked assets and its [plugins](../02-making-a-game/14-plugins.md)' libraries, and no .NET `.dll`, because Zero C# compiled them all into the executable.

`build/ZeroCSharp` has what Zero C# needs on top, each compiled only for Zero C#:

- .NET's implicit usings, which Zero C# turns off, and stand-ins for attributes of .NET that Zero C# doesn't have.
- In `Framework/`, stand-ins that only DNA Framework uses: `Debugger`, which asks the operating system whether a native debugger is attached, `AppContext`, which has no switches, and `SupportedOSPlatformGuardAttribute`, which tells .NET's analyzer that `TargetPlatform` is a check of the platform.
- .NET functions that Zero C#'s types lack, added with extension blocks: `float.Lerp`, `Rune.DecodeFromUtf8` and `Unsafe.BitCast`. They give the same results as .NET's, to the bit: `float.Lerp` rounds once, as .NET's does with a fused multiply-add.
- In `Windows/`, `fabsf`, the C function that Zero C#'s `Math.Abs(float)` calls and Windows' C library doesn't have. Without it, the linker takes `fabsf` from Visual Studio's C++ library, if it finds one, and fails.

`ZeroCSharp.targets` also:

- Gives bflat DNA's namespace as a compiler feature, for the interceptors that count memory by call site, because Zero C#'s SDK doesn't pass `InterceptorsNamespaces`.
- Turns checks on or off with Zero C#'s `--feature`, from `IsEnabledChecks`, and the [profiler](../02-making-a-game/15-profiler.md#leaving-it-out) from `IsEnabledProfiler`, and sets `TargetPlatform`'s switches from `ZeroTarget`, so a build has only its own platform's code.
- Builds for x64 CPUs with AVX2 (`ZeroInstructionSet` `x86-64-v3`), so that the math is the same as .NET's JIT gives on them.
- Turns on Zero C#'s leak report (`ZeroLeakReport`) for a game built in Debug, on every platform: when the game ends, it lists the memory that was left behind more than once from the same place. Zero C# turns it on by itself only on a Mac and on arm64 Linux, so without this a game on x64 Linux or Windows would list nothing. A plugin's library has none.
- Stops a build with Vulkan for Windows when the Vulkan SDK, which has `vulkan-1.lib`, isn't installed.
- Turns off CA1305, because .NET's analyzer for it crashes on Zero C#'s library.
- Builds each project that a game names as a `Plugin` a second time, after the game, as a library: with `IsPluginLibrary`, which `ZeroCSharp.props` turns into Zero C#'s `NativeLib`, and in a folder of its own, such as `release_plugin`, so that the two builds don't delete each other's files. It copies the library to `Plugins/` next to the executable, and to what's published. The game is built with the feature `ArePluginsCompiledIntoGame` turned off, so that `Plugin.Load` loads the library and the executable has none of the plugin's code. A library is built with the game's `IsEnabledProfiler`, so that both have the profiler or neither does.

The examples, planetOS and arenaOS build with Zero C# on macOS, Linux and Windows, without a GPU and with each system's graphics API. Zero C# can't run the tests, so they run with .NET only.

## Native libraries

Native functions are called directly, not looked up when the game starts. Each library DNA Framework calls is named once, in `Platform/NativeLibraries.cs`.

- **macOS:** Zero C#'s linker can't read the libraries' descriptions in Xcode's SDK, so `build/ZeroCSharp/Apple` has stand-ins, `.tbd` files that list only the functions DNA Framework calls. Zero C# also keeps code for Linux in a build for macOS, so a function from `libc` must be in `libSystem.tbd` too. Vulkan's loader, in `/usr/local/lib`, has a stand-in, `libvulkan.tbd`.
- **Linux:** Zero C# binds `libc` itself, and links Vulkan's loader, `libvulkan.so.1`, from where Debian and Ubuntu install it.
- **Windows:** Zero C# binds each library in `ZeroDllImports` in `build/ZeroCSharp/ZeroCSharp.targets` with the import library bflat brings, and links Vulkan's loader with `vulkan-1.lib` from the Vulkan SDK.

When you call a new native function, add it to the `.tbd` stand-in, and add a new library to `ZeroDllImports`: `NativeLibraryTests` fails until you do.

## Assets

Building a project doesn't cook its assets: you run Assetyard, in `src/cs/production/tools/Assetyard`, and later DNA Engine's editor will. For each project that has an `Assets/Raw` folder, `build/Assetyard/Assetyard.targets` writes the cooked folder's path to `CookedAssets.txt` in the project's output when it's built. When it's published, it builds Assetyard, cooks for the build's `GpuApi`, and copies what it cooked next to the executable.

Tools, the projects in `src/cs/production/tools` such as Assetyard, are .NET programs that run on the computer that builds, so they don't get the game settings, DNA Framework or Zero C#. Neither do a tool's tests, such as `tests/Assetyard.Tests`. Assetyard's `Shaders/Dna.slang` is what every shader includes. See [Assets](../02-making-a-game/09-assets.md) and [Shaders](../02-making-a-game/08-gpu.md#shaders).

## CI

CI runs on Windows and Linux for every pull request and every merge to `main`, unless only Markdown changed. A push that changes no files, such as a commit with a new message only, doesn't start it: run it with `gh workflow run Main`. It cooks everything in `src/cs` before it builds. It has no Mac, because GitHub's free plan has too few, so test on a Mac [before you push](#on-a-mac).

| Job | What it runs | The same on a Mac |
| --- | --- | --- |
| Build and test | Everything, built without a GPU (`GpuApi` `None`), so the GPU's tests check all but what's drawn and computed. GitHub's runners have no Vulkan driver, so it names `None` on both. | `dotnet test -p:GpuApi=None` |
| Vulkan | On Linux, the framework's and DNA Engine 2D's tests on Mesa's Vulkan, which draws on the CPU, and the Triangle published with Vulkan and played. It downloads a pinned `slangc` with `.github/scripts/install-slang.sh`. | `dotnet test --project tests/Dna.Framework.Tests -p:GpuApi=Vulkan`, and the same for `tests/Dna.Engine2D.Tests`, with the [Vulkan SDK](../02-making-a-game/08-gpu.md#where-it-runs) |
| Play test | planetOS, built without a GPU, plays 600 frames without a window, records its input and replays it. Then arenaOS does the same. | The scripts [below](#on-a-mac) |
| Zero C# | The same play tests, built with Zero C#. Then planetOS, published, replays what its .NET build recorded. Then planetOS, built in Debug, plays again, and lists the memory that it never freed. Each time, the game loads the in-game editor's library. | The Zero C# part [below](#on-a-mac) |

A play test fails if a replay's [state](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same) differs from its recording's, if the game doesn't end with exit code 0, or if it logs a warning, an error or memory it never freed. Only a game built with Zero C# in Debug lists that memory, so CI plays planetOS that way too. planetOS's replay also fails if Zero C#'s math rounds differently from .NET's.

CI plays only the games, planetOS and arenaOS, to stay short, and only planetOS published and in Debug. The examples are for learning and for trying things by hand: CI builds them with .NET, and they're played on a Mac before a push. The Vulkan job still plays the Triangle, because nothing else runs a game built with Zero C# on Vulkan.

## On a Mac

From the repository's root, run everything as in [TEST-1](02-handbook.md#testing), with Metal, which is the default there. Then play and stop each example, planetOS and arenaOS without a GPU, as the Triangle is here. `stop-test.sh` stops a game with Ctrl+C after 3 seconds, and checks that it ends as `play-test.sh` expects:

```bash
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs --gpu-api None
dotnet build src/cs/examples/Triangle -c Release -p:GpuApi=None
.github/scripts/play-test.sh Triangle dotnet artifacts/bin/Examples.Triangle/release/Examples.Triangle.dll
.github/scripts/stop-test.sh Triangle dotnet artifacts/bin/Examples.Triangle/release/Examples.Triangle.dll
```

Then play and stop each example, planetOS and arenaOS built with Zero C# without a GPU, in Release, as the Triangle is here in Debug, and build them with Metal:

```bash
dotnet build src/cs/examples/Triangle -c Debug -p:IsZeroCSharp=true -p:GpuApi=None
.github/scripts/play-test.sh "Triangle in Debug" artifacts/zero-cs/bin/Examples.Triangle/debug/Examples.Triangle
.github/scripts/stop-test.sh "Triangle in Debug" artifacts/zero-cs/bin/Examples.Triangle/debug/Examples.Triangle
dotnet build src/cs/examples/Triangle -c Release -p:IsZeroCSharp=true -p:GpuApi=Metal
```

## Publishing to itch.io

A game is published to its [itch.io](https://itch.io) page by hand, never on a push. `production/tools/Itch/Itch.cs` is a file-based program: given the game's folder and its page, such as `bottlenoselabs/planetos`, it publishes the game for the computer it runs on, packaged for players as `dotnet publish -p:IsEnabledPlatformPackaging=true` does, and pushes it with itch.io's [butler](https://itch.io/docs/butler/) to a channel named for the platform, such as `osx-arm64` or `windows-x64`. Its version on itch.io is the game's [version](../02-making-a-game/01-game.md#its-version), such as `0.1.0+2026.12.19.4cc74ea9`, the same as the game shows, so every platform's build of a commit has the same one. It doesn't push a commit with changes that aren't committed.

To push every platform from one place, run the workflow `itch.io` from GitHub's Actions tab, with the game's folder and page, which are planetOS's unless you change them. It builds on a Mac and on Windows, each with its own graphics API, and pushes both. With "dry run" ticked, it publishes and pushes nothing. It needs the secret `BUTLER_API_KEY`, an [API key](https://itch.io/user/settings/api-keys) of an account that can edit the page, in the repository's environment `itch`. A fork adds its own key and changes the page in `.github/workflows/itch.yml`, or types its own when it runs it. Linux joins when a game has a window there ([#76](https://github.com/bottlenoselabs/dna/issues/76)).

To push only your own platform, from the repository's root, with [butler](https://itch.io/docs/butler/installing.html) on the `PATH` and logged in with `butler login`:

```bash
dotnet src/cs/production/tools/Itch/Itch.cs src/cs/games/PlanetOS bottlenoselabs/planetos --dry-run
dotnet src/cs/production/tools/Itch/Itch.cs src/cs/games/PlanetOS bottlenoselabs/planetos
```
