// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    internal const int EventsPerThread = 4096;
    internal const int KeptFrameCount = ProfilerFrames.Length - 1;

    private const int EventsKeptForWriting = EventsPerThread / 8;
    private const int ReadableEventsPerThread = EventsPerThread - EventsKeptForWriting;

    internal static long NewestFrameNumber => IsEnabled ? State.NewestKeptFrame : 0;

    internal static int ThreadCount => IsEnabled ? State.WorkerCount + 1 : 0;

    private static int KeptThreadCount => TargetPlatform.IsBrowser ? 1 : ProfilerThreads.Length;

    internal static void RecordForTimeline(bool isRecorded)
    {
        if (IsEnabled)
        {
            State.IsWantedByTimeline = isRecorded;
        }
    }

    internal static void HoldFrames(bool areHeld)
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        state.AreFramesWantedHeld = areHeld;
        if (areHeld)
        {
            state.AreFramesHeld = true;
        }
    }

    internal static bool TryGetFrame(
        long number,
        out long startTicks,
        out long endTicks)
    {
        startTicks = 0;
        endTicks = 0;
        if (!IsKept(number))
        {
            return false;
        }

        ref var frame = ref GetFrame(ref State, number);
        startTicks = frame.StartTicks;
        endTicks = frame.EndTicks;
        return true;
    }

    internal static int FindEvents(
        long frameNumber,
        int thread,
        out long firstNumber,
        out long lostCount)
    {
        firstNumber = 0;
        lostCount = 0;
        if (!IsKept(frameNumber) || State.Events == 0 || thread < 0 || thread >= KeptThreadCount)
        {
            return 0;
        }

        ref var state = ref State;
        var isFirst = frameNumber == state.FirstKeptFrame;
        var firstInFrame = isFirst ? state.EventCountsBeforeTheFirst[thread] : GetFrame(ref state, frameNumber - 1).EventCounts[thread];
        var endInFrame = GetFrame(ref state, frameNumber).EventCounts[thread];
        var firstReadable = Volatile.Read(ref state.Threads[thread].EventCount) - ReadableEventsPerThread;
        firstNumber = Math.Min(Math.Max(firstInFrame, firstReadable), endInFrame);
        lostCount = firstNumber - firstInFrame;
        return (int)(endInFrame - firstNumber);
    }

    internal static long CountLostEvents(long frameNumber)
    {
        var count = 0L;
        for (var thread = 0; thread < ThreadCount; thread++)
        {
            _ = FindEvents(frameNumber, thread, out _, out var lostCount);
            count += lostCount;
        }

        return count;
    }

    internal static long GetBusyTicks(long frameNumber, int thread)
    {
        if (!TryGetFrame(frameNumber, out var frameStart, out var busyStart))
        {
            return 0;
        }

        var busyTicks = 0L;
        var count = FindEvents(frameNumber, thread, out var firstNumber, out _);
        for (var number = firstNumber + count - 1; number >= firstNumber; number--)
        {
            ref readonly var added = ref GetEvent(thread, number);
            var startTicks = Math.Max(added.StartTicks, frameStart);
            busyTicks += Math.Max(Math.Min(added.EndTicks, busyStart) - startTicks, 0);
            busyStart = Math.Min(busyStart, startTicks);
        }

        return busyTicks;
    }

    internal static ref readonly ProfilerEvent GetEvent(int thread, long number)
    {
        return ref GetEventSlot(ref State, thread, number);
    }

    internal static void AddBatchEvent(
        int worker,
        in StringInline name,
        long startTicks,
        long endTicks)
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        var isGameThread = worker == GameThread;
        if (isGameThread && state.ThreadId != Thread.CurrentId)
        {
            return;
        }

        AddEvent(
            ref state,
            worker,
            name,
            startTicks,
            endTicks,
            isGameThread ? state.OpenCount : 0);
    }

    private static void AddEvent(
        ref ProfilerState state,
        int thread,
        in StringInline name,
        long startTicks,
        long endTicks,
        int depth)
    {
        if (state.Events == 0 || state.AreFramesHeld || thread >= KeptThreadCount)
        {
            return;
        }

        ref var eventCount = ref state.Threads[thread].EventCount;
        ref var added = ref GetEventSlot(ref state, thread, eventCount);
        added.Name = name;
        added.StartTicks = startTicks;
        added.EndTicks = endTicks;
        added.Depth = depth;
        Volatile.Write(ref eventCount, eventCount + 1);
    }

    private static void KeepFramesAgain(ref ProfilerState state)
    {
        state.AreFramesHeld = false;
        state.IsNextFrameTheFirst = true;
        ReadEventCounts(ref state, ref state.EventCountsWhenLetGo);
    }

    private static void ReadEventCounts(ref ProfilerState state, ref ProfilerEventCounts counts)
    {
        for (var i = 0; i < ProfilerThreads.Length; i++)
        {
            counts[i] = Volatile.Read(ref state.Threads[i].EventCount);
        }
    }

    private static void KeepFrame(ref ProfilerState state, long endTicks)
    {
        if (state.AreFramesHeld)
        {
            return;
        }

        if (state.IsNextFrameTheFirst)
        {
            state.IsNextFrameTheFirst = false;
            state.FirstKeptFrame = state.FrameNumber;
            state.EventCountsWhenLetGo[..].CopyTo(state.EventCountsBeforeTheFirst[..]);
        }

        state.NewestKeptFrame = state.FrameNumber;
        ref var frame = ref GetFrame(ref state, state.FrameNumber);
        frame.StartTicks = state.FrameStartTicks;
        frame.EndTicks = endTicks;
        frame.GpuStartTicks = 0;
        frame.GpuEndTicks = 0;
        ReadEventCounts(ref state, ref frame.EventCounts);
    }

    private static void ReserveEvents(ref ProfilerState state)
    {
        if (state.Events != 0)
        {
            return;
        }

        unsafe
        {
            var sizeBytes = (nuint)((long)KeptThreadCount * EventsPerThread * sizeof(ProfilerEvent));
            var events = MemoryPages.Reserve(sizeBytes);
            var isCommitted = events != null && MemoryPages.Commit(events, sizeBytes);
            if (!isCommitted)
            {
                if (events != null)
                {
                    MemoryPages.Release(events, sizeBytes);
                }

                Log.Warning("There's no memory for the profiler to keep what ran in the last frames, so a timeline of them is empty."u8);
                return;
            }

            state.Events = (nint)events;
        }
    }

    private static bool IsKept(long frameNumber)
    {
        if (!IsEnabled)
        {
            return false;
        }

        ref var state = ref State;
        var oldest = Math.Max(state.FirstKeptFrame, state.NewestKeptFrame - KeptFrameCount + 1);
        return frameNumber > 0 && frameNumber >= oldest && frameNumber <= state.NewestKeptFrame;
    }

    private static ref ProfilerFrame GetFrame(ref ProfilerState state, long number)
    {
        return ref state.Frames[(int)(number % ProfilerFrames.Length)];
    }

    private static ref ProfilerEvent GetEventSlot(
        ref ProfilerState state,
        int thread,
        long number)
    {
        var index = ((long)thread * EventsPerThread) + (number % EventsPerThread);
        unsafe
        {
            return ref ((ProfilerEvent*)state.Events)[index];
        }
    }
}
