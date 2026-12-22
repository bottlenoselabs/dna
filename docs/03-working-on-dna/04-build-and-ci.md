# Build and CI

The details behind the [handbook](02-handbook.md)'s rules for the build and CI.

## Projects and settings

Every project in `src/cs` gets its settings from `build/Dna.props` and `build/Dna.targets`, and references the other projects it needs by path. Test projects, those named `*.Tests`, also get the test settings, from `src/cs/tests/Directory.Build.props`.

A game imports `build/Game/Sdk.props` at the top of its project file and `build/Game/Sdk.targets` at the bottom, as `examples/Triangle` does. They reference DNA Framework and turn on the [game code rules](03-compiler-rules.md#game-code-rules).

This repository's own company, authors and file header are in `src/cs/Directory.Build.props` and `.editorconfig`.

## Zero C#

With `-p:IsZeroCSharp=true`, a game and DNA Framework build with Zero C#, whose version is in the repository's `global.json`, and the build goes to `artifacts/zero-cs`. `dotnet publish` always uses it. A published game has its executable, its cooked assets and its [plugins](../02-making-a-game/14-plugins.md)' libraries, and no .NET `.dll`.

- **`build/ZeroCSharp` has what Zero C# needs on top,** compiled only for it, such as stand-ins for what it lacks of .NET. See [CODE-10](02-handbook.md#code).
- **x64 builds are for CPUs with AVX2,** so that the math is the same as .NET's.
- **A game built in Debug lists the memory it left behind** when it ends, if it was left more than once from the same place. A plugin's library lists none.
- **Zero C# can't run the tests,** so they run with .NET only.

## Native libraries

Each library that DNA Framework calls is named once, in `Platform/NativeLibraries.cs`. When you call a new native function, Zero C# needs more, and `NativeLibraryTests` fails until it has it:

- **macOS:** add the function to its library's stand-in, a `.tbd` file in `build/ZeroCSharp/Apple`. A function from `libc` goes in `libSystem.tbd` too.
- **Windows:** add a new library to `ZeroDllImports` in `build/ZeroCSharp/ZeroCSharp.targets`.

## Assets

Building a project doesn't cook its assets, and publishing it does, for the build's `GpuApi`. See [Assets](../02-making-a-game/09-assets.md#when-it-cooks).

Tools, the projects in `src/cs/production/tools` such as Assetyard, are .NET programs that run on the computer that builds. They and their tests don't get the game settings, DNA Framework or Zero C#. Assetyard's `Shaders/Dna.slang` is what every [shader](../02-making-a-game/08-gpu.md#shaders) includes.

## CI

CI runs on Windows and Linux for every pull request and every merge to `main`, unless only Markdown changed. A push that changes no files doesn't start it: run it with `gh workflow run Main`. It has no Mac, so test on one [before you push](#on-a-mac).

The job `CI` passes only if the others do, so it's the one to require before merging. When you add a job, add it to the `needs` of `CI`.

| Job | What it runs | The same on a Mac |
| --- | --- | --- |
| Build and test | Everything, built without a GPU (`GpuApi` `None`), so the GPU's tests check all but what's drawn and computed. | `dotnet test -p:GpuApi=None` |
| Vulkan | On Linux, the framework's and DNA Engine 2D's tests with Vulkan, and the Triangle published with Vulkan and played. | `dotnet test --project tests/Dna.Framework.Tests -p:GpuApi=Vulkan`, and the same for `tests/Dna.Engine2D.Tests`, with the [Vulkan SDK](../02-making-a-game/08-gpu.md#where-it-runs) |
| Play test | planetOS, built without a GPU, plays 600 frames without a window, records its input and replays it. Then arenaOS does the same. | The scripts [below](#on-a-mac) |
| Zero C# | The same play tests, built with Zero C#. Then planetOS, published, replays what its .NET build recorded. Then planetOS, built in Debug, plays again, and lists the memory that it never freed. | The Zero C# part [below](#on-a-mac) |
| WebAssembly | On Linux, Bricks, published for a browser, plays without a GPU in [wasmtime](https://wasmtime.dev). It draws with WebGPU in Chrome, as the Triangle, the Sprite and arenaOS do, and starts when a key is held. | The WebAssembly part [below](#on-a-mac) |

A play test fails if:

- a replay's [state](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same) differs from its recording's,
- the game doesn't end with exit code 0, or
- it logs a warning, an error or memory it never freed.

Of the examples, CI plays only the Triangle, so play them on a Mac before a push.

## On a Mac

From the repository's root, run everything as in [TEST-1](02-handbook.md#testing), with Metal, which is the default there. Then play and stop each example, planetOS and arenaOS without a GPU, as the Triangle is here:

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

Then play Bricks, the Triangle, the Sprite and arenaOS built for a browser, with Docker running:

```bash
dotnet publish src/cs/examples/Bricks -p:ZeroTarget=wasm -p:GpuApi=None
.github/scripts/play-wasm-test.sh Examples.Bricks artifacts/zero-cs/publish/Examples.Bricks/release
dotnet publish src/cs/examples/Triangle -p:ZeroTarget=wasm
dotnet src/cs/production/tools/BrowserPlay/BrowserPlay.cs "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" artifacts/zero-cs/publish/Examples.Triangle/release picture.png
dotnet publish src/cs/examples/Sprite -p:ZeroTarget=wasm
dotnet src/cs/production/tools/BrowserPlay/BrowserPlay.cs "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" artifacts/zero-cs/publish/Examples.Sprite/release picture.png --hold ArrowRight
dotnet publish src/cs/examples/Bricks -p:ZeroTarget=wasm
dotnet src/cs/production/tools/BrowserPlay/BrowserPlay.cs "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" artifacts/zero-cs/publish/Examples.Bricks/release picture.png --hold Space
dotnet publish src/cs/games/ArenaOS -p:ZeroTarget=wasm
dotnet src/cs/production/tools/BrowserPlay/BrowserPlay.cs "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" artifacts/zero-cs/publish/Games.ArenaOS/release picture.png --hold KeyD
```

`BrowserPlay` fails if the page's console has a warning or an error, if nothing is drawn, or if the picture stays the same while the `--hold` key is held. It writes a picture of the page.

## Publishing to itch.io

A game is published to its [itch.io](https://itch.io) page by hand, never on a push, with `production/tools/Itch/Itch.cs`:

- **It takes** the game's folder and its page, such as `bottlenoselabs/planetos`.
- **It publishes the game** for the computer it runs on, packaged for players, or for a browser with `--browser`.
- **It pushes it** with itch.io's [butler](https://itch.io/docs/butler/) to a channel named for the platform, such as `osx-arm64`.
- **Its version on itch.io** is the game's [version](../02-making-a-game/01-game.md#its-version).
- **It doesn't push a commit** with changes that aren't committed.

To push only your own platform, from the repository's root, with [butler](https://itch.io/docs/butler/installing.html) on the `PATH` and logged in with `butler login`:

```bash
dotnet src/cs/production/tools/Itch/Itch.cs src/cs/games/PlanetOS bottlenoselabs/planetos --dry-run
dotnet src/cs/production/tools/Itch/Itch.cs src/cs/games/PlanetOS bottlenoselabs/planetos
```

To push several platforms from one place, run the workflow `itch.io` from GitHub's Actions tab, with the game's folder and page, which are planetOS's unless you change them:

- **It pushes each platform that's ticked:** Windows and macOS, unless you change them, and a browser.
- **A browser's channel is `browser`.** After the first push, edit the game's page on itch.io: its kind of project is HTML, and the file `browser` has "This file will be played in the browser" ticked. The other platforms' files stay downloads.
- **With "dry run" ticked,** it publishes and pushes nothing.
- **It needs the secret `BUTLER_API_KEY`,** an [API key](https://itch.io/user/settings/api-keys) of an account that can edit the page, in the repository's environment `itch`.
- **A fork** adds its own key, and changes the page in `.github/workflows/itch.yml` or types its own when it runs the workflow.
