# Contributing

Thanks for helping. This page explains how the repository is laid out, how the build works, and how to test a change.

Bugs go in [issues](https://github.com/bottlenoselabs/dna/issues). Ideas go in [Discussions' Ideas](https://github.com/bottlenoselabs/dna/discussions/categories/ideas), and questions in [Q&A](https://github.com/bottlenoselabs/dna/discussions/categories/q-a). An idea becomes an issue once we agree on it, and only the maintainer opens those: an issue that isn't a bug is closed automatically. For anything bigger than a small fix, start a discussion first so we can agree on the approach.

You can use AI tools, as long as you follow [how we use AI](docs/03-working-on-dna/02-how-we-use-ai.md): you're responsible for what you submit, and you must be able to explain and defend it. Commits name only you, with your GitHub handle and noreply email, and no AI attribution, and they're signed so GitHub shows them as Verified.

## Layout

```text
.github/workflows/main.yml   CI: cooks the assets, builds src/cs, runs its tests and plays the games
.github/workflows/issues.yml Closes issues that aren't bugs, unless the maintainer opened them
.github/ISSUE_TEMPLATE/      The form for bugs, and links to Discussions for ideas and questions
.github/pull_request_template.md  What a pull request says
docs/                        What DNA is and how to use it, in the README's order
  01-start-here/             Getting started, the principles and the roadmap
  02-making-a-game/          DNA Framework, a part on each page
  03-working-on-dna/         The rules the build checks, and how we use AI
src/cs/
  build/                     The build settings, imported by every project
    Dna.props, Dna.targets   Imported before and after each project file
    Framework.targets        DNA Framework's settings, and its source generator, for projects that use it
    Analyzers.targets        DNA's analyzers, as project references
    Assetyard/               Naming a project's cooked assets, and cooking them when it's published
    CodeAnalysis/            .NET's analyzers and code style rules
    Compilation/             NativeAOT for Release, for x64 CPUs with AVX2
    Game/                    A game's Sdk.props and Sdk.targets, settings and platform packaging
    Publish/                 Publish settings
    Tests/                   xUnit and settings for the tests
    ZeroCSharp/              Settings and stand-ins for building with Zero C#
  production/
    Dna.Framework/           DNA Framework. Every game references it
      Game.cs, Game/         Running a game on its own thread, and its frames and clock. See docs/02-making-a-game/01-game.md and docs/02-making-a-game/03-time.md
      Input.cs, Input/       The keyboard and the mouse. See docs/02-making-a-game/02-input.md
      Memory.cs, Memory/     Memory, UTF-8 strings, and ids, which name objects in a table and tell when they're gone
      Results/               Results and errors, in place of exceptions
      Files.cs, Files/       Files and folders, and watching a folder for changes. See docs/02-making-a-game/06-files.md
      Thread.cs, Threading/  The operating system's threads: starting, joining, sleeping and waiting for a lock
      Collections/           Collections. See docs/02-making-a-game/05-collections.md
      Logs/                  The log. See docs/02-making-a-game/07-logging.md
      Diagnostics/           Checks, and the attribute that allows copying a large struct
      Annotations/           The attribute that marks the public API
      Maths.cs, Maths/       Math functions, vectors, quaternions and matrices that give the same bits on every platform. See docs/02-making-a-game/04-maths.md
      Platform.cs, Platform/ Windows, and the operating system's other services
        Apple/               macOS: Objective-C's runtime and AppKit, called from C# with objc_msgSend, and kqueue
        Linux/               Linux: its system calls, by number
        Unix/                macOS and Linux: the C library's functions they both use
        Windows/             Windows: Win32's windows and input, called from C# with P/Invoke
      GpuDevice.cs, Gpu/     The GPU. See docs/02-making-a-game/08-gpu.md
        Apple/               Metal 4, built when GpuApi is Metal. See docs/02-making-a-game/08-gpu.md
        Vulkan/              Vulkan 1.3, built when GpuApi is Vulkan
        None/                No GPU, built when GpuApi is None
    Dna.Framework.Generators/  The source generator for memory call sites
    Dna.Analyzers/           DNA's rules, a folder for each, such as DnaGame0001/ and DnaReadability0001/
    Dna.Analyzers.CodeFixes/ Their fixes, for editors and `dotnet format`
  benchmarks/Maths/          Times DNA's vectors and matrices against System.Numerics. See docs/maths.md
  examples/Cubes/            Two cubes in 3D, where the near one hides the far one
  examples/Particles/        100,000 particles that the GPU moves and draws
  examples/Sprite/           A picture that moves with the keyboard
  examples/Triangle/         A triangle in a window
  games/Planet/              A miniature planet, the game that shows what DNA needs next
  tools/Assetyard/           The asset pipeline, which cooks assets. See docs/02-making-a-game/09-assets.md
  tests/                     Unit tests, one project for each project they test
```

One type goes in each file. DNA Framework has one namespace, `bottlenoselabs.Dna.Framework`, and its folders only group files. In the other projects, each folder is a namespace, `bottlenoselabs.Dna.` and the project's name, then the folder's.

A part of DNA gets a project of its own when something can be used without it. DNA Framework is one project because every game needs all of it. The engine and the asset pipeline will have their own, and depend on DNA Framework, never the other way around. Their tests will be projects of their own too, so a change to the engine won't mean running DNA Framework's tests again.

## How the build works

There are no packages. Every project in `src/cs` gets `build/Dna.props` and `build/Dna.targets` through `src/cs/Directory.Build.props` and `src/cs/Directory.Build.targets`, and references the other projects it needs by path. Test projects, those named `*.Tests`, also get the test settings, through `src/cs/tests/Directory.Build.props`.

A game imports `build/Game/Sdk.props` at the top of its project file and `build/Game/Sdk.targets` at the bottom, as `examples/Triangle` does. They wrap `Microsoft.NET.Sdk`, reference DNA Framework, and turn on the game code rules. The `Directory.Build.props` and `Directory.Build.targets` in `examples/`, `games/` and `benchmarks/` stop their projects from getting the settings twice.

A game and DNA Framework can also be built with [Zero C#](https://onurgumus.github.io/zero-csharp/), from the same project files, with `-p:IsZeroCSharp=true`. They then wrap `ZeroCSharp.Sdk`, whose version is in the repository's `global.json`, in place of `Microsoft.NET.Sdk`, and the build goes to `artifacts/zero-cs`. `build/ZeroCSharp` has what Zero C# needs on top: .NET's implicit usings, which Zero C# turns off, stand-ins for attributes of .NET that Zero C# doesn't have, and in `Framework/` stand-ins that only DNA Framework uses: `Debugger`, which asks the operating system whether a native debugger is attached, and `AppContext`, which has no switches. .NET functions that Zero C#'s types lack are added to them with extension blocks, so a game calls them the same way: `float.Lerp` and `Rune.DecodeFromUtf8`. They give the same results as .NET's, to the bit: `float.Lerp` rounds once, as .NET's does with a fused multiply-add. In `Windows/`, a game for Windows gets `fabsf`, the C function that Zero C#'s `Math.Abs(float)` calls and Windows' C library doesn't have. Without it, the linker takes `fabsf` from Visual Studio's C++ library, if it finds one, and fails. Each stand-in is compiled only for Zero C#. Zero C#'s SDK doesn't pass `InterceptorsNamespaces` to bflat, so `ZeroCSharp.targets` gives it DNA's namespace as a compiler feature, for the interceptors that count memory by call site. Checks are turned on or off with Zero C#'s `--feature` instead, from `IsEnabledChecks`. CA1305 is off for Zero C# only, because .NET's analyzer for it crashes on Zero C#'s library. This is work in progress: DNA Framework and the Triangle example build with Zero C# on macOS. On Windows with Vulkan, so do the other examples and the Planet game. CI doesn't build with Zero C#, because it has no Mac and its Windows runners have no Vulkan driver: test it on a Mac before you push, as [below](#on-a-mac). Zero C# can't run the tests, so they run with .NET only.

Assets are cooked by Assetyard, a tool in `src/cs/tools/Assetyard`. Building a project doesn't cook its assets: you run Assetyard, and later DNA Engine's editor will. For each project that has an `Assets/Raw` folder, `build/Assetyard/Assetyard.targets` writes the cooked folder's path to `CookedAssets.txt` in the project's output when it's built. When it's published, with .NET, NativeAOT or Zero C#, it builds Assetyard, cooks for the build's `GpuApi`, and copies what it cooked next to the executable. CI cooks everything in `src/cs` before it builds. Tools such as Assetyard are .NET programs that run on the computer that builds, so they don't get the game settings, DNA Framework or Zero C#. Its `Shaders/Dna.slang` is what every shader includes. CI's Vulkan job downloads a pinned `slangc` with `.github/scripts/install-slang.sh`. See [Assets](docs/02-making-a-game/09-assets.md) and [Shaders](docs/02-making-a-game/08-gpu.md#shaders).

Native functions are called directly, not looked up when the game starts, with NativeAOT and with Zero C#. Each library DNA Framework calls is named once, in `Platform/NativeLibraries.cs`. For NativeAOT, `build/Framework.targets` lists each macOS library as `DirectPInvoke`. Zero C#'s linker can't read the libraries' descriptions in Xcode's SDK, so `build/ZeroCSharp/Apple` has stand-ins, `.tbd` files that list only the functions DNA Framework calls. Zero C# also keeps code for Linux in a build for macOS, so a function from `libc` must be in `libSystem.tbd` too. When you call a new native function, add it to the stand-in: `NativeLibraryTests` fails until you do. On Windows, Zero C# binds each library in `ZeroDllImports` in `build/ZeroCSharp/ZeroCSharp.targets` with the import library bflat brings, and links Vulkan's loader with `vulkan-1.lib` from the Vulkan SDK, as NativeAOT does. A function from a library that isn't listed fails to compile, so `NativeLibraryTests` fails until a new library is added there too.

The game settings must never put Bottlenose Labs' name on other people's games: no company, authors, copyright, icon or file header by default. This repository sets its own in `src/cs/Directory.Build.props` and `.editorconfig`.

## Code style rules

Code has no comments, not even XML documentation: the code says what it does. A comment isn't code, so nothing checks it, and it can be wrong or mislead. Name things for what they are instead, and say why in the pull request. The exceptions are the license header at the top of each C# file, and comments that tools read, such as `// ReSharper disable` and `// <auto-generated/>`.

Rules in the build are how we keep code readable. They're warnings on your computer and errors in CI, so build with `CI=true dotnet build` in `src/cs` before you push. For a new rule, use the first of these that can do it. We don't add analyzers from others, such as StyleCop:

1. An analyzer that's built into .NET. Turn it on in `build/CodeAnalysis/CodeAnalysis.globalconfig`, as a `warning`.
2. Our own, in `production/Dna.Analyzers`, so we have full control: `DnaReadability` rules for all C# code, and `DnaGame` rules for game code. Add it to `AnalyzerReleases.Unshipped.md` and [docs/03-working-on-dna/01-compiler-rules.md](docs/03-working-on-dna/01-compiler-rules.md). Never change or reuse a number that was released, because it's in people's `.editorconfig`.

## Memory

Keep data in DNA Framework's memory: its collections, such as `ArrayFixed<T>` and `HashMap<TKey, TValue>`, and its allocators. They're counted and checked, and they're freed with `Destroy()`. Static fields hold small things only, such as a count, a flag or a collection. A large struct in a static field, such as a buffer for hundreds of items, isn't allowed: Zero C# 0.25.0 compiles some writes to statics far into a type's static data to the wrong address, so the game crashes.

## Testing

The tests read cooked shaders, so cook the assets first, from `src/cs`, and again after you change one. Cook for the `GpuApi` you test with, such as `--gpu-api Vulkan` for `-p:GpuApi=Vulkan`:

```bash
dotnet run --project tools/Assetyard -- cook
```

While you work, run only the tests for what you change, from `src/cs`: one test project, or some of its classes:

```bash
dotnet test --project tests/Dna.Framework.Tests
dotnet test --project tests/Dna.Framework.Tests --filter-class "*DepthTests"
```

Before you push, run everything:

```bash
CI=true dotnet build
dotnet test
dotnet test -c Release
```

Everything takes a few seconds, so nothing skips tests automatically. If a full run gets slower than about 15 seconds, that's the time to add it.

CI (`.github/workflows/main.yml`) runs on Windows and Linux for every pull request and every merge to `main`. It doesn't run on macOS, because GitHub's free plan has too few Macs for its jobs to start reliably: test on a Mac [before you push](#on-a-mac). Pull requests that only change Markdown skip it. Windows and Linux build without a GPU, `GpuApi` `None`, so the GPU's tests there check everything but what's drawn and computed. On Windows, where Vulkan is the default, CI sets `GpuApi` to `None`, because GitHub's Windows runners have no Vulkan driver. On a Mac, a change to the GPU's checks can be tested the same way with `dotnet test -p:GpuApi=None`. CI also builds everything with Vulkan on Linux, and runs the framework's tests there on Mesa's Vulkan, which draws on the CPU, so the GPU's tests check what's drawn and computed too, and it publishes the Triangle with NativeAOT and plays it there. On a Mac, `dotnet test --project src/cs/tests/Dna.Framework.Tests -p:GpuApi=Vulkan` does the same. It needs the Vulkan SDK, installed as [docs/02-making-a-game/08-gpu.md](docs/02-making-a-game/08-gpu.md#where-it-runs) says.

CI also plays every example and the Planet game, built without a GPU, on Windows and Linux. `.github/scripts/play-test.sh` runs each one for 600 frames of a sixtieth of a second without a window, records its input and replays it. It fails if a replay's [state](docs/02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same) differs from its recording's, if the game doesn't end with exit code 0, or if it logs a warning, an error or memory it never freed. CI then publishes the Planet with NativeAOT and replays a recording from its .NET build, which fails if their math rounds differently. To play one the same way:

```bash
dotnet run --project src/cs/tools/Assetyard -- cook src/cs/examples/Triangle --gpu-api None
dotnet build src/cs/examples/Triangle -c Release -p:GpuApi=None
.github/scripts/play-test.sh Triangle dotnet artifacts/bin/Examples.Triangle/release/Examples.Triangle.dll
```

### On a Mac

CI has no Mac, so before you push, test on one what CI would have, from the repository's root: everything, as above, with Metal, which is the default there, then:

```bash
dotnet run --project src/cs/tools/Assetyard -- cook src/cs --gpu-api None
dotnet build src/cs/examples/Triangle -c Release -p:GpuApi=None
.github/scripts/play-test.sh Triangle dotnet artifacts/bin/Examples.Triangle/release/Examples.Triangle.dll
.github/scripts/stop-test.sh Triangle dotnet artifacts/bin/Examples.Triangle/release/Examples.Triangle.dll
```

Play and stop each example and the Planet game that way. `.github/scripts/stop-test.sh` stops a game with Ctrl+C after 3 seconds, and checks that it ends as `play-test.sh` expects, with its recording written to the end.

Then build the Triangle with Zero C# without a GPU, and play and stop it, in Debug as below and in Release the same way, then build it with Metal:

```bash
dotnet build src/cs/examples/Triangle -c Debug -p:IsZeroCSharp=true -p:GpuApi=None
.github/scripts/play-test.sh "Triangle in Debug" artifacts/zero-cs/bin/Examples.Triangle/debug/Examples.Triangle
.github/scripts/stop-test.sh "Triangle in Debug" artifacts/zero-cs/bin/Examples.Triangle/debug/Examples.Triangle
dotnet build src/cs/examples/Triangle -c Release -p:IsZeroCSharp=true -p:GpuApi=Metal
```
