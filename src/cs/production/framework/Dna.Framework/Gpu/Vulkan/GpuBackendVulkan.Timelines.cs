// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendVulkan
{
    private const uint TimelineSemaphore = 1;

    public static Result CreateTimeline(out GpuTimelineState state)
    {
        state = default;
        var typeInfo = new VkSemaphoreTypeCreateInfo
        {
            Type = VkStructureType.SemaphoreTypeCreateInfo,
            SemaphoreType = TimelineSemaphore
        };
        var semaphoreInfo = new VkSemaphoreCreateInfo
        {
            Type = VkStructureType.SemaphoreCreateInfo,
            Next = &typeInfo
        };
        ulong semaphore = 0;
        unsafe
        {
            if (VulkanFunctions.CreateSemaphore(Vulkan.Device, &semaphoreInfo, null, &semaphore) != 0)
            {
                return new Error(ErrorCode.NativeFunctionFailed, "Vulkan couldn't create a semaphore for a timeline."u8);
            }
        }

        state.Semaphore = semaphore;
        return Result.Success;
    }

    public static void DestroyTimeline(in GpuTimelineState state)
    {
        unsafe
        {
            VulkanFunctions.DestroySemaphore(Vulkan.Device, state.Semaphore, null);
        }
    }

    public static ulong GetCompletedValue(ref GpuTimelineState state)
    {
        ulong value = 0;
        unsafe
        {
            _ = VulkanFunctions.GetSemaphoreCounterValue(Vulkan.Device, state.Semaphore, &value);
        }

        return value;
    }

    public static void WaitForTimeline(in GpuTimelineState state, ulong value)
    {
        var semaphore = state.Semaphore;
        var waitInfo = new VkSemaphoreWaitInfo
        {
            Type = VkStructureType.SemaphoreWaitInfo,
            SemaphoreCount = 1,
            Semaphores = &semaphore,
            Values = &value
        };
        unsafe
        {
            _ = VulkanFunctions.WaitSemaphores(Vulkan.Device, &waitInfo, WaitForever);
        }
    }
}
