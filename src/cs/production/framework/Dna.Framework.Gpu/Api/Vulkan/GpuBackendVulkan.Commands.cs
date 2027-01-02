// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendVulkan
{
    private const uint GraphicsBindPoint = 0;
    private const uint ComputeBindPoint = 1;
    private const ulong HostStage = 0x4000;
    private const ulong HostReadAccess = 0x2000;
    private const uint LoadClear = 1;
    private const uint StoreStore = 0;
    private const uint StoreDontCare = 1;
    private const uint ResolveAverage = 2;
    private const uint IndexUInt16 = 0;
    private const uint IndexUInt32 = 1;
    private const uint SubmitOnce = 1;

    public static Result CreateCommandPool(out GpuCommandPoolState state)
    {
        state = default;
        if (!CreateCommands(out state.Pool, out state.CommandBuffer))
        {
            DestroyCommandPool(state);
            return new Error(ErrorCode.NativeFunctionFailed, "Vulkan couldn't create a command pool."u8);
        }

        return Result.Success;
    }

    public static void DestroyCommandPool(in GpuCommandPoolState state)
    {
        unsafe
        {
            VulkanFunctions.DestroyCommandPool(Vulkan.Device, state.Pool, null);
        }

        VulkanTimes.DestroyQueries(state.Queries);
    }

    public static void ResetCommandPool(in GpuCommandPoolState state)
    {
        unsafe
        {
            _ = VulkanFunctions.ResetCommandPool(Vulkan.Device, state.Pool, 0);
        }
    }

    public static void BeginCommands(ref GpuCommandPoolState state)
    {
        Begin(state.CommandBuffer);
        if (state.IsTimed && state.Queries == 0)
        {
            state.Queries = VulkanTimes.CreateQueries();
            state.IsTimed = state.Queries != 0;
        }

        if (state.IsTimed)
        {
            VulkanTimes.WriteStart(state.CommandBuffer, state.Queries);
        }
    }

    public static void EndCommands(in GpuCommandPoolState state)
    {
        BarrierToHost(state.CommandBuffer);
        if (state.IsTimed)
        {
            VulkanTimes.WriteEnd(state.CommandBuffer, state.Queries);
        }

        unsafe
        {
            _ = VulkanFunctions.EndCommandBuffer(state.CommandBuffer);
        }
    }

    public static void BeginRenderPass(ref GpuCommandPoolState state, in GpuRenderPass renderPass)
    {
        ref var size = ref state.HasColor ? ref renderPass.ColorTarget.State : ref renderPass.DepthTarget.State;
        var commands = state.CommandBuffer;
        Barrier(commands);
        var clearValues = renderPass.GetClearValues();
        var clearColor = new VkClearValue
        {
            RedOrDepth = clearValues.X,
            Green = clearValues.Y,
            Blue = clearValues.Z,
            Alpha = clearValues.W
        };
        var colorAttachment = new VkRenderingAttachmentInfo
        {
            Type = VkStructureType.RenderingAttachmentInfo,
            ImageView = state.HasColor ? size.View : 0,
            ImageLayout = GeneralLayout,
            ResolveMode = state.HasResolveTarget ? ResolveAverage : 0,
            ResolveImageView = state.HasResolveTarget ? renderPass.ResolveTarget.State.View : 0,
            ResolveImageLayout = state.HasResolveTarget ? GeneralLayout : UndefinedLayout,
            LoadOp = LoadClear,
            StoreOp = state.IsMultisampled ? StoreDontCare : StoreStore,
            ClearValue = clearColor
        };
        var depthAttachment = new VkRenderingAttachmentInfo
        {
            Type = VkStructureType.RenderingAttachmentInfo,
            ImageView = state.HasDepth ? renderPass.DepthTarget.State.View : 0,
            ImageLayout = GeneralLayout,
            LoadOp = LoadClear,
            StoreOp = state.IsDepthKept ? StoreStore : StoreDontCare,
            ClearValue = new VkClearValue { RedOrDepth = renderPass.ClearDepth }
        };
        var area = new VkRect2D
        {
            Width = (uint)size.Width,
            Height = (uint)size.Height
        };
        var renderingInfo = new VkRenderingInfo
        {
            Type = VkStructureType.RenderingInfo,
            RenderArea = area,
            LayerCount = 1,
            ColorAttachmentCount = state.HasColor ? 1u : 0u,
            ColorAttachments = &colorAttachment,
            DepthAttachment = state.HasDepth ? &depthAttachment : null
        };
        var wholeTarget = new GpuViewport { Size = new Vector2(size.Width, size.Height) };
        unsafe
        {
            VulkanFunctions.CmdBeginRendering(commands, &renderingInfo);
            VulkanCommands.SetScissor(commands, 0, 1, &area);
        }

        SetViewport(state, wholeTarget);
        BindDescriptors(commands, GraphicsBindPoint);
    }

    public static void SetViewport(in GpuCommandPoolState state, in GpuViewport viewport)
    {
        var vulkanViewport = new VkViewport
        {
            X = viewport.Position.X,
            Y = viewport.Position.Y + viewport.Size.Y,
            Width = viewport.Size.X,
            Height = -viewport.Size.Y,
            MaxDepth = 1
        };
        unsafe
        {
            VulkanCommands.SetViewport(state.CommandBuffer, 0, 1, &vulkanViewport);
        }
    }

    public static void BindRenderPipeline(
        in GpuCommandPoolState state,
        in GpuRenderPipelineState pipeline,
        bool usesDepth)
    {
        var chosen = state.HasDepth ? pipeline.DepthPipeline : pipeline.Pipeline;
        unsafe
        {
            VulkanCommands.BindPipeline(state.CommandBuffer, GraphicsBindPoint, chosen);
        }
    }

    public static void Draw(
        in GpuCommandPoolState state,
        ulong arguments,
        int vertexCount,
        int instanceCount)
    {
        PushArguments(state.CommandBuffer, arguments);
        unsafe
        {
            VulkanCommands.Draw(state.CommandBuffer, (uint)vertexCount, (uint)instanceCount, 0, 0);
        }
    }

    public static void DrawIndexed(
        in GpuCommandPoolState state,
        ulong arguments,
        ulong indices,
        int indexCount,
        GpuIndexFormat indexFormat,
        int instanceCount)
    {
        if (!FindHeap(indices, out var buffer, out var offset))
        {
            Checks.Fail("A draw's indexes at {0:x16} aren't in a GPU heap."u8, indices);
            return;
        }

        PushArguments(state.CommandBuffer, arguments);
        unsafe
        {
            VulkanCommands.BindIndexBuffer(state.CommandBuffer, buffer, offset, indexFormat == GpuIndexFormat.UInt32 ? IndexUInt32 : IndexUInt16);
            VulkanCommands.DrawIndexed(state.CommandBuffer, (uint)indexCount, (uint)instanceCount, 0, 0, 0);
        }
    }

    public static void EndRenderPass(ref GpuCommandPoolState state)
    {
        unsafe
        {
            VulkanFunctions.CmdEndRendering(state.CommandBuffer);
        }

        Barrier(state.CommandBuffer);
    }

    public static void Compute(
        in GpuCommandPoolState state,
        in GpuComputePipelineState pipeline,
        ulong arguments,
        int width,
        int height)
    {
        var commands = state.CommandBuffer;
        var groupCountX = (uint)((width + pipeline.GroupWidth - 1) / pipeline.GroupWidth);
        var groupCountY = (uint)((height + pipeline.GroupHeight - 1) / pipeline.GroupHeight);
        Barrier(commands);
        unsafe
        {
            VulkanCommands.BindPipeline(commands, ComputeBindPoint, pipeline.Pipeline);
        }

        BindDescriptors(commands, ComputeBindPoint);
        PushArguments(commands, arguments);
        unsafe
        {
            VulkanCommands.Dispatch(commands, groupCountX, groupCountY, 1);
        }

        Barrier(commands);
    }

    public static void CopyToTexture(
        in GpuCommandPoolState state,
        in GpuHeapState heap,
        long offset,
        in GpuTextureState texture)
    {
        var region = new VkBufferImageCopy
        {
            BufferOffset = (ulong)offset,
            ImageSubresource = ColorLevel(0),
            ImageExtent = ToExtent(texture.Width, texture.Height)
        };
        Barrier(state.CommandBuffer);
        unsafe
        {
            VulkanFunctions.CmdCopyBufferToImage(state.CommandBuffer, heap.Buffer, texture.Image, GeneralLayout, 1, &region);
        }

        Barrier(state.CommandBuffer);
    }

    public static void GenerateMipmaps(in GpuCommandPoolState state, GpuTexture texture)
    {
        ref var textureState = ref texture.State;
        var commands = state.CommandBuffer;
        var width = textureState.Width;
        var height = textureState.Height;
        for (var level = 1; level < textureState.MipmapCount; level++)
        {
            var smallerWidth = Math.Max(width / 2, 1);
            var smallerHeight = Math.Max(height / 2, 1);
            var blit = new VkImageBlit
            {
                SourceSubresource = ColorLevel(level - 1),
                SourceEnd = ToCorner(width, height),
                DestinationSubresource = ColorLevel(level),
                DestinationEnd = ToCorner(smallerWidth, smallerHeight)
            };
            Barrier(commands);
            unsafe
            {
                VulkanFunctions.CmdBlitImage(commands, textureState.Image, GeneralLayout, textureState.Image, GeneralLayout, 1, &blit, FilterLinear);
            }

            width = smallerWidth;
            height = smallerHeight;
        }

        Barrier(commands);
    }

    public static void Submit(
        in GpuCommandPoolState commands,
        ref GpuTimelineState completion,
        ulong completionValue)
    {
        AddTime(commands, completionValue);
        var commandInfo = new VkCommandBufferSubmitInfo
        {
            Type = VkStructureType.CommandBufferSubmitInfo,
            CommandBuffer = commands.CommandBuffer
        };
        var signalInfo = new VkSemaphoreSubmitInfo
        {
            Type = VkStructureType.SemaphoreSubmitInfo,
            Semaphore = completion.Semaphore,
            Value = completionValue,
            StageMask = AllCommandsStage
        };
        var submitInfo = new VkSubmitInfo2
        {
            Type = VkStructureType.SubmitInfo2,
            CommandBufferInfoCount = 1,
            CommandBufferInfos = &commandInfo,
            SignalSemaphoreInfoCount = 1,
            SignalSemaphoreInfos = &signalInfo
        };
        _queueLock.Enter();
        unsafe
        {
            _ = VulkanFunctions.QueueSubmit2(Vulkan.Queue, 1, &submitInfo, 0);
        }

        _queueLock.Exit();
    }

    private static bool CreateImmediateCommands(out Error error)
    {
        error = default;
        if (!CreateCommands(out _immediatePool, out _immediateCommands))
        {
            error = new Error(ErrorCode.NativeFunctionFailed, "Vulkan couldn't create a command pool."u8);
            return false;
        }

        return true;
    }

    private static bool CreateCommands(out ulong pool, out nint commandBuffer)
    {
        commandBuffer = 0;
        var poolInfo = new VkCommandPoolCreateInfo
        {
            Type = VkStructureType.CommandPoolCreateInfo,
            QueueFamilyIndex = Vulkan.QueueFamily
        };
        ulong createdPool = 0;
        nint createdCommands = 0;
        unsafe
        {
            var result = VulkanFunctions.CreateCommandPool(Vulkan.Device, &poolInfo, null, &createdPool);
            if (result == 0)
            {
                var allocateInfo = new VkCommandBufferAllocateInfo
                {
                    Type = VkStructureType.CommandBufferAllocateInfo,
                    CommandPool = createdPool,
                    Level = PrimaryCommands,
                    CommandBufferCount = 1
                };
                result = VulkanFunctions.AllocateCommandBuffers(Vulkan.Device, &allocateInfo, &createdCommands);
            }

            pool = createdPool;
            commandBuffer = createdCommands;
            return result == 0;
        }
    }

    private static void Begin(nint commandBuffer)
    {
        var beginInfo = new VkCommandBufferBeginInfo
        {
            Type = VkStructureType.CommandBufferBeginInfo,
            Flags = SubmitOnce
        };
        unsafe
        {
            _ = VulkanFunctions.BeginCommandBuffer(commandBuffer, &beginInfo);
        }
    }

    private static nint BeginImmediate()
    {
        _queueLock.Enter();
        unsafe
        {
            _ = VulkanFunctions.ResetCommandPool(Vulkan.Device, _immediatePool, 0);
        }

        Begin(_immediateCommands);
        return _immediateCommands;
    }

    private static void EndImmediate()
    {
        var commandInfo = new VkCommandBufferSubmitInfo
        {
            Type = VkStructureType.CommandBufferSubmitInfo,
            CommandBuffer = _immediateCommands
        };
        var submitInfo = new VkSubmitInfo2
        {
            Type = VkStructureType.SubmitInfo2,
            CommandBufferInfoCount = 1,
            CommandBufferInfos = &commandInfo
        };
        unsafe
        {
            _ = VulkanFunctions.EndCommandBuffer(_immediateCommands);
            _ = VulkanFunctions.QueueSubmit2(Vulkan.Queue, 1, &submitInfo, 0);
            _ = VulkanFunctions.QueueWaitIdle(Vulkan.Queue);
        }

        _queueLock.Exit();
    }

    private static void Barrier(nint commands)
    {
        Barrier(commands, AllCommandsStage, MemoryReadAccess | MemoryWriteAccess);
    }

    private static void BarrierToHost(nint commands)
    {
        Barrier(commands, HostStage, HostReadAccess);
    }

    private static void Barrier(
        nint commands,
        ulong destinationStage,
        ulong destinationAccess)
    {
        var barrier = new VkMemoryBarrier2
        {
            Type = VkStructureType.MemoryBarrier2,
            SourceStageMask = AllCommandsStage,
            SourceAccessMask = MemoryWriteAccess,
            DestinationStageMask = destinationStage,
            DestinationAccessMask = destinationAccess
        };
        var dependencyInfo = new VkDependencyInfo
        {
            Type = VkStructureType.DependencyInfo,
            MemoryBarrierCount = 1,
            MemoryBarriers = &barrier
        };
        unsafe
        {
            VulkanCommands.Barrier(commands, &dependencyInfo);
        }
    }
}
