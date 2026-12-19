# Profiler

`Profiler` times each frame, the blocks of code in it that the game names, and its [jobs](11-jobs.md) and their workers, to show where a frame's time goes, and counts the frames in which one took longer than its [goal](#goals). The [in-game editor](13-in-game-editor.md)'s Performance section shows what it timed.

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
- **Only the thread that runs the frames is timed.** On another thread, such as in a [job](11-jobs.md), `Begin` and `End` do nothing. A job's batches are timed [by themselves](#jobs-and-workers).
- **There's room for 256 blocks, nested 32 deep.** Past either, a block isn't timed, and its time counts as that of the block it's in. The profiler logs a warning the first time it has no room for a block.

## Jobs and workers

While the profiler records, each batch of a [job](11-jobs.md) is timed, on the thread that runs it. There's nothing to add to the game's code:

- **A job is listed by its type's name,** such as `PlantsStep`. DNA Framework's source generator finds the types that a game schedules, from its calls to `Jobs.Schedule`, `Jobs.ScheduleBatches` and `World.Schedule`, and registers their names before the game starts. A [job on entities](12-entities.md#jobs-on-entities) is listed by its own type's name.
- **A type that the generator doesn't see is listed with the `Other jobs`:** one scheduled only through a type parameter, or one that only the type it's in can see. The game can name such a type itself, with `JobTypes.Register<TJob>("Name"u8)`.
- **A job that waits for another** isn't timed for the other's batches that its thread runs while it waits. They're the other job's.
- **A worker's time is that of the batches it ran.** The game's thread runs batches too, while it waits for a job.
- **There's room for 64 jobs with different names.** Past that, a job is listed with the `Other jobs`, and the profiler logs a warning the first time.

## Goals

A game says how long a block or a job may take in one frame, and the profiler counts the frames in which it took longer:

```csharp
Profiler.SetGoal("Hunting"u8, TimeSpan.FromMilliseconds(0.8));
Profiler.SetJobGoal("AirStep"u8, TimeSpan.FromMilliseconds(40));
```

- **A block's goal is for every block with that name,** DNA's own too: a world, a phase or a system by its name.
- **A job's goal is for its batches' time in a frame,** added up over the threads that ran them, and over each time it ran in the frame. It's how much of the computer the job may use, not how long the frame waits for it.
- **Set goals on the game's thread,** such as before the first frame. A goal that's set before its block first runs is kept until then.
- **The count starts again** when the profiler is started again, and when the goal is set again. The goals themselves stay.
- **`TimeSpan.Zero` takes a goal away.**
- **There's room for 64 goals for blocks, and 64 for jobs.** Past that, a goal isn't kept, and the profiler logs a warning.
- **`Frame` has the whole frame's time, with its wait for the display.** With a window, a frame is as long as the display's, so a goal says more on the game's own blocks, such as its steps.

planetOS's goals are on [its page](../03-working-on-dna/05-planetos.md#performance-goals).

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
ReadOnlySpan<ProfilerJob> jobs = Profiler.Jobs;
ReadOnlySpan<ProfilerWorker> workers = Profiler.Workers;
long timedFrameCount = Profiler.TimedFrameCount;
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
| `GoalSeconds` | Its [goal](#goals), or 0 if it has none |
| `OverGoalFrameCount` | How many frames it took longer than its goal in, since the profiler was started |

A block that runs once in many frames, such as the planet's world in planetOS, which progresses once a day, averages to almost nothing. `SlowestSeconds` is what it costs the frame it runs in.

- **`Jobs`** is the jobs that finished in the last 240 frames, in the order they first finished, with `Other jobs` last. A job is counted in the frame it finishes in. Like `Blocks`, it's written again every 30 frames.

| Of a `ProfilerJob` | What it is |
|---|---|
| `Name` | Its type's name |
| `CountPerFrame` | How many times it finished in a frame, on average over 30 frames. A job on entities counts once for each table of entities it ran on |
| `BatchCountPerFrame` | How many batches it ran in a frame, on average over 30 frames |
| `SecondsPerFrame` | How long its batches took in a frame, on average over 30 frames |
| `SlowestSeconds` | The longest its batches took in one frame, of the last 240 |
| `GoalSeconds` | Its [goal](#goals), or 0 if it has none |
| `OverGoalFrameCount` | How many frames its batches took longer than its goal in, since the profiler was started |

A job's batches run at the same time on many threads, and their times are added up. So a job can take longer than the frame it ran in: 8 milliseconds of batches on 8 threads take about 1 millisecond of the frame.

- **`Workers`** is the threads that run batches, written again every 30 frames. The first is the threads that run batches while they wait for a job: the game's thread, and the game's other threads if it has any. Then come the jobs' workers, `Jobs.WorkerCount` of them.

| Of a `ProfilerWorker` | What it is |
|---|---|
| `BatchCountPerFrame` | How many batches it ran in a frame, on average over 30 frames |
| `SecondsPerFrame` | How long its batches took in a frame, on average over 30 frames |

The workers' times add up to the jobs'.

- **`TimedFrameCount`** is how many frames the profiler has timed since it was started, to compare an `OverGoalFrameCount` with.

## What it costs

The goals are 5 nanoseconds for a block or a job's batch while the profiler is stopped, 50 while it records, and no garbage. With Zero C#, on a Mac with an Apple M4:

| | Nanoseconds |
|---|---|
| A block, with the profiler [left out](#leaving-it-out) | 0 |
| A block, while it's stopped | 3 |
| A block, while it records | 36 |
| A frame of planetOS's 16 blocks, while it records | 620 |
| A batch, with the profiler left out | 0 |
| A batch, while it's stopped | 1 |
| A batch, while it records | 33 |

Most of a block's or a batch's time is reading the clock twice. A block also costs about 1 nanosecond for each block that first ran before it in the same block, because the profiler finds a block by its name. A batch costs more, up to 90 nanoseconds, when every thread finishes very short batches of one job at once. A goal adds nothing to a block or a batch: it's compared once a frame. The profiler keeps 82 KB, which isn't in the game's [memory](01-game.md) or its budgets.

## Leaving it out

A game is built with the profiler. To leave it out, set this in the project file:

```xml
<IsEnabledProfiler>false</IsEnabledProfiler>
```

Then `Profiler.IsEnabled` is `false`, nothing is timed, and the in-game editor has no Performance section. A game built with Zero C#, as every published game is, then has nothing of the profiler: not its code, not the calls to `Begin` and `End`, not the blocks' and the jobs' names, not the goals, and not its 82 KB. That's about 11 KB less in the executable, and 8 KB in the editor's library. What the game makes to give to the profiler stays, such as each goal's `TimeSpan`, unless it asks `Profiler.IsEnabled` first, as planetOS's `Goals.cs` does. A game built with .NET keeps the calls, and each returns at once.

To leave it out of a published game only, give it to `dotnet publish`:

```bash
dotnet publish -p:IsEnabledProfiler=false
```
