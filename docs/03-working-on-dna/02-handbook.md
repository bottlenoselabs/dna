# Handbook

How people and AI tools work on DNA.

## Docs

- **DOCS-1. The handbook's guidelines are numbered.** Each is a rule in bold and a sentence or two. Details go on the page it links to. A number never changes and isn't used again, so `DESIGN-7` means the same in an old pull request.

- **DOCS-2. Short, plain sentences, and each one is needed.** A sentence says one thing. Take out a sentence, an example or a table's row: if a person can still use the thing, it stays out.

- **DOCS-3. A list, not a block of text.** A paragraph of more than fifty words becomes a list, with one thing in each bullet.

- **DOCS-4. Change a sentence before you add one.** A page gets longer only for something new that a person uses.

- **DOCS-5. Most pull requests change no docs.** Change a page only when the pull request makes it wrong, or adds something that a person couldn't use without being told. In doubt, leave the docs as they are and say so to the person.

- **DOCS-6. A page says what a thing is and how to use it, not how it works.** Leave out what's inside: the steps of an algorithm, sizes in pixels or bytes, the layout of a file that DNA writes, what each platform does. The code says how, and the pull request says why.

- **DOCS-7. The docs aren't a changelog.** Don't add a sentence because something was done, fixed or tried. Git and the pull request keep that.

- **DOCS-8. Each fact is in one place,** and other pages link to it.
  - The roadmap has a line or two for each thing: its name, what it's for, what comes next, and a link to its page or issue, which has the rest.
  - It changes when work starts, is done or changes order, not when a pull request adds a feature.

- **DOCS-9. Write it down.** When a pull request settles a question that will come up again, add it here. A rule that's only in someone's head can't be followed, so Claude Code's memory is off, in `.claude/settings.json`.

- **DOCS-10. A development log is its author's own writing.** DOCS-2, DOCS-3 and DOCS-7 don't apply in [`docs/00-dev-logs/`](../00-dev-logs/README.md).

## Design

- **DESIGN-1. Use every core.** Work that can run at once does, on all of the CPU's cores, so a frame is done sooner. A core has nothing to do only when there's no work left.

- **DESIGN-2. Gentle on the player's computer.** Frames make no garbage, idle [workers](../02-making-a-game/11-workers.md) sleep, and background threads run at a low priority or throttled.

- **DESIGN-3. Less is more.** Write the smallest thing that does what's needed now. Delete code nothing uses: Git keeps it.

- **DESIGN-4. Our own code, in C#.** Native code is only the operating system's, the graphics API's, what Zero C# compiles from C#, such as a plugin, and what Zero C# itself brings, such as the switch between fibers. JavaScript is only the thin layer that a browser's page needs. What a game runs has no NuGet packages. Take ideas from other projects, never their code, and describe the idea rather than point to the project.

- **DESIGN-5. Data first.** Decide how data is laid out and flows before writing the code, because waiting for memory is what's slow most often. Data is plain structs that functions work on many at a time, and a game's things are [entities](../02-making-a-game/12-entities.md).

- **DESIGN-6. A system has performance budgets,** such as how many entities in what share of the frame, and it's measured against them, as [planetOS](05-planetos.md#performance-budgets) is. A game pays only for what it uses, and a step costs only what's active in it.

- **DESIGN-7. The same input gives the same game.** A replay reaches the same state on every computer and compiler. So maths goes through DNA's [`Maths`](../02-making-a-game/04-maths.md), not the C library or `System.Numerics`.

- **DESIGN-8. Nothing hidden.** No exceptions, `async`, `finally`, `using`, `lock` or `IDisposable`: errors are results, waiting is polling, and what's freed has a `Destroy()` that the game calls.

- **DESIGN-9. Polling, not callbacks.** Code asks when it's ready, such as `App.BeginFrame`, so the caller knows what runs, and on which thread. Input comes only as events.

- **DESIGN-10. Zero C# decides.** When compilers disagree on what's fastest, pick what's fastest with Zero C#, and [measure it first](../04-optimizing-your-game/01-performance.md).

- **DESIGN-11. A game drives each change.** A feature of DNA Framework lands with the example or game that uses it.

- **DESIGN-12. Our layer, our names.** Where DNA replaces a part of .NET, the better design wins over .NET's.

- **DESIGN-13. Tools for making a game go in [DNA Studio](../02-making-a-game/18-studio.md),** not in each game. What a person reads or switches on the game's own screen while it runs, such as the profiler or a cheat, goes in the design's `DevMenu` and [the overlays it opens](../../design/ux/tiers/dev/README.md), which don't edit.

