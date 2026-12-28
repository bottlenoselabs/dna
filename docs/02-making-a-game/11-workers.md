# Workers

Workers are threads that run a world's [parallel systems](12-entities.md#systems) on all of the CPU's cores. A game splits its work into parallel systems, and the world gives their batches to the workers.

- There's a worker for each of the CPU's logical processors but one, because the game's own thread runs batches too while it waits for them.
- A worker with nothing to do sleeps until there's work. While the game's thread waits for a batch that's running, a worker keeps looking for one for 50 microseconds before it sleeps.
- A worker keeps its core while it looks. On a Mac, a thread that gives its turn away can wait 10 milliseconds for a core when another program wants one. See [CODE-11](../03-working-on-dna/02-handbook.md#code).
- On a CPU with performance and efficiency cores, the workers use both, at the priority of the game's own thread. See [Workers and cores](../03-working-on-dna/05-planetos.md#workers-and-cores).
- The [profiler](15-profiler.md#parallel-systems-and-workers) times each parallel system's batches and each worker.

## Jobs

Work that isn't on entities, such as making a map, can be a job:

```csharp
internal readonly struct FillingHeights : IJobBatch
{
    public ArrayBounded<float> Heights { get; init; }

    public void Execute(
        int start,
        int end)
    {
        for (var i = start; i < end; i++)
        {
            Heights[i] = Maths.Sin(i * 0.1f);
        }
    }
}
```

```csharp
var job = new FillingHeights { Heights = heights };
var filling = Jobs.ScheduleBatches(job, heights.Count, 256, default, JobPriority.NextFrame);

filling.Wait();
```

- **`Schedule`** runs an `IJob` once, and **`ScheduleBatches`** splits an `IJobBatch`'s items into batches. Both can start after another job, and `Jobs.Combine` makes one job of two.
- **`Wait`** returns when the job is done. A job can wait too: with Zero C#, its worker runs other jobs meanwhile, and the job may go on on another thread.
- **A priority says when the work is needed:** `CurrentFrame`, the default, `NextFrame` or `AnyFrame`. The most urgent batch runs first. A batch that runs isn't interrupted, so split long work into short ones. What a job starts after, or waits for, is at least as urgent as the job.
- **A signal is for what isn't a job,** such as something that the game loop finds out later. Make it with `Jobs.CreateSignal`, wait for its `Job`, and call `Send` from any thread. The game can't end while a job waits for a signal that isn't sent.
- **A job doesn't use a world's entities.** That's what [systems](12-entities.md#systems) are for.
- **When the game ends,** jobs that have started are finished, and the others don't run.
- **`GameOptions.Jobs`** says how many workers there are, and at most how many fibers, `MaximumFiberCount`. Each worker uses a fiber, and so does each job that waits. With Zero C#, a game that needs more stops, and its log says so.

`Game.Run` starts the workers and stops them. Their memory, except their stacks, comes from the memory's jobs budget, `MemoryOptions.JobsBudget`.
