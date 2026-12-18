# Handbook

The purpose of this handbook is to lay down workflow rules for how humans or AI should operate when working on DNA.

## About the handbook

- **META-1. Each guideline has a short name and a number that never changes.** A guideline that's removed keeps its number, and the number isn't used again, so `DESIGN-4` means the same thing in an old pull request.

- **META-2. Write it down.** A workflow rule that's only in someone's head can't be followed by anyone else, or by an AI tool. When a pull request settles a question that will come up again, add it here. That's why Claude Code's own memory is off in this repository, in `.claude/settings.json`: what an AI tool would remember goes here, or in an issue if it's work for later.

- **META-3. A rule a computer can check deterministically becomes a C# analyzer,** and the guideline here points to it. Use the first of these that can do it, never analyzers from others, such as StyleCop:
  1. An analyzer that's built into .NET. Turn it on in `build/CodeAnalysis/CodeAnalysis.globalconfig`, as a `warning`.
  2. Our own, in `production/Dna.Analyzers`, so we have full control: `DnaReadability` rules for all C# code, and `DnaGame` rules for game code. Add it to `AnalyzerReleases.Unshipped.md` and the [compiler rules](03-compiler-rules.md). `DnaEntities` rules come from DNA Framework's source generator, in `production/Dna.Framework.Generators`, which has its own `AnalyzerReleases.Unshipped.md`. Never change or reuse a number that was released, because it's in people's `.editorconfig`.

- **META-4. When in doubt, do what the code around you does,** or start a discussion. Being the same matters more than which way was picked.

## Design

- **DESIGN-1. Easy to change matters most.** Code that's hard to change doesn't get better. Prefer what's simple to delete or rewrite over what's general.

- **DESIGN-2. Less is more.** Write the smallest thing that does what's needed now, and add more when it's needed. Delete code nothing uses: the Git history keeps it.

- **DESIGN-3. Our own code, in C#.** Native code is only the operating system's and the graphics API's, by P/Invoke. Everything else is ours: no NuGet packages, no analyzers from others, nothing that a player downloads that cooking could replace. Take ideas from other projects, never their code, and in issues and pull requests describe the idea itself rather than point to the project.

- **DESIGN-4. Data first.** Decide how the data is laid out and how it flows before the code, because waiting for memory is what's slow most often. Keep what's read together next to each other in memory, and don't hide what the hardware does. Data is plain structs, and functions work on many of them at once, not objects that each keep their data behind methods. Work over a lot of data runs as [jobs](../02-making-a-game/11-jobs.md) on every core. A game's things are [entities](../02-making-a-game/12-entities.md), with plain structs as components and systems that run over them. Games have no instance classes.

- **DESIGN-5. Gentle on the player's computer.** A game never stalls or slows the computer: frames make no garbage, workers with nothing to do sleep instead of spinning, background threads run at a low priority, and work that can wait goes to a [job](../02-making-a-game/11-jobs.md).

- **DESIGN-6. A system has performance goals.** Say what it must handle, such as how many entities in how many milliseconds a step, and measure it. A system that misses its goals isn't finished. Its costs are where a reader can see them, not hidden behind a call that looks cheap. A game pays only for what it uses, such as the one graphics API it's built with, or checks it leaves out. A step costs as much as what's active in it, such as the entities a system runs on, not everything that exists.

- **DESIGN-7. The same input gives the same game.** A replay of a recording must reach the same state on every computer, with .NET, NativeAOT and Zero C#. That's why maths goes through DNA's [`Maths`](../02-making-a-game/04-maths.md) and vectors, not the C library or `System.Numerics`. It lets tests and tools play a game without a window or a GPU.

- **DESIGN-8. Nothing hidden.** No exceptions, `async`, `await`, `finally`, `using`, `lock` or `IDisposable`, so Zero C# compiles the code, as the [compiler rules](03-compiler-rules.md) check: errors are results, waiting is a job, and what's freed has a `Destroy()` that the game calls where it's done.

- **DESIGN-9. Polling, not callbacks.** Code asks when it's ready, such as `Input.PollEvent` in a loop and `job.IsDone`. A game has a loop, so asking is cheap, and the caller always knows what runs and on which thread. Input comes only as events, as SDL's does, never as a state to read.

