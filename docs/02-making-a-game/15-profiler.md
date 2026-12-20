# Profiler

`Profiler` shows where a frame's time goes. It times each frame, the blocks of code in it that the game names, and its [jobs](11-jobs.md) and their workers. It counts the frames in which one took longer than its [budget](#budgets). The [in-game editor](13-in-game-editor.md)'s Performance section shows what it timed.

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
- **DNA times its own.** `Game.BeginFrame` and `Game.EndFrame` are blocks, and so are a [world](12-entities.md#systems), each of its phases and each of its systems, by their names.
- **Only the thread that runs the frames is timed.** On another thread, such as in a job, `Begin` and `End` do nothing.
- **There's room for 256 blocks, nested 32 deep.** Past either, a block isn't timed, its time counts as that of the block it's in, and the profiler logs a warning the first time.

## Jobs and workers

While the profiler records, each batch of a [job](11-jobs.md) is timed, on the thread that runs it. There's nothing to add to the game's code:

- **A job is listed by its type's name,** such as `PlantsStep`.
- **Some jobs are listed with the `Other jobs`:** one that's scheduled only through a type parameter, or whose type only the type it's in can see. The game can name such a type itself, with `JobTypes.Register<TJob>("Name"u8)`.
- **There's room for 64 jobs with different names.** Past that, a job is listed with the `Other jobs`, and the profiler logs a warning the first time.

## Budgets

A game says how long a block, a system or a job may take in one frame, and the profiler counts the frames in which it took longer. A block's budget is given when it begins:

```csharp
Profiler.Begin("Picture"u8, TimeSpan.FromMilliseconds(1));
```

A system and a job state their own, as a property of the struct:

```csharp
public static TimeSpan Budget => TimeSpan.FromMilliseconds(40);
```

A game declares the budget of a whole frame in its options:

```csharp
var gameOptions = new GameOptions
{
    FrameTimeBudget = TimeSpan.FromSeconds(1.0 / 60)
};
```

- **A block keeps the budget that it's first begun with,** until the profiler is started again.
- **A block with budgets in it has their sum,** as a world and a phase have their systems'. It has none when one of the blocks in it has none. A budget of its own isn't used, and the profiler logs a warning.
- **`Frame` has the budget that the game declared,** and its `GivenBudgetSeconds` says how much of it the blocks' budgets give out. A budget counts once its block has run.
- **`Frame` is never counted as over its budget,** because its time includes the wait for the display.
- **A job's budget is for its batches' time in a frame,** added up over the threads that ran them. It's how much of the computer the job may use, not how long the frame waits for it.
- **What's given no budget has none,** and neither has the `Other jobs`.
- **The count starts again** when the profiler is started again.

## Starting and stopping

The profiler times nothing until it's started:

```csharp
Profiler.Start();
Profiler.Stop();
```

Both wait for the next `Game.BeginFrame`, and `Profiler.IsRecording` says whether this frame is timed. Stopping it keeps what it timed, and starting it again forgets that.

## What it timed

```csharp
ReadOnlySpan<float> frames = Profiler.FrameSeconds;
ReadOnlySpan<ProfilerBlock> blocks = Profiler.Blocks;
ReadOnlySpan<ProfilerJob> jobs = Profiler.Jobs;
ReadOnlySpan<ProfilerWorker> workers = Profiler.Workers;
long timedFrameCount = Profiler.TimedFrameCount;
```

- **`FrameSeconds`** is how long each of the last 240 frames took, the oldest first.
- **`Blocks`** is the blocks that ran in the last 240 frames, each after the block it's in. The first is `Frame`, the whole frame. It's written again every 30 frames, as `Jobs` and `Workers` are, and it's empty for the first 30.
- **`Jobs`** is the jobs that finished in the last 240 frames, with `Other jobs` last. A job is counted in the frame it finishes in.
- **`Workers`** is the threads that run batches. The first is the game's threads, which run batches while they wait for a job. Then come the jobs' workers.
- **`TimedFrameCount`** is how many frames the profiler has timed since it was started, to compare an `OverBudgetFrameCount` with.

A field that ends with `PerFrame` is an average over 30 frames. The others that need a word:

| Field | What it is |
|---|---|
| `Depth` | How many blocks a block is in: 0 for `Frame` |
| `SelfSecondsPerFrame` | A block's `SecondsPerFrame`, without the blocks in it |
| `SlowestSeconds` | The longest it took in one frame, of the last 240 |
| `BudgetSeconds` | Its [budget](#budgets), or 0 if it has none |
| `GivenBudgetSeconds` | Every budget stated in a block, added up. For `Frame`, what's left of its budget is `BudgetSeconds` less this |
| `OverBudgetFrameCount` | How many frames it took longer than its budget in, since the profiler was started |
| `AllocationCountPerFrame` | How many times a block, with the blocks in it, asked a heap, a pool, a stack or an allocator for [memory](01-game.md). Frame memory isn't counted, nor what other threads ask for |
| `AllocatedBytesPerFrame` | How many bytes it asked for |
| A job's `CountPerFrame` | How many times it finished in a frame. A job on entities counts once for each table of entities it ran on |

- **A block that runs once in many frames averages to almost nothing.** `SlowestSeconds` is what it costs the frame it runs in.
- **A job's batches run at the same time on many threads, and their times are added up.** So a job can take longer than the frame it ran in: 8 milliseconds of batches on 8 threads take about 1 millisecond of the frame.

## What it costs

The budgets are 5 nanoseconds for a block or a job's batch while the profiler is stopped, 50 while it records, and no garbage. With Zero C#, on a Mac with an Apple M4:

| | Nanoseconds |
|---|---|
| A block, with the profiler [left out](#leaving-it-out) | 0 |
| A block, while it's stopped | 3 |
| A block, while it records | 36 |
| A batch, with the profiler left out | 0 |
| A batch, while it's stopped | 1 |
| A batch, while it records | 33 |

A block's budget adds less than a nanosecond, and a job's adds nothing to a batch.

## Leaving it out

A game is built with the profiler. To leave it out, set this in the project file:

```xml
<IsEnabledProfiler>false</IsEnabledProfiler>
```

- **`Profiler.IsEnabled` is then `false`,** nothing is timed, and the in-game editor has no Performance section.
- **A game built with Zero C#,** as every published game is, then has nothing of the profiler in it.
- **What the game makes to give to the profiler stays,** such as each budget's `TimeSpan`, unless it asks `Profiler.IsEnabled` first.

To leave it out of a published game only, give it to `dotnet publish`:

```bash
dotnet publish -p:IsEnabledProfiler=false
```