- **DESIGN-14. Newest platforms only.** Drop an old version of an operating system rather than keep a workaround for it. A native program is always 64-bit: see DNA's [limitations](../01-start-here/01-getting-started.md#limitations).

- **DESIGN-15. Ask why a bug got through.** When you fix one, add the rule, test or check that would have found it sooner.

- **DESIGN-16. The game never waits for its window.** It keeps running while its window is hidden, covered or resized, so a multiplayer game doesn't fall behind.

- **DESIGN-17. Fast iterations.** Changing something, building it and trying it stays fast: quick builds, tests that take seconds, assets that reload while the game runs, and games that start quickly.

- **DESIGN-18. The GPU is memory and pointers.** [Graphics & Compute](../02-making-a-game/08-gpu.md) follows No Graphics API, on explicit APIs only. A game partitions its own GPU heaps, shaders read through addresses, and DNA doesn't add back what these APIs removed.

- **DESIGN-19. Shared responsibility.** A problem you see is yours: fix it in its own pull request, or open an issue. A change is done when its design, docs, tests and performance are, and it leaves the code simpler.

- **DESIGN-20. Write for the reader.** Write code plainly: a few clear lines over one clever one.

- **DESIGN-21. Games use only entities, and parallelism is DNA's job.** A game's code is components, singletons and [systems](../02-making-a-game/12-entities.md#systems), and DNA runs its parallel systems on all of the CPU's cores. Work that isn't on entities can be a [job](../02-making-a-game/11-workers.md#jobs). A game doesn't start threads itself.

- **DESIGN-22. A browser is for prototypes.** A full game is a native executable, because a browser gives a game one thread and less of the GPU. So WebGPU only imitates what [Graphics & Compute](../02-making-a-game/08-gpu.md) does on desktops, in files of its own, and nothing changes on desktops for its sake. Plugins are only on desktops: Windows, macOS and Linux.

- **DESIGN-23. An entity has only the components it needs.** In DNA's [entity component system](../02-making-a-game/12-entities.md) (ECS), data that only some entities have goes in a component of its own, such as `Parallax` on a layer, not in a field that's zero on the rest. Data that's always used together, such as a `Transform`'s matrix and depth, stays together.

- **DESIGN-24. Plan the memory first.** Before you write code that keeps items, decide how many it can have and what happens when it's full. A [collection](../02-making-a-game/05-collections.md) that grows is only for when nothing says how many there will be.

## API

- **API-1. Modules are static.** A part of DNA that a game has once, such as `Memory` or `Display`, is a static class in the folder with its name. It has `Initialize`, which returns a `Result`, and `Shutdown`. `Modules.Initialize` starts the ones every game needs, in order.

- **API-2. What a game can go without is a [plugin](../02-making-a-game/14-plugins.md),** loaded with `PluginList.Load`. A game has all of DNA Framework. DNA Engine's parts, such as [`Dna.Engine2D`](../02-making-a-game/16-engine-2d.md), aren't plugins: a game references the one it's made with. Both are projects of their own that use only what a game can, with no `InternalsVisibleTo`. Only DNA Framework's and the `Dna.Native` projects have it, for the ones above them that need it.

- **API-3. `Create` and `Destroy`.** What's made and freed is a struct, with `IsAlive`. `IsAlive` and `Destroy` are safe on a `default` one. A [stack](../02-making-a-game/05-collections.md#arrays-on-a-stack) makes what's on it, as in `Memory.LocalStack.CreateArrayBounded<T>(capacity)`, so that a code editor lists what a stack can hold.

- **API-4. Errors are results.** A call that can fail returns a `Result` or `Result<T>`, never `null`, `-1` or an exception. `Try` is only for lookups. A failed check is a bug: it logs and stops the game.

- **API-5. Zero is the default.** `default(T)` means empty, none or not alive, and an id of 0 is no id.

- **API-6. Counts, bytes and seconds.** `Count` for a number of things, such as `FrameCount`, never `FramesCount`. `…Bytes` for a size, and `TimeSpan` or `…Seconds` for a time.

- **API-7. Parameters in order:** what the call works on, what it's given, options, helpers such as the allocator, then `out` results.

- **API-8. Plain words.** Name things for what they are: job, not `Task`; a handle, `Handle<T>`, finds an object while it's alive, and an id is only a number or a name; `…Frozen`, `…Bounded`, `…Fixed` or `…Dynamic` for collections; no `Native` prefix; `Gpu`, not `GPU`. The operating system's functions too: `GetModuleFilePath`, not Windows' `GetModuleFileName`. A game has folders, `FileFolder`, and the operating system has directories.

- **API-9. Safe to use.** Games get spans, `ref` returns and handles. Pointers stay inside DNA Framework.

- **API-10. Text is UTF-8,** never a C# string in game code. A function takes text as a `StringSpan`, and returns one when the text is kept elsewhere. [Paths](../02-making-a-game/06-files.md) use `/`, relative to the game's folder.

- **API-11. Types say what they are.** A module's types start with its name, such as `MemoryPool`. Adding to a `…Bounded` or `…Fixed` collection never moves its items. A new collection is named after the array that keeps its items the same way, such as `QueueBoundedInline` after `ArrayBoundedInline`. Functions over a struct's state are in `…Functions`.

- **API-12. An engine's names don't repeat it.** A type in `Dna.Engine2D` is `Transform`, not `Transform2D`, because its namespace says 2D. A file has no namespace, so an engine's asset files say it, such as `.clip2d`.

## Code

- **CODE-1. One type per file.** A large static class is split by part, such as `StudioUi.Widgets.cs`. DNA Framework's projects have one namespace together, and so do the `Dna.Native` ones; elsewhere each folder is one, never named like a type, such as `Checks`. A project of DNA Framework with more than about 15 files has a folder for each thing it's about, of three files or more, with its main type at the top.

- **CODE-2. No comments,** not even XML documentation. Name things for what they are, and say why in the pull request. Only the license header and comments that tools read are allowed.

- **CODE-3. Never suppress a rule.** Build with `CI=true dotnet build` and fix the code. If a rule is wrong, change it in its own pull request.

- **CODE-4. One line does one thing.** Three or more parameters go one per line, and an object with two or more properties is made in a local. A `foreach` goes over at most one call ([`DnaReadability`](03-compiler-rules.md#readability-rules)).

- **CODE-5. Readable maths.** Name a formula's steps and avoid bit tricks. Use vectors named for what they are: a position, a displacement such as `blobToPixel`, a direction, or a velocity, never `speed`.

- **CODE-6. Shaders are in Slang,** compiled for each graphics API when the game is cooked.

- **CODE-7. The platform and the graphics API are chosen when the game is built.** Code for one platform goes in its own file, such as `File.Windows.cs`, not `#if`. Ask `TargetPlatform`, never `OperatingSystem`. Name each platform: `else if (TargetPlatform.IsMacOS)`, not `else`. A platform's file marks its code with `[SupportedOSPlatform]`, so `CA1416` checks each call.

- **CODE-8. Memory is DNA's.** Use DNA's [collections](../02-making-a-game/05-collections.md) and allocators. A static field is at most 64 bytes, because Zero C# once miscompiled a large one. A project with a plugin or a system has none that can change, because the game and each build of a library have their own ([`DnaGame0018` and `DnaGame0019`](03-compiler-rules.md#game-code-rules)).

- **CODE-9. A game's layout.** A folder for each kind, in one namespace: `Components/`, with the structs they hold, `Systems/`, `Functions/` for static functions, `Screen/` for what draws the game, such as its image and camera, and `Ui/` for what the player reads and clicks, such as its windows and menus. Types don't carry the game's name: `Grazer`, not `PlanetOSGrazer`.

- **CODE-10. Zero C#'s stand-ins match .NET.** What `build/ZeroCSharp` adds has .NET's names and shape. Whether something missing gets a stand-in is decided with the maintainer.

- **CODE-11. A thread never gives its turn away.** One that waits looks again for 50 microseconds, as `ThreadBackOff` does, then sleeps. On a Mac, a thread that yields can wait 10 milliseconds for a core: see [Workers](../02-making-a-game/11-workers.md).

- **CODE-12. Zero C# inlines little.** It often calls even a one-line function, such as a state's getter. Where a function is called for every item, as an array's indexer and `Entity.Get` are, measure it, and mark the small functions under it `[MethodImpl(MethodImplOptions.AggressiveInlining)]` only if that helps.

- **CODE-13. What a computer can check is an analyzer,** .NET's own first, then ours, never others', such as StyleCop. See [adding a rule](03-compiler-rules.md#adding-a-rule).

- **CODE-14. When in doubt, do what the code around you does.** Being the same matters more than which way was picked.

- **CODE-15. Read before an atomic change.** `Interlocked.CompareExchange` takes 7 nanoseconds on an Apple M4, even when no other thread is there, and `Volatile.Read` takes 1. So where there's usually nothing to change, read the value first, as `EntityComponents.Check` does.

## Repository and build

- **BUILD-1. Where things are:**
  - `.claude/`: Claude Code's settings, and the skills for work that comes back, such as opening a pull request. OpenCode 2 uses the same skills.
  - `.github/`: CI, publishing to itch.io, and the templates for issues and pull requests.
  - `design/ux/`: the UI/UX design system, with a tier for games, for developer overlays in a game, and for DNA Studio: its rules, tokens, components and previews. Another tool generates it, so it's replaced whole, not edited.
  - `docs/`: what DNA is and how to use it, in the README's order.
  - `src/cs/build/`: the build settings, imported by every project.
  - `src/cs/production/analyzers/`: DNA's analyzers.
  - `src/cs/production/framework/`: DNA Framework and its source generators. What an app can use alone, such as memory and files, is in small projects.
  - `src/cs/production/native/`: `Dna.Native`, which calls the operating system, and a project next to it for each graphics API. Only a project that calls native functions references them, and is in their `AssemblyFriends.cs`.
  - `src/cs/production/engine/`: DNA Engine's parts, such as DNA Engine 2D, on top of DNA Framework.
  - `src/cs/production/plugins/`: what a game can go without.
  - `src/cs/production/studio/`: [DNA Studio](../02-making-a-game/18-studio.md), the app next to a game, and `Dna.Studio.Widgets`, its widgets.
  - `src/cs/production/tools/`: programs that run on the computer that builds, such as Assetyard, the asset pipeline, Itch, which pushes a game to itch.io, and Recordings, which makes a recording text or binary. `Dna.Tools` is the library that starts programs from DNA Studio.
  - `src/cs/examples/`: the Triangle, a hello world for computer graphics, Inputs, which shows what the keyboard, mouse and gamepads do, Shapes, which draws every shape of a `ShapeBatch`, and Swarm, which draws beside the next frame's update.
  - `src/cs/games/`: the games that show what DNA needs next: planetOS, and arenaOS, which DNA Engine 2D is made for.
  - `src/cs/benchmarks/`: programs that time DNA's maths, against `System.Numerics`, its arrays and entities, and its jobs.
  - `src/cs/scripts/`: scripts that a person runs, such as the one to [test on a Mac](04-build-and-ci.md#on-a-mac).
  - `src/cs/tests/`: unit tests, one project for each project they test, and `Dna.Testing.Runner`, which runs some of them with Zero C#.

- **BUILD-2. A project of its own when something can be used without it.** A [level](../01-start-here/01-getting-started.md#framework-and-engine) uses only the ones under it. A new thing goes in DNA Framework if any app could need it, such as vectors or entities, and otherwise in an engine, such as 2D collisions.

- **BUILD-3. Only tests, analyzers and generators use packages.** Projects reference each other by path and get their settings from `src/cs/build`. See [Build and CI](04-build-and-ci.md#projects-and-settings).

- **BUILD-4. Games are built with Zero C#,** and the tests with .NET, from the same project files. `-p:IsZeroCSharp=false` builds a game with .NET. See [Build and CI](04-build-and-ci.md#zero-c).

- **BUILD-5. Assets are cooked by Assetyard.** Building doesn't cook; publishing does, for the platform's graphics API. See [Build and CI](04-build-and-ci.md#assets).

- **BUILD-6. Native functions are bound when the game is built,** except those of a library that a computer may not have, such as Vulkan's. Each library that's bound is named once, in `NativeLibraries.cs`, in `Dna.Native`, and `NativeLibraryTests` says what to add for a new one. See [Build and CI](04-build-and-ci.md#native-libraries).

- **BUILD-7. Games are published by hand.** A game goes to itch.io when someone runs the `itch.io` workflow or `Itch.cs`, never on a push, so a fork publishes its own games. See [Build and CI](04-build-and-ci.md#publishing-to-itchio).

## Security

- **SECURITY-1. Check the size before native code gets a pointer.** The operating system and the GPU write where they're told. So a call that takes a span or an address checks that everything fits, and has a test with one that's too small.

- **SECURITY-2. A secret goes only to the step that uses it.** Nothing is built or installed in that step of a workflow, so no installer or package can read the secret.

- **SECURITY-3. What we download is pinned.** Actions are pinned to a commit, and packages and the tools that CI installs to a hash. Only .NET and Ubuntu's packages get updates on their own.

## Testing

- **TEST-1. Test what you change while you work, and everything before you push.** From `src/cs`, while you work:

  ```bash
  dotnet test --project tests/Dna.Framework.Gpu.Tests --filter-class "*DepthTests"
  ```

  Before you push, in Debug and Release:

  ```bash
  CI=true dotnet build
  dotnet test
  dotnet test -c Release
  ```

- **TEST-2. Games are played, not unit tested.** They're recorded, replayed and looked at. Run them without a window, so nothing pops up.

- **TEST-3. Run it, don't reason about it.** Don't guess which platform or configuration a test covers: run it there. Compare the numbers before calling two failures the same.

- **TEST-4. Cook the assets first,** and again after you change a shader:

  ```bash
  dotnet run --project production/tools/Assetyard -- cook
  ```

- **TEST-5. CI runs on Windows and Linux.** It builds and tests everything, and plays planetOS and arenaOS. See [CI](04-build-and-ci.md#ci).

- **TEST-6. CI has no Mac, so test on yours before you push.** Run `src/cs/scripts/TestBeforePush.cs`, which does TEST-1 too, and plays and stops every game. See [On a Mac](04-build-and-ci.md#on-a-mac).

- **TEST-7. On a Mac, time a game as an app.** Start it with `taskpolicy -a` when you measure how long something takes. Without a window, macOS gives its threads an ordinary program's priority, so other programs slow it more.

- **TEST-8. Test on the computer itself.**
  - Run tests and games on your own computer and in CI, never in Docker or an emulator: they're too slow for fast iterations (DESIGN-17).
  - Zero C# builds `wasm` in Docker on a Mac, which is the one exception. What it builds still runs outside Docker.
  - A hot computer slows itself down, which is thermal throttling. So give a time with how warm the computer was: on a Mac, `notifyutil -g com.apple.system.thermalpressurelevel` gives its thermal level.

- **TEST-9. On a computer without a fan, time a game from rest.** A game that uses every core warms a laptop without a fan, such as a MacBook Air, in about two minutes, and it's slowed from then on. Let the computer rest before a run, and compare runs made in turns.

- **TEST-10. Tests are fast, but never check that something was quick.** A test takes milliseconds and doesn't wait for real time to pass. The computer can pause any thread, so a limit of milliseconds fails now and then. Move the time forward in the test, as `ProfilerClock` does, or check only that something took long enough.

- **TEST-11. A test's name says `Given`, `When` and `Then`,** such as `GivenAnEntry_WhenTheLogIsCleared_ThenNoEntryIsKept` ([`DnaTesting0001`](03-compiler-rules.md#testing-rules)).
  - Leave out `Given` when there's nothing to set up.
  - A test has one `When`. Another situation is another test.
  - The test's code has the same order, with an empty line between the parts.

## Working together

- **WORK-1. One pull request at a time,** small, about one thing, and from `main`. Start a discussion first for anything bigger than a small fix.

- **WORK-2. The docs change with the code,** in the same pull request. Most pull requests change none (DOCS-5).

- **WORK-3. Follow the [pull request template](../../.github/pull_request_template.md),** because `gh` skips it.
  - The problem is what goes wrong, and why. The solution has a bullet for each change, with how it works in standard terms, such as "reserve virtual memory".
  - Leave out slogans in bold, tables of benchmarks and the history of the work. Give one number if speed is the point.
  - If the solution needs more than about five bullets, consider splitting the pull request.
  - Tick only what you checked, and leave the last box for the person.
  - Say how you tested it, with what you saw.
  - A change to the Ui or to what's drawn has images: the problem from `main`, and the solution from the branch, replaying the same recording. `gh pr create --attach` uploads them.
  - Open questions go to the person, not in the description.

- **WORK-4. Commits name only people, with their noreply email, and are signed.** No AI attribution, such as a `Co-Authored-By` for Claude. You're responsible for what you submit, as [How we use AI](01-how-we-use-ai.md) says.

- **WORK-5. [Issues](https://github.com/bottlenoselabs/dna/issues) are for bugs.** Ideas and questions go to [Discussions](https://github.com/bottlenoselabs/dna/discussions). Only the maintainer turns an idea into an issue. A vulnerability is [reported privately](../../SECURITY.md).

- **WORK-6. Commits and titles of pull requests are [conventional commits](https://www.conventionalcommits.org),** such as `fix(jobs): stop a game from hanging`.
  - The type is `feat`, `fix`, `perf`, `refactor`, `test`, `docs`, `build`, `ci`, `chore` or `revert`.
  - The scope is the part of DNA that changes, in lowercase, such as `ui` or `arenaos`. Leave it out when there are several.
