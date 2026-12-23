// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuBackend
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
    private const nint BlendFactorSourceAlpha = 4;
    private const nint BlendFactorOneMinusSourceAlpha = 5;
    private const nint PixelFormatBgra8Srgb = 81;
    private const nint PixelFormatRgba8Unorm = 70;
    private const nint PixelFormatRgba8Srgb = 71;
    private const nint PixelFormatDepth32Float = 252;
    private const nint LoadActionClear = 2;
    private const nint StoreActionDontCare = 0;
    private const nint StoreActionStore = 1;
    private const nint VertexAndFragmentStages = 3;
    private const nint PrimitiveTriangle = 3;
    private const nint IndexTypeUInt16 = 0;
    private const nint IndexTypeUInt32 = 1;
    private const nint ArgumentsIndex = 0;
    private const nint VisibleToGpu = 1;
    private const ulong WaitForeverMilliseconds = ulong.MaxValue;

    private static nint _device;
    private static nint _queue;
    private static nint _compiler;
    private static nint _residencySet;
    private static nint _idleEvent;
    private static ulong _idleValue;
    private static nint _layer;
    private static Window _window;
    private static GpuFormat _swapchainFormat;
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
            ObjectiveC.SendVoid(_queue, Selectors.RemoveResidencySet, ObjectiveC.Send(_layer, Selectors.ResidencySet));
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
        _window = default;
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
        ObjectiveC.SendVoid(_queue, Selectors.SignalEventValue, _idleEvent, (nint)value);
        _lock.Exit();
        _ = ObjectiveC.SendByte(_idleEvent, Selectors.WaitUntilSignaledValueTimeoutMS, (nint)value, unchecked((nint)WaitForeverMilliseconds));
    }

    public static Result CreateHeap(ref GpuHeapState state)
    {
        var buffer = ObjectiveC.Send(_device, Selectors.NewBufferWithLengthOptions, (nint)state.Size, SharedStorage);
        if (buffer == 0)
        {
            return new Error(ErrorCode.OutOfMemory, "The GPU has no memory left for a heap of that size."u8);
        }

        state.Buffer = buffer;
        state.CpuAddress = (byte*)ObjectiveC.Send(buffer, Selectors.Contents);
        state.GpuAddress = (ulong)ObjectiveC.Send(buffer, Selectors.GpuAddress);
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
        var isDepth = options.Format == GpuFormat.Depth32Float;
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
            Selectors.Texture2DDescriptorWithPixelFormatWidthHeightMipmapped,
            ToPixelFormat(options.Format),
            options.Width,
            options.Height,
            options.HasMipmaps ? 1 : 0);
        ObjectiveC.SendVoid(descriptor, Selectors.SetUsage, usage);
        ObjectiveC.SendVoid(descriptor, Selectors.SetStorageMode, storage);
        var texture = ObjectiveC.Send(_device, Selectors.NewTextureWithDescriptor, descriptor);
        ObjectiveC.PopAutoreleasePool(pool);
        if (texture == 0)
        {
            return new Error(ErrorCode.OutOfMemory, "The GPU has no memory left for a texture of that size."u8);
        }

        state.Texture = texture;
        state.MipmapCount = (int)ObjectiveC.Send(texture, Selectors.MipmapLevelCount);
        state.GpuId = (ulong)ObjectiveC.Send(texture, Selectors.GpuResourceID);
        AddAllocation(texture);
        return Result.Success;
    }

    public static void DestroyTexture(in GpuTextureState state)
    {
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
        ObjectiveC.SendVoid(descriptor, Selectors.SetMinFilter, filter);
        ObjectiveC.SendVoid(descriptor, Selectors.SetMagFilter, filter);
        ObjectiveC.SendVoid(descriptor, Selectors.SetMipFilter, mipmapFilter);
        ObjectiveC.SendVoid(descriptor, Selectors.SetSAddressMode, wrap);
        ObjectiveC.SendVoid(descriptor, Selectors.SetTAddressMode, wrap);
        if (options.DepthCompare != GpuCompare.None)
        {
            ObjectiveC.SendVoid(descriptor, Selectors.SetCompareFunction, ToCompareFunction(options.DepthCompare));
        }

        ObjectiveC.SendVoid(descriptor, Selectors.SetSupportArgumentBuffers, 1);
        var sampler = ObjectiveC.Send(_device, Selectors.NewSamplerStateWithDescriptor, descriptor);
        Objects.Release(descriptor);
        if (sampler == 0)
        {
            return new Error(ErrorCode.NativeFunctionFailed, "Metal couldn't create the sampler."u8);
        }

        state.Sampler = sampler;
        state.GpuId = (ulong)ObjectiveC.Send(sampler, Selectors.GpuResourceID);
        return Result.Success;
    }

    public static void DestroySampler(in GpuSamplerState state)
    {
        Objects.Release(state.Sampler);
    }

    public static Result PrepareMipmaps(GpuFormat format)
    {
        return Mipmaps.Prepare(format);
    }

    public static void ReadPixels(in GpuTextureState state, Span<byte> destination)
    {
        var region = new MTLRegion
        {
            Width = (nuint)state.Width,
            Height = (nuint)state.Height,
            Depth = 1
        };
        fixed (byte* destinationPointer = destination)
        {
            MetalMessages.SendVoid(state.Texture, Selectors.GetBytesBytesPerRowFromRegionMipmapLevel, (nint)destinationPointer, state.Width * GpuTexture.BytesPerPixel, region, 0);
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
        state.SharedEvent = ObjectiveC.Send(_device, Selectors.NewSharedEvent);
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
        return (ulong)ObjectiveC.Send(state.SharedEvent, Selectors.SignaledValue);
    }

    public static void WaitForTimeline(in GpuTimelineState state, ulong value)
    {
        _ = ObjectiveC.SendByte(state.SharedEvent, Selectors.WaitUntilSignaledValueTimeoutMS, (nint)value, unchecked((nint)WaitForeverMilliseconds));
    }

    public static Result CreateCommandPool(out GpuCommandPoolState state)
    {
        state = default;
        state.Allocator = ObjectiveC.Send(_device, Selectors.NewCommandAllocator);
        state.CommandBuffer = ObjectiveC.Send(_device, Selectors.NewCommandBuffer);
        var argumentTableDescriptor = Objects.New("MTL4ArgumentTableDescriptor"u8);
        ObjectiveC.SendVoid(argumentTableDescriptor, Selectors.SetMaxBufferBindCount, 1);
        ObjectiveC.SendVoid(argumentTableDescriptor, Selectors.SetMaxTextureBindCount, 1);
        nint nativeError = 0;
        state.ArgumentTable = ObjectiveC.Send(_device, Selectors.NewArgumentTableWithDescriptorError, argumentTableDescriptor, (nint)(&nativeError));
        Objects.Release(argumentTableDescriptor);
        if (state.Allocator != 0 && state.CommandBuffer != 0 && state.ArgumentTable != 0)
        {
            return Result.Success;
        }

        DestroyCommandPool(state);
        return AppleErrors.Create(ErrorCode.NativeFunctionFailed, "Metal couldn't create a command pool"u8, nativeError);
    }

    public static void DestroyCommandPool(in GpuCommandPoolState state)
    {
        Objects.Release(state.ArgumentTable);
        Objects.Release(state.CommandBuffer);
        Objects.Release(state.Allocator);
    }

    public static void ResetCommandPool(in GpuCommandPoolState state)
    {
        ObjectiveC.SendVoid(state.Allocator, Selectors.Reset);
    }

    public static void BeginCommands(in GpuCommandPoolState state)
    {
        ObjectiveC.SendVoid(state.CommandBuffer, Selectors.BeginCommandBufferWithAllocator, state.Allocator);
    }

    public static void EndCommands(in GpuCommandPoolState state)
    {
        ObjectiveC.SendVoid(state.CommandBuffer, Selectors.EndCommandBuffer);
    }

    public static void BeginRenderPass(ref GpuCommandPoolState state, in GpuRenderPass renderPass)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var descriptor = Objects.New("MTL4RenderPassDescriptor"u8);
        var isDrawingToTexture = state.HasDepth && renderPass.IsDepthKept;
        if (state.HasColor)
        {
            var colorAttachments = ObjectiveC.Send(descriptor, Selectors.ColorAttachments);
            var colorAttachment = ObjectiveC.Send(colorAttachments, Selectors.ObjectAtIndexedSubscript, 0);
            ref var colorTarget = ref renderPass.ColorTarget.State;
            ObjectiveC.SendVoid(colorAttachment, Selectors.SetTexture, colorTarget.Texture);
            ObjectiveC.SendVoid(colorAttachment, Selectors.SetLoadAction, LoadActionClear);
            ObjectiveC.SendVoid(colorAttachment, Selectors.SetStoreAction, StoreActionStore);
            var clearColor = renderPass.ClearColor;
            var metalClearColor = new MTLClearColor
            {
                Red = clearColor.X,
                Green = clearColor.Y,
                Blue = clearColor.Z,
                Alpha = clearColor.W
            };
            MetalMessages.SendVoid(colorAttachment, Selectors.SetClearColor, metalClearColor);
            isDrawingToTexture |= !colorTarget.IsSwapchain;
        }

        if (state.HasDepth)
        {
            var depthAttachment = ObjectiveC.Send(descriptor, Selectors.DepthAttachment);
            ObjectiveC.SendVoid(depthAttachment, Selectors.SetTexture, renderPass.DepthTarget.State.Texture);
            ObjectiveC.SendVoid(depthAttachment, Selectors.SetLoadAction, LoadActionClear);
            ObjectiveC.SendVoid(depthAttachment, Selectors.SetStoreAction, renderPass.IsDepthKept ? StoreActionStore : StoreActionDontCare);
            MetalMessages.SendVoid(depthAttachment, Selectors.SetClearDepth, (double)renderPass.ClearDepth);
        }

        state.Encoder = Objects.Retain(ObjectiveC.Send(state.CommandBuffer, Selectors.RenderCommandEncoderWithDescriptor, descriptor));
        Objects.Release(descriptor);
        ObjectiveC.PopAutoreleasePool(pool);
        state.IsDrawingToTexture = isDrawingToTexture;
        if (state.HasDepth)
        {
            ObjectiveC.SendVoid(state.Encoder, Selectors.BarrierAfterQueueStages, MetalStages.Fragment, MetalStages.Fragment, VisibleToGpu);
        }

        ObjectiveC.SendVoid(state.Encoder, Selectors.SetArgumentTableAtStages, state.ArgumentTable, VertexAndFragmentStages);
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
        MetalMessages.SendVoid(state.Encoder, Selectors.SetViewport, metalViewport);
    }

    public static void BindRenderPipeline(
        in GpuCommandPoolState state,
        in GpuRenderPipelineState pipeline,
        bool usesDepth)
    {
        ObjectiveC.SendVoid(state.Encoder, Selectors.SetRenderPipelineState, pipeline.Pipeline);
        ObjectiveC.SendVoid(state.Encoder, Selectors.SetDepthStencilState, usesDepth ? pipeline.DepthState : 0);
    }

    public static void Draw(
        in GpuCommandPoolState state,
        ulong arguments,
        int vertexCount,
        int instanceCount)
    {
        ObjectiveC.SendVoid(state.ArgumentTable, Selectors.SetAddressAtIndex, (nint)arguments, ArgumentsIndex);
        MetalMessages.SendVoid(
            state.Encoder,
            Selectors.DrawPrimitivesInstanced,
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
        ObjectiveC.SendVoid(state.ArgumentTable, Selectors.SetAddressAtIndex, (nint)arguments, ArgumentsIndex);
        MetalMessages.SendVoid(
            state.Encoder,
            Selectors.DrawIndexedPrimitivesInstanced,
            PrimitiveTriangle,
            indexCount,
            isWide ? IndexTypeUInt32 : IndexTypeUInt16,
            (nint)indices,
            (nint)indexCount * indexSize,
            instanceCount);
    }

    public static void EndRenderPass(ref GpuCommandPoolState state)
    {
        if (state.IsDrawingToTexture)
        {
            ObjectiveC.SendVoid(state.Encoder, Selectors.BarrierAfterStages, MetalStages.Fragment, MetalStages.AfterDrawing, VisibleToGpu);
        }

        ObjectiveC.SendVoid(state.Encoder, Selectors.EndEncoding);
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
        ObjectiveC.SendVoid(encoder, Selectors.SetComputePipelineState, pipeline.Pipeline);
        ObjectiveC.SendVoid(encoder, Selectors.SetArgumentTable, state.ArgumentTable);
        ObjectiveC.SendVoid(state.ArgumentTable, Selectors.SetAddressAtIndex, (nint)arguments, ArgumentsIndex);
        MetalMessages.SendVoid(encoder, Selectors.DispatchThreadgroups, groupCount, groupSize);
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
            Selectors.CopyFromBufferToTexture,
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

    public static bool Acquire(out GpuTextureState state)
    {
        state = default;
        if (_layer == 0)
        {
            return false;
        }

        var pool = ObjectiveC.PushAutoreleasePool();
        if (_window.TakeChangedDrawableSize(out var size))
        {
            ObjectiveC.SendVoid(_layer, Selectors.SetDrawableSize, size);
        }

        var drawable = ObjectiveC.Send(_layer, Selectors.NextDrawable);
        var texture = drawable == 0 ? 0 : ObjectiveC.Send(drawable, Selectors.Texture);
        var retainedDrawable = drawable == 0 ? 0 : Objects.Retain(drawable);
        ObjectiveC.PopAutoreleasePool(pool);
        if (retainedDrawable == 0)
        {
            return false;
        }

        state.Texture = texture;
        state.Drawable = retainedDrawable;
        state.IsSwapchain = true;
        state.Width = (int)ObjectiveC.Send(texture, Selectors.Width);
        state.Height = (int)ObjectiveC.Send(texture, Selectors.Height);
        state.MipmapCount = 1;
        state.Format = _swapchainFormat;
        state.GpuId = (ulong)ObjectiveC.Send(texture, Selectors.GpuResourceID);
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
        Commit(commands);
        ObjectiveC.SendVoid(_queue, Selectors.SignalEventValue, completion.SharedEvent, (nint)completionValue);
    }

    public static void SubmitAndPresent(
        in GpuCommandPoolState commands,
        in GpuTextureState frame,
        ref GpuTimelineState completion,
        ulong completionValue)
    {
        var drawable = frame.Drawable;
        ObjectiveC.SendVoid(_queue, Selectors.WaitForDrawable, drawable);
        Commit(commands);
        ObjectiveC.SendVoid(_queue, Selectors.SignalEventValue, completion.SharedEvent, (nint)completionValue);
        ObjectiveC.SendVoid(_queue, Selectors.SignalDrawable, drawable);
        ObjectiveC.SendVoid(drawable, Selectors.Present);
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

        state.IsUnified = ObjectiveC.SendByte(state.Device, Selectors.HasUnifiedMemory);
        return ObjectiveC.Send(state.Device, Selectors.RecommendedMaxWorkingSetSize);
    }

    public static long GetUsedMemory(in GpuMemoryState state)
    {
        return state.Device == 0 ? 0 : ObjectiveC.Send(state.Device, Selectors.CurrentAllocatedSize);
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

        if (ObjectiveC.SendByte(_device, Selectors.SupportsFamily, Metal4Family) == 0)
        {
            error = new Error(ErrorCode.NotSupported, "This GPU doesn't support Metal 4."u8);
            return false;
        }

        _queue = ObjectiveC.Send(_device, Selectors.NewMtl4CommandQueue);
        _idleEvent = ObjectiveC.Send(_device, Selectors.NewSharedEvent);
        if (_queue == 0 || _idleEvent == 0)
        {
            error = new Error(ErrorCode.NativeFunctionFailed, "Metal couldn't create a command queue."u8);
            return false;
        }

        nint nativeError = 0;
        var compilerDescriptor = Objects.New("MTL4CompilerDescriptor"u8);
        _compiler = ObjectiveC.Send(_device, Selectors.NewCompilerWithDescriptorError, compilerDescriptor, (nint)(&nativeError));
        Objects.Release(compilerDescriptor);
        if (_compiler == 0)
        {
            error = AppleErrors.Create(ErrorCode.NativeFunctionFailed, "Metal couldn't create a shader compiler"u8, nativeError);
            return false;
        }

        var residencySetDescriptor = Objects.New("MTLResidencySetDescriptor"u8);
        _residencySet = ObjectiveC.Send(_device, Selectors.NewResidencySetWithDescriptorError, residencySetDescriptor, (nint)(&nativeError));
        Objects.Release(residencySetDescriptor);
        if (_residencySet == 0)
        {
            error = AppleErrors.Create(ErrorCode.NativeFunctionFailed, "Metal couldn't create a residency set"u8, nativeError);
            return false;
        }

        ObjectiveC.SendVoid(_queue, Selectors.AddResidencySet, _residencySet);
        if (options.Window.IsAlive)
        {
            AttachSwapchain(options.Window, options.SwapchainFormat);
        }

        return true;
    }

    private static void AttachSwapchain(
        Window window,
        GpuFormat format)
    {
        _window = window;
        _layer = window.Layer;
        _swapchainFormat = format;
        ObjectiveC.SendVoid(_layer, Selectors.SetDevice, _device);
        ObjectiveC.SendVoid(_layer, Selectors.SetPixelFormat, ToPixelFormat(format));
        ObjectiveC.SendVoid(_layer, Selectors.SetFramebufferOnly, 1);
        ObjectiveC.SendVoid(_queue, Selectors.AddResidencySet, ObjectiveC.Send(_layer, Selectors.ResidencySet));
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
        ObjectiveC.SendVoid(pipelineDescriptor, Selectors.SetVertexFunctionDescriptor, vertexFunction);
        if (hasFragment)
        {
            ObjectiveC.SendVoid(pipelineDescriptor, Selectors.SetFragmentFunctionDescriptor, fragmentFunction);
        }

        if (state.HasColor)
        {
            var colorAttachments = ObjectiveC.Send(pipelineDescriptor, Selectors.ColorAttachments);
            var colorAttachment = ObjectiveC.Send(colorAttachments, Selectors.ObjectAtIndexedSubscript, 0);
            ObjectiveC.SendVoid(colorAttachment, Selectors.SetPixelFormat, ToPixelFormat(options.ColorFormat));
            if (options.Blend == GpuBlend.Alpha)
            {
                ObjectiveC.SendVoid(colorAttachment, Selectors.SetBlendingState, BlendStateEnabled);
                ObjectiveC.SendVoid(colorAttachment, Selectors.SetSourceRgbBlendFactor, BlendFactorSourceAlpha);
                ObjectiveC.SendVoid(colorAttachment, Selectors.SetDestinationRgbBlendFactor, BlendFactorOneMinusSourceAlpha);
                ObjectiveC.SendVoid(colorAttachment, Selectors.SetDestinationAlphaBlendFactor, BlendFactorOneMinusSourceAlpha);
            }
        }

        var pipelineState = ObjectiveC.Send(_compiler, Selectors.NewRenderPipelineStateWithDescriptorCompilerTaskOptionsError, pipelineDescriptor, 0, (nint)(&nativeError));
        Objects.Release(pipelineDescriptor);
        Objects.Release(fragmentFunction);
        Objects.Release(vertexFunction);
        Objects.Release(library);
        if (pipelineState == 0)
        {
            error = AppleErrors.Create(ErrorCode.NativeFunctionFailed, "Metal couldn't create the pipeline"u8, nativeError);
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
        ObjectiveC.SendVoid(pipelineDescriptor, Selectors.SetComputeFunctionDescriptor, function);
        MetalMessages.SendVoid(pipelineDescriptor, Selectors.SetRequiredThreadsPerThreadgroup, groupSize);
        var pipelineState = ObjectiveC.Send(_compiler, Selectors.NewComputePipelineStateWithDescriptorCompilerTaskOptionsError, pipelineDescriptor, 0, (nint)(&nativeError));
        Objects.Release(pipelineDescriptor);
        Objects.Release(function);
        Objects.Release(library);
        if (pipelineState == 0)
        {
            error = AppleErrors.Create(ErrorCode.NativeFunctionFailed, "Metal couldn't create the compute pipeline"u8, nativeError);
            return false;
        }

        var largestGroup = ObjectiveC.Send(pipelineState, Selectors.MaxTotalThreadsPerThreadgroup);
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
        ObjectiveC.SendVoid(compileOptions, Selectors.SetLanguageVersion, ShaderLanguageVersion);
        var libraryDescriptor = Objects.New("MTL4LibraryDescriptor"u8);
        ObjectiveC.SendVoid(libraryDescriptor, Selectors.SetSource, source);
        ObjectiveC.SendVoid(libraryDescriptor, Selectors.SetOptions, compileOptions);
        var library = ObjectiveC.Send(_compiler, Selectors.NewLibraryWithDescriptorError, libraryDescriptor, (nint)(&nativeError));
        Objects.Release(libraryDescriptor);
        Objects.Release(compileOptions);
        Objects.Release(source);
        error = library == 0 ? AppleErrors.Create(ErrorCode.NotParsed, "The shader didn't compile"u8, nativeError) : default;
        return library;
    }

    private static bool HasFunction(
        nint library,
        ReadOnlySpan<byte> entryPoint,
        nint functionType,
        out Error error)
    {
        var name = Objects.CreateString(entryPoint);
        var function = ObjectiveC.Send(library, Selectors.NewFunctionWithName, name);
        Objects.Release(name);
        var isFound = function != 0 && ObjectiveC.Send(function, Selectors.FunctionType) == functionType;
        Objects.Release(function);
        var problem = functionType switch
        {
            VertexFunction => "The shader has no vertex function with this name"u8,
            FragmentFunction => "The shader has no fragment function with this name"u8,
            _ => "The shader has no compute function, a kernel, with this name"u8
        };
        error = isFound ? default : AppleErrors.Create(ErrorCode.NotFound, problem, entryPoint);
        return isFound;
    }

    private static nint CreateDepthState(GpuCompare compare, bool isWritten)
    {
        var descriptor = Objects.New("MTLDepthStencilDescriptor"u8);
        ObjectiveC.SendVoid(descriptor, Selectors.SetDepthCompareFunction, ToCompareFunction(compare));
        ObjectiveC.SendVoid(descriptor, Selectors.SetDepthWriteEnabled, isWritten ? 1 : 0);
        var depthState = ObjectiveC.Send(_device, Selectors.NewDepthStencilStateWithDescriptor, descriptor);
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

    private static nint ToPixelFormat(GpuFormat format)
    {
        return format switch
        {
            GpuFormat.Bgra8Srgb => PixelFormatBgra8Srgb,
            GpuFormat.Rgba8Unorm => PixelFormatRgba8Unorm,
            GpuFormat.Rgba8Srgb => PixelFormatRgba8Srgb,
            GpuFormat.Depth32Float => PixelFormatDepth32Float,
            GpuFormat.None => 0,
            _ => 0
        };
    }

    private static nint CreateFunctionDescriptor(
        nint library,
        ReadOnlySpan<byte> entryPoint)
    {
        var name = Objects.CreateString(entryPoint);
        var descriptor = Objects.New("MTL4LibraryFunctionDescriptor"u8);
        ObjectiveC.SendVoid(descriptor, Selectors.SetName, name);
        ObjectiveC.SendVoid(descriptor, Selectors.SetLibrary, library);
        Objects.Release(name);
        return descriptor;
    }

    private static void AddAllocation(nint allocation)
    {
        _lock.Enter();
        ObjectiveC.SendVoid(_residencySet, Selectors.AddAllocation, allocation);
        ObjectiveC.SendVoid(_residencySet, Selectors.Commit);
        _lock.Exit();
    }

    private static void DestroyAllocation(nint allocation)
    {
        _lock.Enter();
        ObjectiveC.SendVoid(_residencySet, Selectors.RemoveAllocation, allocation);
        ObjectiveC.SendVoid(_residencySet, Selectors.Commit);
        _lock.Exit();
        Objects.Release(allocation);
    }

    private static void Commit(in GpuCommandPoolState commands)
    {
        var commandBuffer = commands.CommandBuffer;
        ObjectiveC.SendVoid(_queue, Selectors.CommitCount, (nint)(&commandBuffer), 1);
    }

    private static nint BeginComputing(in GpuCommandPoolState state, nint stage)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var encoder = Objects.Retain(ObjectiveC.Send(state.CommandBuffer, Selectors.ComputeCommandEncoder));
        ObjectiveC.PopAutoreleasePool(pool);
        ObjectiveC.SendVoid(encoder, Selectors.BarrierAfterQueueStages, MetalStages.ShadersAndCopies, stage, VisibleToGpu);
        return encoder;
    }

    private static void EndComputing(nint encoder, nint stage)
    {
        ObjectiveC.SendVoid(encoder, Selectors.BarrierAfterStages, stage, MetalStages.ShadersAndCopies, VisibleToGpu);
        ObjectiveC.SendVoid(encoder, Selectors.EndEncoding);
        Objects.Release(encoder);
    }
}
