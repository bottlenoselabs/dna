// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class GpuDevice
{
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
    private const nint RenderTargetAndShaderReadUsage = 5;
    private const nint CompareLess = 1;
    private const nint CompareEqual = 2;
    private const nint CompareLessOrEqual = 3;
    private const nint CompareGreater = 4;
    private const nint CompareGreaterOrEqual = 6;
    private const nint CompareAlways = 7;
    private const int MaximumGroupSize = 1024;
    private const int MaximumTextureSize = 16384;
    private const ulong WaitForeverMilliseconds = ulong.MaxValue;

    private const int MaximumHeapCount = 1024;
    private const int MaximumTextureCount = 16384;
    private const int MaximumRenderPipelineCount = 4096;
    private const int MaximumComputePipelineCount = 4096;
    private const int MaximumTimelineCount = 256;
    private const int MaximumCommandPoolCount = 256;

    private static nint _device;
    private static nint _queue;
    private static nint _compiler;
    private static nint _residencySet;
    private static nint _idleEvent;
    private static ulong _idleValue;
    private static nint _layer;
    private static Window _window;
    private static MemoryLock _lock;

    public static bool IsInitialized => _device != 0;

    internal static ObjectPool<GpuHeapState> Heaps { get; private set; }

    internal static ObjectPool<GpuTextureState> Textures { get; private set; }

    internal static ObjectPool<GpuRenderPipelineState> RenderPipelines { get; private set; }

    internal static ObjectPool<GpuComputePipelineState> ComputePipelines { get; private set; }

    internal static ObjectPool<GpuTimelineState> Timelines { get; private set; }

    internal static ObjectPool<GpuCommandPoolState> CommandPools { get; private set; }

    public static Result Initialize(in GpuOptions options)
    {
        if (IsInitialized)
        {
            Checks.Fail("The GPU is already initialized: shut it down before initializing it again."u8);
            return Result.Success;
        }

        if (!Memory.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the memory before the GPU."u8);
        }

        if (!OperatingSystem.IsMacOS() || MacOS.GetMajorVersion() < MinimumMacOSVersion)
        {
            return new Error(ErrorCode.NotSupported, "The GPU module needs macOS 27 or newer."u8);
        }

        var pool = ObjectiveC.PushAutoreleasePool();
        var isCreated = CreatePools(out var error) && CreateDevice(options, out error);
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

        DestroyPools();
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
    }

    public static void WaitIdle()
    {
        _lock.Enter();
        var value = ++_idleValue;
        ObjectiveC.SendVoid(_queue, Selectors.SignalEventValue, _idleEvent, (nint)value);
        _lock.Exit();
        _ = ObjectiveC.SendByte(_idleEvent, Selectors.WaitUntilSignaledValueTimeoutMS, (nint)value, unchecked((nint)WaitForeverMilliseconds));
    }

    public static Result<GpuHeap> CreateHeap(long size)
    {
        var buffer = ObjectiveC.Send(_device, Selectors.NewBufferWithLengthOptions, (nint)size, SharedStorage);
        if (buffer == 0)
        {
            return new Error(ErrorCode.OutOfMemory, "The GPU has no memory left for a heap of that size."u8);
        }

        var state = new GpuHeapState
        {
            Buffer = buffer,
            CpuAddress = (byte*)ObjectiveC.Send(buffer, Selectors.Contents),
            GpuAddress = (ulong)ObjectiveC.Send(buffer, Selectors.GpuAddress),
            Size = size
        };
        var handle = Add(Heaps, state);
        if (handle.IsNone)
        {
            Objects.Release(buffer);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU heaps at most."u8, MaximumHeapCount);
        }

        AddAllocation(buffer);
        return new GpuHeap(handle);
    }

    public static Result<GpuTexture> CreateRenderTexture(
        int width,
        int height,
        GpuFormat format)
    {
        var textureOptions = new GpuTextureOptions
        {
            Width = width,
            Height = height,
            Format = format
        };
        return format == GpuFormat.Depth32Float
            ? CreateTexture(textureOptions, PrivateStorage, RenderTargetUsage)
            : CreateTexture(textureOptions, SharedStorage, RenderTargetAndShaderReadUsage);
    }

    public static Result<GpuTexture> CreateTexture(in GpuTextureOptions options)
    {
        if (options.Format == GpuFormat.Depth32Float)
        {
            return new Error(ErrorCode.NotSupported, "Make a depth texture with CreateRenderTexture: it's only for drawing to."u8);
        }

        if (options.IsWrittenByShaders && options.Format != GpuFormat.Rgba8Unorm)
        {
            return new Error(ErrorCode.NotSupported, "A texture that shaders write needs GpuFormat.Rgba8Unorm."u8);
        }

        var writeUsage = options.IsWrittenByShaders ? ShaderWriteUsage : 0;
        if (!options.HasMipmaps)
        {
            return CreateTexture(options, PrivateStorage, ShaderReadUsage | writeUsage);
        }

        var texture = CreateTexture(options, PrivateStorage, RenderTargetAndShaderReadUsage | writeUsage);
        if (texture.IsError)
        {
            return texture.Error;
        }

        var prepared = Mipmaps.Prepare(options.Format);
        if (prepared.IsError)
        {
            texture.Value.Destroy();
            return prepared.Error;
        }

        return texture.Value;
    }

    public static Result<GpuRenderPipeline> CreateRenderPipeline(scoped in GpuRenderPipelineOptions options)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var isCompiled = CompileRenderPipeline(options, out var pipeline, out var error);
        ObjectiveC.PopAutoreleasePool(pool);
        return isCompiled ? pipeline : error;
    }

    public static Result<GpuComputePipeline> CreateComputePipeline(scoped in GpuComputePipelineOptions options)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var isCompiled = CompileComputePipeline(options, out var pipeline, out var error);
        ObjectiveC.PopAutoreleasePool(pool);
        return isCompiled ? pipeline : error;
    }

    public static Result<GpuTimeline> CreateTimeline()
    {
        var sharedEvent = ObjectiveC.Send(_device, Selectors.NewSharedEvent);
        if (sharedEvent == 0)
        {
            return new Error(ErrorCode.NativeFunctionFailed, "Metal couldn't create a shared event for a timeline."u8);
        }

        var handle = Add(Timelines, new GpuTimelineState { SharedEvent = sharedEvent });
        if (handle.IsNone)
        {
            Objects.Release(sharedEvent);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU timelines at most."u8, MaximumTimelineCount);
        }

        return new GpuTimeline(handle);
    }

    public static Result<GpuCommandPool> CreateCommandPool()
    {
        var allocator = ObjectiveC.Send(_device, Selectors.NewCommandAllocator);
        var commandBuffer = ObjectiveC.Send(_device, Selectors.NewCommandBuffer);
        var argumentTableDescriptor = Objects.New("MTL4ArgumentTableDescriptor"u8);
        ObjectiveC.SendVoid(argumentTableDescriptor, Selectors.SetMaxBufferBindCount, 1);
        ObjectiveC.SendVoid(argumentTableDescriptor, Selectors.SetMaxTextureBindCount, 1);
        nint error = 0;
        var argumentTable = ObjectiveC.Send(_device, Selectors.NewArgumentTableWithDescriptorError, argumentTableDescriptor, (nint)(&error));
        Objects.Release(argumentTableDescriptor);
        var isCreated = allocator != 0 && commandBuffer != 0 && argumentTable != 0;
        var state = new GpuCommandPoolState
        {
            Allocator = allocator,
            CommandBuffer = commandBuffer,
            ArgumentTable = argumentTable
        };
        var handle = isCreated ? Add(CommandPools, state) : default;
        if (!handle.IsNone)
        {
            return new GpuCommandPool(handle);
        }

        Objects.Release(argumentTable);
        Objects.Release(commandBuffer);
        Objects.Release(allocator);
        return isCreated
            ? Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU command pools at most."u8, MaximumCommandPoolCount)
            : Objects.ToError(ErrorCode.NativeFunctionFailed, "Metal couldn't create a command pool"u8, error);
    }

    public static GpuSwapchainFrame Acquire()
    {
        if (_layer == 0)
        {
            return default;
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
            return default;
        }

        var state = new GpuTextureState
        {
            Texture = texture,
            Drawable = retainedDrawable
        };
        var handle = Add(Textures, state);
        if (handle.IsNone)
        {
            Objects.Release(retainedDrawable);
        }

        return new GpuSwapchainFrame(handle);
    }

    public static void Submit(
        in GpuCommands commands,
        in GpuTimeline completion,
        ulong completionValue)
    {
        Commit(commands);
        ObjectiveC.SendVoid(_queue, Selectors.SignalEventValue, completion.SharedEvent, (nint)completionValue);
    }

    public static void SubmitAndPresent(
        in GpuCommands commands,
        in GpuSwapchainFrame frame,
        in GpuTimeline completion,
        ulong completionValue)
    {
        var drawable = frame.Drawable;
        ObjectiveC.SendVoid(_queue, Selectors.WaitForDrawable, drawable);
        Commit(commands);
        ObjectiveC.SendVoid(_queue, Selectors.SignalEventValue, completion.SharedEvent, (nint)completionValue);
        ObjectiveC.SendVoid(_queue, Selectors.SignalDrawable, drawable);
        ObjectiveC.SendVoid(drawable, Selectors.Present);
        frame.Release();
    }

    internal static bool Remove<T>(
        ObjectPool<T> pool,
        Handle<T> handle,
        out T state)
        where T : unmanaged
    {
        _lock.Enter();
        var isRemoved = pool.IsAlive && pool.Contains(handle);
        state = isRemoved ? pool.Get(handle) : default;
        if (isRemoved)
        {
            _ = pool.Remove(handle);
        }

        _lock.Exit();
        return isRemoved;
    }

    internal static void DestroyAllocation(nint allocation)
    {
        _lock.Enter();
        ObjectiveC.SendVoid(_residencySet, Selectors.RemoveAllocation, allocation);
        ObjectiveC.SendVoid(_residencySet, Selectors.Commit);
        _lock.Exit();
        Objects.Release(allocation);
    }

    private static Result<GpuTexture> CreateTexture(
        in GpuTextureOptions options,
        nint storage,
        nint usage)
    {
        if (options.Width is < 1 or > MaximumTextureSize || options.Height is < 1 or > MaximumTextureSize)
        {
            return Error.Create(ErrorCode.OutOfRange, "A texture can be 1 to {0} pixels wide and high, not {1} by {2}."u8, MaximumTextureSize, options.Width, options.Height);
        }

        if (GpuTexture.ToPixelFormat(options.Format) == 0)
        {
            return new Error(ErrorCode.NotSupported, "A texture needs a format."u8);
        }

        var pool = ObjectiveC.PushAutoreleasePool();
        var descriptor = ObjectiveC.Send(
            ObjectiveC.Class("MTLTextureDescriptor"u8),
            Selectors.Texture2DDescriptorWithPixelFormatWidthHeightMipmapped,
            GpuTexture.ToPixelFormat(options.Format),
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

        var handle = Add(Textures, new GpuTextureState { Texture = texture });
        if (handle.IsNone)
        {
            Objects.Release(texture);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU textures at most."u8, MaximumTextureCount);
        }

        AddAllocation(texture);
        return new GpuTexture(handle);
    }

    private static Handle<T> Add<T>(ObjectPool<T> pool, in T state)
        where T : unmanaged
    {
        _lock.Enter();
        var handle = pool.Add(state);
        _lock.Exit();
        return handle;
    }

    private static bool CreatePools(out Error error)
    {
        var allocator = Memory.Allocator;
        Heaps = ObjectPool.Create<GpuHeapState>(allocator, MaximumHeapCount);
        Textures = ObjectPool.Create<GpuTextureState>(allocator, MaximumTextureCount);
        RenderPipelines = ObjectPool.Create<GpuRenderPipelineState>(allocator, MaximumRenderPipelineCount);
        ComputePipelines = ObjectPool.Create<GpuComputePipelineState>(allocator, MaximumComputePipelineCount);
        Timelines = ObjectPool.Create<GpuTimelineState>(allocator, MaximumTimelineCount);
        CommandPools = ObjectPool.Create<GpuCommandPoolState>(allocator, MaximumCommandPoolCount);
        var isCreated = Heaps.IsAlive && Textures.IsAlive && RenderPipelines.IsAlive && ComputePipelines.IsAlive && Timelines.IsAlive && CommandPools.IsAlive;
        error = isCreated ? default : new Error(ErrorCode.OutOfMemory, "There's no memory left to keep track of the GPU's objects."u8);
        return isCreated;
    }

    private static void DestroyPools()
    {
        if (CommandPools.IsAlive)
        {
            foreach (var entry in CommandPools)
            {
                new GpuCommandPool(entry.Handle).Destroy();
            }
        }

        if (Timelines.IsAlive)
        {
            foreach (var entry in Timelines)
            {
                new GpuTimeline(entry.Handle).Destroy();
            }
        }

        if (ComputePipelines.IsAlive)
        {
            foreach (var entry in ComputePipelines)
            {
                new GpuComputePipeline(entry.Handle).Destroy();
            }
        }

        if (RenderPipelines.IsAlive)
        {
            foreach (var entry in RenderPipelines)
            {
                new GpuRenderPipeline(entry.Handle).Destroy();
            }
        }

        if (Textures.IsAlive)
        {
            foreach (var entry in Textures)
            {
                if (entry.Value.Drawable != 0)
                {
                    new GpuSwapchainFrame(entry.Handle).Release();
                }
                else
                {
                    new GpuTexture(entry.Handle).Destroy();
                }
            }
        }

        if (Heaps.IsAlive)
        {
            foreach (var entry in Heaps)
            {
                new GpuHeap(entry.Handle).Destroy();
            }
        }

        CommandPools.Destroy();
        Timelines.Destroy();
        ComputePipelines.Destroy();
        RenderPipelines.Destroy();
        Textures.Destroy();
        Heaps.Destroy();
        CommandPools = default;
        Timelines = default;
        ComputePipelines = default;
        RenderPipelines = default;
        Textures = default;
        Heaps = default;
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
        ObjectiveC.SendVoid(_layer, Selectors.SetDevice, _device);
        ObjectiveC.SendVoid(_layer, Selectors.SetPixelFormat, GpuTexture.ToPixelFormat(format));
        ObjectiveC.SendVoid(_layer, Selectors.SetFramebufferOnly, 1);
        ObjectiveC.SendVoid(_queue, Selectors.AddResidencySet, ObjectiveC.Send(_layer, Selectors.ResidencySet));
    }

    private static bool CompileRenderPipeline(
        scoped in GpuRenderPipelineOptions options,
        out GpuRenderPipeline pipeline,
        out Error error)
    {
        pipeline = default;
        var library = CompileLibrary(options.ShaderSource, out error);
        if (library == 0)
        {
            return false;
        }

        if (!HasFunction(library, options.VertexEntryPoint, VertexFunction, out error) ||
            !HasFunction(library, options.FragmentEntryPoint, FragmentFunction, out error))
        {
            Objects.Release(library);
            return false;
        }

        nint nativeError = 0;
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

        var usesDepth = options.DepthCompare != GpuCompare.None || options.IsDepthWritten;
        var depthState = usesDepth ? CreateDepthState(options.DepthCompare, options.IsDepthWritten) : 0;
        if (usesDepth && depthState == 0)
        {
            Objects.Release(pipelineState);
            error = new Error(ErrorCode.NativeFunctionFailed, "Metal couldn't create the pipeline's depth state."u8);
            return false;
        }

        var state = new GpuRenderPipelineState
        {
            Pipeline = pipelineState,
            DepthState = depthState,
            DepthCompare = options.DepthCompare
        };
        var handle = Add(RenderPipelines, state);
        if (handle.IsNone)
        {
            Objects.Release(depthState);
            Objects.Release(pipelineState);
            error = Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU render pipelines at most."u8, MaximumRenderPipelineCount);
            return false;
        }

        pipeline = new GpuRenderPipeline(handle);
        return true;
    }

    private static bool CompileComputePipeline(
        scoped in GpuComputePipelineOptions options,
        out GpuComputePipeline pipeline,
        out Error error)
    {
        pipeline = default;
        var groupHeight = options.GroupHeight == 0 ? 1 : options.GroupHeight;
        if (options.GroupWidth is < 1 or > MaximumGroupSize || groupHeight is < 1 or > MaximumGroupSize || options.GroupWidth * groupHeight > MaximumGroupSize)
        {
            error = Error.Create(ErrorCode.OutOfRange, "A compute pipeline needs a GroupWidth, and groups of {0} at most: they are {1} by {2}."u8, MaximumGroupSize, options.GroupWidth, groupHeight);
            return false;
        }

        var library = CompileLibrary(options.ShaderSource, out error);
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
            error = Objects.ToError(ErrorCode.NativeFunctionFailed, "Metal couldn't create the compute pipeline"u8, nativeError);
            return false;
        }

        var largestGroup = ObjectiveC.Send(pipelineState, Selectors.MaxTotalThreadsPerThreadgroup);
        if (options.GroupWidth * groupHeight > largestGroup)
        {
            Objects.Release(pipelineState);
            error = Error.Create(ErrorCode.NotSupported, "The compute pipeline's groups are {0} by {1}, and this shader can run {2} times in a group at most."u8, options.GroupWidth, groupHeight, largestGroup);
            return false;
        }

        var state = new GpuComputePipelineState
        {
            Pipeline = pipelineState,
            GroupSize = groupSize
        };
        var handle = Add(ComputePipelines, state);
        if (handle.IsNone)
        {
            Objects.Release(pipelineState);
            error = Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU compute pipelines at most."u8, MaximumComputePipelineCount);
            return false;
        }

        pipeline = new GpuComputePipeline(handle);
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
        error = library == 0 ? Objects.ToError(ErrorCode.NotParsed, "The shader didn't compile"u8, nativeError) : default;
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
        error = isFound ? default : Objects.CreateError(ErrorCode.NotFound, problem, entryPoint);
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

    private static void Commit(in GpuCommands commands)
    {
        var commandBuffer = commands.CommandBuffer;
        ObjectiveC.SendVoid(_queue, Selectors.CommitCount, (nint)(&commandBuffer), 1);
    }
}
