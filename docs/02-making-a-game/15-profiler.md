# Profiler

`Profiler` times each frame, and the blocks of code in it that the game names, to show where a frame's time goes. The [in-game editor](13-in-game-editor.md)'s Performance section shows what it timed.

## Timing a block

A block is the code between `Profiler.Begin` and `Profiler.End`:

```csharp
Profiler.Begin("Steps"u8);
while (stepCount > 0)
{
    stepCount -= planet.Step(stepCount);
}

Profiler.End();
```

- **Blocks nest.** A block that begins in another is listed under it, so the same name in two blocks is two blocks.
- **Each `Begin` needs an `End` in the same frame,** also before a `return`. One without the other fails a [check](07-logging.md#checks).
- **A name** is UTF-8 text of up to 31 bytes. A longer one is cut.
- **DNA times its own.** `Game.BeginFrame` and `Game.EndFrame` are blocks, and so are a [world](12-entities.md#systems), each of its phases and each of its systems while it progresses, by their names.
- **Only the thread that runs the frames is timed.** On another thread, such as in a [job](11-jobs.md), `Begin` and `End` do nothing.
- **There's room for 256 blocks, nested 32 deep.** Past either, a block isn't timed, and its time counts as that of the block it's in. The profiler logs a warning the first time it has no room for a block.

## Starting and stopping

The profiler times nothing until it's started:

```csharp
Profiler.Start();
Profiler.Stop();
```

Both wait for the next `Game.BeginFrame`, so a frame is timed whole or not at all, and `Profiler.IsRecording` says whether this one is. Stopping it keeps what it timed, to read, and starting it again forgets that. The in-game editor's Performance section has a button that starts and stops it.

## What it timed

```csharp
ReadOnlySpan<float> frames = Profiler.FrameSeconds;
ReadOnlySpan<ProfilerBlock> blocks = Profiler.Blocks;
```

- **`FrameSeconds`** is how long each of the last 240 frames took, from one `Game.BeginFrame` to the next, the oldest first.
- **`Blocks`** is the blocks that ran in the last 240 frames, each after the block it's in, in the order they first ran. The first is `Frame`, the whole frame. It's written again every 30 frames, and it's empty for the first 30.

| Of a `ProfilerBlock` | What it is |
|---|---|
| `Name` | Its name |
| `Depth` | How many blocks it's in: 0 for `Frame` |
| `CountPerFrame` | How many times it ran in a frame, on average over 30 frames |
| `SecondsPerFrame` | How long it took in a frame, on average over 30 frames |
| `SelfSecondsPerFrame` | The same, without the blocks in it |
| `SlowestSeconds` | The longest it took in one frame, of the last 240 |

A block that runs once in many frames, such as the Planet's world, which progresses once a day, averages to almost nothing. `SlowestSeconds` is what it costs the frame it runs in.

## What it costs

The goals are 5 nanoseconds for a block while the profiler is stopped, 50 while it records, and no garbage. With Zero C#, on a Mac with an Apple M4:

| | Nanoseconds |
|---|---|
| A block, with the profiler [left out](#leaving-it-out) | 0 |
| A block, while it's stopped | 3 |
| A block, while it records | 36 |
| A frame of the Planet's 16 blocks, while it records | 620 |

Most of a block's time is reading the clock twice. A block also costs about 1 nanosecond for each block that first ran before it in the same block, because the profiler finds a block by its name. The profiler keeps 53 KB, which isn't in the game's [memory](01-game.md) or its budgets.

## Leaving it out

A game is built with the profiler. To leave it out, set this in the project file:

```xml
<IsEnabledProfiler>false</IsEnabledProfiler>
```

Then `Profiler.IsEnabled` is `false`, nothing is timed, and the in-game editor has no Performance section. A game built with Zero C#, as every published game is, then has nothing of the profiler: not its code, not the calls to `Begin` and `End`, not the blocks' names, and not its 53 KB. That's about 5 KB less in the executable, and in the editor's library. A game built with .NET keeps the calls, and each returns at once.

To leave it out of a published game only, give it to `dotnet publish`:

```bash
dotnet publish -p:IsEnabledProfiler=false
```
