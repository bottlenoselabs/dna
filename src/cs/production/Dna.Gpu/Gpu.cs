// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Gpu.Apple;

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public static unsafe class Gpu
{
    private const int MacOSVersionWithMetal4 = 26;
    private const nint Metal4Family = 5002;
    private const nint SharedStorage = 0;
    private const nint RenderTargetAndShaderReadUsage = 5;
    private const ulong WaitForeverMilliseconds = ulong.MaxValue;

    private static nint _device;
    private static nint _queue;
    private static nint _compiler;
    private static nint _residencySet;
    private static nint _idleEvent;
    private static ulong _idleValue;
    private static nint _layer;

    public static bool IsInitialized => _device != 0;

    public static Result Initialize(in GpuOptions options)
    {
        if (IsInitialized)
        {
            Checks.Fail("The GPU is already initialized: shut it down before initializing it again."u8);
            return Result.Success;
        }

        if (!OperatingSystem.IsMacOSVersionAtLeast(MacOSVersionWithMetal4))
        {
            return new Error(ErrorCode.NotSupported, "The GPU module needs macOS 26 or newer, for Metal 4."u8);
        }

        var pool = ObjectiveC.PushAutoreleasePool();
        var isCreated = CreateDevice(options, out var error);
        ObjectiveC.PopAutoreleasePool(pool);
        if (!isCreated)
        {
            Shutdown();
            return Result.FromError(error);
        }

        return Result.Success;
    }

    public static void Shutdown()
    {
        if (_queue != 0)
        {
            WaitIdle();
        }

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
    }

    public static void WaitIdle()
    {
        _idleValue++;
        ObjectiveC.SendVoid(_queue, Selectors.SignalEventValue, _idleEvent, (nint)_idleValue);
        _ = ObjectiveC.SendByte(_idleEvent, Selectors.WaitUntilSignaledValueTimeoutMS, (nint)_idleValue, unchecked((nint)WaitForeverMilliseconds));
    }

    public static Result<GpuHeap> CreateHeap(long size)
    {
        var buffer = ObjectiveC.Send(_device, Selectors.NewBufferWithLengthOptions, (nint)size, SharedStorage);
        if (buffer == 0)
        {
            return new Error(ErrorCode.OutOfMemory, "The GPU has no memory left for a heap of that size."u8);
        }

        AddAllocation(buffer);
        var state = (HeapState*)NativeMemory.AllocZeroed((nuint)sizeof(HeapState));
        state->Buffer = buffer;
        state->CpuAddress = (byte*)ObjectiveC.Send(buffer, Selectors.Contents);
        state->GpuAddress = (ulong)ObjectiveC.Send(buffer, Selectors.GpuAddress);
        state->Size = size;
        return new GpuHeap(state);
    }

    public static Result<GpuTexture> CreateRenderTexture(
        int width,
        int height,
        GpuFormat format)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var descriptor = ObjectiveC.Send(
            ObjectiveC.Class("MTLTextureDescriptor"u8),
            Selectors.Texture2DDescriptorWithPixelFormatWidthHeightMipmapped,
            GpuTexture.ToPixelFormat(format),
            width,
            height,
            0);
        ObjectiveC.SendVoid(descriptor, Selectors.SetUsage, RenderTargetAndShaderReadUsage);
        ObjectiveC.SendVoid(descriptor, Selectors.SetStorageMode, SharedStorage);
        var texture = ObjectiveC.Send(_device, Selectors.NewTextureWithDescriptor, descriptor);
        ObjectiveC.PopAutoreleasePool(pool);
        if (texture == 0)
        {
            return new Error(ErrorCode.OutOfMemory, "The GPU has no memory left for a texture of that size."u8);
        }

        AddAllocation(texture);
        return new GpuTexture(texture, isSwapchain: false);
    }

    public static Result<GpuPipeline> CreatePipeline(scoped in GpuPipelineOptions options)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var isCompiled = CompilePipeline(options, out var pipeline, out var error);
        ObjectiveC.PopAutoreleasePool(pool);
        return isCompiled ? pipeline : error;
    }

    public static Result<GpuTimeline> CreateTimeline()
    {
        var sharedEvent = ObjectiveC.Send(_device, Selectors.NewSharedEvent);
        return sharedEvent == 0
            ? new Error(ErrorCode.NativeFunctionFailed, "Metal couldn't create a shared event for a timeline."u8)
            : new GpuTimeline(sharedEvent);
    }

    public static Result<GpuCommandPool> CreateCommandPool()
    {
        var allocator = ObjectiveC.Send(_device, Selectors.NewCommandAllocator);
        var commandBuffer = ObjectiveC.Send(_device, Selectors.NewCommandBuffer);
        var argumentTableDescriptor = Objects.New("MTL4ArgumentTableDescriptor"u8);
        ObjectiveC.SendVoid(argumentTableDescriptor, Selectors.SetMaxBufferBindCount, 1);
        nint error = 0;
        var argumentTable = ObjectiveC.Send(_device, Selectors.NewArgumentTableWithDescriptorError, argumentTableDescriptor, (nint)(&error));
        Objects.Release(argumentTableDescriptor);
        if (allocator != 0 && commandBuffer != 0 && argumentTable != 0)
        {
            var state = (CommandPoolState*)NativeMemory.AllocZeroed((nuint)sizeof(CommandPoolState));
            state->Allocator = allocator;
            state->CommandBuffer = commandBuffer;
            state->ArgumentTable = argumentTable;
            return new GpuCommandPool(state);
        }

        Objects.Release(argumentTable);
        Objects.Release(commandBuffer);
        Objects.Release(allocator);
        return Objects.ToError(ErrorCode.NativeFunctionFailed, "Metal couldn't create a command pool"u8, error);
    }

    public static GpuSwapchainFrame Acquire()
    {
        if (_layer == 0)
        {
            return default;
        }

        var pool = ObjectiveC.PushAutoreleasePool();
        var drawable = ObjectiveC.Send(_layer, Selectors.NextDrawable);
        var texture = drawable == 0 ? 0 : ObjectiveC.Send(drawable, Selectors.Texture);
        var retainedDrawable = drawable == 0 ? 0 : Objects.Retain(drawable);
        ObjectiveC.PopAutoreleasePool(pool);
        return new GpuSwapchainFrame(retainedDrawable, texture);
    }

    public static void Submit(
        in GpuCommands commands,
        in GpuTimeline completion,
        ulong completionValue)
    {
        Commit(commands);
        ObjectiveC.SendVoid(_queue, Selectors.SignalEventValue, completion.Handle, (nint)completionValue);
    }

    public static void SubmitAndPresent(
        in GpuCommands commands,
        in GpuSwapchainFrame frame,
        in GpuTimeline completion,
        ulong completionValue)
    {
        ObjectiveC.SendVoid(_queue, Selectors.WaitForDrawable, frame.Drawable);
        Commit(commands);
        ObjectiveC.SendVoid(_queue, Selectors.SignalEventValue, completion.Handle, (nint)completionValue);
        ObjectiveC.SendVoid(_queue, Selectors.SignalDrawable, frame.Drawable);
        ObjectiveC.SendVoid(frame.Drawable, Selectors.Present);
        Objects.Release(frame.Drawable);
    }

    internal static void DestroyAllocation(nint allocation)
    {
        if (allocation == 0)
        {
            return;
        }

        ObjectiveC.SendVoid(_residencySet, Selectors.RemoveAllocation, allocation);
        ObjectiveC.SendVoid(_residencySet, Selectors.Commit);
        Objects.Release(allocation);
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
            error = Objects.ToError(ErrorCode.NativeFunctionFailed, "Metal couldn't create a shader compiler"u8, nativeError);
            return false;
        }

        var residencySetDescriptor = Objects.New("MTLResidencySetDescriptor"u8);
        _residencySet = ObjectiveC.Send(_device, Selectors.NewResidencySetWithDescriptorError, residencySetDescriptor, (nint)(&nativeError));
        Objects.Release(residencySetDescriptor);
        if (_residencySet == 0)
        {
            error = Objects.ToError(ErrorCode.NativeFunctionFailed, "Metal couldn't create a residency set"u8, nativeError);
            return false;
        }

        ObjectiveC.SendVoid(_queue, Selectors.AddResidencySet, _residencySet);
        if (options.Window.IsCreated)
        {
            AttachSwapchain(options.Window, options.SwapchainFormat);
        }

        return true;
    }

    private static void AttachSwapchain(
        Window window,
        GpuFormat format)
    {
        _layer = window.Layer;
        ObjectiveC.SendVoid(_layer, Selectors.SetDevice, _device);
        ObjectiveC.SendVoid(_layer, Selectors.SetPixelFormat, GpuTexture.ToPixelFormat(format));
        ObjectiveC.SendVoid(_layer, Selectors.SetFramebufferOnly, 1);
        ObjectiveC.SendVoid(_queue, Selectors.AddResidencySet, ObjectiveC.Send(_layer, Selectors.ResidencySet));
    }

    private static bool CompilePipeline(
        scoped in GpuPipelineOptions options,
        out GpuPipeline pipeline,
        out Error error)
    {
        pipeline = default;
        error = default;
        nint nativeError = 0;
        var source = Objects.CreateString(options.ShaderSource);
        var libraryDescriptor = Objects.New("MTL4LibraryDescriptor"u8);
        ObjectiveC.SendVoid(libraryDescriptor, Selectors.SetSource, source);
        var library = ObjectiveC.Send(_compiler, Selectors.NewLibraryWithDescriptorError, libraryDescriptor, (nint)(&nativeError));
        Objects.Release(libraryDescriptor);
        Objects.Release(source);
        if (library == 0)
        {
            error = Objects.ToError(ErrorCode.NotParsed, "The shader didn't compile"u8, nativeError);
            return false;
        }

        var vertexFunction = CreateFunctionDescriptor(library, options.VertexEntryPoint);
        var fragmentFunction = CreateFunctionDescriptor(library, options.FragmentEntryPoint);
        var pipelineDescriptor = Objects.New("MTL4RenderPipelineDescriptor"u8);
        ObjectiveC.SendVoid(pipelineDescriptor, Selectors.SetVertexFunctionDescriptor, vertexFunction);
        ObjectiveC.SendVoid(pipelineDescriptor, Selectors.SetFragmentFunctionDescriptor, fragmentFunction);
        var colorAttachments = ObjectiveC.Send(pipelineDescriptor, Selectors.ColorAttachments);
        var colorAttachment = ObjectiveC.Send(colorAttachments, Selectors.ObjectAtIndexedSubscript, 0);
        ObjectiveC.SendVoid(colorAttachment, Selectors.SetPixelFormat, GpuTexture.ToPixelFormat(options.ColorFormat));
        var pipelineState = ObjectiveC.Send(_compiler, Selectors.NewRenderPipelineStateWithDescriptorCompilerTaskOptionsError, pipelineDescriptor, 0, (nint)(&nativeError));
        Objects.Release(pipelineDescriptor);
        Objects.Release(fragmentFunction);
        Objects.Release(vertexFunction);
        Objects.Release(library);
        if (pipelineState == 0)
        {
            error = Objects.ToError(ErrorCode.NativeFunctionFailed, "Metal couldn't create the pipeline"u8, nativeError);
            return false;
        }

        pipeline = new GpuPipeline(pipelineState);
        return true;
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
        ObjectiveC.SendVoid(_residencySet, Selectors.AddAllocation, allocation);
        ObjectiveC.SendVoid(_residencySet, Selectors.Commit);
    }

    private static void Commit(in GpuCommands commands)
    {
        var commandBuffer = commands.CommandBuffer;
        ObjectiveC.SendVoid(_queue, Selectors.CommitCount, (nint)(&commandBuffer), 1);
    }
}
