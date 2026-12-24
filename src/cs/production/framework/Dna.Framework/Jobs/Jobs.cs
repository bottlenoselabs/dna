// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

internal static class Jobs
{
    public const int MaximumJobCount = 1024;
    public const int MaximumJobSize = 256;
    public const int MaximumWorkerCount = 63;

    private const int MaximumDependencyCount = 2;
    private const int MaximumWakesAfterFinishing = 8;

    private static JobsState* _state;

    [ThreadStatic]
    private static int _workerNumber;

    [ThreadStatic]
    private static long _batchTicks;

    public static bool IsInitialized => State.Ready.IsAlive;

    public static int WorkerCount => IsInitialized ? State.Workers.Count : 0;

    public static int DefaultWorkerCount => Math.Clamp(Environment.ProcessorCount - 1, 0, MaximumWorkerCount);

    internal static int SleepingWorkerCount => IsInitialized ? Volatile.Read(ref State.SleepingCount) : 0;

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

    public static Result Initialize()
    {
        return Initialize(DefaultWorkerCount);
    }

    public static Result Initialize(int workerCount)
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

        if (workerCount is < 0 or > MaximumWorkerCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "The jobs can have from 0 to {0} workers, and {1} were asked for."u8, MaximumWorkerCount, workerCount);
        }

        ref var state = ref State;
        state.Allocator = Memory.CreateAllocator(Memory.JobsBudget, "Jobs"u8);
        state.SlotsBlock = state.Allocator.Allocate<JobSlot>(MaximumJobCount);
        state.DataBlock = state.Allocator.Allocate(MaximumJobCount * MaximumJobSize);
        state.LinksBlock = state.Allocator.Allocate<JobLink>(MaximumJobCount * MaximumDependencyCount);
        state.ResultsBlock = state.Allocator.Allocate<JobResultRecord>(MaximumJobCount);
        state.Ready = QueueFixed.Create<int>(state.Allocator, MaximumJobCount);
        state.Workers = ArrayBounded.Create<Thread>(state.Allocator, Math.Max(workerCount, 1));
        if (state.SlotsBlock.IsEmpty || state.DataBlock.IsEmpty || state.LinksBlock.IsEmpty || state.ResultsBlock.IsEmpty || !state.Ready.IsAlive || !state.Workers.IsAlive)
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

        state.ResultsBlock.Bytes.Clear();
        var results = state.ResultsBlock.AsSpan<JobResultRecord>();
        for (var i = 0; i < results.Length; i++)
        {
            results[i].NextFree = i + 1 < results.Length ? i + 1 : -1;
        }

        state.FirstFree = 0;
        state.FirstFreeLink = 0;
        state.FirstFreeResult = 0;
        for (var i = 0; i < workerCount; i++)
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

        Profiler.SetWorkerCount(workerCount);
        return Result.Success;
    }

    public static void Shutdown()
    {
        ref var state = ref State;
        if (state.Workers.IsAlive)
        {
            Volatile.Write(ref state.IsStopping, 1);
            _ = Interlocked.Increment(ref state.Signal);
            unsafe
            {
                ThreadSignal.WakeAll((int*)Unsafe.AsPointer(ref state.Signal));
            }

            foreach (ref readonly var worker in state.Workers)
            {
                worker.Join();
            }
        }

        Profiler.SetWorkerCount(0);
        if (!state.ResultsBlock.IsEmpty)
        {
            foreach (ref readonly var result in state.ResultsBlock.AsSpan<JobResultRecord>())
            {
                state.Allocator.Free(result.BatchResults);
            }
        }

        state.Workers.Destroy();
        state.Ready.Destroy();
        state.Allocator.Free(state.ResultsBlock);
        state.Allocator.Free(state.LinksBlock);
        state.Allocator.Free(state.DataBlock);
        state.Allocator.Free(state.SlotsBlock);
        state.Allocator.Destroy();
        state = default;
    }

    public static Job Schedule<TJob>(
        in TJob job,
        Job after = default)
        where TJob : unmanaged, IJob
    {
        unsafe
        {
            return Add(job, JobTypeName<TJob>.Value, &RunJob<TJob>, null, 0, 1, 1, after, out _);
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

    public static JobResult<TResult> ScheduleBatches<TJob, TResult>(
        in TJob job,
        int itemCount,
        int batchSize,
        Job after = default)
        where TJob : unmanaged, IJobResult<TResult>
        where TResult : unmanaged
    {
        if (itemCount < 0 || batchSize <= 0)
        {
            Checks.Fail("A job with a result for {0} items was scheduled in batches of {1}: neither can be less than 0, and batches need at least 1 item."u8, itemCount, batchSize);
            return default;
        }

        unsafe
        {
            var added = Add(job, JobTypeName<TJob>.Value, &RunBatchWithResult<TJob, TResult>, &MergeBatchResults<TJob, TResult>, sizeof(TResult), itemCount, batchSize, after, out var record);
            if (record == 0)
            {
                return default;
            }

            return new JobResult<TResult>(added, record, GetResult(record - 1).Generation);
        }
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

        var index = TakeFreeSlot();
        ref var slot = ref GetSlot(index);
        slot.Function = null;
        slot.Complete = null;
        slot.Data = 0;
        slot.BatchResults = 0;
        slot.ItemCount = 0;
        slot.BatchSize = 0;
        slot.BatchCount = 0;
        slot.NextBatch = 0;
        slot.UnfinishedBatchCount = 0;
        slot.UnfinishedDependencyCount = 0;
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
            return Add(job, name, &RunBatch<TJob>, null, 0, itemCount, batchSize, after, out _);
        }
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
        var backOff = default(ThreadBackOff);
        while (!IsDone(slot, generation))
        {
            if (TryRunBatch())
            {
                backOff = default;
                continue;
            }

            if (Volatile.Read(ref State.WaitingJobCount) > 0 && backOff.IsSpinning())
            {
                continue;
            }

            backOff = default;

            ref var waited = ref GetSlot(slot - 1);
            _ = Interlocked.Increment(ref waited.WaiterCount);
            if (Volatile.Read(ref waited.Generation) == generation)
            {
                unsafe
                {
                    ThreadSignal.Wait((int*)Unsafe.AsPointer(ref waited.Generation), generation);
                }
            }

            _ = Interlocked.Decrement(ref waited.WaiterCount);
        }
    }

    internal static TResult TakeResult<TResult>(
        int record,
        int generation)
        where TResult : unmanaged
    {
        if (!IsInitialized || record == 0)
        {
            Checks.Fail("A result was taken from a job that wasn't scheduled with one, or after the jobs were shut down."u8);
            return default;
        }

        ref var state = ref State;
        state.Lock.Enter();
        ref var resultRecord = ref GetResult(record - 1);
        if (resultRecord.Generation != generation)
        {
            state.Lock.Exit();
            Checks.Fail("A job's result was taken twice."u8);
            return default;
        }

        TResult result;
        unsafe
        {
            result = *(TResult*)resultRecord.BatchResults.Address;
        }

        state.Allocator.Free(resultRecord.BatchResults);
        resultRecord.BatchResults = default;
        resultRecord.Generation++;
        resultRecord.NextFree = state.FirstFreeResult;
        state.FirstFreeResult = record - 1;
        state.Lock.Exit();
        return result;
    }

    private static Job Add<TJob>(
        in TJob job,
        in StringInline name,
        delegate*<nint, nint, int, int, int, void> function,
        delegate*<nint, nint, int, void> complete,
        int resultSize,
        int itemCount,
        int batchSize,
        Job after,
        out int record)
        where TJob : unmanaged
    {
        record = 0;
        if (!IsInitialized)
        {
            Checks.Fail("A job was scheduled before the jobs were initialized."u8);
            return default;
        }

        if (Unsafe.SizeOf<TJob>() > MaximumJobSize)
        {
            Checks.Fail("A job of {0} bytes was scheduled, and jobs can have at most {1}."u8, Unsafe.SizeOf<TJob>(), MaximumJobSize);
            return default;
        }

        var batchCount = Math.Max((itemCount + batchSize - 1) / batchSize, 1);
        ref var state = ref State;
        EnterWithFreeSlot();
        var batchResults = default(MemoryBlock);
        if (resultSize > 0)
        {
            if (state.FirstFreeResult < 0)
            {
                state.Lock.Exit();
                Checks.Fail("A job with a result was scheduled while {0} jobs' results weren't taken yet: take each job's result."u8, MaximumJobCount);
                return default;
            }

            batchResults = state.Allocator.Allocate(batchCount * resultSize);
            if (batchResults.IsEmpty)
            {
                state.Lock.Exit();
                return default;
            }

            record = state.FirstFreeResult + 1;
            ref var resultRecord = ref GetResult(record - 1);
            state.FirstFreeResult = resultRecord.NextFree;
            resultRecord.BatchResults = batchResults;
        }

        var index = TakeFreeSlot();
        ref var slot = ref GetSlot(index);
        unsafe
        {
            var data = state.DataBlock.Address + ((nint)index * MaximumJobSize);
            *(TJob*)data = job;
            slot.Data = (nint)data;
        }

        slot.Function = function;
        slot.Complete = complete;
        slot.Name = name;
        slot.Ticks = 0;
        unsafe
        {
            slot.BatchResults = (nint)batchResults.Address;
        }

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
            _ = state.Ready.Enqueue(index);
            Volatile.Write(ref state.ReadyJobCount, state.Ready.Count);
        }
        else
        {
            Link(after.Slot - 1, index);
            _ = Interlocked.Increment(ref state.WaitingJobCount);
        }

        state.Lock.Exit();
        if (isReady)
        {
            WakeWorkers(batchCount);
        }

        return new Job(index + 1, generation);
    }

    private static bool TryRunBatch()
    {
        ref var state = ref State;
        if (Volatile.Read(ref state.ReadyJobCount) == 0)
        {
            return false;
        }

        state.Lock.Enter();
        if (state.Ready.IsEmpty)
        {
            state.Lock.Exit();
            return false;
        }

        var index = state.Ready.Peek();
        ref var slot = ref GetSlot(index);
        var batch = slot.NextBatch++;
        if (slot.NextBatch == slot.BatchCount)
        {
            _ = state.Ready.Dequeue();
            Volatile.Write(ref state.ReadyJobCount, state.Ready.Count);
        }

        state.Lock.Exit();
        var start = batch * slot.BatchSize;
        var end = Math.Min(start + slot.BatchSize, slot.ItemCount);
        var isTimed = Profiler.IsRecording;
        var timing = isTimed ? BeginTimingBatch() : default;
        unsafe
        {
            slot.Function(slot.Data, slot.BatchResults, batch, start, end);
        }

        if (isTimed)
        {
            EndTimingBatch(ref slot, timing);
        }

        if (Interlocked.Decrement(ref slot.UnfinishedBatchCount) == 0)
        {
            unsafe
            {
                if (slot.Complete != null)
                {
                    slot.Complete(slot.Data, slot.BatchResults, slot.BatchCount);
                }
            }

            if (isTimed)
            {
                Profiler.AddJob(slot.Name, Volatile.Read(ref slot.Ticks), slot.BatchCount);
            }

            Finish(index);
        }

        return true;
    }

    private static JobBatchTiming BeginTimingBatch()
    {
        var timing = default(JobBatchTiming);
        timing.BatchTicksBefore = _batchTicks;
        timing.StartTicks = Stopwatch.GetTimestamp();
        return timing;
    }

    private static void EndTimingBatch(
        ref JobSlot slot,
        JobBatchTiming timing)
    {
        var ticks = Stopwatch.GetTimestamp() - timing.StartTicks;
        var ticksInOtherBatches = _batchTicks - timing.BatchTicksBefore;
        var ownTicks = ticks - ticksInOtherBatches;
        _batchTicks = timing.BatchTicksBefore + ticks;
        _ = Interlocked.Add(ref slot.Ticks, ownTicks);
        Profiler.AddBatch(_workerNumber, ownTicks);
    }

    private static void Finish(int index)
    {
        ref var state = ref State;
        Span<int> woken = stackalloc int[MaximumWakesAfterFinishing];
        var wokenCount = 0;
        var batchCount = 0;
        state.Lock.Enter();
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
                        _ = state.Ready.Enqueue(linked.Dependent);
                        batchCount += dependent.BatchCount;
                    }
                }

                var nextLink = linked.Next;
                linked.Next = state.FirstFreeLink;
                state.FirstFreeLink = link;
                link = nextLink;
            }

            slot.FirstLink = -1;
            slot.NextFree = state.FirstFree;
            state.FirstFree = finished;
            _ = Interlocked.Increment(ref slot.Generation);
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

        Volatile.Write(ref state.ReadyJobCount, state.Ready.Count);
        state.Lock.Exit();
        for (var i = 0; i < wokenCount; i++)
        {
            WakeWaiters(woken[i]);
        }

        if (batchCount > 0)
        {
            WakeWorkers(batchCount);
        }
    }

    private static void WakeWaiters(int index)
    {
        unsafe
        {
            ThreadSignal.WakeAll((int*)Unsafe.AsPointer(ref GetSlot(index).Generation));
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
            if (TryRunBatch())
            {
                backOff = default;
            }
            else
            {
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

    private static void WakeWorkers(int batchCount)
    {
        ref var state = ref State;
        _ = Interlocked.Increment(ref state.Signal);
        if (Volatile.Read(ref state.SleepingCount) > 0)
        {
            unsafe
            {
                ThreadSignal.Wake((int*)Unsafe.AsPointer(ref state.Signal), Math.Min(batchCount, state.Workers.Count));
            }
        }
    }

    private static void RunWorker()
    {
        ref var state = ref State;
        _workerNumber = Interlocked.Increment(ref state.StartedWorkerCount);
        var backOff = default(ThreadBackOff);
        while (true)
        {
            var signal = Volatile.Read(ref state.Signal);
            if (Volatile.Read(ref state.IsStopping) != 0)
            {
                return;
            }

            if (TryRunBatch())
            {
                backOff = default;
                continue;
            }

            if (Volatile.Read(ref state.WaitingJobCount) > 0 && backOff.IsSpinning())
            {
                continue;
            }

            backOff = default;

            _ = Interlocked.Increment(ref state.SleepingCount);
            unsafe
            {
                ThreadSignal.Wait((int*)Unsafe.AsPointer(ref state.Signal), signal);
            }

            _ = Interlocked.Decrement(ref state.SleepingCount);
        }
    }

    private static ref JobLink GetLink(int index)
    {
        unsafe
        {
            return ref ((JobLink*)State.LinksBlock.Address)[index];
        }
    }

    private static ref JobResultRecord GetResult(int index)
    {
        unsafe
        {
            return ref ((JobResultRecord*)State.ResultsBlock.Address)[index];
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
        nint batchResults,
        int batch,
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
        nint batchResults,
        int batch,
        int start,
        int end)
        where TJob : unmanaged, IJobBatch
    {
        unsafe
        {
            ((TJob*)data)->Execute(start, end);
        }
    }

    private static void RunBatchWithResult<TJob, TResult>(
        nint data,
        nint batchResults,
        int batch,
        int start,
        int end)
        where TJob : unmanaged, IJobResult<TResult>
        where TResult : unmanaged
    {
        unsafe
        {
            ((TJob*)data)->Execute(start, end, out ((TResult*)batchResults)[batch]);
        }
    }

    private static void MergeBatchResults<TJob, TResult>(
        nint data,
        nint batchResults,
        int batchCount)
        where TJob : unmanaged, IJobResult<TResult>
        where TResult : unmanaged
    {
        unsafe
        {
            var results = (TResult*)batchResults;
            for (var batch = 1; batch < batchCount; batch++)
            {
                ((TJob*)data)->Merge(ref results[0], in results[batch]);
            }
        }
    }
}
