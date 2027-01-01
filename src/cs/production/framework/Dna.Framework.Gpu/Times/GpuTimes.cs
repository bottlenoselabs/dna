// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuTimes
{
    public static bool AreAllTaken => State.TakenCount == Volatile.Read(ref State.AddedCount);

    private static ref GpuTimesState State => ref GpuDevice.Times;

    public static ref GpuTimeSlot Add(ulong completionValue)
    {
        ref var state = ref State;
        if (state.AddedCount - Volatile.Read(ref state.TakenCount) == GpuTimeSlots.Length)
        {
            return ref Unsafe.NullRef<GpuTimeSlot>();
        }

        ref var slot = ref GetSlot(ref state, state.AddedCount);
        slot.Time = new GpuTime { CompletionValue = completionValue };
        Volatile.Write(ref state.AddedCount, state.AddedCount + 1);
        return ref slot;
    }

    public static bool TryTake(ulong completedValue, out GpuTime time)
    {
        ref var state = ref State;
        while (state.TakenCount != Volatile.Read(ref state.AddedCount))
        {
            ref var slot = ref GetSlot(ref state, state.TakenCount);
            if (slot.Time.CompletionValue > completedValue || !GpuBackendNative.TryFinishTime(ref slot))
            {
                break;
            }

            time = slot.Time;
            Volatile.Write(ref state.TakenCount, state.TakenCount + 1);
            if (time.EndTicks > time.StartTicks && time.CompletionValue != 0)
            {
                return true;
            }
        }

        time = default;
        return false;
    }

    public static void Clear()
    {
        while (TryTake(ulong.MaxValue, out _))
        {
        }

        ref var state = ref State;
        for (var number = state.TakenCount; number < state.AddedCount; number++)
        {
            GetSlot(ref state, number).Time.CompletionValue = 0;
        }
    }

    private static ref GpuTimeSlot GetSlot(ref GpuTimesState state, long number)
    {
        return ref state.Slots[(int)(number % GpuTimeSlots.Length)];
    }
}
