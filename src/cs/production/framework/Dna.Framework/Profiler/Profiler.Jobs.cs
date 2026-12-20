// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    public const int MaximumJobCount = 64;

    private const int OtherJobsNode = 0;

    public static ReadOnlySpan<ProfilerJob> Jobs
    {
        get
        {
            if (!IsEnabled)
            {
                return default;
            }

            ref var state = ref State;
            return ((ReadOnlySpan<ProfilerJob>)state.Jobs)[..state.JobCount];
        }
    }

    public static ReadOnlySpan<ProfilerWorker> Workers
    {
        get
        {
            if (!IsEnabled)
            {
                return default;
            }

            ref var state = ref State;
            return ((ReadOnlySpan<ProfilerWorker>)state.Workers)[..state.ListedWorkerCount];
        }
    }

    internal static void SetWorkerCount(int workerCount)
    {
        if (IsEnabled)
        {
            State.WorkerCount = workerCount;
        }
    }

    internal static void AddBatch(
        int worker,
        long ticks)
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var node = ref State.WorkerNodes[worker];
        _ = Interlocked.Increment(ref node.BatchCountInFrame);
        _ = Interlocked.Add(ref node.TicksInFrame, ticks);
    }

    internal static void AddJob(
        in StringName name,
        long ticks,
        int batchCount)
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        state.JobsLock.Enter();
        var index = FindOrAddJobNode(ref state, name);
        ref var node = ref state.JobNodes[index];
        node.CountInFrame++;
        node.BatchCountInFrame += batchCount;
        node.TicksInFrame += ticks;
        var isFirstWithoutRoom = index == OtherJobsNode && !name.IsEmpty && !state.IsFullOfJobs;
        if (isFirstWithoutRoom)
        {
            state.IsFullOfJobs = true;
        }

        state.JobsLock.Exit();
        if (isFirstWithoutRoom)
        {
            Log.Warning("The profiler has no room for more than {0} jobs with different names, so it lists the rest as other jobs."u8, MaximumJobCount);
        }
    }

    private static void ClearJobs(ref ProfilerState state)
    {
        state.JobsLock.Enter();
        ref var otherJobs = ref state.JobNodes[OtherJobsNode];
        otherJobs = default;
        otherJobs.Name = "Other jobs"u8;
        otherJobs.BudgetTicks = GetBudgetTicks(
            ref state.JobBudgets,
            state.JobBudgetCount,
            otherJobs.Name);
        state.JobNodeCount = 1;
        state.JobCount = 0;
        state.IsFullOfJobs = false;
        state.JobsLock.Exit();
        ((Span<ProfilerWorkerNode>)state.WorkerNodes).Clear();
        state.ListedWorkerCount = 0;
    }

    private static int FindOrAddJobNode(ref ProfilerState state, in StringName name)
    {
        if (name.IsEmpty)
        {
            return OtherJobsNode;
        }

        for (var i = OtherJobsNode + 1; i < state.JobNodeCount; i++)
        {
            if (state.JobNodes[i].Name == name)
            {
                return i;
            }
        }

        if (state.JobNodeCount == ProfilerJobNodes.Length)
        {
            return OtherJobsNode;
        }

        var added = state.JobNodeCount;
        state.JobNodeCount++;
        ref var node = ref state.JobNodes[added];
        node = default;
        node.Name = name;
        node.BudgetTicks = GetBudgetTicks(
            ref state.JobBudgets,
            state.JobBudgetCount,
            name);
        return added;
    }

    private static void AddFrameToJobs(ref ProfilerState state)
    {
        state.JobsLock.Enter();
        for (var i = 0; i < state.JobNodeCount; i++)
        {
            ref var node = ref state.JobNodes[i];
            if (node.CountInFrame == 0)
            {
                continue;
            }

            ref var slowestTicks = ref node.SlowestTicks[state.Window];
            slowestTicks = Math.Max(slowestTicks, node.TicksInFrame);
            if (node.BudgetTicks > 0 && node.TicksInFrame > node.BudgetTicks)
            {
                node.OverBudgetFrameCount++;
            }

            node.Count += node.CountInFrame;
            node.BatchCount += node.BatchCountInFrame;
            node.Ticks += node.TicksInFrame;
            node.LastFrame = state.FrameNumber;
            node.CountInFrame = 0;
            node.BatchCountInFrame = 0;
            node.TicksInFrame = 0;
        }

        state.JobsLock.Exit();
    }

    private static void AddFrameToWorkers(ref ProfilerState state)
    {
        for (var i = 0; i <= state.WorkerCount; i++)
        {
            ref var node = ref state.WorkerNodes[i];
            node.BatchCount += Interlocked.Exchange(ref node.BatchCountInFrame, 0);
            node.Ticks += Interlocked.Exchange(ref node.TicksInFrame, 0);
        }
    }

    private static void WriteJobs(ref ProfilerState state)
    {
        var jobCount = 0;
        state.JobsLock.Enter();
        for (var i = 0; i < state.JobNodeCount; i++)
        {
            var index = i + 1 < state.JobNodeCount ? i + 1 : OtherJobsNode;
            ref var node = ref state.JobNodes[index];
            var isTimed = node.LastFrame != 0 && state.FrameNumber - node.LastFrame < MaximumFrameCount;
            if (isTimed)
            {
                state.Jobs[jobCount] = CreateJob(ref state, ref node);
                jobCount++;
            }
        }

        state.JobsLock.Exit();
        state.JobCount = jobCount;
    }

    private static ProfilerJob CreateJob(ref ProfilerState state, ref ProfilerJobNode node)
    {
        var frameCount = state.AveragedFrameCount;
        var secondsPerTick = 1.0 / Stopwatch.Frequency;
        var countPerFrame = (float)node.Count / frameCount;
        var batchCountPerFrame = (float)node.BatchCount / frameCount;
        var secondsPerFrame = (float)(node.Ticks * secondsPerTick / frameCount);
        var slowestSeconds = (float)(GetSlowestTicks(ref node.SlowestTicks) * secondsPerTick);
        var budgetSeconds = (float)(node.BudgetTicks * secondsPerTick);
        return new ProfilerJob(
            node.Name,
            countPerFrame,
            batchCountPerFrame,
            secondsPerFrame,
            slowestSeconds,
            budgetSeconds,
            node.OverBudgetFrameCount);
    }

    private static void WriteWorkers(ref ProfilerState state)
    {
        var frameCount = state.AveragedFrameCount;
        var secondsPerTick = 1.0 / Stopwatch.Frequency;
        var listedCount = state.WorkerCount + 1;
        for (var i = 0; i < listedCount; i++)
        {
            ref var node = ref state.WorkerNodes[i];
            var batchCountPerFrame = (float)node.BatchCount / frameCount;
            var secondsPerFrame = (float)(node.Ticks * secondsPerTick / frameCount);
            state.Workers[i] = new ProfilerWorker(batchCountPerFrame, secondsPerFrame);
        }

        state.ListedWorkerCount = listedCount;
    }

    private static void BeginAverageOfJobs(ref ProfilerState state)
    {
        state.JobsLock.Enter();
        for (var i = 0; i < state.JobNodeCount; i++)
        {
            ref var node = ref state.JobNodes[i];
            node.Count = 0;
            node.BatchCount = 0;
            node.Ticks = 0;
            node.SlowestTicks[state.Window] = 0;
        }

        state.JobsLock.Exit();
        for (var i = 0; i < ProfilerWorkerNodes.Length; i++)
        {
            ref var node = ref state.WorkerNodes[i];
            node.BatchCount = 0;
            node.Ticks = 0;
        }
    }
}
