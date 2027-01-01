// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendVulkan
{
    public static bool HasTimes => VulkanTimes.IsAvailable;

    public static bool TryFinishTime(ref GpuTimeSlot slot)
    {
        VulkanTimes.Read(slot.Queries, ref slot.Time);
        return true;
    }

    private static void AddTime(in GpuCommandPoolState commands, ulong completionValue)
    {
        if (!commands.IsTimed)
        {
            return;
        }

        ref var slot = ref GpuTimes.Add(completionValue);
        if (!Unsafe.IsNullRef(ref slot))
        {
            slot.Queries = commands.Queries;
        }
    }
}