- **DESIGN-10. Zero C# decides.** When .NET with NativeAOT and Zero C# disagree on what's fastest, pick what's fastest with Zero C#, and measure with Zero C# first. For example, its `Vector128` is fast for whole vectors but slow for single lanes.

- **DESIGN-11. A game drives each change.** A feature of DNA Framework lands in the same pull request as the example or game that uses it, so it's tried as a game would use it.

- **DESIGN-12. Our layer, our names.** Where DNA replaces a part of .NET, it doesn't have to follow .NET's names or design. The better design wins.

- **DESIGN-13. Tools that every game needs go in the [in-game editor](../02-making-a-game/13-in-game-editor.md),** not in each game.

- **DESIGN-14. Newest platforms only.** Drop an older version of an operating system rather than keep a workaround for it.

- **DESIGN-15. Ask why a bug got through.** When you fix one, ask whether a rule, a test or a check would have found it sooner, and add it.

- **DESIGN-16. The game never waits for its window.** A game keeps running while its window is hidden, covered or resized, because a multiplayer game that stops falls behind the others.

- **DESIGN-17. Fast iterations.** The loop of changing something, building it and trying it stays fast, for people and AI tools alike. Builds stay quick: nothing that costs compile time without a reason, such as heavy generics or a generator that rewrites much of the code. A full test run takes seconds. Assets, such as shaders, reload while the game runs, and a recording replays a session instead of playing it again. A game starts quickly, because every check pays for its start.

- **DESIGN-18. The GPU is memory and pointers.** [Graphics & Compute](../02-making-a-game/08-gpu.md) follows the ideas of No Graphics API, on the explicit APIs only, such as Vulkan 1.3 and Metal 4. A game allocates GPU heaps and partitions them itself, and shaders read through GPU addresses. Each draw and each compute takes one address, of the shader's arguments, and a texture is an index in one table. There are no buffers of different kinds, vertex layouts, descriptor sets or bindings, and DNA doesn't add back what these APIs removed. Waiting for the GPU is a timeline.

- **DESIGN-19. Shared responsibility.** DNA is everyone's to look after. A problem you see is yours: fix it, in its own pull request, or open an issue if it's a bug you can't fix now. In a part of DNA you don't know, ask the people who do. A change is done when its design, docs, tests and performance are, not when it works, and the code it touches is left simpler than it was. A question answered twice goes in the docs or here.

