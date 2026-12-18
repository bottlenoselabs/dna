# Handbook

The purpose of this handbook is to lay down workflow rules for how humans or AI should operate when working on DNA.

## About the handbook

- **META-1. Each guideline has a short name and a number that never changes.** A guideline that's removed keeps its number, and the number isn't used again, so `DESIGN-4` means the same thing in an old pull request.

- **META-2. Write it down.** A workflow rule that's only in someone's head can't be followed by anyone else, or by an AI tool. When a pull request settles a question that will come up again, add it here. That's why Claude Code's own memory is off in this repository, in `.claude/settings.json`: what an AI tool would remember goes here, or in an issue if it's work for later.

- **META-3. A rule a computer can check deterministically becomes a C# analyzer,** as [CONTRIBUTING](../../CONTRIBUTING.md#code-style-rules) says, and the guideline here points to it.

- **META-4. When in doubt, do what the code around you does,** or start a discussion. Being the same matters more than which way was picked.

## Design

- **DESIGN-1. Easy to change matters most.** Code that's hard to change doesn't get better. Prefer what's simple to delete or rewrite over what's general.

- **DESIGN-2. Less is more.** Write the smallest thing that does what's needed now, and add more when it's needed. Delete code nothing uses: the Git history keeps it.

- **DESIGN-3. Our own code, in C#.** Native code is only the operating system's and the graphics API's, by P/Invoke. Everything else is ours: no NuGet packages, no analyzers from others, nothing that a player downloads that cooking could replace. Take ideas from other projects, never their code, and in issues and pull requests describe the idea itself rather than point to the project.

- **DESIGN-4. Data first.** Decide how the data is laid out and how it flows before the code, because waiting for memory is what's slow most often. Keep what's read together next to each other in memory, and don't hide what the hardware does. Data is plain structs, and functions work on many of them at once, not objects that each keep their data behind methods. Work over a lot of data runs as [jobs](../02-making-a-game/11-jobs.md) on every core. A game's things are [entities](../02-making-a-game/12-entities.md), with plain structs as components and systems that run over them. Games have no instance classes.

- **DESIGN-5. Gentle on the player's computer.** A game never stalls or slows the computer: frames make no garbage, workers with nothing to do sleep instead of spinning, background threads run at a low priority, and work that can wait goes to a [job](../02-making-a-game/11-jobs.md).

- **DESIGN-6. A system has performance goals.** Say what it must handle, such as how many entities in how many milliseconds a step, and measure it. A system that misses its goals isn't finished. Its costs are where a reader can see them, not hidden behind a call that looks cheap. A game pays only for what it uses, such as the one graphics API it's built with, or checks it leaves out. A step costs as much as what's active in it, such as the entities a system runs on, not everything that exists.

- **DESIGN-7. The same input gives the same game.** A replay of a recording must reach the same state on every computer, with .NET, NativeAOT and Zero C#. That's why maths goes through DNA's [`Maths`](../02-making-a-game/04-maths.md) and vectors, not the C library or `System.Numerics`. It lets tests and tools play a game without a window or a GPU.

- **DESIGN-8. Nothing hidden.** No exceptions, `async`, `await`, `finally` or `IDisposable`: errors are results, waiting is a job, and what's freed has a `Destroy()` that the game calls where it's done.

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

- **CODE-1. One type per file,** nested types too. A large static class is split into files by part, such as `Ui.Widgets.cs` and `Ui.Windows.cs`. DNA Framework has one namespace. In the other projects, each folder is a namespace. No namespace has the name of a type that code uses without its namespace, such as `Checks`, because C# finds the namespace first.

- **CODE-2. No comments,** in any kind of file, not even XML documentation. Only the license header, and comments that tools read. Name things for what they are, and say why in the pull request.

- **CODE-3. Never suppress a rule.** Fix the code. If a rule is wrong, change the rule in its own pull request.

- **CODE-4. One line does one thing.** Three or more parameters go one per line, and an object with two or more properties is made in a local, one property per line ([`DnaReadability`](03-compiler-rules.md#readability-rules)).

- **CODE-5. Readable maths.** Name the steps of a formula, in C# and in shaders, instead of writing it on one dense line, and avoid bit tricks. Use vectors, not pairs of numbers such as `speedX` and `speedY`, and name a vector for what it is: a position, from a known origin, a displacement, such as `blobToPixel`, a direction, of length 1, or a velocity. Never `speed` for a vector.

- **CODE-6. Shaders are in Slang,** compiled when the game is cooked, for each graphics API.

- **CODE-7. Platforms in their own files,** such as `Terminal.Unix.cs` and `Terminal.Windows.cs`, and the graphics API chosen when the game is built. Not `#if` scattered through the code, and no choice while it runs.

- **CODE-8. Memory is DNA's.** Use DNA's [collections](../02-making-a-game/05-collections.md) and allocators, which are counted and checked. Static fields hold small things only: a large struct in a static field crashes with Zero C# 0.25.0.

- **CODE-9. A game's layout.** A game's components are in `Components/` and its systems in `Systems/`, one file each, in the game's one namespace. A game's types don't carry the game's name: `Grazer`, not `PlanetGrazer`.

- **CODE-10. Zero C#'s stand-ins match .NET.** What `build/ZeroCSharp` adds for Zero C# has .NET's names and shape, so a game calls it the same way. Whether something missing gets a stand-in or becomes DNA's own code is decided case by case, with the maintainer.

## Testing

- **TEST-1. Test what you change while you work, and everything before you push,** in Debug and Release, as well as with the JIT, NativeAOT and Zero C# compilers.

- **TEST-2. Games are played, not unit tested.** Examples and games have no tests: they're played, recorded and replayed, and their pictures looked at. Run them without a window when you check something, so nothing pops up on the screen, not even a crash report.

- **TEST-3. Run it, don't reason about it.** Don't guess which configuration or platform a test covers: run it there. When a test fails on another operating system than the one you reproduced it on, compare the numbers before you call it the same cause.

## Working together

- **WORK-1. One pull request at a time,** small and about one thing, from `main`. For anything bigger than a small fix, start a discussion first.

- **WORK-2. The docs change with the code,** in the same pull request: the page for what changed, and the roadmap.

- **WORK-3. Follow the [pull request template](../../.github/pull_request_template.md).** Tick only what you checked, and leave the last box for the person. Say how you tested it, with what you saw. No list of things to check: the checklist says that, and open questions go to the person in the conversation.

- **WORK-4. Commits name only the person,** with their GitHub handle and noreply email, and they're signed. No AI attribution. See [How we use AI](01-how-we-use-ai.md).

- **WORK-5. Issues are for bugs.** Ideas go to Discussions, and only the maintainer turns them into issues.

## AI tools

- **AI-1. The person decides.** An AI tool opens pull requests for the person, who reviews and merges them. Choices the person hasn't made are raised with them, not made quietly.

- **AI-2. Leave the person's computer alone.** Nothing opens a window or a dialog on their screen without asking first, and a tool stops only the programs it started.

- **AI-3. The person writes the docs' intent.** An AI tool polishes the wording and fixes typos, without changing what the person meant.

- **AI-4. Spell out each argument.** In zsh, a variable doesn't split into words, so `$arguments` is one argument: write each one out, or a game run with `--no-window` in a variable opens a window.
