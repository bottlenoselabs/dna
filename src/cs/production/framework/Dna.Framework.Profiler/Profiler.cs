// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Profiler
{
    public const string IsEnabledSwitch = "bottlenoselabs.Dna.Framework.IsEnabledProfiler";
    public const int AverageFrameCount = 30;
    public const int MaximumFrameCount = 240;
    public const int MaximumBlockCount = 256;
    public const int MaximumDepth = 32;

    private const int FrameNode = 0;
    private const int GameThread = 0;

    private static readonly bool IsEnabledValue = !AppContext.TryGetSwitch(IsEnabledSwitch, out var isEnabled) || isEnabled;

    private static ProfilerState* _state;

    [FeatureSwitchDefinition(IsEnabledSwitch)]
    public static bool IsEnabled => IsEnabledValue;

    public static bool IsRecording => IsEnabled && State.IsRecording;

    public static ReadOnlySpan<float> FrameSeconds
    {
        get
        {
            if (!IsEnabled)
            {
                return default;
            }

            ref var state = ref State;
            return ((ReadOnlySpan<float>)state.FrameSeconds)[..state.FrameCount];
        }
    }

    public static ReadOnlySpan<ProfilerBlock> Blocks
    {
        get
        {
            if (!IsEnabled)
            {
                return default;
            }

            ref var state = ref State;
            return ((ReadOnlySpan<ProfilerBlock>)state.Blocks)[..state.BlockCount];
        }
    }

    private static ref ProfilerState State
    {
        get
        {
            unsafe
            {
                if (_state == null)
                {
                    _state = Memory.GetSharedState<ProfilerState>("Profiler"u8, out _);
                }

                return ref *_state;
            }
        }
    }

    public static void Start()
    {
        if (IsEnabled)
        {
            State.IsWanted = true;
        }
    }

    public static void Stop()
    {
        if (IsEnabled)
        {
            State.IsWanted = false;
        }
    }

    public static void Begin(StringSpan name)
    {
        Begin(name, default);
    }

    public static void Begin(StringSpan name, float budgetShare)
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        if (!state.IsRecording || state.AreBlocksSkipped || state.ThreadId != Thread.CurrentId)
        {
            return;
        }

        if (state.SkippedCount > 0 || state.OpenCount == MaximumDepth)
        {
            state.SkippedCount++;
            return;
        }

        var node = FindOrAddNode(ref state, name, budgetShare);
        if (node == FrameNode)
        {
            state.SkippedCount++;
            return;
        }

        ref var open = ref state.Open[state.OpenCount];
        state.OpenCount++;
        state.CurrentNode = node;
        open.Node = node;
        if (state.ThreadAllocations != 0)
        {
            open.StartAllocations = state.GetThreadAllocations();
        }

        open.StartTicks = Stopwatch.GetTimestamp();
    }

    public static void End()
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        if (!state.IsRecording || state.AreBlocksSkipped || state.ThreadId != Thread.CurrentId)
        {
            return;
        }

        var ticks = Stopwatch.GetTimestamp();
        if (state.SkippedCount > 0)
        {
            state.SkippedCount--;
            return;
        }

        if (state.OpenCount == 0)
        {
            Checks.Fail("A block of the profiler was ended that wasn't begun in this frame."u8);
            return;
        }

        state.OpenCount--;
        ref var open = ref state.Open[state.OpenCount];
        ref var node = ref state.Nodes[open.Node];
        node.CountInFrame++;
        node.TicksInFrame += ticks - open.StartTicks;
        AddEvent(
            ref state,
            GameThread,
            node.Name,
            open.StartTicks,
            ticks,
            state.OpenCount);
        if (state.ThreadAllocations != 0)
        {
            ref var allocations = ref state.GetThreadAllocations();
            node.AllocationCount += allocations.Count - open.StartAllocations.Count;
            node.AllocatedBytes += allocations.Bytes - open.StartAllocations.Bytes;
        }

        state.CurrentNode = node.Parent;
    }

    internal static void SkipBlocks(bool areSkipped)
    {
        if (!IsRecording)
        {
            return;
        }

        ref var state = ref State;
        if (state.ThreadId == Thread.CurrentId)
        {
            state.AreBlocksSkipped = areSkipped;
        }
    }

    internal static void MarkFrame(long number)
    {
        var none = default(MemoryStack);
        MarkFrame(number, ref none, default);
    }

    internal static void MarkFrame(
        long number,
        ref MemoryStack endedFrameMemory,
        MemoryAllocator allocator)
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        var isWanted = state.IsWanted || state.IsWantedByTimeHistory;
        if (!state.IsRecording && !isWanted)
        {
            return;
        }

        var ticks = Stopwatch.GetTimestamp();
        var isInANewRun = number < state.FrameNumber;
        if (state.IsRecording && !isInANewRun)
        {
            EndFrame(
                ref state,
                ticks,
                ref endedFrameMemory,
                allocator);
        }
        else
        {
            Clear(ref state);
            state.FirstTimedFrame = number;
        }

        state.IsRecording = isWanted;
        state.ThreadId = Thread.CurrentId;
        state.FrameStartTicks = ticks;
        state.FrameNumber = number;
        state.Stages = default;
        BeginFrameAllocations(ref state);
    }

    private static void Clear(ref ProfilerState state)
    {
        ref var frame = ref state.Nodes[FrameNode];
        frame = default;
        frame.Name = "Frame"u8;
        state.NodeCount = 1;
        state.OpenCount = 0;
        state.SkippedCount = 0;
        state.CurrentNode = FrameNode;
        state.AveragedFrameCount = 0;
        state.BlockCount = 0;
        state.FrameCount = 0;
        state.TimedFrameCount = 0;
        state.Window = 0;
        state.IsFull = false;
        state.InputStartTicks = 0;
        ClearJobs(ref state);
        ReserveEvents(ref state);
        SkipEvents(ref state);
        ForgetFrames(ref state);
    }

    private static void EndFrame(
        ref ProfilerState state,
        long ticks,
        ref MemoryStack memory,
        MemoryAllocator allocator)
    {
        if (state.OpenCount != 0 || state.SkippedCount != 0)
        {
            Checks.Fail("A block of the profiler was begun and not ended before its frame ended."u8);
            state.OpenCount = 0;
            state.SkippedCount = 0;
            state.CurrentNode = FrameNode;
        }

        var frameTicks = ticks - state.FrameStartTicks;
        AddFrameSeconds(ref state, (float)(frameTicks / (double)Stopwatch.Frequency));
        ref var frame = ref state.Nodes[FrameNode];
        frame.CountInFrame = 1;
        frame.TicksInFrame = frameTicks;
        EndFrameAllocations(ref state, ref frame);
        state.TimedFrameCount++;
        KeepFrame(
            ref state,
            ticks,
            ref memory,
            allocator);
        AddFrameToNodes(ref state);
        AddFrameToJobs(ref state);
        AddFrameToWorkers(ref state);
        state.AveragedFrameCount++;
        if (state.AveragedFrameCount == AverageFrameCount)
        {
            WriteBlocks(ref state);
            WriteJobs(ref state);
            WriteWorkers(ref state);
            BeginAverage(ref state);
        }
    }

    private static void BeginAverage(ref ProfilerState state)
    {
        state.Window = (state.Window + 1) % ProfilerSlowestTicks.Length;
        state.AveragedFrameCount = 0;
        for (var i = 0; i < state.NodeCount; i++)
        {
            ref var node = ref state.Nodes[i];
            node.Count = 0;
            node.Ticks = 0;
            node.RanFrameCount = 0;
            node.AllocationCount = 0;
            node.AllocatedBytes = 0;
            node.SlowestTicks[state.Window] = 0;
        }

        BeginAverageOfJobs(ref state);
    }

    private static void AddFrameToNodes(ref ProfilerState state)
    {
        CountBudgets(ref state);
        for (var i = 0; i < state.NodeCount; i++)
        {
            ref var node = ref state.Nodes[i];
            if (node.CountInFrame == 0)
            {
                continue;
            }

            node.RanFrameCount++;
            ref var slowestTicks = ref node.SlowestTicks[state.Window];
            slowestTicks = Math.Max(slowestTicks, node.TicksInFrame);
            node.Count += node.CountInFrame;
            node.Ticks += node.TicksInFrame;
            node.LastFrame = state.FrameNumber;
            node.CountInFrame = 0;
            node.TicksInFrame = 0;
        }
    }

    private static void AddFrameSeconds(ref ProfilerState state, float seconds)
    {
        Span<float> frames = state.FrameSeconds;
        if (state.FrameCount == MaximumFrameCount)
        {
            frames[1..].CopyTo(frames);
            state.FrameCount--;
        }

        frames[state.FrameCount] = seconds;
        state.FrameCount++;
    }

    private static int FindOrAddNode(
        ref ProfilerState state,
        StringSpan name,
        float budgetShare)
    {
        var utf8 = name.AsUtf8();
        var shortName = utf8[..Utf8.FindCharacterStart(utf8, StringInline.MaximumLength)];
        ref var parent = ref state.Nodes[state.CurrentNode];
        var child = parent.FirstChild;
        while (child != FrameNode)
        {
            ref var found = ref state.Nodes[child];
            if (found.Name.AsUtf8().SequenceEqual(shortName))
            {
                return child;
            }

            child = found.NextSibling;
        }

        if (state.NodeCount == MaximumBlockCount)
        {
            WarnThatItsFull(ref state);
            return FrameNode;
        }

        var added = state.NodeCount;
        state.NodeCount++;
        ref var node = ref state.Nodes[added];
        node = default;
        node.Name = shortName;
        node.Parent = state.CurrentNode;
        if (parent.LastChild == FrameNode)
        {
            parent.FirstChild = added;
        }
        else
        {
            state.Nodes[parent.LastChild].NextSibling = added;
        }

        parent.LastChild = added;
        if (budgetShare != 0)
        {
            GiveBudgetShare(ref state, added, budgetShare);
        }

        return added;
    }

    private static void WarnThatItsFull(ref ProfilerState state)
    {
        if (state.IsFull)
        {
            return;
        }

        state.IsFull = true;
        Log.Warning("The profiler has no room for more than {0} blocks with different names, so it doesn't time the rest."u8, MaximumBlockCount);
    }

    private static void WriteBlocks(ref ProfilerState state)
    {
        var blockCount = 0;
        var depth = 0;
        var index = FrameNode;
        while (true)
        {
            ref var node = ref state.Nodes[index];
            var isTimed = node.LastFrame != 0 && state.FrameNumber - node.LastFrame < MaximumFrameCount;
            if (isTimed)
            {
                state.Blocks[blockCount] = CreateBlock(
                    ref state,
                    index,
                    depth);
                blockCount++;
            }

            if (isTimed && node.FirstChild != FrameNode)
            {
                index = node.FirstChild;
                depth++;
                continue;
            }

            while (index != FrameNode && state.Nodes[index].NextSibling == FrameNode)
            {
                index = state.Nodes[index].Parent;
                depth--;
            }

            if (index == FrameNode)
            {
                break;
            }

            index = state.Nodes[index].NextSibling;
        }

        state.BlockCount = blockCount;
    }

    private static ProfilerBlock CreateBlock(
        ref ProfilerState state,
        int index,
        int depth)
    {
        ref var node = ref state.Nodes[index];
        var slowestTicks = GetSlowestTicks(ref node.SlowestTicks);
        var frameCount = Math.Max(node.RanFrameCount, 1);
        var secondsPerTick = 1.0 / Stopwatch.Frequency;
        var countPerFrame = (float)node.Count / frameCount;
        var secondsPerFrame = (float)(node.Ticks * secondsPerTick / frameCount);
        var slowestSeconds = (float)(slowestTicks * secondsPerTick);
        var frameTimeBudgetTicks = state.FrameTimeBudgetTicks;
        var share = index != FrameNode && frameTimeBudgetTicks > 0 ? (float)((double)node.Ticks / frameCount / frameTimeBudgetTicks) : 0;
        var budgetTicks = index == FrameNode ? frameTimeBudgetTicks : node.BudgetShare * (double)frameTimeBudgetTicks;
        var budgetSeconds = (float)(budgetTicks * secondsPerTick);
        var jobTicks = index == FrameNode ? 0 : GetJobTicks(ref state, node.Name);
        var cores = node.Ticks > 0 ? (float)jobTicks / node.Ticks : 0;
        var allocationCountPerFrame = (float)node.AllocationCount / frameCount;
        var allocatedBytesPerFrame = (float)node.AllocatedBytes / frameCount;
        return new ProfilerBlock(
            node.Name,
            depth,
            (int)Math.Min(node.RanFrameCount, AverageFrameCount),
            countPerFrame,
            secondsPerFrame,
            slowestSeconds,
            node.BudgetShare,
            share,
            budgetSeconds,
            node.GivenBudgetShare,
            node.OverBudgetFrameCount,
            cores,
            allocationCountPerFrame,
            allocatedBytesPerFrame);
    }

    private static long GetSlowestTicks(ref ProfilerSlowestTicks windows)
    {
        var slowestTicks = 0L;
        for (var window = 0; window < ProfilerSlowestTicks.Length; window++)
        {
            slowestTicks = Math.Max(slowestTicks, windows[window]);
        }

        return slowestTicks;
    }
}
