// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendMetal
{
    public static bool HasTimes => true;

    public static bool TryFinishTime(ref GpuTimeSlot slot)
    {
        return Volatile.Read(ref slot.IsFinished) != 0;
    }

    private static void CommitTimed(nint commandBuffer, ref GpuTimeSlot slot)
    {
        slot.IsFinished = 0;
        var isNew = slot.CommitOptions == 0;
        if (isNew)
        {
            slot.CommitOptions = Objects.New("MTL4CommitOptions"u8);
            PrepareFeedback(ref slot);
        }

        unsafe
        {
            ObjectiveC.SendVoid(slot.CommitOptions, MetalSelectors.AddFeedbackHandler, (nint)Unsafe.AsPointer(ref slot.Feedback));
        }

        ObjectiveC.SendVoid(
            _queue,
            MetalSelectors.CommitCountOptions,
            (nint)(&commandBuffer),
            1,
            slot.CommitOptions);
    }

    private static void PrepareFeedback(ref GpuTimeSlot slot)
    {
        unsafe
        {
            slot.FeedbackDescriptor.Size = (nuint)sizeof(BlockLiteral);
            slot.Feedback = new BlockLiteral
            {
                Class = ObjectiveC.Class("__NSGlobalBlock__"u8),
                Flags = BlockLiteral.IsGlobal,
                Invoke = (delegate* unmanaged<BlockLiteral*, nint, void>)&FinishTime,
                Descriptor = (BlockDescriptor*)Unsafe.AsPointer(ref slot.FeedbackDescriptor),
                Context = Unsafe.AsPointer(ref slot)
            };
        }
    }

    [UnmanagedCallersOnly]
    private static void FinishTime(BlockLiteral* block, nint feedback)
    {
        unsafe
        {
            ref var slot = ref *(GpuTimeSlot*)block->Context;
            slot.Time.StartTicks = ToTicks(ObjectiveC.SendDouble(feedback, MetalSelectors.GpuStartTime));
            slot.Time.EndTicks = ToTicks(ObjectiveC.SendDouble(feedback, MetalSelectors.GpuEndTime));
            Volatile.Write(ref slot.IsFinished, 1);
        }
    }

    private static long ToTicks(double seconds)
    {
        return (long)(seconds * Stopwatch.Frequency);
    }
}
