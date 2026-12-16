// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuBackend
{
    public const GpuApi Api = GpuApi.Vulkan;

    private const int MaximumNameLength = 127;
    private const int ArgumentsSize = sizeof(ulong);
    private const uint SamplerBinding = 0;
    private const uint TextureBinding = 1;
    private const uint WritableTextureBinding = 2;
    private const uint SamplerDescriptor = 0;
    private const uint TextureDescriptor = 2;
    private const uint WritableTextureDescriptor = 3;
    private const uint ShaderStages = 0x1 | 0x10 | 0x20;
    private const uint VertexShader = 0x1;
    private const uint FragmentShader = 0x10;
    private const uint ComputeShader = 0x20;
    private const uint UpdateAfterBindPool = 2;
    private const uint UpdateAfterBind = 1;
    private const uint UpdateUnusedWhilePending = 2;
    private const uint PartiallyBound = 4;
    private const uint GraphicsBindPoint = 0;
    private const uint ComputeBindPoint = 1;
    private const uint TransferSourceUsage = 0x1;
    private const uint TransferDestinationUsage = 0x2;
    private const uint SampledUsage = 0x4;
    private const uint StorageImageUsage = 0x8;
    private const uint ColorTargetUsage = 0x10;
    private const uint DepthTargetUsage = 0x20;
    private const uint StorageBufferUsage = 0x20;
    private const uint IndexBufferUsage = 0x40;
    private const uint DeviceAddressUsage = 0x20000;
    private const uint DeviceAddressMemory = 2;
    private const uint FormatRgba8Unorm = 37;
    private const uint FormatRgba8Srgb = 43;
    private const uint FormatBgra8Srgb = 50;
    private const uint FormatDepth32Float = 126;
    private const uint Image2D = 1;
    private const uint View2D = 1;
    private const uint UndefinedLayout = 0;
    private const uint GeneralLayout = 1;
    private const uint ColorAspect = 1;
    private const uint DepthAspect = 2;
    private const uint OneSample = 1;
    private const uint IgnoredQueueFamily = uint.MaxValue;
    private const ulong AllCommandsStage = 0x10000;
    private const ulong HostStage = 0x4000;
    private const ulong MemoryReadAccess = 0x8000;
    private const ulong MemoryWriteAccess = 0x10000;
    private const ulong HostReadAccess = 0x2000;
    private const uint LoadClear = 1;
    private const uint StoreStore = 0;
    private const uint StoreDontCare = 1;
    private const uint TriangleList = 3;
    private const uint AllColorChannels = 0xF;
    private const uint DynamicViewport = 0;
    private const uint DynamicScissor = 1;
    private const uint CompareAlways = 7;
    private const uint IndexUInt16 = 0;
    private const uint IndexUInt32 = 1;
    private const uint FilterNearest = 0;
    private const uint FilterLinear = 1;
    private const uint AddressRepeat = 0;
    private const uint AddressMirror = 1;
    private const uint AddressClamp = 2;
    private const float NoMipmapsLod = 0.25f;
    private const float AllMipmapsLod = 1000f;
    private const uint TimelineSemaphore = 1;
    private const uint PrimaryCommands = 0;
    private const uint SubmitOnce = 1;
    private const ulong WaitForever = ulong.MaxValue;
    private const int NotSupportedLayout = int.MinValue;
    private const uint MinimumTextureCount = 64;

    private static int _samplerCount;
    private static int _textureCount;
    private static ulong _descriptorSetLayout;
    private static ulong _descriptorPool;
    private static ulong _descriptorSet;
    private static ulong _pipelineLayout;
    private static ulong _immediatePool;
    private static nint _immediateCommands;
    private static VulkanSlots _textureSlots;
    private static VulkanSlots _samplerSlots;
    private static MemoryLock _queueLock;
    private static MemoryLock _descriptorLock;

    public static Result Initialize(in GpuOptions options)
    {
        if (!VulkanDevice.Create(out var error) || !CreateDescriptors(out error) || !CreateImmediateCommands(out error))
        {
            return Result.FromError(error);
        }

        if (!_textureSlots.Initialize(Memory.Allocator, _textureCount) ||
            !_samplerSlots.Initialize(Memory.Allocator, _samplerCount))
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left to keep track of the GPU's textures and samplers."u8);
        }

        return Result.Success;
    }

    public static void Shutdown()
    {
        var device = VulkanDevice.Device;
        if (device != 0)
        {
            unsafe
            {
                VulkanFunctions.DestroyCommandPool(device, _immediatePool, null);
                VulkanFunctions.DestroyPipelineLayout(device, _pipelineLayout, null);
                VulkanFunctions.DestroyDescriptorPool(device, _descriptorPool, null);
                VulkanFunctions.DestroyDescriptorSetLayout(device, _descriptorSetLayout, null);
            }
        }

        VulkanDevice.Destroy();
        _textureSlots.Destroy();
        _samplerSlots.Destroy();
        _immediatePool = 0;
        _immediateCommands = 0;
        _pipelineLayout = 0;
        _descriptorSet = 0;
        _descriptorPool = 0;
        _descriptorSetLayout = 0;
    }

    public static void WaitIdle()
    {
        if (VulkanDevice.Queue == 0)
        {
            return;
        }

        _queueLock.Enter();
        unsafe
        {
            _ = VulkanFunctions.QueueWaitIdle(VulkanDevice.Queue);
        }

        _queueLock.Exit();
    }

    public static Result CreateHeap(ref GpuHeapState state)
    {
        if (!CreateBuffer(state.Size, StorageBufferUsage | IndexBufferUsage | TransferSourceUsage | TransferDestinationUsage | DeviceAddressUsage, out state.Buffer, out state.Memory, out var address))
        {
            return new Error(ErrorCode.OutOfMemory, "The GPU has no memory left for a heap of that size."u8);
        }

        state.CpuAddress = (byte*)address;
        var addressInfo = new VkBufferDeviceAddressInfo
        {
            Type = VkStructureType.BufferDeviceAddressInfo,
            Buffer = state.Buffer
        };
        unsafe
        {
            state.GpuAddress = VulkanFunctions.GetBufferDeviceAddress(VulkanDevice.Device, &addressInfo);
        }

        return Result.Success;
    }

    public static void DestroyHeap(in GpuHeapState state)
    {
        DestroyBuffer(state.Buffer, state.Memory);
    }

    public static Result CreateTexture(
        in GpuTextureOptions options,
        bool isRenderTarget,
        ref GpuTextureState state)
    {
        var isDepth = options.Format == GpuFormat.Depth32Float;
        var largestSide = (uint)Math.Max(options.Width, options.Height);
        var mipmapCount = options.HasMipmaps ? BitOperations.Log2(largestSide) + 1 : 1;
        var usage = isDepth ? DepthTargetUsage : SampledUsage | TransferSourceUsage | TransferDestinationUsage;
        if (!isDepth && isRenderTarget)
        {
            usage |= ColorTargetUsage;
        }

        if (options.IsWrittenByShaders)
        {
            usage |= StorageImageUsage;
        }

        var aspect = isDepth ? DepthAspect : ColorAspect;
        var format = ToFormat(options.Format);
        if (!CreateImage(options, format, usage, mipmapCount, ref state))
        {
            DestroyTexture(state);
            return new Error(ErrorCode.OutOfMemory, "The GPU has no memory left for a texture of that size."u8);
        }

        state.View = CreateView(state.Image, format, aspect, (uint)mipmapCount);
        state.WritableView = options.IsWrittenByShaders ? CreateView(state.Image, format, aspect, 1) : 0;
        var slot = _textureSlots.Take();
        if (state.View == 0 || (options.IsWrittenByShaders && state.WritableView == 0) || slot == 0)
        {
            _textureSlots.Give(slot);
            DestroyTexture(state);
            return new Error(ErrorCode.OutOfMemory, "The GPU has no room left for a texture."u8);
        }

        state.MipmapCount = mipmapCount;
        state.GpuId = slot;
        if (!isDepth)
        {
            WriteTextureDescriptor(TextureBinding, TextureDescriptor, slot, state.View);
        }

        if (state.WritableView != 0)
        {
            WriteTextureDescriptor(WritableTextureBinding, WritableTextureDescriptor, slot, state.WritableView);
        }

        PrepareLayout(state.Image, aspect, (uint)mipmapCount);
        return Result.Success;
    }

    public static void DestroyTexture(in GpuTextureState state)
    {
        var device = VulkanDevice.Device;
        unsafe
        {
            VulkanFunctions.DestroyImageView(device, state.WritableView, null);
            VulkanFunctions.DestroyImageView(device, state.View, null);
            VulkanFunctions.DestroyImage(device, state.Image, null);
            VulkanFunctions.FreeMemory(device, state.Memory, null);
        }

        _textureSlots.Give((uint)state.GpuId);
    }

    public static Result CreateSampler(in GpuSamplerOptions options, out GpuSamplerState state)
    {
        state = default;
        var filter = options.Filter == GpuFilter.Linear ? FilterLinear : FilterNearest;
        var address = options.Wrap switch
        {
            GpuWrap.Repeat => AddressRepeat,
            GpuWrap.Mirror => AddressMirror,
            _ => AddressClamp
        };
        var samplerInfo = new VkSamplerCreateInfo
        {
            Type = VkStructureType.SamplerCreateInfo,
            MagFilter = filter,
            MinFilter = filter,
            MipmapMode = options.MipmapFilter == GpuMipmapFilter.Linear ? FilterLinear : FilterNearest,
            AddressModeU = address,
            AddressModeV = address,
            AddressModeW = address,
            MaxLod = options.MipmapFilter == GpuMipmapFilter.None ? NoMipmapsLod : AllMipmapsLod
        };
        ulong sampler = 0;
        unsafe
        {
            if (VulkanFunctions.CreateSampler(VulkanDevice.Device, &samplerInfo, null, &sampler) != 0)
            {
                return new Error(ErrorCode.NativeFunctionFailed, "Vulkan couldn't create the sampler."u8);
            }
        }

        var slot = _samplerSlots.Take();
        if (slot == 0)
        {
            unsafe
            {
                VulkanFunctions.DestroySampler(VulkanDevice.Device, sampler, null);
            }

            return new Error(ErrorCode.OutOfMemory, "The GPU has no room left for a sampler."u8);
        }

        state.Sampler = sampler;
        state.GpuId = slot;
        WriteSamplerDescriptor(slot, sampler);
        return Result.Success;
    }

    public static void DestroySampler(in GpuSamplerState state)
    {
        unsafe
        {
            VulkanFunctions.DestroySampler(VulkanDevice.Device, state.Sampler, null);
        }

        _samplerSlots.Give((uint)state.GpuId);
    }

    public static Result PrepareMipmaps(GpuFormat format)
    {
        return Result.Success;
    }

    public static void ReadPixels(in GpuTextureState state, Span<byte> destination)
    {
        var size = (long)state.Width * state.Height * GpuTexture.BytesPerPixel;
        if (!CreateBuffer(size, TransferDestinationUsage, out var buffer, out var memory, out var address))
        {
            destination.Clear();
            return;
        }

        var region = new VkBufferImageCopy
        {
            ImageSubresource = ColorLevel(0),
            ImageExtent = ToExtent(state.Width, state.Height)
        };
        var commands = BeginImmediate();
        Barrier(commands);
        unsafe
        {
            VulkanFunctions.CmdCopyImageToBuffer(commands, state.Image, GeneralLayout, buffer, 1, &region);
        }

        BarrierToHost(commands);
        EndImmediate();
        var length = (int)Math.Min(size, destination.Length);
        unsafe
        {
            new ReadOnlySpan<byte>(address, length).CopyTo(destination);
        }

        DestroyBuffer(buffer, memory);
    }

    public static Result CreateRenderPipeline(scoped in GpuRenderPipelineOptions options, ref GpuRenderPipelineState state)
    {
        if (!VulkanShaders.CreateModule(options.Shader, out var module, out var error))
        {
            return Result.FromError(error);
        }

        var hasEntryPoints = VulkanShaders.HasEntryPoint(options.Shader, options.VertexEntryPoint, VulkanShaders.VertexStage, out error) &&
            VulkanShaders.HasEntryPoint(options.Shader, options.FragmentEntryPoint, VulkanShaders.FragmentStage, out error);
        if (hasEntryPoints)
        {
            state.Pipeline = CreateGraphicsPipeline(module, options, state.UsesDepth, false);
            state.DepthPipeline = CreateGraphicsPipeline(module, options, state.UsesDepth, true);
        }

        VulkanShaders.DestroyModule(module);
        if (!hasEntryPoints)
        {
            return Result.FromError(error);
        }

        if (state.Pipeline == 0 || state.DepthPipeline == 0)
        {
            DestroyRenderPipeline(state);
            return new Error(ErrorCode.NativeFunctionFailed, "Vulkan couldn't create the pipeline."u8);
        }

        return Result.Success;
    }

    public static void DestroyRenderPipeline(in GpuRenderPipelineState state)
    {
        unsafe
        {
            VulkanFunctions.DestroyPipeline(VulkanDevice.Device, state.Pipeline, null);
            VulkanFunctions.DestroyPipeline(VulkanDevice.Device, state.DepthPipeline, null);
        }
    }

    public static Result CreateComputePipeline(
        scoped in GpuComputePipelineOptions options,
        int groupHeight,
        out GpuComputePipelineState state)
    {
        state = default;
        if (options.GroupWidth > VulkanDevice.MaximumGroupWidth || groupHeight > VulkanDevice.MaximumGroupHeight || options.GroupWidth * groupHeight > VulkanDevice.MaximumGroupInvocations)
        {
            return Error.Create(ErrorCode.NotSupported, "The compute pipeline's groups are {0} by {1}, and this GPU runs {2} times in a group at most."u8, options.GroupWidth, groupHeight, VulkanDevice.MaximumGroupInvocations);
        }

        if (!VulkanShaders.CreateModule(options.Shader, out var module, out var error))
        {
            return Result.FromError(error);
        }

        if (!VulkanShaders.HasEntryPoint(options.Shader, options.EntryPoint, VulkanShaders.ComputeStage, out error))
        {
            VulkanShaders.DestroyModule(module);
            return Result.FromError(error);
        }

        state.Pipeline = CreateComputePipeline(module, options.EntryPoint, options.GroupWidth, groupHeight);
        state.GroupWidth = options.GroupWidth;
        state.GroupHeight = groupHeight;
        VulkanShaders.DestroyModule(module);
        return state.Pipeline != 0
            ? Result.Success
            : new Error(ErrorCode.NativeFunctionFailed, "Vulkan couldn't create the compute pipeline."u8);
    }

    public static void DestroyComputePipeline(in GpuComputePipelineState state)
    {
        unsafe
        {
            VulkanFunctions.DestroyPipeline(VulkanDevice.Device, state.Pipeline, null);
        }
    }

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
            if (VulkanFunctions.CreateSemaphore(VulkanDevice.Device, &semaphoreInfo, null, &semaphore) != 0)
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
            VulkanFunctions.DestroySemaphore(VulkanDevice.Device, state.Semaphore, null);
        }
    }

    public static ulong GetCompletedValue(ref GpuTimelineState state)
    {
        ulong value = 0;
        unsafe
        {
            _ = VulkanFunctions.GetSemaphoreCounterValue(VulkanDevice.Device, state.Semaphore, &value);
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
            _ = VulkanFunctions.WaitSemaphores(VulkanDevice.Device, &waitInfo, WaitForever);
        }
    }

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
            VulkanFunctions.DestroyCommandPool(VulkanDevice.Device, state.Pool, null);
        }
    }

    public static void ResetCommandPool(in GpuCommandPoolState state)
    {
        unsafe
        {
            _ = VulkanFunctions.ResetCommandPool(VulkanDevice.Device, state.Pool, 0);
        }
    }

    public static void BeginCommands(in GpuCommandPoolState state)
    {
        Begin(state.CommandBuffer);
    }

    public static void EndCommands(in GpuCommandPoolState state)
    {
        BarrierToHost(state.CommandBuffer);
        unsafe
        {
            _ = VulkanFunctions.EndCommandBuffer(state.CommandBuffer);
        }
    }

    public static void BeginRenderPass(ref GpuCommandPoolState state, in GpuRenderPass renderPass)
    {
        ref var colorTarget = ref renderPass.ColorTarget.State;
        var commands = state.CommandBuffer;
        Barrier(commands);
        var colorAttachment = new VkRenderingAttachmentInfo
        {
            Type = VkStructureType.RenderingAttachmentInfo,
            ImageView = colorTarget.View,
            ImageLayout = GeneralLayout,
            LoadOp = LoadClear,
            StoreOp = StoreStore,
            ClearValue = renderPass.ClearColor
        };
        var depthAttachment = new VkRenderingAttachmentInfo
        {
            Type = VkStructureType.RenderingAttachmentInfo,
            ImageView = state.HasDepth ? renderPass.DepthTarget.State.View : 0,
            ImageLayout = GeneralLayout,
            LoadOp = LoadClear,
            StoreOp = StoreDontCare,
            ClearValue = new Vector4(renderPass.ClearDepth, 0, 0, 0)
        };
        var area = new VkRect2D
        {
            Width = (uint)colorTarget.Width,
            Height = (uint)colorTarget.Height
        };
        var renderingInfo = new VkRenderingInfo
        {
            Type = VkStructureType.RenderingInfo,
            RenderArea = area,
            LayerCount = 1,
            ColorAttachmentCount = 1,
            ColorAttachments = &colorAttachment,
            DepthAttachment = state.HasDepth ? &depthAttachment : null
        };
        var viewport = new VkViewport
        {
            Y = colorTarget.Height,
            Width = colorTarget.Width,
            Height = -colorTarget.Height,
            MaxDepth = 1
        };
        unsafe
        {
            VulkanFunctions.CmdBeginRendering(commands, &renderingInfo);
            VulkanFunctions.CmdSetViewport(commands, 0, 1, &viewport);
            VulkanFunctions.CmdSetScissor(commands, 0, 1, &area);
        }

        BindDescriptors(commands, GraphicsBindPoint);
    }

    public static void BindRenderPipeline(
        in GpuCommandPoolState state,
        in GpuRenderPipelineState pipeline,
        bool usesDepth)
    {
        var chosen = state.HasDepth ? pipeline.DepthPipeline : pipeline.Pipeline;
        unsafe
        {
            VulkanFunctions.CmdBindPipeline(state.CommandBuffer, GraphicsBindPoint, chosen);
        }
    }

    public static void Draw(
        in GpuCommandPoolState state,
        ulong arguments,
        int vertexCount)
    {
        PushArguments(state.CommandBuffer, arguments);
        unsafe
        {
            VulkanFunctions.CmdDraw(state.CommandBuffer, (uint)vertexCount, 1, 0, 0);
        }
    }

    public static void DrawIndexed(
        in GpuCommandPoolState state,
        ulong arguments,
        ulong indices,
        int indexCount,
        GpuIndexFormat indexFormat)
    {
        if (!FindHeap(indices, out var buffer, out var offset))
        {
            Checks.Fail("A draw's indexes at {0:x16} aren't in a GPU heap."u8, indices);
            return;
        }

        PushArguments(state.CommandBuffer, arguments);
        unsafe
        {
            VulkanFunctions.CmdBindIndexBuffer(state.CommandBuffer, buffer, offset, indexFormat == GpuIndexFormat.UInt32 ? IndexUInt32 : IndexUInt16);
            VulkanFunctions.CmdDrawIndexed(state.CommandBuffer, (uint)indexCount, 1, 0, 0, 0);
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
            VulkanFunctions.CmdBindPipeline(commands, ComputeBindPoint, pipeline.Pipeline);
        }

        BindDescriptors(commands, ComputeBindPoint);
        PushArguments(commands, arguments);
        unsafe
        {
            VulkanFunctions.CmdDispatch(commands, groupCountX, groupCountY, 1);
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

    public static bool Acquire(out GpuTextureState state)
    {
        state = default;
        return false;
    }

    public static void ReleaseFrame(in GpuTextureState state)
    {
    }

    public static void Submit(
        in GpuCommandPoolState commands,
        ref GpuTimelineState completion,
        ulong completionValue)
    {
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
            _ = VulkanFunctions.QueueSubmit2(VulkanDevice.Queue, 1, &submitInfo, 0);
        }

        _queueLock.Exit();
    }

    public static void SubmitAndPresent(
        in GpuCommandPoolState commands,
        in GpuTextureState frame,
        ref GpuTimelineState completion,
        ulong completionValue)
    {
        Submit(commands, ref completion, completionValue);
    }

    public static long ReadMemoryBudget(ref GpuMemoryState state)
    {
        if (VulkanDevice.Device == 0)
        {
            return 0;
        }

        state.IsUnified = VulkanDevice.IsIntegrated ? 1 : 0;
        return VulkanDevice.GetDeviceMemorySize();
    }

    public static long GetUsedMemory(in GpuMemoryState state)
    {
        return 0;
    }

    private static bool CreateDescriptors(out Error error)
    {
        error = default;
        var samplerCount = (uint)GpuDevice.MaximumSamplerCount;
        var textureCount = (uint)GpuDevice.MaximumTextureCount;
        var result = CreateDescriptorSetLayout(samplerCount, textureCount);
        while (result == NotSupportedLayout && textureCount > MinimumTextureCount)
        {
            samplerCount /= 2;
            textureCount /= 2;
            result = CreateDescriptorSetLayout(samplerCount, textureCount);
        }

        _samplerCount = (int)samplerCount;
        _textureCount = (int)textureCount;
        if (result == 0)
        {
            result = CreateDescriptorSet(samplerCount, textureCount);
        }

        if (result == 0)
        {
            result = CreatePipelineLayout();
        }

        if (result == NotSupportedLayout)
        {
            error = new Error(ErrorCode.NotSupported, "This GPU can't keep enough textures and samplers in one descriptor set."u8);
            return false;
        }

        if (result != 0)
        {
            error = Error.Create(ErrorCode.NotSupported, "Vulkan couldn't create the GPU's descriptors: it failed with {0}."u8, result);
            return false;
        }

        return true;
    }

    private static int CreateDescriptorSetLayout(uint samplerCount, uint textureCount)
    {
        Span<VkDescriptorSetLayoutBinding> bindings = stackalloc VkDescriptorSetLayoutBinding[3];
        bindings[0] = ToBinding(SamplerBinding, SamplerDescriptor, samplerCount);
        bindings[1] = ToBinding(TextureBinding, TextureDescriptor, textureCount);
        bindings[2] = ToBinding(WritableTextureBinding, WritableTextureDescriptor, textureCount);
        Span<uint> bindingFlags = stackalloc uint[3];
        bindingFlags.Fill(UpdateAfterBind | UpdateUnusedWhilePending | PartiallyBound);
        fixed (VkDescriptorSetLayoutBinding* bindingsPointer = bindings)
        fixed (uint* bindingFlagsPointer = bindingFlags)
        {
            var flagsInfo = new VkDescriptorSetLayoutBindingFlagsCreateInfo
            {
                Type = VkStructureType.DescriptorSetLayoutBindingFlagsCreateInfo,
                BindingCount = (uint)bindingFlags.Length,
                BindingFlags = bindingFlagsPointer
            };
            var layoutInfo = new VkDescriptorSetLayoutCreateInfo
            {
                Type = VkStructureType.DescriptorSetLayoutCreateInfo,
                Next = &flagsInfo,
                Flags = UpdateAfterBindPool,
                BindingCount = (uint)bindings.Length,
                Bindings = bindingsPointer
            };
            var support = new VkDescriptorSetLayoutSupport
            {
                Type = VkStructureType.DescriptorSetLayoutSupport
            };
            ulong setLayout = 0;
            unsafe
            {
                VulkanFunctions.GetDescriptorSetLayoutSupport(VulkanDevice.Device, &layoutInfo, &support);
                if (support.Supported == 0)
                {
                    return NotSupportedLayout;
                }

                var result = VulkanFunctions.CreateDescriptorSetLayout(VulkanDevice.Device, &layoutInfo, null, &setLayout);
                _descriptorSetLayout = setLayout;
                return result;
            }
        }
    }

    private static int CreateDescriptorSet(uint samplerCount, uint textureCount)
    {
        Span<VkDescriptorPoolSize> poolSizes = stackalloc VkDescriptorPoolSize[3];
        poolSizes[0].Type = SamplerDescriptor;
        poolSizes[0].DescriptorCount = samplerCount;
        poolSizes[1].Type = TextureDescriptor;
        poolSizes[1].DescriptorCount = textureCount;
        poolSizes[2].Type = WritableTextureDescriptor;
        poolSizes[2].DescriptorCount = textureCount;
        var setLayout = _descriptorSetLayout;
        ulong pool = 0;
        ulong set = 0;
        fixed (VkDescriptorPoolSize* poolSizesPointer = poolSizes)
        {
            var poolInfo = new VkDescriptorPoolCreateInfo
            {
                Type = VkStructureType.DescriptorPoolCreateInfo,
                Flags = UpdateAfterBindPool,
                MaxSets = 1,
                PoolSizeCount = (uint)poolSizes.Length,
                PoolSizes = poolSizesPointer
            };
            unsafe
            {
                var result = VulkanFunctions.CreateDescriptorPool(VulkanDevice.Device, &poolInfo, null, &pool);
                _descriptorPool = pool;
                if (result != 0)
                {
                    return result;
                }

                var allocateInfo = new VkDescriptorSetAllocateInfo
                {
                    Type = VkStructureType.DescriptorSetAllocateInfo,
                    DescriptorPool = pool,
                    DescriptorSetCount = 1,
                    SetLayouts = &setLayout
                };
                result = VulkanFunctions.AllocateDescriptorSets(VulkanDevice.Device, &allocateInfo, &set);
                _descriptorSet = set;
                return result;
            }
        }
    }

    private static int CreatePipelineLayout()
    {
        var setLayout = _descriptorSetLayout;
        var pushRange = new VkPushConstantRange
        {
            StageFlags = ShaderStages,
            Size = ArgumentsSize
        };
        var pipelineLayoutInfo = new VkPipelineLayoutCreateInfo
        {
            Type = VkStructureType.PipelineLayoutCreateInfo,
            SetLayoutCount = 1,
            SetLayouts = &setLayout,
            PushConstantRangeCount = 1,
            PushConstantRanges = &pushRange
        };
        ulong pipelineLayout = 0;
        unsafe
        {
            var result = VulkanFunctions.CreatePipelineLayout(VulkanDevice.Device, &pipelineLayoutInfo, null, &pipelineLayout);
            _pipelineLayout = pipelineLayout;
            return result;
        }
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
            QueueFamilyIndex = VulkanDevice.QueueFamily
        };
        ulong createdPool = 0;
        nint createdCommands = 0;
        unsafe
        {
            var result = VulkanFunctions.CreateCommandPool(VulkanDevice.Device, &poolInfo, null, &createdPool);
            if (result == 0)
            {
                var allocateInfo = new VkCommandBufferAllocateInfo
                {
                    Type = VkStructureType.CommandBufferAllocateInfo,
                    CommandPool = createdPool,
                    Level = PrimaryCommands,
                    CommandBufferCount = 1
                };
                result = VulkanFunctions.AllocateCommandBuffers(VulkanDevice.Device, &allocateInfo, &createdCommands);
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
            _ = VulkanFunctions.ResetCommandPool(VulkanDevice.Device, _immediatePool, 0);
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
            _ = VulkanFunctions.QueueSubmit2(VulkanDevice.Queue, 1, &submitInfo, 0);
            _ = VulkanFunctions.QueueWaitIdle(VulkanDevice.Queue);
        }

        _queueLock.Exit();
    }

    private static bool CreateBuffer(
        long size,
        uint usage,
        out ulong buffer,
        out ulong memory,
        out void* address)
    {
        buffer = 0;
        memory = 0;
        address = null;
        var device = VulkanDevice.Device;
        var bufferInfo = new VkBufferCreateInfo
        {
            Type = VkStructureType.BufferCreateInfo,
            Size = (ulong)size,
            Usage = usage
        };
        ulong createdBuffer = 0;
        VkMemoryRequirements requirements;
        unsafe
        {
            if (VulkanFunctions.CreateBuffer(device, &bufferInfo, null, &createdBuffer) != 0)
            {
                return false;
            }

            VulkanFunctions.GetBufferMemoryRequirements(device, createdBuffer, &requirements);
        }

        buffer = createdBuffer;
        var hostMemory = VulkanDevice.HostVisibleMemory | VulkanDevice.HostCoherentMemory;
        memory = AllocateMemory(requirements, hostMemory | VulkanDevice.DeviceLocalMemory, VulkanDevice.AnyMemory, true);
        if (memory == 0)
        {
            memory = AllocateMemory(requirements, hostMemory, VulkanDevice.DeviceLocalMemory, true);
        }

        void* mapped = null;
        unsafe
        {
            var isMapped = memory != 0 &&
                VulkanFunctions.BindBufferMemory(device, createdBuffer, memory, 0) == 0 &&
                VulkanFunctions.MapMemory(device, memory, 0, ulong.MaxValue, 0, &mapped) == 0;
            if (!isMapped)
            {
                DestroyBuffer(buffer, memory);
                buffer = 0;
                memory = 0;
                return false;
            }
        }

        address = mapped;
        return true;
    }

    private static void DestroyBuffer(ulong buffer, ulong memory)
    {
        unsafe
        {
            VulkanFunctions.DestroyBuffer(VulkanDevice.Device, buffer, null);
            VulkanFunctions.FreeMemory(VulkanDevice.Device, memory, null);
        }
    }

    private static ulong AllocateMemory(
        in VkMemoryRequirements requirements,
        uint required,
        uint avoided,
        bool hasAddress)
    {
        var memoryType = VulkanDevice.FindMemoryType(requirements.MemoryTypeBits, required, avoided);
        if (memoryType == VulkanDevice.NoMemoryType)
        {
            return 0;
        }

        var flagsInfo = new VkMemoryAllocateFlagsInfo
        {
            Type = VkStructureType.MemoryAllocateFlagsInfo,
            Flags = DeviceAddressMemory
        };
        var allocateInfo = new VkMemoryAllocateInfo
        {
            Type = VkStructureType.MemoryAllocateInfo,
            Next = hasAddress ? &flagsInfo : null,
            AllocationSize = requirements.Size,
            MemoryTypeIndex = memoryType
        };
        ulong memory = 0;
        unsafe
        {
            return VulkanFunctions.AllocateMemory(VulkanDevice.Device, &allocateInfo, null, &memory) == 0 ? memory : 0;
        }
    }

    private static bool CreateImage(
        in GpuTextureOptions options,
        uint format,
        uint usage,
        int mipmapCount,
        ref GpuTextureState state)
    {
        var device = VulkanDevice.Device;
        var imageInfo = new VkImageCreateInfo
        {
            Type = VkStructureType.ImageCreateInfo,
            ImageType = Image2D,
            Format = format,
            Extent = ToExtent(options.Width, options.Height),
            MipLevels = (uint)mipmapCount,
            ArrayLayers = 1,
            Samples = OneSample,
            Usage = usage,
            InitialLayout = UndefinedLayout
        };
        ulong image = 0;
        VkMemoryRequirements requirements;
        unsafe
        {
            if (VulkanFunctions.CreateImage(device, &imageInfo, null, &image) != 0)
            {
                return false;
            }

            VulkanFunctions.GetImageMemoryRequirements(device, image, &requirements);
        }

        state.Image = image;
        state.Memory = AllocateMemory(requirements, VulkanDevice.DeviceLocalMemory, VulkanDevice.AnyMemory, false);
        if (state.Memory == 0)
        {
            state.Memory = AllocateMemory(requirements, VulkanDevice.AnyMemory, VulkanDevice.AnyMemory, false);
        }

        unsafe
        {
            return state.Memory != 0 && VulkanFunctions.BindImageMemory(device, image, state.Memory, 0) == 0;
        }
    }

    private static ulong CreateView(
        ulong image,
        uint format,
        uint aspect,
        uint mipmapCount)
    {
        var viewInfo = new VkImageViewCreateInfo
        {
            Type = VkStructureType.ImageViewCreateInfo,
            Image = image,
            ViewType = View2D,
            Format = format,
            SubresourceRange = ToRange(aspect, mipmapCount)
        };
        ulong view = 0;
        unsafe
        {
            return VulkanFunctions.CreateImageView(VulkanDevice.Device, &viewInfo, null, &view) == 0 ? view : 0;
        }
    }

    private static void PrepareLayout(
        ulong image,
        uint aspect,
        uint mipmapCount)
    {
        var barrier = new VkImageMemoryBarrier2
        {
            Type = VkStructureType.ImageMemoryBarrier2,
            SourceStageMask = AllCommandsStage,
            DestinationStageMask = AllCommandsStage,
            DestinationAccessMask = MemoryReadAccess | MemoryWriteAccess,
            OldLayout = UndefinedLayout,
            NewLayout = GeneralLayout,
            SourceQueueFamilyIndex = IgnoredQueueFamily,
            DestinationQueueFamilyIndex = IgnoredQueueFamily,
            Image = image,
            SubresourceRange = ToRange(aspect, mipmapCount)
        };
        var dependencyInfo = new VkDependencyInfo
        {
            Type = VkStructureType.DependencyInfo,
            ImageMemoryBarrierCount = 1,
            ImageMemoryBarriers = &barrier
        };
        var commands = BeginImmediate();
        unsafe
        {
            VulkanFunctions.CmdPipelineBarrier2(commands, &dependencyInfo);
        }

        EndImmediate();
    }

    private static void WriteTextureDescriptor(
        uint binding,
        uint descriptorType,
        uint slot,
        ulong view)
    {
        var imageInfo = new VkDescriptorImageInfo
        {
            ImageView = view,
            ImageLayout = GeneralLayout
        };
        WriteDescriptor(binding, descriptorType, slot, imageInfo);
    }

    private static void WriteSamplerDescriptor(uint slot, ulong sampler)
    {
        var imageInfo = new VkDescriptorImageInfo
        {
            Sampler = sampler
        };
        WriteDescriptor(SamplerBinding, SamplerDescriptor, slot, imageInfo);
    }

    private static void WriteDescriptor(
        uint binding,
        uint descriptorType,
        uint slot,
        VkDescriptorImageInfo imageInfo)
    {
        var write = new VkWriteDescriptorSet
        {
            Type = VkStructureType.WriteDescriptorSet,
            DestinationSet = _descriptorSet,
            DestinationBinding = binding,
            DestinationArrayElement = slot,
            DescriptorCount = 1,
            DescriptorType = descriptorType,
            ImageInfo = &imageInfo
        };
        _descriptorLock.Enter();
        unsafe
        {
            VulkanFunctions.UpdateDescriptorSets(VulkanDevice.Device, 1, &write, 0, null);
        }

        _descriptorLock.Exit();
    }

    private static void BindDescriptors(nint commands, uint bindPoint)
    {
        var set = _descriptorSet;
        unsafe
        {
            VulkanFunctions.CmdBindDescriptorSets(commands, bindPoint, _pipelineLayout, 0, 1, &set, 0, null);
        }
    }

    private static void PushArguments(nint commands, ulong arguments)
    {
        unsafe
        {
            VulkanFunctions.CmdPushConstants(commands, _pipelineLayout, ShaderStages, 0, ArgumentsSize, &arguments);
        }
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
            VulkanFunctions.CmdPipelineBarrier2(commands, &dependencyInfo);
        }
    }

    private static bool FindHeap(
        ulong address,
        out ulong buffer,
        out ulong offset)
    {
        foreach (var entry in GpuDevice.Heaps)
        {
            ref var heap = ref entry.Value;
            if (address >= heap.GpuAddress && address < heap.GpuAddress + (ulong)heap.Size)
            {
                buffer = heap.Buffer;
                offset = address - heap.GpuAddress;
                return true;
            }
        }

        buffer = 0;
        offset = 0;
        return false;
    }

    private static ulong CreateGraphicsPipeline(
        ulong module,
        scoped in GpuRenderPipelineOptions options,
        bool usesDepth,
        bool hasDepthTarget)
    {
        Span<byte> vertexName = stackalloc byte[MaximumNameLength + 1];
        Span<byte> fragmentName = stackalloc byte[MaximumNameLength + 1];
        if (!Terminate(options.VertexEntryPoint, vertexName) || !Terminate(options.FragmentEntryPoint, fragmentName))
        {
            return 0;
        }

        Span<VkPipelineShaderStageCreateInfo> stages = stackalloc VkPipelineShaderStageCreateInfo[2];
        Span<uint> dynamicStates = stackalloc uint[2];
        dynamicStates[0] = DynamicViewport;
        dynamicStates[1] = DynamicScissor;
        fixed (byte* vertexNamePointer = vertexName)
        fixed (byte* fragmentNamePointer = fragmentName)
        fixed (VkPipelineShaderStageCreateInfo* stagesPointer = stages)
        fixed (uint* dynamicStatesPointer = dynamicStates)
        {
            stages[0] = new VkPipelineShaderStageCreateInfo
            {
                Type = VkStructureType.PipelineShaderStageCreateInfo,
                Stage = VertexShader,
                Module = module,
                Name = vertexNamePointer
            };
            stages[1] = new VkPipelineShaderStageCreateInfo
            {
                Type = VkStructureType.PipelineShaderStageCreateInfo,
                Stage = FragmentShader,
                Module = module,
                Name = fragmentNamePointer
            };
            var vertexInput = new VkPipelineVertexInputStateCreateInfo
            {
                Type = VkStructureType.PipelineVertexInputStateCreateInfo
            };
            var inputAssembly = new VkPipelineInputAssemblyStateCreateInfo
            {
                Type = VkStructureType.PipelineInputAssemblyStateCreateInfo,
                Topology = TriangleList
            };
            var viewport = new VkPipelineViewportStateCreateInfo
            {
                Type = VkStructureType.PipelineViewportStateCreateInfo,
                ViewportCount = 1,
                ScissorCount = 1
            };
            var rasterization = new VkPipelineRasterizationStateCreateInfo
            {
                Type = VkStructureType.PipelineRasterizationStateCreateInfo,
                LineWidth = 1
            };
            var multisample = new VkPipelineMultisampleStateCreateInfo
            {
                Type = VkStructureType.PipelineMultisampleStateCreateInfo,
                RasterizationSamples = OneSample
            };
            var depthStencil = new VkPipelineDepthStencilStateCreateInfo
            {
                Type = VkStructureType.PipelineDepthStencilStateCreateInfo,
                DepthTestEnable = usesDepth ? 1u : 0u,
                DepthWriteEnable = usesDepth && options.IsDepthWritten ? 1u : 0u,
                DepthCompareOp = usesDepth ? ToCompare(options.DepthCompare) : CompareAlways
            };
            var blendAttachment = new VkPipelineColorBlendAttachmentState
            {
                ColorWriteMask = AllColorChannels
            };
            var colorBlend = new VkPipelineColorBlendStateCreateInfo
            {
                Type = VkStructureType.PipelineColorBlendStateCreateInfo,
                AttachmentCount = 1,
                Attachments = &blendAttachment
            };
            var dynamicState = new VkPipelineDynamicStateCreateInfo
            {
                Type = VkStructureType.PipelineDynamicStateCreateInfo,
                DynamicStateCount = (uint)dynamicStates.Length,
                DynamicStates = dynamicStatesPointer
            };
            var colorFormat = ToFormat(options.ColorFormat);
            var rendering = new VkPipelineRenderingCreateInfo
            {
                Type = VkStructureType.PipelineRenderingCreateInfo,
                ColorAttachmentCount = 1,
                ColorAttachmentFormats = &colorFormat,
                DepthAttachmentFormat = hasDepthTarget ? FormatDepth32Float : 0
            };
            var pipelineInfo = new VkGraphicsPipelineCreateInfo
            {
                Type = VkStructureType.GraphicsPipelineCreateInfo,
                Next = &rendering,
                StageCount = (uint)stages.Length,
                Stages = stagesPointer,
                VertexInputState = &vertexInput,
                InputAssemblyState = &inputAssembly,
                ViewportState = &viewport,
                RasterizationState = &rasterization,
                MultisampleState = &multisample,
                DepthStencilState = &depthStencil,
                ColorBlendState = &colorBlend,
                DynamicState = &dynamicState,
                Layout = _pipelineLayout,
                BasePipelineIndex = -1
            };
            ulong pipeline = 0;
            unsafe
            {
                return VulkanFunctions.CreateGraphicsPipelines(VulkanDevice.Device, 0, 1, &pipelineInfo, null, &pipeline) == 0 ? pipeline : 0;
            }
        }
    }

    private static ulong CreateComputePipeline(
        ulong module,
        ReadOnlySpan<byte> entryPoint,
        int groupWidth,
        int groupHeight)
    {
        Span<byte> name = stackalloc byte[MaximumNameLength + 1];
        if (!Terminate(entryPoint, name))
        {
            return 0;
        }

        Span<int> groupSize = stackalloc int[2];
        groupSize[0] = groupWidth;
        groupSize[1] = groupHeight;
        Span<VkSpecializationMapEntry> entries = stackalloc VkSpecializationMapEntry[2];
        for (var i = 0; i < entries.Length; i++)
        {
            entries[i].ConstantId = (uint)i;
            entries[i].Offset = (uint)(i * sizeof(int));
            entries[i].Size = sizeof(int);
        }

        fixed (byte* namePointer = name)
        fixed (int* groupSizePointer = groupSize)
        fixed (VkSpecializationMapEntry* entriesPointer = entries)
        {
            var specialization = new VkSpecializationInfo
            {
                MapEntryCount = (uint)entries.Length,
                MapEntries = entriesPointer,
                DataSize = (nuint)(groupSize.Length * sizeof(int)),
                Data = groupSizePointer
            };
            var pipelineInfo = new VkComputePipelineCreateInfo
            {
                Type = VkStructureType.ComputePipelineCreateInfo,
                Stage = new VkPipelineShaderStageCreateInfo
                {
                    Type = VkStructureType.PipelineShaderStageCreateInfo,
                    Stage = ComputeShader,
                    Module = module,
                    Name = namePointer,
                    SpecializationInfo = &specialization
                },
                Layout = _pipelineLayout,
                BasePipelineIndex = -1
            };
            ulong pipeline = 0;
            unsafe
            {
                return VulkanFunctions.CreateComputePipelines(VulkanDevice.Device, 0, 1, &pipelineInfo, null, &pipeline) == 0 ? pipeline : 0;
            }
        }
    }

    private static VkDescriptorSetLayoutBinding ToBinding(
        uint binding,
        uint descriptorType,
        uint count)
    {
        return new VkDescriptorSetLayoutBinding
        {
            Binding = binding,
            DescriptorType = descriptorType,
            DescriptorCount = count,
            StageFlags = ShaderStages
        };
    }

    private static VkImageSubresourceLayers ColorLevel(int level)
    {
        return new VkImageSubresourceLayers
        {
            AspectMask = ColorAspect,
            MipLevel = (uint)level,
            LayerCount = 1
        };
    }

    private static VkImageSubresourceRange ToRange(uint aspect, uint mipmapCount)
    {
        return new VkImageSubresourceRange
        {
            AspectMask = aspect,
            LevelCount = mipmapCount,
            LayerCount = 1
        };
    }

    private static VkExtent3D ToExtent(int width, int height)
    {
        return new VkExtent3D
        {
            Width = (uint)width,
            Height = (uint)height,
            Depth = 1
        };
    }

    private static VkOffset3D ToCorner(int width, int height)
    {
        return new VkOffset3D
        {
            X = width,
            Y = height,
            Z = 1
        };
    }

    private static bool Terminate(ReadOnlySpan<byte> name, Span<byte> terminated)
    {
        if (name.Length > MaximumNameLength)
        {
            return false;
        }

        name.CopyTo(terminated);
        terminated[name.Length] = 0;
        return true;
    }

    private static uint ToCompare(GpuCompare compare)
    {
        return compare switch
        {
            GpuCompare.Less => 1,
            GpuCompare.Equal => 2,
            GpuCompare.LessOrEqual => 3,
            GpuCompare.Greater => 4,
            GpuCompare.GreaterOrEqual => 6,
            GpuCompare.None => CompareAlways,
            _ => CompareAlways
        };
    }

    private static uint ToFormat(GpuFormat format)
    {
        return format switch
        {
            GpuFormat.Bgra8Srgb => FormatBgra8Srgb,
            GpuFormat.Rgba8Unorm => FormatRgba8Unorm,
            GpuFormat.Rgba8Srgb => FormatRgba8Srgb,
            GpuFormat.Depth32Float => FormatDepth32Float,
            GpuFormat.None => 0,
            _ => 0
        };
    }
}
