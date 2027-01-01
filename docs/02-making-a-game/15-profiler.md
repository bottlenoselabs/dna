# Profiler

`Profiler` shows where a frame's time goes. It times each frame, the blocks of code in it that the game names, and the batches of its [parallel systems](12-entities.md#systems) on the [workers](11-workers.md). It counts the frames in which one took longer than its [budget](#budgets).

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
- **DNA times its own.** `App.BeginFrame` and `App.EndFrame` are blocks, and so are a [world](12-entities.md#systems), each of its phases and each of its systems, by their names.
- **`GPU` is how long the GPU took for a frame,** from when it began to when it was done. It draws one frame while the game makes the next, so its time isn't a part of `Frame`'s. There's none in a browser, or with a Vulkan driver that doesn't have `VK_EXT_calibrated_timestamps`.
- **`Draw job` is how long a [draw job](01-game.md#drawing-beside-the-next-update) took,** until the jobs that it started were done. It usually runs beside the next frame's update, so its budget isn't a part of `Frame`'s. All of a game's draw jobs are in this block, with the first budget that one of them has.
- **Only the thread that runs the frames is timed.** On another thread, and in a [job](11-workers.md#jobs), `Begin` and `End` do nothing.
- **There's room for 256 blocks, nested 32 deep.** Past either, a block isn't timed, its time counts as that of the block it's in, and the profiler logs a warning the first time.

## Parallel systems and workers

While the profiler records, each batch of a [parallel system](12-entities.md#systems) is timed, on the [worker](11-workers.md) that runs it. There's nothing to add to the game's code:

- **The batches are listed by their system's name,** such as `CellsStep`.
- **There's room for 64 names.** Past that, the batches are listed with the `Other jobs`, and the profiler logs a warning the first time.

## Budgets

A game declares how long a frame should take, in its options. That's all of the frame, 100%:

```csharp
var appOptions = new AppOptions
{
    Id = "my-studio.my-game"u8,
    FrameTimeBudget = TimeSpan.FromSeconds(1.0 / 60)
};
```

A budget is the share of that frame that a block may take, however deep it is. It's given when the block begins:

```csharp
Profiler.Begin("Image"u8, budgetShare: 0.02f);
```

A system states its own, as a property of the struct, and so does a draw job:

```csharp
public static float BudgetShare => 0.05f;
```

- **A share is from 0 to 1,** so `0.05f` is 5% of the frame. One outside that is a [failed check](07-logging.md#checks).
- **The budgets in a block add up to its own at most,** and those in `Frame` to all of it, without the draw job's. The profiler logs a warning if they don't. A block without a budget is passed through: what's in it counts in the budgeted block around it.
- **A block keeps the budget that it's first begun with,** until the profiler is started again.
- **The profiler counts the frames in which a block took more than its share.**
- **A budget is the time from a block's beginning to its end.** A parallel system's batches run on several cores in that time. How many it kept busy is its cores, and they don't count against its budget.
- **On a slower computer, the game declares a longer frame,** and each budget grows with it.
- **A game that declares no `FrameTimeBudget` has no budgets checked.**
- **The count starts again** when the profiler is started again.

### Hard budgets

Budgets are soft: going over one is counted, not stopped. A run made to check them, such as a replay of a recording, makes them hard with `--hard-budgets` or `AppAutomationOptions.AreBudgetsHard`:

```bash
./MyGame --no-window --replay-input recording.txt --hard-budgets
```

- **The profiler records from the first frame.**
- **When the game ends, each block's share is averaged over the frames it ran in,** so a frame that's slow now and then doesn't count.
- **The profiler logs each block's share** beside its budget.
- **A block over its budget fails the run.** It's logged as an error, and the game exits with an error.
- **A share depends on what the game does,** so a hard budget is checked against the same recording each time.

## Starting and stopping

The profiler times nothing until it's started:

```csharp
Profiler.Start();
Profiler.Stop();
```

Both wait for the next `App.BeginFrame`, and `Profiler.IsRecording` says whether this frame is timed. Stopping it keeps what it timed, and starting it again forgets that.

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

A block's field that ends with `PerFrame` is an average over the frames it ran in, of the last 30. A job's or a worker's is over all 30. The others that need a word:

| Field | What it is |
|---|---|
| `Depth` | How many blocks a block is in: 0 for `Frame` |
| `RanFrameCount` | How many of the last 30 frames a block ran in |
| `SlowestSeconds` | The longest it took in one frame, of the last 240 |
| `Share` | How much of the frame it took |
| `BudgetShare` | Its [budget](#budgets), or 0 if it has none |
| `BudgetSeconds` | Its budget in seconds. For `Frame`, the time that the game declared |
| `GivenBudgetShare` | The budgets in it, added up |
| `OverBudgetFrameCount` | How many frames it took longer than its budget in, since the profiler was started |
| `Cores` | For a parallel system, how many cores its batches kept busy: their time on every thread over its own |
| `AllocationCountPerFrame` | How many times a block, with the blocks in it, asked a heap, a pool or an allocator for [memory](01-game.md). What other threads ask for isn't counted |
| `AllocatedBytesPerFrame` | How many bytes it asked for |
| A job's `CountPerFrame` | How many times its batches finished in a frame, once for each table of entities they ran on |

- **A parallel system's batches run at the same time on many threads, and their times are added up.** So its job can take longer than the frame it ran in: 8 milliseconds of batches on 8 threads take about 1 millisecond of the frame.

## Time history

`DevUi` shows one of the last frames over the running game, with what each thread did in it:

```csharp
App.UpdateClock(ref clock);
clock.Advance(frame.ElapsedTime);

DevUi.Show(Ui.FreeArea);
```

`DevUi.Show` goes with the game's [Ui](10-ui.md), outside any window or menu. It's drawn over all of it, the game's own menus too.

- **The `` ` `` key opens the debug menu,** and so do a gamepad's two sticks when they're pressed together. Choose Profile, then Time history. The same key or sticks close what's open. The key doesn't open it while the player types in a text field.
- **All of it works with a gamepad too.** The hints at the bottom name its buttons while it's used.
- **The profiler records while the time history is open or the profile trap is on.** The open time history has the keyboard, the mouse and the gamepads until you press Esc.
- **P pauses the game's [clock](03-time.md),** in the menu and in what it opens, and P again resumes it. When they're closed, a game that they paused resumes.
- **The first rows are the frame's stages:** Input, Update, Draw and GPU. An outline is a wait, for the GPU or for the screen.
- **What a player presses while Input is open is in this frame.** It's open from one update's start to the next one's.
- **Next is the game's thread:** its blocks, each under the block it's in, and the batches it ran.
- **Then come the workers,** each with its batches.
- **On the right is a share of the frame:** how long its update, its drawing or the GPU took, or how long a worker was busy.
- **Faded blocks are of the frames around it.**
- **The colors behind them are the frame rate:** green is within 60 frames a second, blue is within 30, and red is too slow. A white line is where the frame ended.
- **It changes to the newest frame that the GPU is done with about four times a second,** until you select a block, choose a frame or pause the game.
- **`[` and `]` show the previous and the next frame,** and S the slowest one. The time history keeps that frame until you press Esc.
- **A click or the arrow keys select a block or a stage:** left and right in its row, up and down in another one. The time history keeps its frame, and says what the block is, how long it took and which blocks it's in.
- **Enter grays out the blocks with other names** than the selected one, on all threads. Enter again shows them all.
- **Z zooms:** the whole frame, the frame against 30 frames a second, and the selected block close up.
- **A batch is in the frame that it ends in.** One that waited and went on on another worker isn't shown.
- **The profile trap finds a slow frame for you.** Set it under Profile to below 60 or 30 frames a second, and close the menu.
  - The first frame that's slower pauses the game and opens the time history on it. P resumes the game until the next one.
  - Waiting for the screen doesn't count.
  - While the trap is on, the `` ` `` key closes the time history and shows the trap's row, where you can switch it off.
  - It catches nothing while the game records or replays its input.

A block's color is its kind of work. The game says which blocks are of which kind, each time after `Ui.Initialize`:

```csharp
DevUi.SetBlockKind("WindStep"u8, "Wind"u8);
DevUi.SetBlockKind("AirFlowStep"u8, "Wind"u8);
```

A system's block has the system's name. There are up to 16 kinds, and the first six that the game names are the easiest to tell apart. All other blocks are gray.

## What it costs

The budgets are 5 nanoseconds for a block or a batch while the profiler is stopped, 50 while it records, and no garbage. With Zero C#, on a Mac with an Apple M4:

| | Nanoseconds |
|---|---|
| A block, with the profiler [left out](#leaving-it-out) | 0 |
| A block, while it's stopped | 3 |
| A block, while it records | 39 |
| A batch, with the profiler left out | 0 |
| A batch, while it's stopped | 1 |
| A batch, while it records | 33 |

A block's budget adds less than a nanosecond.

## Leaving it out

A game for Windows, macOS or Linux is built with the profiler, and one for a browser without it. To leave it out of all of them, set this in the project file. With `true`, a browser gets it too:

```xml
<IsEnabledProfiler>false</IsEnabledProfiler>
```

- **`Profiler.IsEnabled` is then `false`,** nothing is timed, and the [time history](#time-history) doesn't open.
- **A game built with Zero C#,** as every published game is, then has nothing of the profiler in it.
- **What the game makes to give to the profiler stays,** such as a budget's share, unless it asks `Profiler.IsEnabled` first.

To leave it out of a published game only, give it to `dotnet publish`:

```bash
dotnet publish -p:IsEnabledProfiler=false
```
