# Profiler

`Profiler` shows where a frame's time goes. It times each frame, the blocks of code in it that the game names, and the batches of its [parallel systems](12-entities.md#systems) on the [workers](11-workers.md). It counts the frames in which one took longer than its [budget](#budgets). The [in-game editor](13-in-game-editor.md)'s Performance section shows what it timed.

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
- **Only the thread that runs the frames is timed.** On another thread, such as a worker, `Begin` and `End` do nothing.
- **There's room for 256 blocks, nested 32 deep.** Past either, a block isn't timed, its time counts as that of the block it's in, and the profiler logs a warning the first time.

## Parallel systems and workers

While the profiler records, each batch of a [parallel system](12-entities.md#systems) is timed, on the [worker](11-workers.md) that runs it. There's nothing to add to the game's code:

- **The batches are listed by their system's name,** such as `CellsStep`.
- **There's room for 64 names.** Past that, the batches are listed with the `Other jobs`, and the profiler logs a warning the first time.

## Budgets

A budget is a share of time: how much of the block it's in a block may take. It doesn't depend on how fast the computer is. A block's budget is given when it begins:

```csharp
Profiler.Begin("Picture"u8, budgetShare: 0.02f);
```

A system states its own, as a property of the struct. It's a share of its world's time:

```csharp
public static float BudgetShare => 0.05f;
```

A game declares the budget of a whole frame in its options. The blocks directly in `Frame` have shares of it:

```csharp
var gameOptions = new GameOptions
{
    FrameTimeBudget = TimeSpan.FromSeconds(1.0 / 60)
};
```

- **A share is from 0 to 1,** so `0.05f` is 5%. One outside that is a [failed check](07-logging.md#checks).
- **A block keeps the budget that it's first begun with,** until the profiler is started again.
- **The profiler counts the frames in which a block took more than its share.** For a block in `Frame`, that's its share of the frame's budget, or of the frame's time when the game declared none.
- **The shares in a block can add up to more than all of it,** so each one has room. The shares of the frame's budget can't, and the profiler logs a warning if they do.
- **`Frame` is never counted as over its budget,** because its time includes the wait for the display.
- **What's given no budget has none.**
- **The count starts again** when the profiler is started again.

### Hard budgets

Budgets are soft: going over one is counted, not stopped. A run made to check them, such as a replay of a recording, makes them hard with `--hard-budgets` or `GameAutomationOptions.AreBudgetsHard`:

```bash
./MyGame --no-window --replay-input recording.txt --hard-budgets
```

- **The profiler records from the first frame.**
- **When the game ends, each block's share is measured over the whole run,** so a frame that's slow now and then doesn't count.
- **A block over its budget fails the run.** The profiler logs each one as an error, and the game exits with an error.
- **A share depends on what the game does,** so a hard budget is checked against the same recording each time.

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
- **`Jobs`** is the parallel systems whose batches finished in the last 240 frames, with `Other jobs` last. Their batches are counted in the frame they finish in.
- **`Workers`** is the threads that run batches. The first is the game's threads, which run batches while they wait for them. Then come the workers.
- **`TimedFrameCount`** is how many frames the profiler has timed since it was started, to compare an `OverBudgetFrameCount` with.

A field that ends with `PerFrame` is an average over 30 frames. The others that need a word:

| Field | What it is |
|---|---|
| `Depth` | How many blocks a block is in: 0 for `Frame` |
| `SelfSecondsPerFrame` | A block's `SecondsPerFrame`, without the blocks in it |
| `SlowestSeconds` | The longest it took in one frame, of the last 240 |
| `Share` | How much of what its budget is a share of it took: the block it's in, its world for a system, and the frame's budget for a block in `Frame` |
| `BudgetShare` | Its [budget](#budgets), or 0 if it has none |
| `BudgetSeconds` | Its budget in seconds, from the time of what it's a share of. For `Frame`, the budget that the game declared |
| `GivenBudgetShare` | Every budget that's a share of it, added up |
| `OverBudgetFrameCount` | How many frames it took longer than its budget in, since the profiler was started |
| `AllocationCountPerFrame` | How many times a block, with the blocks in it, asked a heap, a pool, a stack or an allocator for [memory](01-game.md). Frame memory isn't counted, nor what other threads ask for |
| `AllocatedBytesPerFrame` | How many bytes it asked for |
| A job's `CountPerFrame` | How many times its batches finished in a frame, once for each table of entities they ran on |

- **A block that runs once in many frames averages to almost nothing.** `SlowestSeconds` is what it costs the frame it runs in.
- **A parallel system's batches run at the same time on many threads, and their times are added up.** So its job can take longer than the frame it ran in: 8 milliseconds of batches on 8 threads take about 1 millisecond of the frame.

## What it costs

The budgets are 5 nanoseconds for a block or a batch while the profiler is stopped, 50 while it records, and no garbage. With Zero C#, on a Mac with an Apple M4:

| | Nanoseconds |
|---|---|
| A block, with the profiler [left out](#leaving-it-out) | 0 |
| A block, while it's stopped | 3 |
| A block, while it records | 36 |
| A batch, with the profiler left out | 0 |
| A batch, while it's stopped | 1 |
| A batch, while it records | 33 |

A block's budget adds less than a nanosecond.

## Leaving it out

A game is built with the profiler. To leave it out, set this in the project file:

```xml
<IsEnabledProfiler>false</IsEnabledProfiler>
```

- **`Profiler.IsEnabled` is then `false`,** nothing is timed, and the in-game editor has no Performance section.
- **A game built with Zero C#,** as every published game is, then has nothing of the profiler in it.
- **What the game makes to give to the profiler stays,** such as a budget's share, unless it asks `Profiler.IsEnabled` first.

To leave it out of a published game only, give it to `dotnet publish`:

```bash
dotnet publish -p:IsEnabledProfiler=false
```
