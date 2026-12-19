// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class VulkanCommands
{
    public static void Barrier(nint commands, VkDependencyInfo* dependency)
    {
        unsafe
        {
            if (Checks.IsEnabled)
            {
                VulkanFunctions.CmdPipelineBarrier2(commands, dependency);
            }
            else
            {
                VulkanFunctions.CmdPipelineBarrier2Unchecked(commands, dependency);
            }
        }
    }

    public static void BindPipeline(
        nint commands,
        uint bindPoint,
        ulong pipeline)
    {
        unsafe
        {
            if (Checks.IsEnabled)
            {
                VulkanFunctions.CmdBindPipeline(commands, bindPoint, pipeline);
            }
            else
            {
                VulkanFunctions.CmdBindPipelineUnchecked(commands, bindPoint, pipeline);
            }
        }
    }

    public static void BindDescriptorSets(
        nint commands,
        uint bindPoint,
        ulong layout,
        uint firstSet,
        uint setCount,
        ulong* sets,
        uint offsetCount,
        uint* offsets)
    {
        unsafe
        {
            if (Checks.IsEnabled)
            {
                VulkanFunctions.CmdBindDescriptorSets(commands, bindPoint, layout, firstSet, setCount, sets, offsetCount, offsets);
            }
            else
            {
                VulkanFunctions.CmdBindDescriptorSetsUnchecked(commands, bindPoint, layout, firstSet, setCount, sets, offsetCount, offsets);
            }
        }
    }

    public static void PushConstants(
        nint commands,
        ulong layout,
        uint stages,
        uint offset,
        uint size,
        void* values)
    {
        unsafe
        {
            if (Checks.IsEnabled)
            {
                VulkanFunctions.CmdPushConstants(commands, layout, stages, offset, size, values);
            }
            else
            {
                VulkanFunctions.CmdPushConstantsUnchecked(commands, layout, stages, offset, size, values);
            }
        }
    }

    public static void SetViewport(
        nint commands,
        uint first,
        uint count,
        VkViewport* viewports)
    {
        unsafe
        {
            if (Checks.IsEnabled)
            {
                VulkanFunctions.CmdSetViewport(commands, first, count, viewports);
            }
            else
            {
                VulkanFunctions.CmdSetViewportUnchecked(commands, first, count, viewports);
            }
        }
    }

    public static void SetScissor(
        nint commands,
        uint first,
        uint count,
        VkRect2D* scissors)
    {
        unsafe
        {
            if (Checks.IsEnabled)
            {
                VulkanFunctions.CmdSetScissor(commands, first, count, scissors);
            }
            else
            {
                VulkanFunctions.CmdSetScissorUnchecked(commands, first, count, scissors);
            }
        }
    }

    public static void Draw(
        nint commands,
        uint vertexCount,
        uint instanceCount,
        uint firstVertex,
        uint firstInstance)
    {
        unsafe
        {
            if (Checks.IsEnabled)
            {
                VulkanFunctions.CmdDraw(commands, vertexCount, instanceCount, firstVertex, firstInstance);
            }
            else
            {
                VulkanFunctions.CmdDrawUnchecked(commands, vertexCount, instanceCount, firstVertex, firstInstance);
            }
        }
    }

    public static void DrawIndexed(
        nint commands,
        uint indexCount,
        uint instanceCount,
        uint firstIndex,
        int vertexOffset,
        uint firstInstance)
    {
        unsafe
        {
            if (Checks.IsEnabled)
            {
                VulkanFunctions.CmdDrawIndexed(commands, indexCount, instanceCount, firstIndex, vertexOffset, firstInstance);
            }
            else
            {
                VulkanFunctions.CmdDrawIndexedUnchecked(commands, indexCount, instanceCount, firstIndex, vertexOffset, firstInstance);
            }
        }
    }

    public static void BindIndexBuffer(
        nint commands,
        ulong buffer,
        ulong offset,
        uint indexType)
    {
        unsafe
        {
            if (Checks.IsEnabled)
            {
                VulkanFunctions.CmdBindIndexBuffer(commands, buffer, offset, indexType);
            }
            else
            {
                VulkanFunctions.CmdBindIndexBufferUnchecked(commands, buffer, offset, indexType);
            }
        }
    }

    public static void Dispatch(
        nint commands,
        uint groupCountX,
        uint groupCountY,
        uint groupCountZ)
    {
        unsafe
        {
            if (Checks.IsEnabled)
            {
                VulkanFunctions.CmdDispatch(commands, groupCountX, groupCountY, groupCountZ);
            }
            else
            {
                VulkanFunctions.CmdDispatchUnchecked(commands, groupCountX, groupCountY, groupCountZ);
            }
        }
    }
}
