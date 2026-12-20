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
- **`IJobBatch`** has `Execute(start, end)`, which runs one batch: the items from `start` up to `end`. `Jobs.ScheduleBatches` splits `itemCount` items into batches of `batchSize`. Get the spans once at the start of a batch, as above: a loop over a span is much faster than one that looks each item up.
- **`after:`** makes a job wait for another before it starts: `Jobs.Schedule(second, after: first)`.
- **`Jobs.Combine(first, second)`** gives a job that's done when both are, so a job can wait for two: `Jobs.Schedule(third, after: Jobs.Combine(first, second))`. Combine its result again to wait for more.
- **`job.Wait()`** returns when the job is done. While it waits, the thread runs other jobs' batches. So a job mustn't wait for something that the code calling `Wait` only does after `Wait` returns: that code may be the one running it.
- **`job.IsDone`** tells without waiting.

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
var job = Jobs.ScheduleBatches<CarbonCount, long>(carbonCount, carbon.Count, batchSize: 512);
var carbonInPlants = job.TakeResult();
```

- `ScheduleBatches` with a result returns a `JobResult<TResult>`. Its `Job` is what other jobs can wait for.
- `TakeResult()` waits, then gives the result and frees its memory. Take each job's result once.
- The batches' results are merged in batch order. So a sum of floats, which depends on the order of the adding, is the same however many workers there are.

## What a job holds

- A job is copied when it's scheduled, so it can be a local.
- It's unmanaged, and at most `Jobs.MaximumJobSize` bytes. It holds its data with what points to memory, such as an [`ArrayFixed<T>`](05-collections.md).
- The batches of a job run at the same time, so each writes only its own items, and reads only what no batch writes. Then the results are the same however many workers there are, and a [replay](02-input.md#recording-and-replaying) plays the same on every computer.
- At most `Jobs.MaximumJobCount` jobs wait or run at once. When there are more, `Schedule` runs batches itself until one is done.

## Workers

- There's a worker for each of the CPU's logical processors but one, because the game's own thread runs jobs too while it waits. `Jobs.WorkerCount` says how many.
- A worker with nothing to do sleeps until a job is scheduled. While a job is waiting for one that's running, a worker keeps looking for a batch for 50 microseconds before it sleeps.
- A worker keeps its core while it looks. On a Mac, a thread that gives its turn away can wait 10 milliseconds for a core when another program wants one. See [CODE-11](../03-working-on-dna/02-handbook.md#code).
- On a CPU with performance and efficiency cores, the workers use both, at the priority of the game's own thread. See [Workers and cores](../03-working-on-dna/05-planetos.md#workers-and-cores).
- The [profiler](15-profiler.md#jobs-and-workers) times each job and each worker.

`Game.Run` initializes the jobs and shuts them down. Their memory comes from the memory's jobs budget, `MemoryOptions.JobsBudget`. A test that doesn't run a game initializes them itself, after the memory, with `Jobs.Initialize()`, or `Jobs.Initialize(0)` to run every job on the thread that waits for it.
