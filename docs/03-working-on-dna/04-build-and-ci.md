# Build and CI

The details behind the [handbook](02-handbook.md)'s rules for the build and CI.

## Projects and settings

Every project in `src/cs` gets its settings from `build/Dna.props` and `build/Dna.targets`, and references the other projects it needs by path. Test projects, those named `*.Tests`, also get the test settings, from `src/cs/tests/Directory.Build.props`.

A game imports `build/Game/Sdk.props` at the top of its project file and `build/Game/Sdk.targets` at the bottom, as `examples/Triangle` does. They reference DNA Framework and turn on the [game code rules](03-compiler-rules.md#game-code-rules).

This repository's own company, authors and file header are in `src/cs/Directory.Build.props` and `.editorconfig`.

## Zero C#

With `-p:IsZeroCSharp=true`, a game and DNA Framework build with Zero C#, whose version is in the repository's `global.json`, and the build goes to `artifacts/zero-cs`. `dotnet publish` always uses it. A published game has its executable, its [assets' bundles](../02-making-a-game/09-assets.md#bundles) and the libraries of the [plugins](../02-making-a-game/14-plugins.md) that it publishes, and no .NET `.dll`.

- **`build/ZeroCSharp` has what Zero C# needs on top,** compiled only for it, such as stand-ins for what it lacks of .NET. See [CODE-10](02-handbook.md#code).
- **x64 builds are for CPUs with AVX2,** so that the math is the same as .NET's.
- **A game built in Debug lists the memory it left behind** when it ends, if it was left more than once from the same place. A plugin's library lists none.
- **Zero C# runs the tests that `Dna.Testing.Runner` references,** which .NET runs too. The others run with .NET only. From `src/cs`, with a part of a test's name to run only some:

  ```bash
  dotnet run --project tests/Dna.Testing.Runner -p:IsZeroCSharp=true -- ThreadTests
  ```

## Native libraries

Only the `Dna.Runtime.Bedrock` projects declare a game's native functions, and each library is named once, in `NativeLibraries.cs`. When you call a new native function, Zero C# needs more, and `NativeLibraryTests` fails until it has it:

- **macOS:** add the function to its library's stand-in, a `.tbd` file in `build/ZeroCSharp/Apple`. A function from `libc` goes in `libSystem.tbd` too.
- **Windows:** add a new library to `ZeroDllImports` in `build/ZeroCSharp/ZeroCSharp.targets`.

## Assets

Building a project doesn't cook its assets, and publishing it does, for the build's `GpuApi`. See [Assets](../02-making-a-game/09-assets.md#when-it-cooks).

Tools, the projects in `src/cs/production/tools` such as Assetyard, are .NET programs that run on the computer that builds. They and their tests don't get the game settings, DNA Framework or Zero C#. `Dna.Tools` does, because the in-game editor uses it, and so does [DNA Studio](../02-making-a-game/18-studio.md), which is made like a game. Assetyard's `Shaders/Dna.slang` is what every [shader](../02-making-a-game/08-gpu.md#shaders) includes.

## CI

CI runs on Windows and Linux for every pull request and every merge to `main`, unless only Markdown changed. A push that changes no files doesn't start it: run it with `gh workflow run Main`. It has no Mac, so test on one [before you push](#on-a-mac).

The job `CI` passes only if the others do, so it's the one to require before merging. When you add a job, add it to the `needs` of `CI`.

| Job | What it runs | The same on a Mac |
| --- | --- | --- |
| Check the commits | A pull request's commits are signed, have noreply emails and name no AI tool, and its title and commits are conventional commits, as [WORK-4 and WORK-6](02-handbook.md#working-together) say. | |
| Build and test | Everything, built without a GPU (`GpuApi` `None`), so the GPU's tests check all but what's drawn and computed. | `dotnet test -p:GpuApi=None` |
| Test with Vulkan | On Linux, the tests of DNA Framework, DNA Engine 2D and their editors with Vulkan, and the Triangle published with Vulkan and played. | `dotnet test --project tests/Dna.Framework.Tests -p:GpuApi=Vulkan`, and the same for `Dna.Editor.Tests`, `Dna.Engine2D.Tests` and `Dna.Engine2D.Editor.Tests`, with the [Vulkan SDK](../02-making-a-game/08-gpu.md#where-it-runs) |
| Play the games | planetOS, built without a GPU, plays 600 frames without a window, records its input and replays it. Then arenaOS and [DNA Studio](../02-making-a-game/18-studio.md) do the same. On Windows, the games are then stopped while they play. | The script [below](#on-a-mac) |
| Test with Zero C# | The tests that Zero C# runs, in Debug and Release. | The script [below](#on-a-mac) |
| Play the games with Zero C# | The same play tests, built with Zero C#. Then planetOS and arenaOS, published, replay what their .NET builds recorded. Then planetOS, built in Debug, plays again, and lists the memory that it never freed. | The script [below](#on-a-mac) |
| Compare the games | What planetOS and arenaOS recorded on Windows and on Linux, from the same input, has the same state in each frame. | |
| Play in a browser | On Linux, arenaOS, published for a browser, plays without a GPU in [wasmtime](https://wasmtime.dev). It draws with WebGPU in Chrome, as the Triangle does. | The script [below](#on-a-mac), with `--browser` |

A play test fails if:

- a replay's [state](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same) differs from its recording's,
- the game doesn't end with exit code 0, or
- it logs a warning, an error or memory it never freed.

## On a Mac

Run this from the repository's root:

```bash
dotnet src/cs/scripts/TestBeforePush.cs
```

- **It runs everything in [TEST-1](02-handbook.md#testing),** with Metal, and cooks the assets first.
- **It plays and stops every game,** with .NET and Zero C#.
- **It builds every game for Windows, and the tests for Windows and Linux,** with Zero C#, but can't run them.
- **`--browser`** also plays the Triangle and arenaOS in Chrome, with Docker running. CI does this on Linux, so use it when you change what only a browser runs.
- **`--safari`** does what `--browser` does, and plays them in Safari too. In Safari's settings, first turn on "Show features for web developers" under Advanced, and "Allow remote automation and external agents" under Developer.
- **Don't use Safari until `--safari` has played both games in it.** Quit it before. The script opens it, a click in it interrupts the test, and it's closed after.
- **It says what passed and how long it took.** When something fails, it shows the end of its log, and where the log is.
- **A new game** is added to `games` in the script.

`BrowserPlay` fails if the page's console has a warning or an error, if nothing is drawn, or if the image stays the same while a `--hold` key is held. It writes an image of the page.

## Playing a worktree

This cooks a game's assets and starts it, in any of the repository's Git worktrees:

```bash
dotnet src/cs/scripts/Play.cs my-branch games/PlanetOS
```

- **The worktree** is its branch, its folder's name or its path.
- **The game** is arenaOS if left out. What follows it are the game's own options.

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
- **It keeps the maps** as the artifacts `symbols-…` of its run, for 90 days.

## Naming the calls in a player's log

When a published game on Windows or macOS crashes or fails a check, its [log](../02-making-a-game/07-logging.md#where-the-log-goes) ends with addresses, such as `at +0x24580 +0x1fdf0`. A map of the game's functions names them:

- **`dotnet publish` keeps the map** in `artifacts/symbols`, if everything is committed.
- **A map fits only its own version.** If it's gone, publish that version's commit again, with the same .NET and options.

With the map in `artifacts/symbols`, run this from the repository's root:

```bash
dotnet src/cs/scripts/NameCalls.cs log.txt
```

When a game crashes in CI on Windows, its run keeps the maps. Save the step's output to a file, and give the script the map too: `NameCalls.cs log.txt Games.ArenaOS.map`.
