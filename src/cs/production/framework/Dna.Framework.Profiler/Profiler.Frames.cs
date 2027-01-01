// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    internal const int EventsPerThread = 2048;
    internal const int FramesKeptAroundTheShown = 2;
    internal const int KeptFrameCount = ProfilerFrames.Length - (FramesKeptAroundTheShown * 2) - 1;

    private const int EventsKeptForWriting = EventsPerThread / 8;
    private const int ReadableEventsPerThread = EventsPerThread - EventsKeptForWriting;

    internal static long NewestFrameNumber => IsEnabled ? State.NewestKeptFrame : 0;

    internal static int ThreadCount => IsEnabled ? State.WorkerCount + 1 : 0;

    internal static void RecordForTimeHistory(bool isRecorded)
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        state.IsWantedByTimeHistory = isRecorded;
        if (!isRecorded)
        {
            ForgetFrames(ref state);
        }
    }

    internal static void HoldFrames(bool areHeld)
    {
        if (IsEnabled)
        {
            State.AreFramesHeld = areHeld;
        }
    }

    internal static void SetShownFrame(long number)
    {
        if (IsEnabled)
        {
            State.ShownFrame = number;
        }
    }

    internal static bool IsFrameKept(long number)
    {
        return IsEnabled && !Unsafe.IsNullRef(ref FindFrame(ref State, number));
    }

    internal static bool TryGetFrame(
        long number,
        out long startTicks,
        out long endTicks)
    {
        startTicks = 0;
        endTicks = 0;
        if (!IsFrameKept(number))
        {
            return false;
        }

        ref var frame = ref FindFrame(ref State, number);
        startTicks = frame.StartTicks;
        endTicks = frame.EndTicks;
        return true;
    }

    internal static long FindNextFrame(long number, int direction)
    {
        if (!IsEnabled)
        {
            return number;
        }

        var next = number;
        var smallestDistance = long.MaxValue;
        for (var i = 0; i < ProfilerFrames.Length; i++)
        {
            var found = State.Frames[i].Number;
            var distance = (found - number) * direction;
            if (distance > 0 && distance < smallestDistance && IsFrameKept(found))
            {
                smallestDistance = distance;
                next = found;
            }
        }

        return next;
    }

    internal static long FindSlowestFrame()
    {
        if (!IsEnabled)
        {
            return 0;
        }

        var slowest = 0L;
        var mostTicks = -1L;
        for (var i = 0; i < ProfilerFrames.Length; i++)
        {
            var number = State.Frames[i].Number;
            if (TryGetFrame(number, out var startTicks, out var endTicks) && endTicks - startTicks > mostTicks)
            {
                mostTicks = endTicks - startTicks;
                slowest = number;
            }
        }

        return slowest;
    }

    internal static int GetFramePosition(long number, out int frameCount)
    {
        frameCount = 0;
        if (!IsEnabled)
        {
            return 0;
        }

        var position = 0;
        for (var i = 0; i < ProfilerFrames.Length; i++)
        {
            var found = State.Frames[i].Number;
            if (IsFrameKept(found))
            {
                frameCount++;
                position += found <= number ? 1 : 0;
            }
        }

        return position;
    }

    internal static ReadOnlySpan<ProfilerEvent> GetEvents(long frameNumber, int thread)
    {
        if (!IsFrameKept(frameNumber) || thread < 0 || thread >= ProfilerThreads.Length)
        {
            return default;
        }

        ref var frame = ref FindFrame(ref State, frameNumber);
        ref readonly var kept = ref frame.Threads[thread];
        return frame.Events.AsSpan().Slice(kept.FirstEvent, kept.EventCount);
    }

    internal static long CountLostEvents(long frameNumber)
    {
        if (!IsFrameKept(frameNumber))
        {
            return 0;
        }

        var count = 0L;
        ref var frame = ref FindFrame(ref State, frameNumber);
        for (var thread = 0; thread < ProfilerThreads.Length; thread++)
        {
            count += frame.Threads[thread].LostEventCount;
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
        var events = GetEvents(frameNumber, thread);
        for (var i = events.Length - 1; i >= 0; i--)
        {
            ref readonly var added = ref events[i];
            var startTicks = Math.Max(added.StartTicks, frameStart);
            busyTicks += Math.Max(Math.Min(added.EndTicks, busyStart) - startTicks, 0);
            busyStart = Math.Min(busyStart, startTicks);
        }

        return busyTicks;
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
        if (state.Events == 0 || thread >= ProfilerThreads.Length)
        {
            return;
        }

        ref var eventCount = ref state.Threads[thread].EventCount;
        ref var added = ref GetEventsOf(ref state, thread)[(int)(eventCount % EventsPerThread)];
        added.Name = name;
        added.StartTicks = startTicks;
        added.EndTicks = endTicks;
        added.Depth = depth;
        Volatile.Write(ref eventCount, eventCount + 1);
    }

    private static void KeepFrame(
        ref ProfilerState state,
        long endTicks,
        ref MemoryStack memory,
        MemoryAllocator allocator)
    {
        var isKept = state.IsWantedByTimeHistory && !state.AreFramesHeld;
        if (isKept && !memory.IsAlive && allocator.IsAlive)
        {
            memory = MemoryStack.Create(allocator);
        }

        if (!isKept || !memory.IsAlive)
        {
            SkipEvents(ref state);
            return;
        }

        state.NewestKeptFrame = state.FrameNumber;
        ref var frame = ref FindFreeFrame(ref state);
        frame = default;
        frame.Number = state.FrameNumber;
        frame.StartTicks = state.FrameStartTicks;
        frame.EndTicks = endTicks;
        EndOpenStages(ref state, endTicks);
        state.Stages[..].CopyTo(frame.Stages[..]);
        var eventCount = TakeEvents(ref state, ref frame.Threads);
        frame.Events = memory.CreateArrayBounded<ProfilerEvent>(eventCount);
        for (var thread = 0; thread < ProfilerThreads.Length; thread++)
        {
            CopyEvents(ref state, thread, ref frame);
        }
    }

    private static int TakeEvents(ref ProfilerState state, ref ProfilerFrameThreads threads)
    {
        var eventCount = 0;
        for (var thread = 0; thread < ProfilerThreads.Length; thread++)
        {
            var end = Volatile.Read(ref state.Threads[thread].EventCount);
            ref var taken = ref state.TakenEventCounts[thread];
            var newCount = end - taken;
            taken = end;
            ref var kept = ref threads[thread];
            kept.FirstEvent = eventCount;
            kept.EventCount = (int)Math.Min(newCount, ReadableEventsPerThread);
            kept.LostEventCount = newCount - kept.EventCount;
            eventCount += kept.EventCount;
        }

        return eventCount;
    }

    private static void CopyEvents(
        ref ProfilerState state,
        int thread,
        ref ProfilerFrame frame)
    {
        var count = frame.Threads[thread].EventCount;
        if (count == 0)
        {
            return;
        }

        var events = GetEventsOf(ref state, thread);
        var first = (int)((state.TakenEventCounts[thread] - count) % EventsPerThread);
        var countToTheEnd = Math.Min(count, EventsPerThread - first);
        _ = frame.Events.AddRange(events.Slice(first, countToTheEnd));
        _ = frame.Events.AddRange(events[..(count - countToTheEnd)]);
    }

    private static void SkipEvents(ref ProfilerState state)
    {
        for (var thread = 0; thread < ProfilerThreads.Length; thread++)
        {
            state.TakenEventCounts[thread] = Volatile.Read(ref state.Threads[thread].EventCount);
        }
    }

    private static void ForgetFrames(ref ProfilerState state)
    {
        state.NewestKeptFrame = 0;
        state.ShownFrame = 0;
        foreach (ref var frame in state.Frames[..])
        {
            frame.Number = 0;
        }
    }

    private static ref ProfilerFrame FindFrame(ref ProfilerState state, long number)
    {
        if (IsNumberKept(ref state, number))
        {
            foreach (ref var frame in state.Frames[..])
            {
                if (frame.Number == number && frame.Events.IsAlive)
                {
                    return ref frame;
                }
            }
        }

        return ref Unsafe.NullRef<ProfilerFrame>();
    }

    private static ref ProfilerFrame FindFreeFrame(ref ProfilerState state)
    {
        var free = 0;
        for (var i = 0; i < ProfilerFrames.Length; i++)
        {
            var number = state.Frames[i].Number;
            if (number == state.FrameNumber)
            {
                return ref state.Frames[i];
            }

            free = IsNumberKept(ref state, number) ? free : i;
        }

        return ref state.Frames[free];
    }

    private static bool IsNumberKept(ref ProfilerState state, long number)
    {
        var isAroundTheShown = state.ShownFrame > 0 && Math.Abs(number - state.ShownFrame) <= FramesKeptAroundTheShown;
        return number > 0 && (isAroundTheShown || number > state.NewestKeptFrame - KeptFrameCount);
    }

    private static void ReserveEvents(ref ProfilerState state)
    {
        if (state.Events != 0)
        {
            return;
        }

        unsafe
        {
            var sizeBytes = (nuint)((long)ProfilerThreads.Length * EventsPerThread * sizeof(ProfilerEvent));
            var events = MemoryPages.Reserve(sizeBytes);
            var isCommitted = events != null && MemoryPages.Commit(events, sizeBytes);
            if (!isCommitted)
            {
                if (events != null)
                {
                    MemoryPages.Release(events, sizeBytes);
                }

                Log.Warning("There's no memory for the profiler to keep what ran in the last frames, so the time history is empty."u8);
                return;
            }

            state.Events = (nint)events;
        }
    }

    private static Span<ProfilerEvent> GetEventsOf(ref ProfilerState state, int thread)
    {
        unsafe
        {
            var events = (ProfilerEvent*)state.Events + ((long)thread * EventsPerThread);
            return new Span<ProfilerEvent>(events, EventsPerThread);
        }
    }
}
