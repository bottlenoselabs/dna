# Workers

Workers are threads that run a world's [parallel systems](12-entities.md#systems) on all of the CPU's cores. A game doesn't use them itself: it splits its work into parallel systems, and the world gives their batches to the workers.

- There's a worker for each of the CPU's logical processors but one, because the game's own thread runs batches too while it waits for them.
- A worker with nothing to do sleeps until there's work. While the game's thread waits for a batch that's running, a worker keeps looking for one for 50 microseconds before it sleeps.
- A worker keeps its core while it looks. On a Mac, a thread that gives its turn away can wait 10 milliseconds for a core when another program wants one. See [CODE-11](../03-working-on-dna/02-handbook.md#code).
- On a CPU with performance and efficiency cores, the workers use both, at the priority of the game's own thread. See [Workers and cores](../03-working-on-dna/05-planetos.md#workers-and-cores).
- The [profiler](15-profiler.md#parallel-systems-and-workers) times each parallel system's batches and each worker.

`Game.Run` starts the workers and stops them. Their memory, except their stacks, comes from the memory's jobs budget, `MemoryOptions.JobsBudget`.
