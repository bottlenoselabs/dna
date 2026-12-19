# Jobs

`Jobs` runs work on all of the CPU's cores. A job is a struct with the data it needs and the code that uses it. `Jobs.Schedule` gives it to the workers, threads that `Game.Run` starts, and returns a `Job` to wait for:

```csharp
internal readonly struct CoolingStep : IJobBatch
{
    public ArrayFixed<float> Temperatures { get; init; }

    public ArrayFixed<float> NextTemperatures { get; init; }

    public void Execute(
        int start,
        int end)
    {
        ReadOnlySpan<float> temperatures = Temperatures.AsSpan();
        var nextTemperatures = NextTemperatures.AsSpan();
        for (var cell = start; cell < end; cell++)
        {
            nextTemperatures[cell] = temperatures[cell] * 0.99f;
        }
    }
}
```

```csharp
var coolingStep = new CoolingStep
{
    Temperatures = temperatures,
    NextTemperatures = nextTemperatures
};
var job = Jobs.ScheduleBatches(coolingStep, temperatures.Count, batchSize: 1024);
job.Wait();
```

- **`IJob`** has `Execute()`, which runs once. Schedule it with `Jobs.Schedule`.
- **`IJobBatch`** has `Execute(start, end)`, which runs one batch: the items from `start` up to `end`. `Jobs.ScheduleBatches` splits `itemCount` items into batches of `batchSize`, and the workers take them as they're free. Get the spans once at the start of a batch, as above: a loop over a span is much faster than one that looks each item up.
- **`after:`** makes a job wait for another before it starts: `Jobs.Schedule(second, after: first)`.
- **`Jobs.Combine(first, second)`** gives a job that's done when both are, so a job can wait for two: `Jobs.Schedule(third, after: Jobs.Combine(first, second))`. Combine its result again to wait for more. Combining jobs that are done gives a job that's done.
- **`job.Wait()`** returns when the job is done. While it waits, the thread runs other jobs' batches, so a game that waits still does its share. So a job mustn't wait for something that the code calling `Wait` only does after `Wait` returns: that code may be the one running it. `job.IsDone` tells without waiting.

In planetOS, the air and the climate of each step run at the same time, because neither writes what the other reads. The plants grow after both, and the next step's air and climate wait for the plants:

```csharp
for (var step = 0; step < count; step++)
{
    var airJob = air.ScheduleStep(step, climate, plants.Cover, after: plantsJob);
    var climateJob = climate.ScheduleStep(step, after: plantsJob);
    plantsJob = plants.ScheduleStep(step, climate, air, after: Jobs.Combine(airJob, climateJob));
}

plantsJob.Wait();
```

## Results

A job can give a result, such as a total, a largest value or a count. An `IJobResult<TResult>` works out one batch's result, and merges one batch's result into the job's:

```csharp
internal readonly struct CarbonCount : IJobResult<long>
{
    public ArrayFixed<int> Carbon { get; init; }

    public void Execute(
        int start,
        int end,
        out long result)
    {
        ReadOnlySpan<int> carbon = Carbon.AsSpan();
        result = 0;
        for (var cell = start; cell < end; cell++)
        {
            result += carbon[cell];
        }
    }

    public void Merge(
        ref long result,
        in long batchResult)
    {
        result += batchResult;
    }
}
```

```csharp
var carbonCount = new CarbonCount { Carbon = carbon };
var job = Jobs.ScheduleBatches<CarbonCount, long>(carbonCount, carbon.Count, batchSize: 512, after: plantsJob);
var carbonInPlants = job.TakeResult();
```

`ScheduleBatches` with a result returns a `JobResult<TResult>`. Its `Job` is what other jobs can wait for, and `TakeResult()` waits, then gives the result and frees its memory: take each job's result once. The batches' results are merged in batch order, by the thread that finishes the last batch. So a sum of floats, which depends on the order of the adding, is the same however many workers there are. planetOS measures its averages and its carbon this way at the end of each day.

## What a job holds

A job is copied when it's scheduled, so it can be a local. It's unmanaged, at most `Jobs.MaximumJobSize` bytes, and it holds its data with what points to memory, such as an [`ArrayFixed<T>`](05-collections.md). The batches of a job run at the same time, so each writes only its own items, and reads only what no batch writes. Then the results are the same however many workers there are, and a [replay](02-input.md#recording-and-replaying) plays the same on every computer.

Scheduling, waiting and taking results make no garbage. At most `Jobs.MaximumJobCount` jobs wait or run at once: when there are more, `Schedule` runs batches itself until one is done.

## How long a job took

While the [profiler](15-profiler.md#jobs-and-workers) records, it times each batch, and lists each job by its type's name, such as `ClimateCellsStep`, with how long its batches took and how many there were. It lists each worker too, with the time of the batches it ran. The [in-game editor](13-in-game-editor.md)'s Performance section shows both.

## Workers

There's a worker for each of the CPU's logical processors but one, because the game's own thread runs jobs too while it waits. `Jobs.WorkerCount` says how many. A worker with nothing to do sleeps until a job is scheduled, so it uses none of the computer's time. Waking takes a few microseconds, so while a job is waiting for one that's running, a worker keeps looking for a batch for 50 microseconds before it sleeps: a chain of short jobs, such as a frame's steps, then goes from one to the next without waiting for the workers to wake.

A worker keeps its core while it looks. It doesn't give its turn to other threads, because on a Mac a thread that does can wait 10 milliseconds for a core when another program wants one: beside two busy programs, a frame of planetOS then took 11 milliseconds, and it takes 8 now. See [CODE-11](../03-working-on-dna/02-handbook.md#code).

On a CPU with performance and efficiency cores, the workers use both, at the priority of the game's own thread. In planetOS, keeping a frame's work to the performance cores made it slower, and it took almost twice the energy: see [Workers and cores](../03-working-on-dna/05-planetos.md#workers-and-cores). The threads that only watch, for a changed file or for Ctrl+C, run at a low priority. Windows runs a thread with a lower priority only when no core has anything else to run: with every core busy, the thread that watches a folder took 5 seconds to start, and saw a changed file 5 to 10 seconds late. So on Windows it keeps the game's priority and is throttled instead: Windows runs it at a lower speed, or on an efficiency core.

`Game.Run` initializes the jobs and shuts them down. Their memory comes from the memory's jobs budget, `MemoryOptions.JobsBudget`. A test that doesn't run a game initializes them itself, after the memory, with `Jobs.Initialize()`, or `Jobs.Initialize(0)` to run every job on the thread that waits for it.