- **DESIGN-20. Write for the reader.** Code is read more often than it's written, by someone new to DNA, by you later, and by AI tools. Write it plainly: no clever tricks, and a few more lines that read easily over a short one that doesn't. [CODE-4](#code) and [CODE-5](#code) say how for lines and for maths.

## API

- **API-1. Modules are static.** A part of DNA that a game has once, such as `Memory`, `Jobs`, `Input` or `Ui`, is a static class named after it, with `Initialize`, which returns a `Result`, and `Shutdown`.

- **API-2. `Create` and `Destroy`.** What's made and freed is a struct made with `Create` and freed with `Destroy`, and `IsAlive` says whether it still is. `IsAlive` and `Destroy` are safe on a `default` one. Using one that was never made is caught by one check, in its `State` property, only while checks are on.

- **API-3. Errors are results.** A call that can fail returns a `Result` or a `Result<T>` with an `ErrorCode`, never `null`, `-1` or an exception. `Try` is only for lookups, such as `TryGetValue`. A failed check is a bug: it logs a critical message and stops the game. `Files.Open` and `Files.Create` are the exception: they log, and give a reader or writer that isn't open.

- **API-4. Zero is the default.** `default(T)` is a value that makes sense: empty, none, or not alive. An id of 0 is no id.

- **API-5. Counts, bytes and seconds.** A number of things is a count, named `Count`. A size in bytes is named `…Bytes`. Times are `TimeSpan`, or seconds named `…Seconds`.

- **API-6. Parameters in order:** what the call works on, then what it's given, then options, then helpers such as the allocator, then `out` results.

- **API-7. Plain words.** Name things for what they are, not with jargon: the struct a draw passes is the shader's arguments. No `Task` or `Array` in names, which read as .NET's types: say job. No `Native` prefix. A collection that can't grow is `…Fixed`, and one that can is `…Dynamic`. Something kept is an id, `Id<T>`, not a handle. Acronyms are words: `Gpu`, `Ui`.

- **API-8. Safe to use.** What DNA Framework offers games is spans, `ref` returns and ids. Pointers stay inside it, and games can't use `unsafe`.

- **API-9. Text is UTF-8.** `"…"u8`, `StringFixed`, `StringDynamic` and `StringName`, never a C# string in game code. [Paths](../02-making-a-game/06-files.md) use `/`, relative to the game's folder.

- **API-10. Types say what they are.** A module's types start with its name, such as `MemoryAllocator` and `MemoryPool`, not `Native…`. A collection that can't grow never moves its items, so a `ref` or a span into it stays valid. A queue and a deque are different types, even though a deque can do a queue's job, so the reader knows which data structure is meant. A static class of functions over a struct's state is named `…Functions`, such as `ArrayFunctions`.

- **API-11. Waiting and jobs read as one API.** An operation that can run in the background has two forms: `Load` waits, and `LoadAsJob` gives a job that the game keeps, named for what it does, such as `LoadJob<T>`, with `IsDone`, and `TakeResult`, which gives the result once. Work that the caller adds to is built with an `…Builder`, whose `Schedule()` gives the job.

## Code

- **CODE-1. One type per file,** nested types too. A large static class is split into files by part, such as `Ui.Widgets.cs` and `Ui.Windows.cs`. DNA Framework has one namespace, `bottlenoselabs.Dna.Framework`, and its folders only group files. In the other projects, each folder is a namespace: `bottlenoselabs.Dna.` and the project's name, then the folder's. No namespace has the name of a type that code uses without its namespace, such as `Checks`, because C# finds the namespace first.

- **CODE-2. No comments,** in any kind of file, not even XML documentation: the code says what it does. A comment isn't code, so nothing checks it, and it can be wrong or mislead. Name things for what they are, and say why in the pull request. The exceptions are the license header at the top of each C# file, and comments that tools read, such as `// ReSharper disable` and `// <auto-generated/>`.

- **CODE-3. Never suppress a rule.** Rules are warnings on your computer and errors in CI, so build with `CI=true dotnet build` in `src/cs`, and fix the code. If a rule is wrong, change the rule in its own pull request.

- **CODE-4. One line does one thing.** Three or more parameters go one per line, and an object with two or more properties is made in a local, one property per line ([`DnaReadability`](03-compiler-rules.md#readability-rules)).

- **CODE-5. Readable maths.** Name the steps of a formula, in C# and in shaders, instead of writing it on one dense line, and avoid bit tricks. Use vectors, not pairs of numbers such as `speedX` and `speedY`, and name a vector for what it is: a position, from a known origin, a displacement, such as `blobToPixel`, a direction, of length 1, or a velocity. Never `speed` for a vector.

- **CODE-6. Shaders are in Slang,** compiled when the game is cooked, for each graphics API.

- **CODE-7. Platforms in their own files,** such as `Terminal.Unix.cs` and `Terminal.Windows.cs`, and the graphics API chosen when the game is built. Not `#if` scattered through the code, and no choice while it runs. Code asks which platform it's on with `TargetPlatform.IsMacOS`, `IsLinux` and `IsWindows`, never `OperatingSystem`, and names each platform it's for, such as `else if (TargetPlatform.IsMacOS)`, not a plain `else`. With Zero C#, they're decided when the game is built, so a game's build has only its own platform's code, and calls only libraries that are there. `TargetPlatformTests` fails if anything else asks `OperatingSystem`.

- **CODE-8. Memory is DNA's.** Use DNA's [collections](../02-making-a-game/05-collections.md), such as `ArrayFixed<T>` and `HashMapDynamic<TKey, TValue>`, and its allocators. They're counted and checked, and they're freed with `Destroy()`. Static fields hold small things only, such as a count, a flag or a collection. A large struct in a static field, such as a buffer for hundreds of items, isn't allowed: Zero C# 0.25.0 compiles some writes to statics far into a type's static data to the wrong address, so the game crashes.

- **CODE-9. A game's layout.** A game's components are in `Components/` and its systems in `Systems/`, one file each, in the game's one namespace. A game's types don't carry the game's name: `Grazer`, not `PlanetGrazer`.

- **CODE-10. Zero C#'s stand-ins match .NET.** What `build/ZeroCSharp` adds for Zero C# has .NET's names and shape, so a game calls it the same way. Whether something missing gets a stand-in or becomes DNA's own code is decided case by case, with the maintainer.

## Repository and build

- **BUILD-1. Where things are:**
  - `.github/`: CI, which builds, tests and plays the games, and the templates for issues and pull requests.
  - `docs/`: what DNA is and how to use it, in the README's order.
  - `src/cs/build/`: the build settings, imported by every project.
  - `src/cs/production/`: DNA Framework, its source generators, DNA's analyzers and their fixes, and DNA Editor, the [in-game editor](../02-making-a-game/13-in-game-editor.md).
  - `src/cs/examples/`: small games, each showing a part of DNA: Triangle, Sprite, Cubes and Particles.
  - `src/cs/games/`: Planet, a miniature planet: the game that shows what DNA needs next.
  - `src/cs/benchmarks/`: times DNA's vectors and matrices against System.Numerics. See [Maths](../02-making-a-game/04-maths.md).
  - `src/cs/tools/`: Assetyard, the asset pipeline. See [Assets](../02-making-a-game/09-assets.md).
  - `src/cs/tests/`: unit tests, one project for each project they test.

- **BUILD-2. A project of its own when something can be used without it.** DNA Framework is one project because every game needs all of it. The engine and the asset pipeline will have their own, and depend on DNA Framework, never the other way around. Their tests will be projects of their own too, so a change to the engine won't mean running DNA Framework's tests again.

- **BUILD-3. No packages.** Every project in `src/cs` gets `build/Dna.props` and `build/Dna.targets` through `src/cs/Directory.Build.props` and `src/cs/Directory.Build.targets`, and references the other projects it needs by path. Test projects, those named `*.Tests`, also get the test settings, through `src/cs/tests/Directory.Build.props`. A game imports `build/Game/Sdk.props` at the top of its project file and `build/Game/Sdk.targets` at the bottom, as `examples/Triangle` does. They wrap `Microsoft.NET.Sdk`, reference DNA Framework, and turn on the game code rules. The `Directory.Build.props` and `Directory.Build.targets` in `examples/`, `games/` and `benchmarks/` stop their projects from getting the settings twice.

- **BUILD-4. Zero C# builds from the same project files,** with `-p:IsZeroCSharp=true`. A game and DNA Framework then wrap `ZeroCSharp.Sdk`, whose version is in the repository's `global.json`, in place of `Microsoft.NET.Sdk`, and the build goes to `artifacts/zero-cs`. `build/ZeroCSharp` has what Zero C# needs on top, each compiled only for Zero C#, and not for DNA Editor, which sees DNA Framework's:
  - .NET's implicit usings, which Zero C# turns off, and stand-ins for attributes of .NET that Zero C# doesn't have.
  - In `Framework/`, stand-ins that only DNA Framework uses: `Debugger`, which asks the operating system whether a native debugger is attached, `AppContext`, which has no switches, and `SupportedOSPlatformGuardAttribute`, which tells .NET's analyzer that `TargetPlatform` is a check of the platform.
  - .NET functions that Zero C#'s types lack, added with extension blocks, as [CODE-10](#code) says: `float.Lerp`, `Rune.DecodeFromUtf8` and `Unsafe.BitCast`. They give the same results as .NET's, to the bit: `float.Lerp` rounds once, as .NET's does with a fused multiply-add.
  - In `Windows/`, `fabsf`, the C function that Zero C#'s `Math.Abs(float)` calls and Windows' C library doesn't have. Without it, the linker takes `fabsf` from Visual Studio's C++ library, if it finds one, and fails.

  Zero C#'s SDK doesn't pass `InterceptorsNamespaces` to bflat, so `ZeroCSharp.targets` gives it DNA's namespace as a compiler feature, for the interceptors that count memory by call site. Checks are turned on or off with Zero C#'s `--feature` instead, from `IsEnabledChecks`, and so are `TargetPlatform`'s switches, from `ZeroTarget`. For x64, games are built for CPUs with AVX2 (`ZeroInstructionSet` `x86-64-v3`), as with NativeAOT, so that their math is the same as .NET's. CA1305 is off for Zero C# only, because .NET's analyzer for it crashes on Zero C#'s library. The examples and the Planet game build with Zero C# on macOS, Linux and Windows, without a GPU and with each system's graphics API. CI builds them on Linux and Windows, and the Triangle with Vulkan on Linux. It has no Mac, so test Zero C# there before you push, as [TEST-6](#testing) says. Zero C# can't run the tests, so they run with .NET only.

- **BUILD-5. Assets are cooked by Assetyard,** a tool in `src/cs/tools/Assetyard`. Building a project doesn't cook its assets: you run Assetyard, and later DNA Engine's editor will. For each project that has an `Assets/Raw` folder, `build/Assetyard/Assetyard.targets` writes the cooked folder's path to `CookedAssets.txt` in the project's output when it's built. When it's published, with .NET, NativeAOT or Zero C#, it builds Assetyard, cooks for the build's `GpuApi`, and copies what it cooked next to the executable. CI cooks everything in `src/cs` before it builds. Tools such as Assetyard are .NET programs that run on the computer that builds, so they don't get the game settings, DNA Framework or Zero C#. Its `Shaders/Dna.slang` is what every shader includes. CI's Vulkan job downloads a pinned `slangc` with `.github/scripts/install-slang.sh`. See [Assets](../02-making-a-game/09-assets.md) and [Shaders](../02-making-a-game/08-gpu.md#shaders).

- **BUILD-6. Native functions are called directly,** not looked up when the game starts, with NativeAOT and with Zero C#. Each library DNA Framework calls is named once, in `Platform/NativeLibraries.cs`. For NativeAOT, `build/Framework.targets` lists each macOS library as `DirectPInvoke`. Zero C#'s linker can't read the libraries' descriptions in Xcode's SDK, so `build/ZeroCSharp/Apple` has stand-ins, `.tbd` files that list only the functions DNA Framework calls. Zero C# also keeps code for Linux in a build for macOS, so a function from `libc` must be in `libSystem.tbd` too. When you call a new native function, add it to the stand-in: `NativeLibraryTests` fails until you do. Vulkan's loader on macOS, in `/usr/local/lib`, has a stand-in too, `libvulkan.tbd`. On Linux, Zero C# binds `libc` itself, and links Vulkan's loader, `libvulkan.so.1`, from where Debian and Ubuntu install it. On Windows, Zero C# binds each library in `ZeroDllImports` in `build/ZeroCSharp/ZeroCSharp.targets` with the import library bflat brings, and links Vulkan's loader with `vulkan-1.lib` from the Vulkan SDK, as NativeAOT does. A function from a library that isn't listed fails to compile, so `NativeLibraryTests` fails until a new library is added there too.

- **BUILD-7. Games don't carry our name.** The game settings never put Bottlenose Labs' name on other people's games: no company, authors, copyright, icon or file header by default. This repository sets its own in `src/cs/Directory.Build.props` and `.editorconfig`.

## Testing

- **TEST-1. Test what you change while you work, and everything before you push,** in Debug and Release, as well as with the JIT, NativeAOT and Zero C# compilers. From `src/cs`, while you work, run only the tests for what you change: one test project, or some of its classes:

  ```bash
  dotnet test --project tests/Dna.Framework.Tests
  dotnet test --project tests/Dna.Framework.Tests --filter-class "*DepthTests"
  ```

  Before you push, run everything. It takes seconds, so no tests skip automatically. On a Mac, also do [TEST-6](#testing).

  ```bash
  CI=true dotnet build
  dotnet test
  dotnet test -c Release
  ```

- **TEST-2. Games are played, not unit tested.** Examples and games have no tests: they're played, recorded and replayed, and their pictures looked at. Run them without a window when you check something, so nothing pops up on the screen, not even a crash report.

- **TEST-3. Run it, don't reason about it.** Don't guess which configuration or platform a test covers: run it there. When a test fails on another operating system than the one you reproduced it on, compare the numbers before you call it the same cause.

- **TEST-4. Cook the assets first,** because the tests read cooked shaders. Cook again after you change a shader, and for the `GpuApi` you test with, such as `--gpu-api Vulkan` for `-p:GpuApi=Vulkan`. From `src/cs`:

  ```bash
  dotnet run --project tools/Assetyard -- cook
  ```

- **TEST-5. What CI runs.** CI runs on Windows and Linux for every pull request and every merge to `main`, unless only Markdown changed. A push that changes no files, such as a commit with a new message only, doesn't start it either: run it with `gh workflow run Main`. It has no Mac, because GitHub's free plan has too few, so do [TEST-6](#testing) before you push. Its jobs, and how to run the same on a Mac:
  - **Build and test:** everything, built without a GPU (`GpuApi` `None`), so the GPU's tests check all but what's drawn and computed. GitHub's Windows runners have no Vulkan driver. On a Mac: `dotnet test -p:GpuApi=None`.
  - **Vulkan:** the framework's tests on Mesa's Vulkan for Linux, which draws on the CPU, and the Triangle published with NativeAOT, and built with Zero C#, and played. On a Mac, with the [Vulkan SDK](../02-making-a-game/08-gpu.md#where-it-runs): `dotnet test --project tests/Dna.Framework.Tests -p:GpuApi=Vulkan`.
  - **Play test:** every example and the Planet game, built without a GPU, play 600 frames without a window, record their input and replay it. Then the Planet, published with NativeAOT, replays what its .NET build recorded. On a Mac: the scripts in TEST-6.
  - **Zero C#:** the same play test, with every example and the Planet game built with Zero C#, then the Planet built with Zero C# replays what its .NET build recorded. On a Mac: the Zero C# part of TEST-6.

  A play test fails if a replay's [state](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same) differs from its recording's, if the game doesn't end with exit code 0, or if it logs a warning, an error or memory it never freed. The Planet's replays also fail if NativeAOT's or Zero C#'s math rounds differently from .NET's.

- **TEST-6. On a Mac, before you push,** from the repository's root: run everything, as in TEST-1, with Metal, which is the default there. Then play and stop each example and the Planet game without a GPU, as the Triangle is here. `stop-test.sh` stops a game with Ctrl+C after 3 seconds, and checks that it ends as `play-test.sh` expects:

  ```bash
  dotnet run --project src/cs/tools/Assetyard -- cook src/cs --gpu-api None
  dotnet build src/cs/examples/Triangle -c Release -p:GpuApi=None
  .github/scripts/play-test.sh Triangle dotnet artifacts/bin/Examples.Triangle/release/Examples.Triangle.dll
  .github/scripts/stop-test.sh Triangle dotnet artifacts/bin/Examples.Triangle/release/Examples.Triangle.dll
  ```

  Then play and stop each example and the Planet game built with Zero C# without a GPU, in Release, as the Triangle is here in Debug, and build them with Metal:

  ```bash
  dotnet build src/cs/examples/Triangle -c Debug -p:IsZeroCSharp=true -p:GpuApi=None
  .github/scripts/play-test.sh "Triangle in Debug" artifacts/zero-cs/bin/Examples.Triangle/debug/Examples.Triangle
  .github/scripts/stop-test.sh "Triangle in Debug" artifacts/zero-cs/bin/Examples.Triangle/debug/Examples.Triangle
  dotnet build src/cs/examples/Triangle -c Release -p:IsZeroCSharp=true -p:GpuApi=Metal
  ```

## Working together

- **WORK-1. One pull request at a time,** small and about one thing, from `main`. For anything bigger than a small fix, start a discussion first, so we can agree on the approach.

- **WORK-2. The docs change with the code,** in the same pull request: the page for what changed, and the roadmap.

- **WORK-3. Follow the [pull request template](../../.github/pull_request_template.md).** `gh` skips GitHub's templates, so fill it in yourself. Tick only what you checked, and leave the last box for the person. Say how you tested it, with what you saw. No list of things to check: the checklist says that, and open questions go to the person in the conversation.

- **WORK-4. Commits name only the person,** with their GitHub handle and noreply email, and they're signed, so GitHub shows them as Verified: never turn it off. No AI attribution, such as `Co-Authored-By` lines or "Generated with" footers. You can use AI tools, as [How we use AI](01-how-we-use-ai.md) says: you're responsible for what you submit, and you must be able to explain and defend it.

- **WORK-5. [Issues](https://github.com/bottlenoselabs/dna/issues) are for bugs,** as [bug.yml](../../.github/ISSUE_TEMPLATE/bug.yml) asks, with the `bug` label. Ideas go to [Discussions' Ideas](https://github.com/bottlenoselabs/dna/discussions/categories/ideas), and questions to [Q&A](https://github.com/bottlenoselabs/dna/discussions/categories/q-a). Only the maintainer turns an idea into an issue, once we agree on it: an issue that isn't a bug is closed automatically.
