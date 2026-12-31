// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Jobs
{
    public const int MaximumJobCount = 1024;
    public const int MaximumJobSize = 256;
    public const int MaximumWorkerThreadCount = 63;
    public const int MaximumUnsentSignalCount = 256;

    private const int MaximumDependencyCount = 2;
    private const int MaximumWakesAfterFinishing = 8;

    private static JobsState* _state;

    public static bool IsInitialized => State.Allocator.IsAlive;

    public static int WorkerThreadCount => IsInitialized ? State.Workers.Count : 0;

    public static int DefaultWorkerThreadCount => Math.Clamp(Environment.ProcessorCount - 1, 0, MaximumWorkerThreadCount);

    internal static int StartedWorkerThreadCount => IsInitialized ? Volatile.Read(ref State.StartedWorkerThreadCount) : 0;

    internal static int SleepingWorkerThreadCount => IsInitialized ? Volatile.Read(ref State.SleepingCount) : 0;

    internal static bool IsDrawing => IsInitialized && !State.Drawing.IsDone;

    internal static FrameStage CurrentStage
    {
        get => GetCurrentFiber().Stage;
        set => GetCurrentFiber().Stage = value;
    }

    private static ref JobsState State
    {
        get
        {
            unsafe
            {
                if (_state == null)
                {
                    _state = Memory.GetSharedState<JobsState>("Jobs"u8, out _);
                }

                return ref *_state;
            }
        }
    }

    public static Result Initialize(in JobsOptions options)
    {
        if (IsInitialized)
        {
            Checks.Fail("The jobs are already initialized: shut them down before initializing them again."u8);
            return Result.Success;
        }

        if (!Memory.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the memory before the jobs."u8);
        }

        var workerThreadCount = options.WorkerThreadCount ?? DefaultWorkerThreadCount;
        if (workerThreadCount is < 0 or > MaximumWorkerThreadCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "The jobs can have from 0 to {0} workers, and {1} were asked for."u8, MaximumWorkerThreadCount, workerThreadCount);
        }

        var smallestFiberCount = workerThreadCount + FibersBesidesWorkers;
        if (options.MaximumFiberCount < smallestFiberCount || options.MaximumFiberCount > MaximumFiberCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "With {0} workers, the jobs can have from {1} to {2} fibers, and {3} were asked for."u8, workerThreadCount, smallestFiberCount, MaximumFiberCount, options.MaximumFiberCount);
        }

        ref var state = ref State;
        state.MaximumFiberCount = options.MaximumFiberCount;
        state.Allocator = Memory.CreateAllocator(Memory.JobsBudget, "Jobs"u8);
        state.SlotsBlock = state.Allocator.Allocate<JobSlot>(MaximumJobCount);
        state.DataBlock = state.Allocator.Allocate(MaximumJobCount * MaximumJobSize);
        state.LinksBlock = state.Allocator.Allocate<JobLink>(MaximumJobCount * MaximumDependencyCount);
        state.Workers = ArrayBounded.Create<Thread>(state.Allocator, Math.Max(workerThreadCount, 1));
        var hasFibers = CreateFibers(ref state);
        if (state.SlotsBlock.IsEmpty || state.DataBlock.IsEmpty || state.LinksBlock.IsEmpty || !state.Workers.IsAlive || !hasFibers)
        {
            Shutdown();
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the jobs."u8);
        }

        state.SlotsBlock.Bytes.Clear();
        var slots = state.SlotsBlock.AsSpan<JobSlot>();
        for (var i = 0; i < slots.Length; i++)
        {
            slots[i].FirstLink = -1;
            slots[i].NextFree = i + 1 < slots.Length ? i + 1 : -1;
        }

        var links = state.LinksBlock.AsSpan<JobLink>();
        for (var i = 0; i < links.Length; i++)
        {
            links[i].Next = i + 1 < links.Length ? i + 1 : -1;
        }

        state.Queues = default;
        state.FirstFree = 0;
        state.FirstFreeLink = 0;
        for (var i = 0; i < workerThreadCount; i++)
        {
            Result<Thread> worker;
            unsafe
            {
                worker = Thread.Start(&RunWorker, ThreadWork.Frame);
            }

            if (worker.IsError)
            {
                Shutdown();
                return worker.Error;
            }

            _ = state.Workers.Add(worker.Value);
        }

        Profiler.SetWorkerCount(workerThreadCount);
        return Result.Success;
    }

    public static void Shutdown()
    {
        ref var state = ref State;
        if (state.Workers.IsAlive)
        {
            state.Lock.Enter();
            Volatile.Write(ref state.IsStopping, 1);
            var unsentSignalCount = state.UnsentSignalCount;
            state.Lock.Exit();
            if (unsentSignalCount > 0)
            {
                Log.Warning("The jobs shut down with {0} signals that weren't sent, and wait for each one that a job waits for."u8, unsentSignalCount);
            }

            _ = Interlocked.Increment(ref state.Signal);
            unsafe
            {
                ThreadSignal.WakeAll((int*)Unsafe.AsPointer(ref state.Signal));
            }

            foreach (ref readonly var worker in state.Workers)
            {
                worker.Join();
            }

            if (state.SuspendedFiberCount > 0)
            {
                RunUntilStopped();
            }
        }

        Profiler.SetWorkerCount(0);
        state.Lock.Enter();
        state.Workers.Destroy();
        DestroyFibers(ref state);
        state.Allocator.Free(state.LinksBlock);
        state.Allocator.Free(state.DataBlock);
        state.Allocator.Free(state.SlotsBlock);
        state.Allocator.Destroy();
        state = new JobsState { Lock = state.Lock };
        state.Lock.Exit();
    }

    public static Job Schedule<TJob>(
        in TJob job,
        Job after = default)
        where TJob : unmanaged, IJob
    {
        unsafe
        {
            return Add(job, JobTypeName<TJob>.Value, &RunJob<TJob>, 1, 1, after);
        }
    }

    public static Job ScheduleBatches<TJob>(
        in TJob job,
        int itemCount,
        int batchSize,
        Job after = default)
        where TJob : unmanaged, IJobBatch
    {
        return ScheduleBatches(job, JobTypeName<TJob>.Value, itemCount, batchSize, after);
    }

    public static Job Combine(
        Job first,
        Job second)
    {
        if (!IsInitialized)
        {
            Checks.Fail("Jobs were combined before the jobs were initialized."u8);
            return default;
        }

        ref var state = ref State;
        EnterWithFreeSlot();
        var isFirstDone = first.IsDone;
        var isSecondDone = second.IsDone;
        if (isFirstDone && isSecondDone)
        {
            state.Lock.Exit();
            return default;
        }

        var index = TakeEmptySlot();
        ref var slot = ref GetSlot(index);
        var firstStage = isFirstDone ? FrameStage.Draw : GetSlot(first.Slot - 1).Stage;
        var secondStage = isSecondDone ? FrameStage.Draw : GetSlot(second.Slot - 1).Stage;
        ChangeStage(ref state, ref slot, firstStage < secondStage ? firstStage : secondStage);
        if (!isFirstDone)
        {
            Link(first.Slot - 1, index);
        }

        if (!isSecondDone)
        {
            Link(second.Slot - 1, index);
        }

        _ = Interlocked.Increment(ref state.WaitingJobCount);
        var generation = slot.Generation;
        state.Lock.Exit();
        return new Job(index + 1, generation);
    }

    public static JobSignal CreateSignal()
    {
        if (!IsInitialized)
        {
            Checks.Fail("A signal was created before the jobs were initialized."u8);
            return default;
        }

        ref var state = ref State;
        EnterWithFreeSlot();
        if (state.UnsentSignalCount == MaximumUnsentSignalCount)
        {
            state.Lock.Exit();
            Checks.Fail("At most {0} signals can wait to be sent, and one more was created."u8, MaximumUnsentSignalCount);
            return default;
        }

        state.UnsentSignalCount++;
        var index = TakeEmptySlot();
        ref var slot = ref GetSlot(index);
        slot.UnfinishedDependencyCount = 1;
        ChangeStage(ref state, ref slot, FrameStage.None);
        var generation = slot.Generation;
        state.Lock.Exit();
        return new JobSignal(new Job(index + 1, generation));
    }

    internal static void Send(Job job)
    {
        ref var state = ref State;
        state.Lock.Enter();
        if (job.IsDone)
        {
            state.Lock.Exit();
            return;
        }

        state.UnsentSignalCount--;
        GetSlot(job.Slot - 1).UnfinishedDependencyCount = 0;
        FinishAndExit(job.Slot - 1);
    }

    internal static Result Initialize(int workerThreadCount)
    {
        var options = new JobsOptions { WorkerThreadCount = workerThreadCount };
        return Initialize(options);
    }

    internal static Job ScheduleBatches<TJob>(
        in TJob job,
        in StringInline name,
        int itemCount,
        int batchSize,
        Job after)
        where TJob : unmanaged, IJobBatch
    {
        if (itemCount < 0 || batchSize <= 0)
        {
            Checks.Fail("A job for {0} items was scheduled in batches of {1}: neither can be less than 0, and batches need at least 1 item."u8, itemCount, batchSize);
            return default;
        }

        unsafe
        {
            return Add(job, name, &RunBatch<TJob>, itemCount, batchSize, after);
        }
    }

    internal static void EnterStage(FrameStage stage)
    {
        if (CurrentStage != FrameStage.None)
        {
            WaitForStage(CurrentStage, 0);
        }

        CurrentStage = stage;
    }

    internal static void ScheduleDraw<TJob>(
        in TJob job,
        in StringInline name)
        where TJob : unmanaged, IJob
    {
        WaitForDraw();
        var stageBefore = CurrentStage;
        CurrentStage = FrameStage.Draw;
        unsafe
        {
            State.Drawing = Add(job, name, &RunJob<TJob>, 1, 1, default);
        }

        CurrentStage = stageBefore;
        if (WorkerThreadCount == 0)
        {
            WaitForDraw();
        }
    }

    internal static void WaitForDraw()
    {
        if (IsInitialized && !GetCurrentFiber().IsInJob)
        {
            State.Drawing.Wait();
        }
    }

    internal static void WaitForTheDrawsJobs()
    {
        WaitForStage(FrameStage.Draw, 1);
    }

    internal static bool IsDone(
        int slot,
        int generation)
    {
        return slot == 0 || !IsInitialized || Volatile.Read(ref GetSlot(slot - 1).Generation) != generation;
    }

    internal static void Wait(
        int slot,
        int generation)
    {
        var job = new Job(slot, generation);
        if (job.IsDone || TryWaitOnFiber(job))
        {
            return;
        }

        var backOff = default(ThreadBackOff);
        while (true)
        {
            var stages = GetStagesWhileWaiting(job);
            var signal = Volatile.Read(ref GetSlot(slot - 1).Signal);
            if (job.IsDone)
            {
                return;
            }

            if (TryRunBatchOnTop(stages) || TryPutBackForFiber(stages))
            {
                backOff = default;
            }
            else
            {
                WaitForWork(
                    ref backOff,
                    job,
                    signal,
                    stages);
            }
        }
    }

    private static void WaitForStage(
        FrameStage stage,
        int runningCount)
    {
        ref var state = ref State;
        ref var queue = ref state.Queues[(int)stage];
        state.Lock.Enter();
        var isDone = queue.UnfinishedCount == runningCount;
        state.Lock.Exit();
        if (isDone)
        {
            return;
        }

        EnterWithFreeSlot();
        if (queue.UnfinishedCount == runningCount)
        {
            state.Lock.Exit();
            return;
        }

        var index = TakeEmptySlot();
        GetSlot(index).UnfinishedDependencyCount = 1;
        queue.EndSlot = index + 1;
        queue.EndCount = runningCount + 1;
        var end = new Job(index + 1, GetSlot(index).Generation);
        state.Lock.Exit();
        end.Wait();
    }

    private static Job Add<TJob>(
        in TJob job,
        in StringInline name,
        delegate*<nint, int, int, void> function,
        int itemCount,
        int batchSize,
        Job after)
        where TJob : unmanaged
    {
        if (!IsInitialized)
        {
            Checks.Fail("A job was scheduled before the jobs were initialized."u8);
            return default;
        }

        if (sizeof(TJob) > MaximumJobSize)
        {
            Checks.Fail("A job of {0} bytes was scheduled, and jobs can have at most {1}."u8, sizeof(TJob), MaximumJobSize);
            return default;
        }

        var batchCount = (int)Math.Max(((long)itemCount + batchSize - 1) / batchSize, 1);
        ref var state = ref State;
        EnterWithFreeSlot();
        var index = TakeFreeSlot();
        ref var slot = ref GetSlot(index);
        unsafe
        {
            var data = state.DataBlock.Address + ((nint)index * MaximumJobSize);
            *(TJob*)data = job;
            slot.Data = (nint)data;
        }

        slot.Function = function;
        slot.Name = name;
        slot.Ticks = 0;
        slot.ItemCount = itemCount;
        slot.BatchSize = batchSize;
        slot.BatchCount = batchCount;
        slot.NextBatch = 0;
        slot.UnfinishedBatchCount = slot.BatchCount;
        slot.UnfinishedDependencyCount = 0;
        var generation = slot.Generation;
        var isReady = after.IsDone;
        if (isReady)
        {
            AddReadyJob(ref state, index);
        }
        else
        {
            Link(after.Slot - 1, index);
            _ = Interlocked.Increment(ref state.WaitingJobCount);
        }

        state.Lock.Exit();
        if (isReady)
        {
            WakeThreads(batchCount);
        }

        return new Job(index + 1, generation);
    }

    private static void AddReadyJob(
        ref JobsState state,
        int index)
    {
        ref var queue = ref state.Queues[(int)GetSlot(index).Stage];
        _ = queue.Jobs.Enqueue(index);
        Volatile.Write(ref queue.ReadyCount, queue.ReadyCount + 1);
    }

    private static bool HasWork(JobStages stages)
    {
        ref var state = ref State;
        for (var stage = stages.MostUrgent; stage >= stages.LeastUrgent; stage--)
        {
            if (Volatile.Read(ref state.Queues[(int)stage].ReadyCount) != 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryRunWork(JobStages stages)
    {
        for (var stage = stages.MostUrgent; stage >= stages.LeastUrgent; stage--)
        {
            if (TryResumeFiber(stage, default) || TryRunBatches(stage))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryRunBatchOnTop(JobStages stages)
    {
        for (var stage = stages.MostUrgent; stage >= stages.LeastUrgent; stage--)
        {
            if (TryRunBatch(stage))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryPutBackForFiber(JobStages stages)
    {
        for (var stage = stages.MostUrgent; stage >= stages.LeastUrgent; stage--)
        {
            if (TryResumeFiber(stage, Job.Done))
            {
                return true;
            }
        }

        return false;
    }

    private static JobStages GetStagesWhileWaiting(Job job)
    {
        var isOnlyHelping = job.Slot != 0 && State.Workers.Count > 0 && GetThread().WorkerNumber == 0;
        if (!isOnlyHelping)
        {
            return JobStages.All;
        }

        var stage = GetSlot(job.Slot - 1).Stage;
        return new JobStages
        {
            LeastUrgent = stage,
            MostUrgent = stage
        };
    }

    private static bool TryRunBatch(FrameStage stage)
    {
        var index = TakeBatch(stage, out var batch);
        if (index < 0)
        {
            return false;
        }

        RunBatch(index, batch);
        FinishBatch(index);
        return true;
    }

    private static bool TryRunBatches(FrameStage stage)
    {
        var index = TakeBatch(stage, out var batch);
        if (index < 0)
        {
            return false;
        }

        while (batch >= 0)
        {
            RunBatch(index, batch);
            batch = CanStayWithJob(stage) ? TakeNextBatch(index) : -1;
            FinishBatch(index);
        }

        return true;
    }

    private static int TakeBatch(
        FrameStage stage,
        out int batch)
    {
        batch = -1;
        ref var state = ref State;
        ref var queue = ref state.Queues[(int)stage];
        if (Volatile.Read(ref queue.ReadyCount) == 0)
        {
            return -1;
        }

        var index = -1;
        state.Lock.Enter();
        while (batch < 0 && !queue.Jobs.IsEmpty)
        {
            index = queue.Jobs.Peek();
            batch = TakeBatchOf(ref GetSlot(index), out var isLast);
            if (batch < 0 || isLast)
            {
                RemoveFirstReadyJob(ref queue);
            }
        }

        state.Lock.Exit();
        return batch < 0 ? -1 : index;
    }

    private static int TakeNextBatch(int index)
    {
        ref var state = ref State;
        ref var slot = ref GetSlot(index);
        var batch = TakeBatchOf(ref slot, out var isLast);
        if (isLast)
        {
            ref var queue = ref state.Queues[(int)slot.Stage];
            state.Lock.Enter();
            if (!queue.Jobs.IsEmpty && queue.Jobs.Peek() == index)
            {
                RemoveFirstReadyJob(ref queue);
            }

            state.Lock.Exit();
        }

        return batch;
    }

    private static int TakeBatchOf(
        ref JobSlot slot,
        out bool isLast)
    {
        isLast = false;
        if (Volatile.Read(ref slot.NextBatch) >= slot.BatchCount)
        {
            return -1;
        }

        var next = Interlocked.Increment(ref slot.NextBatch);
        isLast = next == slot.BatchCount;
        return next <= slot.BatchCount ? next - 1 : -1;
    }

    private static void RemoveFirstReadyJob(ref JobQueue queue)
    {
        _ = queue.Jobs.Dequeue();
        Volatile.Write(ref queue.ReadyCount, queue.ReadyCount - 1);
    }

    private static bool CanStayWithJob(FrameStage stage)
    {
        ref var state = ref State;
        var waitsFor = GetThread().OwnStackWaitsFor;
        var stages = GetStagesWhileWaiting(waitsFor);
        var isMoreUrgentReady = HasWork(stages with { LeastUrgent = stage + 1 });
        if (isMoreUrgentReady || Volatile.Read(ref state.Queues[(int)stage].FirstFiber) != 0)
        {
            return false;
        }

        return waitsFor.Slot == 0 ? Volatile.Read(ref state.IsStopping) == 0 : !waitsFor.IsDone;
    }

    private static void RunBatch(
        int index,
        int batch)
    {
        ref var slot = ref GetSlot(index);
        var start = batch * slot.BatchSize;
        var end = start + Math.Min(slot.BatchSize, slot.ItemCount - start);
        var isTimed = Profiler.IsRecording;
        var timing = default(JobBatchTiming);
        if (isTimed)
        {
            BeginTimingBatch(ref timing);
        }

        var stageBefore = CurrentStage;
        var wasInJob = GetCurrentFiber().IsInJob;
        CurrentStage = slot.Stage;
        SetInJob(true);
        unsafe
        {
            slot.Function(slot.Data, start, end);
        }

        CurrentStage = stageBefore;
        SetInJob(wasInJob);
        if (isTimed)
        {
            EndTimingBatch(ref slot, timing);
        }
    }

    private static void SetInJob(bool isInJob)
    {
        GetCurrentFiber().IsInJob = isInJob;
        Profiler.SkipBlocks(isInJob);
    }

    private static void FinishBatch(int index)
    {
        ref var slot = ref GetSlot(index);
        if (Interlocked.Decrement(ref slot.UnfinishedBatchCount) != 0)
        {
            return;
        }

        if (Profiler.IsRecording)
        {
            Profiler.AddJob(slot.Name, Volatile.Read(ref slot.Ticks), slot.BatchCount);
        }

        State.Lock.Enter();
        FinishAndExit(index);
    }

    private static void BeginTimingBatch(ref JobBatchTiming timing)
    {
        ref var thread = ref GetThread();
        timing.WorkerNumber = thread.WorkerNumber;
        timing.OtherTicksBefore = GetFiber(ref thread).OtherTicks;
        timing.StartTicks = Stopwatch.GetTimestamp();
    }

    private static void EndTimingBatch(
        ref JobSlot slot,
        in JobBatchTiming timing)
    {
        var endTicks = Stopwatch.GetTimestamp();
        var ticks = endTicks - timing.StartTicks;
        ref var thread = ref GetThread();
        ref var fiber = ref GetFiber(ref thread);
        var ownTicks = ticks - (fiber.OtherTicks - timing.OtherTicksBefore);
        fiber.OtherTicks = timing.OtherTicksBefore + ticks;
        _ = Interlocked.Add(ref slot.Ticks, ownTicks);
        Profiler.AddBatch(thread.WorkerNumber, ownTicks);
        if (thread.WorkerNumber == timing.WorkerNumber)
        {
            Profiler.AddBatchEvent(
                thread.WorkerNumber,
                slot.Name,
                timing.StartTicks,
                endTicks);
        }
    }

    private static void FinishAndExit(int index)
    {
        ref var state = ref State;
        Span<int> woken = stackalloc int[MaximumWakesAfterFinishing];
        var wokenCount = 0;
        var readyCount = 0;
        GetSlot(index).NextFinished = -1;
        var finished = index;
        while (finished >= 0)
        {
            ref var slot = ref GetSlot(finished);
            var nextFinished = slot.NextFinished;
            var link = slot.FirstLink;
            while (link >= 0)
            {
                ref var linked = ref GetLink(link);
                ref var dependent = ref GetSlot(linked.Dependent);
                dependent.UnfinishedDependencyCount--;
                if (dependent.UnfinishedDependencyCount == 0)
                {
                    _ = Interlocked.Decrement(ref state.WaitingJobCount);
                    if (dependent.BatchCount == 0)
                    {
                        dependent.NextFinished = nextFinished;
                        nextFinished = linked.Dependent;
                    }
                    else
                    {
                        AddReadyJob(ref state, linked.Dependent);
                        readyCount += dependent.BatchCount;
                    }
                }

                var nextLink = linked.Next;
                linked.Next = state.FirstFreeLink;
                state.FirstFreeLink = link;
                link = nextLink;
            }

            nextFinished = FinishInStage(ref state, slot.Stage, nextFinished);
            slot.FirstLink = -1;
            slot.NextFree = state.FirstFree;
            state.FirstFree = finished;
            _ = Interlocked.Increment(ref slot.Generation);
            _ = Interlocked.Increment(ref slot.Signal);
            readyCount += AddReadyFibers(ref state, ref slot);
            if (Volatile.Read(ref slot.WaiterCount) > 0)
            {
                if (wokenCount < woken.Length)
                {
                    woken[wokenCount++] = finished;
                }
                else
                {
                    WakeWaiters(finished);
                }
            }

            finished = nextFinished;
        }

        state.Lock.Exit();
        for (var i = 0; i < wokenCount; i++)
        {
            WakeWaiters(woken[i]);
        }

        if (readyCount > 0)
        {
            WakeThreads(readyCount);
        }
    }

    private static int FinishInStage(
        ref JobsState state,
        FrameStage stage,
        int nextFinished)
    {
        ref var queue = ref state.Queues[(int)stage];
        queue.UnfinishedCount--;
        if (queue.UnfinishedCount != queue.EndCount || queue.EndSlot == 0)
        {
            return nextFinished;
        }

        var end = queue.EndSlot - 1;
        queue.EndSlot = 0;
        GetSlot(end).NextFinished = nextFinished;
        return end;
    }

    private static void ChangeStage(
        ref JobsState state,
        ref JobSlot slot,
        FrameStage stage)
    {
        state.Queues[(int)slot.Stage].UnfinishedCount--;
        slot.Stage = stage;
        state.Queues[(int)stage].UnfinishedCount++;
    }

    private static void WakeWaiters(int index)
    {
        unsafe
        {
            ThreadSignal.WakeAll((int*)Unsafe.AsPointer(ref GetSlot(index).Signal));
        }
    }

    private static void EnterWithFreeSlot()
    {
        ref var state = ref State;
        state.Lock.Enter();
        var backOff = default(ThreadBackOff);
        while (state.FirstFree < 0)
        {
            state.Lock.Exit();
            if (TryRunBatchOnTop(JobStages.All))
            {
                backOff = default;
            }
            else
            {
                _ = TryPutBackForFiber(JobStages.All);
                backOff.Wait();
            }

            state.Lock.Enter();
        }
    }

    private static int TakeFreeSlot()
    {
        ref var state = ref State;
        var index = state.FirstFree;
        ref var slot = ref GetSlot(index);
        state.FirstFree = slot.NextFree;
        slot.FirstLink = -1;
        slot.Stage = CurrentStage;
        state.Queues[(int)slot.Stage].UnfinishedCount++;
        return index;
    }

    private static int TakeEmptySlot()
    {
        var index = TakeFreeSlot();
        ref var slot = ref GetSlot(index);
        slot.Function = null;
        slot.Data = 0;
        slot.ItemCount = 0;
        slot.BatchSize = 0;
        slot.BatchCount = 0;
        slot.NextBatch = 0;
        slot.UnfinishedBatchCount = 0;
        slot.UnfinishedDependencyCount = 0;
        return index;
    }

    private static void Link(
        int before,
        int dependent)
    {
        ref var state = ref State;
        var index = state.FirstFreeLink;
        ref var link = ref GetLink(index);
        state.FirstFreeLink = link.Next;
        ref var beforeSlot = ref GetSlot(before);
        link.Dependent = dependent;
        link.Next = beforeSlot.FirstLink;
        beforeSlot.FirstLink = index;
        GetSlot(dependent).UnfinishedDependencyCount++;
    }

    private static void WakeThreads(int count)
    {
        ref var state = ref State;
        _ = Interlocked.Increment(ref state.Signal);
        var sleepingCount = Volatile.Read(ref state.SleepingCount);
        if (sleepingCount > 0)
        {
            unsafe
            {
                ThreadSignal.Wake((int*)Unsafe.AsPointer(ref state.Signal), Math.Min(count, sleepingCount));
            }
        }

        if (sleepingCount < count && Volatile.Read(ref state.SleepingOnJobCount) > 0)
        {
            WakeThreadsThatSleepOnJobs(ref state);
        }
    }

    private static void WakeThreadsThatSleepOnJobs(ref JobsState state)
    {
        foreach (ref var thread in state.ThreadsBlock.AsSpan<JobThread>())
        {
            var number = Volatile.Read(ref thread.SleepsOnSlot);
            if (number != 0)
            {
                _ = Interlocked.Increment(ref GetSlot(number - 1).Signal);
                WakeWaiters(number - 1);
            }
        }
    }

    private static void RunWorker()
    {
        ref var state = ref State;
        GetThread().WorkerNumber = Interlocked.Increment(ref state.StartedWorkerThreadCount);
        RunUntilStopped();
        GetThread() = default;
        Memory.EndThread();
    }

    private static void RunUntilStopped()
    {
        var fiber = ThreadFibers.IsSupported ? TakeFiber() : 0;
        if (fiber != 0)
        {
            SwitchTo(fiber);
        }
        else
        {
            RunUntilOwnStackIsReady();
        }
    }

    private static void RunUntilOwnStackIsReady()
    {
        ref var state = ref State;
        var backOff = default(ThreadBackOff);
        while (true)
        {
            var waitsFor = GetThread().OwnStackWaitsFor;
            var stages = GetStagesWhileWaiting(waitsFor);
            var signal = Volatile.Read(ref waitsFor.Slot == 0 ? ref state.Signal : ref GetSlot(waitsFor.Slot - 1).Signal);
            var isReady = waitsFor.Slot == 0 ? IsStopped(ref state) : waitsFor.IsDone;
            if (isReady)
            {
                GetThread().OwnStackWaitsFor = default;
                return;
            }

            if (TryRunWork(stages))
            {
                backOff = default;
            }
            else
            {
                WaitForWork(
                    ref backOff,
                    waitsFor,
                    signal,
                    stages);
            }
        }
    }

    private static bool IsStopped(ref JobsState state)
    {
        return Volatile.Read(ref state.IsStopping) != 0 && Volatile.Read(ref state.SuspendedFiberCount) == 0;
    }

    private static void WaitForWork(
        ref ThreadBackOff backOff,
        Job job,
        int signal,
        JobStages stages)
    {
        ref var state = ref State;
        if (Volatile.Read(ref state.WaitingJobCount) > 0 && backOff.IsSpinning())
        {
            return;
        }

        backOff = default;
        if (job.Slot == 0)
        {
            _ = Interlocked.Increment(ref state.SleepingCount);
            SleepUntilWoken(ref state.Signal, signal, stages);
            _ = Interlocked.Decrement(ref state.SleepingCount);
            return;
        }

        ref var slot = ref GetSlot(job.Slot - 1);
        ref var thread = ref GetThread();
        Volatile.Write(ref thread.SleepsOnSlot, job.Slot);
        _ = Interlocked.Increment(ref slot.WaiterCount);
        _ = Interlocked.Increment(ref state.SleepingOnJobCount);
        SleepUntilWoken(ref slot.Signal, signal, stages);
        _ = Interlocked.Decrement(ref state.SleepingOnJobCount);
        _ = Interlocked.Decrement(ref slot.WaiterCount);
        Volatile.Write(ref thread.SleepsOnSlot, 0);
    }

    private static void SleepUntilWoken(
        ref int signal,
        int expected,
        JobStages stages)
    {
        if (HasWork(stages) || Volatile.Read(ref signal) != expected)
        {
            return;
        }

        unsafe
        {
            ThreadSignal.Wait((int*)Unsafe.AsPointer(ref signal), expected);
        }
    }

    private static ref JobLink GetLink(int index)
    {
        unsafe
        {
            return ref ((JobLink*)State.LinksBlock.Address)[index];
        }
    }

    private static ref JobSlot GetSlot(int index)
    {
        unsafe
        {
            return ref ((JobSlot*)State.SlotsBlock.Address)[index];
        }
    }

    private static void RunJob<TJob>(
        nint data,
        int start,
        int end)
        where TJob : unmanaged, IJob
    {
        unsafe
        {
            ((TJob*)data)->Execute();
        }
    }

    private static void RunBatch<TJob>(
        nint data,
        int start,
        int end)
        where TJob : unmanaged, IJobBatch
    {
        unsafe
        {
            ((TJob*)data)->Execute(start, end);
        }
    }
}
