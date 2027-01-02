// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendMetal
{
    public const GpuApi Api = GpuApi.Metal;

    private const int MinimumMacOSVersion = 27;
    private const nint Metal4Family = 5002;
    private const nint ShaderLanguageVersion = 4 << 16;
    private const nint VertexFunction = 1;
    private const nint FragmentFunction = 2;
    private const nint ComputeFunction = 3;
    private const nint SharedStorage = 0;
    private const nint PrivateStorage = 2;
    private const nint MemorylessStorage = 3;
    private const nint MultisampledTextureType = 4;
    private const nint MultisampledSampleCount = 4;
    private const nint ShaderReadUsage = 1;
    private const nint ShaderWriteUsage = 2;
    private const nint RenderTargetUsage = 4;
    private const nint CompareLess = 1;
    private const nint CompareEqual = 2;
    private const nint CompareLessOrEqual = 3;
    private const nint CompareGreater = 4;
    private const nint CompareGreaterOrEqual = 6;
    private const nint CompareAlways = 7;
    private const nint BlendStateEnabled = 1;
    private const nint BlendFactorOne = 1;
    private const nint BlendFactorSourceAlpha = 4;
    private const nint BlendFactorOneMinusSourceAlpha = 5;
    private const nint CullNone = 0;
    private const nint CullBack = 2;
    private const nint WindingCounterclockwise = 1;
    private const nint PixelFormatBgra8Srgb = 81;
    private const nint PixelFormatRgba8Unorm = 70;
    private const nint PixelFormatRgba8Srgb = 71;
    private const nint PixelFormatRgba16Float = 115;
    private const nint PixelFormatDepth32Float = 252;
    private const nint LoadActionClear = 2;
    private const nint StoreActionDontCare = 0;
    private const nint StoreActionStore = 1;
    private const nint StoreActionResolve = 2;
    private const nint VertexAndFragmentStages = 3;
    private const nint PrimitiveTriangle = 3;
    private const nint IndexTypeUInt16 = 0;
    private const nint IndexTypeUInt32 = 1;
    private const nint ArgumentsIndex = 0;
    private const nint VisibleToGpu = 1;
    private const int DefaultDrawableCount = 3;
    private const int PacedDrawableCount = 2;
    private const ulong WaitForeverMilliseconds = ulong.MaxValue;

    private static nint _device;
    private static nint _queue;
    private static nint _compiler;
    private static nint _residencySet;
    private static nint _idleEvent;
    private static ulong _idleValue;
    private static nint _layer;
    private static int _drawableCount;
    private static int _wantedDrawableCount;
    private static int _drawableWidth;
    private static int _drawableHeight;
    private static GpuPixelFormat _swapchainFormat;
    private static MemoryLock _lock;

    public static Result Initialize(in GpuOptions options)
    {
        if (!TargetPlatform.IsMacOS || MacOS.GetMajorVersion() < MinimumMacOSVersion)
        {
            return new Error(ErrorCode.NotSupported, "The GPU module needs macOS 27 or newer."u8);
        }

        var pool = ObjectiveC.PushAutoreleasePool();
        var isCreated = CreateDevice(options, out var error);
        ObjectiveC.PopAutoreleasePool(pool);
        return isCreated ? Result.Success : Result.FromError(error);
    }

    public static void Shutdown()
    {
        Mipmaps.Reset();
        if (_layer != 0)
        {
            ObjectiveC.SendVoid(_queue, MetalSelectors.RemoveResidencySet, ObjectiveC.Send(_layer, MetalSelectors.ResidencySet));
        }

        Objects.Release(_idleEvent);
        Objects.Release(_residencySet);
        Objects.Release(_compiler);
        Objects.Release(_queue);
        Objects.Release(_device);
        _idleEvent = 0;
        _idleValue = 0;
        _residencySet = 0;
        _compiler = 0;
        _queue = 0;
        _device = 0;
        _layer = 0;
        _drawableCount = 0;
        _wantedDrawableCount = 0;
        _drawableWidth = 0;
        _drawableHeight = 0;
        _swapchainFormat = default;
    }

    public static void WaitIdle()
    {
        if (_queue == 0)
        {
            return;
        }

        _lock.Enter();
        var value = ++_idleValue;
        ObjectiveC.SendVoid(_queue, MetalSelectors.SignalEventValue, _idleEvent, (nint)value);
        _lock.Exit();
        _ = ObjectiveC.SendByte(_idleEvent, MetalSelectors.WaitUntilSignaledValueTimeoutMS, (nint)value, unchecked((nint)WaitForeverMilliseconds));
    }

    public static Result CreateHeap(ref GpuHeapState state)
    {
        var buffer = ObjectiveC.Send(_device, MetalSelectors.NewBufferWithLengthOptions, (nint)state.Size, SharedStorage);
        if (buffer == 0)
        {
            return new Error(ErrorCode.OutOfMemory, "The GPU has no memory left for a heap of that size."u8);
        }

        state.Buffer = buffer;
        state.CpuAddress = (byte*)ObjectiveC.Send(buffer, MetalSelectors.Contents);
        state.GpuAddress = (ulong)ObjectiveC.Send(buffer, MetalSelectors.GpuAddress);
        AddAllocation(buffer);
        return Result.Success;
    }

    public static void DestroyHeap(in GpuHeapState state)
    {
        DestroyAllocation(state.Buffer);
    }

    public static Result CreateTexture(
        in GpuTextureOptions options,
        bool isRenderTarget,
        ref GpuTextureState state)
    {
        var isDepth = options.Format == GpuPixelFormat.Depth32Float;
        var storage = isRenderTarget && !isDepth ? SharedStorage : PrivateStorage;
        var usage = ShaderReadUsage;
        if (isDepth || isRenderTarget || options.HasMipmaps)
        {
            usage |= RenderTargetUsage;
        }

        if (options.IsWrittenByShaders)
        {
            usage |= ShaderWriteUsage;
        }

        var pool = ObjectiveC.PushAutoreleasePool();
        var descriptor = ObjectiveC.Send(
            ObjectiveC.Class("MTLTextureDescriptor"u8),
            MetalSelectors.Texture2DDescriptorWithPixelFormatWidthHeightMipmapped,
            ToPixelFormat(options.Format),
            options.Width,
            options.Height,
            options.HasMipmaps ? 1 : 0);
        if (options.IsMultisampled)
        {
            usage = RenderTargetUsage;
            storage = MemorylessStorage;
            ObjectiveC.SendVoid(descriptor, MetalSelectors.SetTextureType, MultisampledTextureType);
            ObjectiveC.SendVoid(descriptor, MetalSelectors.SetSampleCount, MultisampledSampleCount);
        }

        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetUsage, usage);
        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetStorageMode, storage);
        var texture = ObjectiveC.Send(_device, MetalSelectors.NewTextureWithDescriptor, descriptor);
        ObjectiveC.PopAutoreleasePool(pool);
        if (texture == 0)
        {
            return new Error(ErrorCode.OutOfMemory, "The GPU has no memory left for a texture of that size."u8);
        }

        state.Texture = texture;
        state.MipmapCount = (int)ObjectiveC.Send(texture, MetalSelectors.MipmapLevelCount);
        if (!options.IsMultisampled)
        {
            state.GpuId = (ulong)ObjectiveC.Send(texture, MetalSelectors.GpuResourceID);
            AddAllocation(texture);
        }

        return Result.Success;
    }

    public static Result CreateSharedTexture(
        in GpuTextureOptions options,
        nint surface,
        int plane,
        ref GpuTextureState state)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var descriptor = ObjectiveC.Send(
            ObjectiveC.Class("MTLTextureDescriptor"u8),
            MetalSelectors.Texture2DDescriptorWithPixelFormatWidthHeightMipmapped,
            ToPixelFormat(options.Format),
            options.Width,
            options.Height,
            0);
        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetUsage, ShaderReadUsage | RenderTargetUsage);
        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetStorageMode, SharedStorage);
        var texture = ObjectiveC.Send(
            _device,
            MetalSelectors.NewTextureWithDescriptorIOSurfacePlane,
            descriptor,
            surface,
            plane);
        ObjectiveC.PopAutoreleasePool(pool);
        if (texture == 0)
        {
            return new Error(ErrorCode.NativeFunctionFailed, "Metal couldn't make a texture that's shared between programs."u8);
        }

        state.Texture = texture;
        state.MipmapCount = 1;
        state.GpuId = (ulong)ObjectiveC.Send(texture, MetalSelectors.GpuResourceID);
        AddAllocation(texture);
        return Result.Success;
    }

    public static void DestroyTexture(in GpuTextureState state)
    {
        if (state.IsMultisampled)
        {
            Objects.Release(state.Texture);
            return;
        }

        DestroyAllocation(state.Texture);
    }

    public static Result CreateSampler(in GpuSamplerOptions options, out GpuSamplerState state)
    {
        state = default;
        var filter = options.Filter == GpuFilter.Linear ? 1 : 0;
        var mipmapFilter = options.MipmapFilter switch
        {
            GpuMipmapFilter.Nearest => 1,
            GpuMipmapFilter.Linear => 2,
            _ => 0
        };
        var wrap = options.Wrap switch
        {
            GpuWrap.Repeat => 2,
            GpuWrap.Mirror => 3,
            _ => 0
        };
        var descriptor = Objects.New("MTLSamplerDescriptor"u8);
        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetMinFilter, filter);
        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetMagFilter, filter);
        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetMipFilter, mipmapFilter);
        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetSAddressMode, wrap);
        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetTAddressMode, wrap);
        if (options.DepthCompare != GpuCompare.None)
        {
            ObjectiveC.SendVoid(descriptor, MetalSelectors.SetCompareFunction, ToCompareFunction(options.DepthCompare));
        }

        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetSupportArgumentBuffers, 1);
        var sampler = ObjectiveC.Send(_device, MetalSelectors.NewSamplerStateWithDescriptor, descriptor);
        Objects.Release(descriptor);
        if (sampler == 0)
        {
            return new Error(ErrorCode.NativeFunctionFailed, "Metal couldn't create the sampler."u8);
        }

        state.Sampler = sampler;
        state.GpuId = (ulong)ObjectiveC.Send(sampler, MetalSelectors.GpuResourceID);
        return Result.Success;
    }

    public static void DestroySampler(in GpuSamplerState state)
    {
        Objects.Release(state.Sampler);
    }

    public static Result PrepareMipmaps(GpuPixelFormat format)
    {
        return Mipmaps.Prepare(format);
    }

    public static void ReadPixels(in GpuTextureState state, Span<byte> destination)
    {
        if (ObjectiveC.Send(state.Texture, MetalSelectors.StorageMode) == PrivateStorage)
        {
            ReadPrivatePixels(state, destination);
            return;
        }

        var region = new MTLRegion
        {
            Width = (nuint)state.Width,
            Height = (nuint)state.Height,
            Depth = 1
        };
        fixed (byte* destinationPointer = destination)
        {
            MetalMessages.SendVoid(state.Texture, MetalSelectors.GetBytesBytesPerRowFromRegionMipmapLevel, (nint)destinationPointer, state.Width * GpuTexture.BytesPerPixel, region, 0);
        }
    }

    public static Result CreateRenderPipeline(scoped in GpuRenderPipelineOptions options, ref GpuRenderPipelineState state)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var isCompiled = CompileRenderPipeline(options, ref state, out var error);
        ObjectiveC.PopAutoreleasePool(pool);
        return isCompiled ? Result.Success : Result.FromError(error);
    }

    public static void DestroyRenderPipeline(in GpuRenderPipelineState state)
    {
        Objects.Release(state.Pipeline);
        Objects.Release(state.DepthState);
    }

    public static Result CreateComputePipeline(
        scoped in GpuComputePipelineOptions options,
        int groupHeight,
        out GpuComputePipelineState state)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var isCompiled = CompileComputePipeline(options, groupHeight, out state, out var error);
        ObjectiveC.PopAutoreleasePool(pool);
        return isCompiled ? Result.Success : Result.FromError(error);
    }

    public static void DestroyComputePipeline(in GpuComputePipelineState state)
    {
        Objects.Release(state.Pipeline);
    }

    public static Result CreateTimeline(out GpuTimelineState state)
    {
        state = default;
        state.SharedEvent = ObjectiveC.Send(_device, MetalSelectors.NewSharedEvent);
        return state.SharedEvent != 0
            ? Result.Success
            : new Error(ErrorCode.NativeFunctionFailed, "Metal couldn't create a shared event for a timeline."u8);
    }

    public static void DestroyTimeline(in GpuTimelineState state)
    {
        Objects.Release(state.SharedEvent);
    }

    public static ulong GetCompletedValue(ref GpuTimelineState state)
    {
        return (ulong)ObjectiveC.Send(state.SharedEvent, MetalSelectors.SignaledValue);
    }

    public static void WaitForTimeline(in GpuTimelineState state, ulong value)
    {
        _ = ObjectiveC.SendByte(state.SharedEvent, MetalSelectors.WaitUntilSignaledValueTimeoutMS, (nint)value, unchecked((nint)WaitForeverMilliseconds));
    }

    public static Result CreateCommandPool(out GpuCommandPoolState state)
    {
        state = default;
        state.Allocator = ObjectiveC.Send(_device, MetalSelectors.NewCommandAllocator);
        state.CommandBuffer = ObjectiveC.Send(_device, MetalSelectors.NewCommandBuffer);
        var argumentTableDescriptor = Objects.New("MTL4ArgumentTableDescriptor"u8);
        ObjectiveC.SendVoid(argumentTableDescriptor, MetalSelectors.SetMaxBufferBindCount, 1);
        ObjectiveC.SendVoid(argumentTableDescriptor, MetalSelectors.SetMaxTextureBindCount, 1);
        nint nativeError = 0;
        state.ArgumentTable = ObjectiveC.Send(_device, MetalSelectors.NewArgumentTableWithDescriptorError, argumentTableDescriptor, (nint)(&nativeError));
        Objects.Release(argumentTableDescriptor);
        if (state.Allocator != 0 && state.CommandBuffer != 0 && state.ArgumentTable != 0)
        {
            return Result.Success;
        }

        DestroyCommandPool(state);
        return AppleError.Create(ErrorCode.NativeFunctionFailed, "Metal couldn't create a command pool"u8, nativeError);
    }

    public static void DestroyCommandPool(in GpuCommandPoolState state)
    {
        Objects.Release(state.ArgumentTable);
        Objects.Release(state.CommandBuffer);
        Objects.Release(state.Allocator);
    }

    public static void ResetCommandPool(in GpuCommandPoolState state)
    {
        ObjectiveC.SendVoid(state.Allocator, MetalSelectors.Reset);
    }

    public static void BeginCommands(ref GpuCommandPoolState state)
    {
        ObjectiveC.SendVoid(state.CommandBuffer, MetalSelectors.BeginCommandBufferWithAllocator, state.Allocator);
    }

    public static void EndCommands(in GpuCommandPoolState state)
    {
        ObjectiveC.SendVoid(state.CommandBuffer, MetalSelectors.EndCommandBuffer);
    }

    public static void BeginRenderPass(ref GpuCommandPoolState state, in GpuRenderPass renderPass)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var descriptor = Objects.New("MTL4RenderPassDescriptor"u8);
        if (state.HasColor)
        {
            var colorAttachments = ObjectiveC.Send(descriptor, MetalSelectors.ColorAttachments);
            var colorAttachment = ObjectiveC.Send(colorAttachments, MetalSelectors.ObjectAtIndexedSubscript, 0);
            ref var colorTarget = ref renderPass.ColorTarget.State;
            ObjectiveC.SendVoid(colorAttachment, MetalSelectors.SetTexture, colorTarget.Texture);
            ObjectiveC.SendVoid(colorAttachment, MetalSelectors.SetLoadAction, LoadActionClear);
            ObjectiveC.SendVoid(colorAttachment, MetalSelectors.SetStoreAction, state.IsMultisampled ? StoreActionDontCare : StoreActionStore);
            if (state.HasResolveTarget)
            {
                ObjectiveC.SendVoid(colorAttachment, MetalSelectors.SetResolveTexture, renderPass.ResolveTarget.State.Texture);
                ObjectiveC.SendVoid(colorAttachment, MetalSelectors.SetStoreAction, StoreActionResolve);
            }

            var clearColor = renderPass.GetClearValues();
            var metalClearColor = new MTLClearColor
            {
                Red = clearColor.X,
                Green = clearColor.Y,
                Blue = clearColor.Z,
                Alpha = clearColor.W
            };
            MetalMessages.SendVoid(colorAttachment, MetalSelectors.SetClearColor, metalClearColor);
        }

        if (state.HasDepth)
        {
            var depthAttachment = ObjectiveC.Send(descriptor, MetalSelectors.DepthAttachment);
            ObjectiveC.SendVoid(depthAttachment, MetalSelectors.SetTexture, renderPass.DepthTarget.State.Texture);
            ObjectiveC.SendVoid(depthAttachment, MetalSelectors.SetLoadAction, LoadActionClear);
            ObjectiveC.SendVoid(depthAttachment, MetalSelectors.SetStoreAction, state.IsDepthKept ? StoreActionStore : StoreActionDontCare);
            MetalMessages.SendVoid(depthAttachment, MetalSelectors.SetClearDepth, (double)renderPass.ClearDepth);
        }

        state.Encoder = Objects.Retain(ObjectiveC.Send(state.CommandBuffer, MetalSelectors.RenderCommandEncoderWithDescriptor, descriptor));
        Objects.Release(descriptor);
        ObjectiveC.PopAutoreleasePool(pool);
        ObjectiveC.SendVoid(state.Encoder, MetalSelectors.BarrierAfterQueueStages, MetalStages.Fragment, MetalStages.Fragment, VisibleToGpu);
        ObjectiveC.SendVoid(state.Encoder, MetalSelectors.SetFrontFacingWinding, WindingCounterclockwise);
        ObjectiveC.SendVoid(state.Encoder, MetalSelectors.SetArgumentTableAtStages, state.ArgumentTable, VertexAndFragmentStages);
    }

    public static void SetViewport(in GpuCommandPoolState state, in GpuViewport viewport)
    {
        var metalViewport = new MTLViewport
        {
            X = viewport.Position.X,
            Y = viewport.Position.Y,
            Width = viewport.Size.X,
            Height = viewport.Size.Y,
            FarDepth = 1
        };
        MetalMessages.SendVoid(state.Encoder, MetalSelectors.SetViewport, metalViewport);
    }

    public static void BindRenderPipeline(
        in GpuCommandPoolState state,
        in GpuRenderPipelineState pipeline,
        bool usesDepth)
    {
        ObjectiveC.SendVoid(state.Encoder, MetalSelectors.SetRenderPipelineState, pipeline.Pipeline);
        ObjectiveC.SendVoid(state.Encoder, MetalSelectors.SetDepthStencilState, usesDepth ? pipeline.DepthState : 0);
        ObjectiveC.SendVoid(state.Encoder, MetalSelectors.SetCullMode, pipeline.Cull == GpuCull.Back ? CullBack : CullNone);
    }

    public static void Draw(
        in GpuCommandPoolState state,
        ulong arguments,
        int vertexCount,
        int instanceCount)
    {
        ObjectiveC.SendVoid(state.ArgumentTable, MetalSelectors.SetAddressAtIndex, (nint)arguments, ArgumentsIndex);
        MetalMessages.SendVoid(
            state.Encoder,
            MetalSelectors.DrawPrimitivesInstanced,
            PrimitiveTriangle,
            0,
            vertexCount,
            instanceCount,
            0);
    }

    public static void DrawIndexed(
        in GpuCommandPoolState state,
        ulong arguments,
        ulong indices,
        int indexCount,
        GpuIndexFormat indexFormat,
        int instanceCount)
    {
        var isWide = indexFormat == GpuIndexFormat.UInt32;
        var indexSize = isWide ? sizeof(uint) : sizeof(ushort);
        ObjectiveC.SendVoid(state.ArgumentTable, MetalSelectors.SetAddressAtIndex, (nint)arguments, ArgumentsIndex);
        MetalMessages.SendVoid(
            state.Encoder,
            MetalSelectors.DrawIndexedPrimitivesInstanced,
            PrimitiveTriangle,
            indexCount,
            isWide ? IndexTypeUInt32 : IndexTypeUInt16,
            (nint)indices,
            (nint)indexCount * indexSize,
            instanceCount);
    }

    public static void EndRenderPass(ref GpuCommandPoolState state)
    {
        ObjectiveC.SendVoid(state.Encoder, MetalSelectors.EndEncoding);
        Objects.Release(state.Encoder);
        state.Encoder = 0;
    }

    public static void Compute(
        in GpuCommandPoolState state,
        in GpuComputePipelineState pipeline,
        ulong arguments,
        int width,
        int height)
    {
        var groupSize = pipeline.GroupSize;
        var groupCount = new MTLSize
        {
            Width = ((nuint)width + groupSize.Width - 1) / groupSize.Width,
            Height = ((nuint)height + groupSize.Height - 1) / groupSize.Height,
            Depth = 1
        };
        var encoder = BeginComputing(state, MetalStages.Dispatch);
        ObjectiveC.SendVoid(encoder, MetalSelectors.SetComputePipelineState, pipeline.Pipeline);
        ObjectiveC.SendVoid(encoder, MetalSelectors.SetArgumentTable, state.ArgumentTable);
        ObjectiveC.SendVoid(state.ArgumentTable, MetalSelectors.SetAddressAtIndex, (nint)arguments, ArgumentsIndex);
        MetalMessages.SendVoid(encoder, MetalSelectors.DispatchThreadgroups, groupCount, groupSize);
        EndComputing(encoder, MetalStages.Dispatch);
    }

    public static void CopyToTexture(
        in GpuCommandPoolState state,
        in GpuHeapState heap,
        long offset,
        in GpuTextureState texture)
    {
        var bytesPerRow = (long)texture.Width * GpuTexture.BytesPerPixel;
        var size = new MTLSize
        {
            Width = (nuint)texture.Width,
            Height = (nuint)texture.Height,
            Depth = 1
        };
        var encoder = BeginComputing(state, MetalStages.Blit);
        MetalMessages.SendVoid(
            encoder,
            MetalSelectors.CopyFromBufferToTexture,
            heap.Buffer,
            (nint)offset,
            (nint)bytesPerRow,
            (nint)(bytesPerRow * texture.Height),
            size,
            texture.Texture,
            0,
            0,
            default);
        EndComputing(encoder, MetalStages.Blit);
    }

    public static void GenerateMipmaps(in GpuCommandPoolState state, GpuTexture texture)
    {
        Mipmaps.Generate(state, texture);
    }

    public static bool Acquire(
        int width,
        int height,
        out GpuTextureState state)
    {
        state = default;
        if (_layer == 0)
        {
            return false;
        }

        var pool = ObjectiveC.PushAutoreleasePool();
        if (width != _drawableWidth || height != _drawableHeight)
        {
            _drawableWidth = width;
            _drawableHeight = height;
            var size = new CGSize
            {
                Width = width,
                Height = height
            };
            ObjectiveC.SendVoid(_layer, MetalSelectors.SetDrawableSize, size);
        }

        SetDrawableCount(Volatile.Read(ref _wantedDrawableCount));
        if (_drawableCount == PacedDrawableCount)
        {
            Jobs.WaitForDraw();
        }

        var drawable = ObjectiveC.Send(_layer, MetalSelectors.NextDrawable);
        var texture = drawable == 0 ? 0 : ObjectiveC.Send(drawable, MetalSelectors.Texture);
        var retainedDrawable = drawable == 0 ? 0 : Objects.Retain(drawable);
        ObjectiveC.PopAutoreleasePool(pool);
        if (retainedDrawable == 0)
        {
            return false;
        }

        state.Texture = texture;
        state.Drawable = retainedDrawable;
        state.IsSwapchain = true;
        state.Width = (int)ObjectiveC.Send(texture, MetalSelectors.Width);
        state.Height = (int)ObjectiveC.Send(texture, MetalSelectors.Height);
        state.MipmapCount = 1;
        state.Format = _swapchainFormat;
        state.GpuId = (ulong)ObjectiveC.Send(texture, MetalSelectors.GpuResourceID);
        return true;
    }

    public static void ReleaseFrame(in GpuTextureState state)
    {
        Objects.Release(state.Drawable);
    }

    public static void Submit(
        in GpuCommandPoolState commands,
        ref GpuTimelineState completion,
        ulong completionValue)
    {
        Commit(commands, completionValue);
        ObjectiveC.SendVoid(_queue, MetalSelectors.SignalEventValue, completion.SharedEvent, (nint)completionValue);
    }

    public static void SubmitAndPresent(
        in GpuCommandPoolState commands,
        in GpuTextureState frame,
        ref GpuTimelineState completion,
        ulong completionValue,
        TimeSpan minimumFrameTime)
    {
        var drawable = frame.Drawable;
        ObjectiveC.SendVoid(_queue, MetalSelectors.WaitForDrawable, drawable);
        Commit(commands, completionValue);
        ObjectiveC.SendVoid(_queue, MetalSelectors.SignalEventValue, completion.SharedEvent, (nint)completionValue);
        ObjectiveC.SendVoid(_queue, MetalSelectors.SignalDrawable, drawable);
        Volatile.Write(ref _wantedDrawableCount, minimumFrameTime > TimeSpan.Zero ? PacedDrawableCount : DefaultDrawableCount);
        if (minimumFrameTime > TimeSpan.Zero)
        {
            ObjectiveC.SendVoid(drawable, MetalSelectors.PresentAfterMinimumDuration, minimumFrameTime.TotalSeconds);
        }
        else
        {
            ObjectiveC.SendVoid(drawable, MetalSelectors.Present);
        }
    }

    public static long ReadMemoryBudget(ref GpuMemoryState state)
    {
        if (!TargetPlatform.IsMacOS)
        {
            return 0;
        }

        state.Device = MetalFunctions.CreateSystemDefaultDevice();
        if (state.Device == 0)
        {
            return 0;
        }

        state.IsUnified = ObjectiveC.SendByte(state.Device, MetalSelectors.HasUnifiedMemory);
        return ObjectiveC.Send(state.Device, MetalSelectors.RecommendedMaxWorkingSetSize);
    }

    public static long GetUsedMemory(in GpuMemoryState state)
    {
        return state.Device == 0 ? 0 : ObjectiveC.Send(state.Device, MetalSelectors.CurrentAllocatedSize);
    }

    private static void SetDrawableCount(int count)
    {
        if (count == 0 || _drawableCount == count)
        {
            return;
        }

        _drawableCount = count;
        ObjectiveC.SendVoid(_layer, MetalSelectors.SetMaximumDrawableCount, (nint)count);
    }

    private static bool CreateDevice(
        in GpuOptions options,
        out Error error)
    {
        error = default;
        _device = MetalFunctions.CreateSystemDefaultDevice();
        if (_device == 0)
        {
            error = new Error(ErrorCode.NotSupported, "This computer has no GPU that Metal can use."u8);
            return false;
        }

        if (ObjectiveC.SendByte(_device, MetalSelectors.SupportsFamily, Metal4Family) == 0)
        {
            error = new Error(ErrorCode.NotSupported, "This GPU doesn't support Metal 4."u8);
            return false;
        }

        _queue = ObjectiveC.Send(_device, MetalSelectors.NewMtl4CommandQueue);
        _idleEvent = ObjectiveC.Send(_device, MetalSelectors.NewSharedEvent);
        if (_queue == 0 || _idleEvent == 0)
        {
            error = new Error(ErrorCode.NativeFunctionFailed, "Metal couldn't create a command queue."u8);
            return false;
        }

        nint nativeError = 0;
        var compilerDescriptor = Objects.New("MTL4CompilerDescriptor"u8);
        _compiler = ObjectiveC.Send(_device, MetalSelectors.NewCompilerWithDescriptorError, compilerDescriptor, (nint)(&nativeError));
        Objects.Release(compilerDescriptor);
        if (_compiler == 0)
        {
            error = AppleError.Create(ErrorCode.NativeFunctionFailed, "Metal couldn't create a shader compiler"u8, nativeError);
            return false;
        }

        var residencySetDescriptor = Objects.New("MTLResidencySetDescriptor"u8);
        _residencySet = ObjectiveC.Send(_device, MetalSelectors.NewResidencySetWithDescriptorError, residencySetDescriptor, (nint)(&nativeError));
        Objects.Release(residencySetDescriptor);
        if (_residencySet == 0)
        {
            error = AppleError.Create(ErrorCode.NativeFunctionFailed, "Metal couldn't create a residency set"u8, nativeError);
            return false;
        }

        ObjectiveC.SendVoid(_queue, MetalSelectors.AddResidencySet, _residencySet);
        if (!options.Surface.IsNone)
        {
            AttachSwapchain(options.Surface, options.SwapchainFormat);
        }

        return true;
    }

    private static void AttachSwapchain(
        GpuSurface surface,
        GpuPixelFormat format)
    {
        _layer = surface.Handle;
        _swapchainFormat = format;
        ObjectiveC.SendVoid(_layer, MetalSelectors.SetDevice, _device);
        ObjectiveC.SendVoid(_layer, MetalSelectors.SetPixelFormat, ToPixelFormat(format));
        ObjectiveC.SendVoid(_layer, MetalSelectors.SetFramebufferOnly, 1);
        ObjectiveC.SendVoid(_queue, MetalSelectors.AddResidencySet, ObjectiveC.Send(_layer, MetalSelectors.ResidencySet));
    }

    private static bool CompileRenderPipeline(
        scoped in GpuRenderPipelineOptions options,
        ref GpuRenderPipelineState state,
        out Error error)
    {
        var library = CompileLibrary(options.Shader.Bytes, out error);
        if (library == 0)
        {
            return false;
        }

        var hasFragment = !options.FragmentEntryPoint.IsEmpty;
        if (!HasFunction(library, options.VertexEntryPoint, VertexFunction, out error) ||
            (hasFragment && !HasFunction(library, options.FragmentEntryPoint, FragmentFunction, out error)))
        {
            Objects.Release(library);
            return false;
        }

        nint nativeError = 0;
        var vertexFunction = CreateFunctionDescriptor(library, options.VertexEntryPoint);
        var fragmentFunction = hasFragment ? CreateFunctionDescriptor(library, options.FragmentEntryPoint) : 0;
        var pipelineDescriptor = Objects.New("MTL4RenderPipelineDescriptor"u8);
        ObjectiveC.SendVoid(pipelineDescriptor, MetalSelectors.SetVertexFunctionDescriptor, vertexFunction);
        if (hasFragment)
        {
            ObjectiveC.SendVoid(pipelineDescriptor, MetalSelectors.SetFragmentFunctionDescriptor, fragmentFunction);
        }

        if (options.IsMultisampled)
        {
            ObjectiveC.SendVoid(pipelineDescriptor, MetalSelectors.SetRasterSampleCount, MultisampledSampleCount);
        }

        if (state.HasColor)
        {
            var colorAttachments = ObjectiveC.Send(pipelineDescriptor, MetalSelectors.ColorAttachments);
            var colorAttachment = ObjectiveC.Send(colorAttachments, MetalSelectors.ObjectAtIndexedSubscript, 0);
            ObjectiveC.SendVoid(colorAttachment, MetalSelectors.SetPixelFormat, ToPixelFormat(options.ColorFormat));
            if (options.Blend != GpuBlend.None)
            {
                var destinationFactor = options.Blend == GpuBlend.Add ? BlendFactorOne : BlendFactorOneMinusSourceAlpha;
                var sourceFactor = options.Blend == GpuBlend.Premultiplied ? BlendFactorOne : BlendFactorSourceAlpha;
                ObjectiveC.SendVoid(colorAttachment, MetalSelectors.SetBlendingState, BlendStateEnabled);
                ObjectiveC.SendVoid(colorAttachment, MetalSelectors.SetSourceRgbBlendFactor, sourceFactor);
                ObjectiveC.SendVoid(colorAttachment, MetalSelectors.SetDestinationRgbBlendFactor, destinationFactor);
                ObjectiveC.SendVoid(colorAttachment, MetalSelectors.SetDestinationAlphaBlendFactor, destinationFactor);
            }
        }

        var pipelineState = ObjectiveC.Send(_compiler, MetalSelectors.NewRenderPipelineStateWithDescriptorCompilerTaskOptionsError, pipelineDescriptor, 0, (nint)(&nativeError));
        Objects.Release(pipelineDescriptor);
        Objects.Release(fragmentFunction);
        Objects.Release(vertexFunction);
        Objects.Release(library);
        if (pipelineState == 0)
        {
            error = AppleError.Create(ErrorCode.NativeFunctionFailed, "Metal couldn't create the pipeline"u8, nativeError);
            return false;
        }

        var depthState = state.UsesDepth ? CreateDepthState(options.DepthCompare, options.IsDepthWritten) : 0;
        if (state.UsesDepth && depthState == 0)
        {
            Objects.Release(pipelineState);
            error = new Error(ErrorCode.NativeFunctionFailed, "Metal couldn't create the pipeline's depth state."u8);
            return false;
        }

        state.Pipeline = pipelineState;
        state.DepthState = depthState;
        return true;
    }

    private static bool CompileComputePipeline(
        scoped in GpuComputePipelineOptions options,
        int groupHeight,
        out GpuComputePipelineState state,
        out Error error)
    {
        state = default;
        var library = CompileLibrary(options.Shader.Bytes, out error);
        if (library == 0)
        {
            return false;
        }

        if (!HasFunction(library, options.EntryPoint, ComputeFunction, out error))
        {
            Objects.Release(library);
            return false;
        }

        nint nativeError = 0;
        var function = CreateFunctionDescriptor(library, options.EntryPoint);
        var groupSize = new MTLSize
        {
            Width = (nuint)options.GroupWidth,
            Height = (nuint)groupHeight,
            Depth = 1
        };
        var pipelineDescriptor = Objects.New("MTL4ComputePipelineDescriptor"u8);
        ObjectiveC.SendVoid(pipelineDescriptor, MetalSelectors.SetComputeFunctionDescriptor, function);
        MetalMessages.SendVoid(pipelineDescriptor, MetalSelectors.SetRequiredThreadsPerThreadgroup, groupSize);
        var pipelineState = ObjectiveC.Send(_compiler, MetalSelectors.NewComputePipelineStateWithDescriptorCompilerTaskOptionsError, pipelineDescriptor, 0, (nint)(&nativeError));
        Objects.Release(pipelineDescriptor);
        Objects.Release(function);
        Objects.Release(library);
        if (pipelineState == 0)
        {
            error = AppleError.Create(ErrorCode.NativeFunctionFailed, "Metal couldn't create the compute pipeline"u8, nativeError);
            return false;
        }

        var largestGroup = ObjectiveC.Send(pipelineState, MetalSelectors.MaxTotalThreadsPerThreadgroup);
        if (options.GroupWidth * groupHeight > largestGroup)
        {
            Objects.Release(pipelineState);
            error = Error.Create(ErrorCode.NotSupported, "The compute pipeline's groups are {0} by {1}, and this shader can run {2} times in a group at most."u8, options.GroupWidth, groupHeight, largestGroup);
            return false;
        }

        state.Pipeline = pipelineState;
        state.GroupSize = groupSize;
        return true;
    }

    private static nint CompileLibrary(ReadOnlySpan<byte> shaderSource, out Error error)
    {
        nint nativeError = 0;
        var source = Objects.CreateString(shaderSource);
        var compileOptions = Objects.New("MTLCompileOptions"u8);
        ObjectiveC.SendVoid(compileOptions, MetalSelectors.SetLanguageVersion, ShaderLanguageVersion);
        var libraryDescriptor = Objects.New("MTL4LibraryDescriptor"u8);
        ObjectiveC.SendVoid(libraryDescriptor, MetalSelectors.SetSource, source);
        ObjectiveC.SendVoid(libraryDescriptor, MetalSelectors.SetOptions, compileOptions);
        var library = ObjectiveC.Send(_compiler, MetalSelectors.NewLibraryWithDescriptorError, libraryDescriptor, (nint)(&nativeError));
        Objects.Release(libraryDescriptor);
        Objects.Release(compileOptions);
        Objects.Release(source);
        error = library == 0 ? AppleError.Create(ErrorCode.NotParsed, "The shader didn't compile"u8, nativeError) : default;
        return library;
    }

    private static bool HasFunction(
        nint library,
        StringSpan entryPoint,
        nint functionType,
        out Error error)
    {
        var name = Objects.CreateString(entryPoint.AsUtf8());
        var function = ObjectiveC.Send(library, MetalSelectors.NewFunctionWithName, name);
        Objects.Release(name);
        var isFound = function != 0 && ObjectiveC.Send(function, MetalSelectors.FunctionType) == functionType;
        Objects.Release(function);
        var problem = functionType switch
        {
            VertexFunction => "The shader has no vertex function with this name"u8,
            FragmentFunction => "The shader has no fragment function with this name"u8,
            _ => "The shader has no compute function, a kernel, with this name"u8
        };
        error = isFound ? default : AppleError.Create(ErrorCode.NotFound, problem, entryPoint);
        return isFound;
    }

    private static nint CreateDepthState(GpuCompare compare, bool isWritten)
    {
        var descriptor = Objects.New("MTLDepthStencilDescriptor"u8);
        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetDepthCompareFunction, ToCompareFunction(compare));
        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetDepthWriteEnabled, isWritten ? 1 : 0);
        var depthState = ObjectiveC.Send(_device, MetalSelectors.NewDepthStencilStateWithDescriptor, descriptor);
        Objects.Release(descriptor);
        return depthState;
    }

    private static nint ToCompareFunction(GpuCompare compare)
    {
        return compare switch
        {
            GpuCompare.Less => CompareLess,
            GpuCompare.LessOrEqual => CompareLessOrEqual,
            GpuCompare.Equal => CompareEqual,
            GpuCompare.Greater => CompareGreater,
            GpuCompare.GreaterOrEqual => CompareGreaterOrEqual,
            GpuCompare.None => CompareAlways,
            _ => CompareAlways
        };
    }

    private static nint ToPixelFormat(GpuPixelFormat format)
    {
        return format switch
        {
            GpuPixelFormat.Bgra8Srgb => PixelFormatBgra8Srgb,
            GpuPixelFormat.Rgba8Unorm => PixelFormatRgba8Unorm,
            GpuPixelFormat.Rgba8Srgb => PixelFormatRgba8Srgb,
            GpuPixelFormat.Rgba16Float => PixelFormatRgba16Float,
            GpuPixelFormat.Depth32Float => PixelFormatDepth32Float,
            GpuPixelFormat.None => 0,
            _ => 0
        };
    }

    private static nint CreateFunctionDescriptor(
        nint library,
        StringSpan entryPoint)
    {
        var name = Objects.CreateString(entryPoint.AsUtf8());
        var descriptor = Objects.New("MTL4LibraryFunctionDescriptor"u8);
        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetName, name);
        ObjectiveC.SendVoid(descriptor, MetalSelectors.SetLibrary, library);
        Objects.Release(name);
        return descriptor;
    }

    private static void AddAllocation(nint allocation)
    {
        _lock.Enter();
        ObjectiveC.SendVoid(_residencySet, MetalSelectors.AddAllocation, allocation);
        ObjectiveC.SendVoid(_residencySet, MetalSelectors.Commit);
        _lock.Exit();
    }

    private static void DestroyAllocation(nint allocation)
    {
        _lock.Enter();
        ObjectiveC.SendVoid(_residencySet, MetalSelectors.RemoveAllocation, allocation);
        ObjectiveC.SendVoid(_residencySet, MetalSelectors.Commit);
        _lock.Exit();
        Objects.Release(allocation);
    }

    private static void ReadPrivatePixels(in GpuTextureState texture, Span<byte> destination)
    {
        var bytesPerRow = (long)texture.Width * GpuTexture.BytesPerPixel;
        var heap = new GpuHeapState { Size = bytesPerRow * texture.Height };
        if (CreateHeap(ref heap).IsError)
        {
            destination.Clear();
            return;
        }

        if (CreateCommandPool(out var commands).IsError)
        {
            DestroyHeap(heap);
            destination.Clear();
            return;
        }

        BeginCommands(ref commands);
        CopyToHeap(commands, texture, heap);
        EndCommands(commands);
        Commit(commands);
        WaitIdle();
        unsafe
        {
            new ReadOnlySpan<byte>(heap.CpuAddress, (int)heap.Size).CopyTo(destination);
        }

        DestroyCommandPool(commands);
        DestroyHeap(heap);
    }

    private static void CopyToHeap(
        in GpuCommandPoolState commands,
        in GpuTextureState texture,
        in GpuHeapState heap)
    {
        var size = new MTLSize
        {
            Width = (nuint)texture.Width,
            Height = (nuint)texture.Height,
            Depth = 1
        };
        var encoder = BeginComputing(commands, MetalStages.Blit);
        MetalMessages.SendVoid(
            encoder,
            MetalSelectors.CopyFromTextureToBuffer,
            texture.Texture,
            0,
            0,
            default,
            size,
            heap.Buffer,
            0,
            (nint)texture.Width * GpuTexture.BytesPerPixel,
            (nint)heap.Size);
        EndComputing(encoder, MetalStages.Blit);
    }

    private static void Commit(in GpuCommandPoolState commands)
    {
        var commandBuffer = commands.CommandBuffer;
        ObjectiveC.SendVoid(_queue, MetalSelectors.CommitCount, (nint)(&commandBuffer), 1);
    }

    private static void Commit(in GpuCommandPoolState commands, ulong completionValue)
    {
        if (commands.IsTimed)
        {
            ref var slot = ref GpuTimes.Add(completionValue);
            if (!Unsafe.IsNullRef(ref slot))
            {
                CommitTimed(commands.CommandBuffer, ref slot);
                return;
            }
        }

        Commit(commands);
    }

    private static nint BeginComputing(in GpuCommandPoolState state, nint stage)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var encoder = Objects.Retain(ObjectiveC.Send(state.CommandBuffer, MetalSelectors.ComputeCommandEncoder));
        ObjectiveC.PopAutoreleasePool(pool);
        ObjectiveC.SendVoid(encoder, MetalSelectors.BarrierAfterQueueStages, MetalStages.ShadersAndCopies, stage, VisibleToGpu);
        return encoder;
    }

    private static void EndComputing(nint encoder, nint stage)
    {
        ObjectiveC.SendVoid(encoder, MetalSelectors.BarrierAfterStages, stage, MetalStages.ShadersAndCopies, VisibleToGpu);
        ObjectiveC.SendVoid(encoder, MetalSelectors.EndEncoding);
        Objects.Release(encoder);
    }
}
