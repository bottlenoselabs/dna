// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Gpu
{
    private const int MaximumGroupSize = 1024;
    internal const int MaximumTextureSize = 16384;

    private const int MaximumHeapCount = 1024;
    internal const int MaximumTextureCount = 16384;
    internal const int MaximumSamplerCount = 1024;
    private const int MaximumRenderPipelineCount = 4096;
    private const int MaximumComputePipelineCount = 4096;
    private const int MaximumTimelineCount = 256;
    private const int MaximumCommandPoolCount = 256;

    private static GpuState* _state;
    private static MemoryLock _lock;

    public static bool IsInitialized { get; private set; }

    public static GpuApi Api => AreTestsWithoutGpu || State.IsWithoutGpu ? GpuApi.None : GpuBackendNative.Api;

    internal static bool AreTestsWithoutGpu { get; set; }

    internal static bool IsFrameMemoryFullLogged
    {
        get => State.IsFrameMemoryFullLogged;
        set => State.IsFrameMemoryFullLogged = value;
    }

    internal static PoolBounded<GpuHeapState> Heaps { get; private set; }

    internal static PoolBounded<GpuTextureState> Textures
    {
        get => State.Textures;
        private set => State.Textures = value;
    }

    internal static PoolBounded<GpuSamplerState> Samplers { get; private set; }

    internal static PoolBounded<GpuRenderPipelineState> RenderPipelines { get; private set; }

    internal static PoolBounded<GpuComputePipelineState> ComputePipelines { get; private set; }

    internal static PoolBounded<GpuTimelineState> Timelines { get; private set; }

    internal static PoolBounded<GpuCommandPoolState> CommandPools { get; private set; }

    internal static ref GpuTimesState Times => ref State.Times;

    private static ref GpuState State
    {
        get
        {
            unsafe
            {
                if (_state == null)
                {
                    _state = Memory.GetSharedState<GpuState>("Gpu"u8, out _);
                }

                return ref *_state;
            }
        }
    }

    public static Result Initialize(in GpuOptions options)
    {
        if (IsInitialized)
        {
            Checks.Fail("The GPU is already initialized: shut it down before initializing it again."u8);
            return Result.Success;
        }

        if (!CheckInGame())
        {
            return Result.Success;
        }

        if (!Memory.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the memory before the GPU."u8);
        }

        if (options.SwapchainFormat == GpuPixelFormat.Rgba16Float)
        {
            return new Error(ErrorCode.NotSupported, "The swapchain's format can't be Rgba16Float: draw to a render texture with it first."u8);
        }

        State.IsWithoutGpu = options.IsWithoutGpu;
        IsFrameMemoryFullLogged = false;
        var initialized = CreatePools(out var error) ? GpuBackend.Initialize(options) : Result.FromError(error);
        if (initialized.IsError)
        {
            Destroy();
            return initialized.Error;
        }

        GpuShaderReloads.Initialize();
        GpuTextureReloads.Initialize();
        IsInitialized = true;
        GpuMemoryInfo.OnGpuMade();
        return Result.Success;
    }

    public static void Shutdown()
    {
        if (CheckInGame())
        {
            Destroy();
        }
    }

    public static void WaitIdle()
    {
        Jobs.WaitForDraw();
        GpuBackend.WaitIdle();
    }

    internal static long CreateRecordingId()
    {
        return Interlocked.Increment(ref State.RecordingCount);
    }

    public static Result<GpuHeap> CreateHeap(long size)
    {
        var state = new GpuHeapState { Size = size };
        var created = GpuBackend.CreateHeap(ref state);
        if (created.IsError)
        {
            return created.Error;
        }

        var handle = Add(Heaps, state);
        if (handle.IsNone)
        {
            GpuBackend.DestroyHeap(state);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU heaps at most."u8, MaximumHeapCount);
        }

        return new GpuHeap(handle);
    }

    public static Result<GpuTexture> CreateRenderTexture(
        int width,
        int height,
        GpuPixelFormat format,
        bool isMultisampled = false)
    {
        var textureOptions = new GpuTextureOptions
        {
            Width = width,
            Height = height,
            Format = format,
            IsMultisampled = isMultisampled
        };
        return CreateTexture(textureOptions, true);
    }

    public static Result<GpuTexture> CreateTexture(in GpuTextureOptions options)
    {
        if (options.Format is GpuPixelFormat.Depth32Float or GpuPixelFormat.Rgba16Float)
        {
            return new Error(ErrorCode.NotSupported, "A texture with GpuPixelFormat.Depth32Float or Rgba16Float can only be made by CreateRenderTexture."u8);
        }

        if (options.IsWrittenByShaders && options.Format != GpuPixelFormat.Rgba8Unorm)
        {
            return new Error(ErrorCode.NotSupported, "A texture that shaders write needs GpuPixelFormat.Rgba8Unorm."u8);
        }

        var texture = CreateTexture(options, false);
        if (texture.IsError)
        {
            return texture.Error;
        }

        if (!options.HasMipmaps)
        {
            return texture.Value;
        }

        var prepared = GpuBackend.PrepareMipmaps(options.Format);
        if (prepared.IsError)
        {
            texture.Value.Destroy();
            return prepared.Error;
        }

        return texture.Value;
    }

    public static Result<GpuRenderPipeline> CreateRenderPipeline(scoped in GpuRenderPipelineOptions options)
    {
        if (options.ColorFormat == GpuPixelFormat.Depth32Float)
        {
            return new Error(ErrorCode.NotSupported, "A pipeline's ColorFormat can't be a depth format: a DepthTarget gets the depth."u8);
        }

        if (options.ColorFormat != GpuPixelFormat.None && options.FragmentEntryPoint.IsEmpty)
        {
            return new Error(ErrorCode.NotFound, "A pipeline with a ColorFormat needs a FragmentEntryPoint to choose the colors."u8);
        }

        if (options.ColorFormat == GpuPixelFormat.None && options.DepthCompare == GpuCompare.None && !options.IsDepthWritten)
        {
            return new Error(ErrorCode.NotSupported, "A pipeline without a ColorFormat only draws depth, so it needs DepthCompare or IsDepthWritten."u8);
        }

        var state = GetRenderPipelineState(options);
        var created = GpuBackend.CreateRenderPipeline(options, ref state);
        if (created.IsError)
        {
            return created.Error;
        }

        var handle = Add(RenderPipelines, state);
        if (handle.IsNone)
        {
            GpuBackend.DestroyRenderPipeline(state);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU render pipelines at most."u8, MaximumRenderPipelineCount);
        }

        GpuShaderReloads.Add(options, handle);
        return new GpuRenderPipeline(handle);
    }

    public static Result<GpuComputePipeline> CreateComputePipeline(scoped in GpuComputePipelineOptions options)
    {
        var groupHeight = options.GroupHeight == 0 ? 1 : options.GroupHeight;
        if (options.GroupWidth is < 1 or > MaximumGroupSize || groupHeight is < 1 or > MaximumGroupSize || options.GroupWidth * groupHeight > MaximumGroupSize)
        {
            return Error.Create(ErrorCode.OutOfRange, "A compute pipeline needs a GroupWidth, and groups of {0} at most: they are {1} by {2}."u8, MaximumGroupSize, options.GroupWidth, groupHeight);
        }

        var created = GpuBackend.CreateComputePipeline(options, groupHeight, out var state);
        if (created.IsError)
        {
            return created.Error;
        }

        var handle = Add(ComputePipelines, state);
        if (handle.IsNone)
        {
            GpuBackend.DestroyComputePipeline(state);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU compute pipelines at most."u8, MaximumComputePipelineCount);
        }

        GpuShaderReloads.Add(options, handle);
        return new GpuComputePipeline(handle);
    }

    public static Result<GpuSampler> CreateSampler(in GpuSamplerOptions options)
    {
        var created = GpuBackend.CreateSampler(options, out var state);
        if (created.IsError)
        {
            return created.Error;
        }

        var handle = Add(Samplers, state);
        if (handle.IsNone)
        {
            GpuBackend.DestroySampler(state);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU samplers at most."u8, MaximumSamplerCount);
        }

        return new GpuSampler(handle);
    }

    public static Result<GpuTimeline> CreateTimeline()
    {
        var created = GpuBackend.CreateTimeline(out var state);
        if (created.IsError)
        {
            return created.Error;
        }

        var handle = Add(Timelines, state);
        if (handle.IsNone)
        {
            GpuBackend.DestroyTimeline(state);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU timelines at most."u8, MaximumTimelineCount);
        }

        return new GpuTimeline(handle);
    }

    public static Result<GpuCommandPool> CreateCommandPool()
    {
        return CreateCommandPool(MemoryAllocatorLinearGpu.DefaultBytes);
    }

    public static Result<GpuCommandPool> CreateCommandPool(long frameMemoryBytes)
    {
        if (frameMemoryBytes < 0)
        {
            return Error.Create(ErrorCode.OutOfRange, "A frame's GPU memory can't have {0} bytes."u8, frameMemoryBytes);
        }

        var frameMemory = default(GpuHeap);
        if (frameMemoryBytes != 0)
        {
            var createdHeap = CreateHeap(frameMemoryBytes);
            if (createdHeap.IsError)
            {
                return createdHeap.Error;
            }

            frameMemory = createdHeap.Value;
        }

        var created = GpuBackend.CreateCommandPool(out var state);
        if (created.IsError)
        {
            frameMemory.Destroy();
            return created.Error;
        }

        state.FrameMemory = frameMemory;
        state.FrameMemoryBytes = frameMemoryBytes;
        var handle = Add(CommandPools, state);
        if (handle.IsNone)
        {
            GpuBackend.DestroyCommandPool(state);
            frameMemory.Destroy();
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU command pools at most."u8, MaximumCommandPoolCount);
        }

        return new GpuCommandPool(handle);
    }

    public static GpuSwapchainFrame Acquire(int width, int height)
    {
        if (width < 0 || height < 0)
        {
            Checks.Fail("A swapchain frame was acquired with a negative size."u8);
            return default;
        }

        if (width == 0 || height == 0)
        {
            return default;
        }

        if (!GpuBackend.Acquire(
                width,
                height,
                out var state))
        {
            return default;
        }

        var handle = Add(Textures, state);
        if (handle.IsNone)
        {
            GpuBackend.ReleaseFrame(state);
        }

        return new GpuSwapchainFrame(handle);
    }

    public static void Submit(
        in GpuCommands commands,
        in GpuTimeline completion,
        ulong completionValue)
    {
        GpuBackend.Submit(commands.State, ref completion.State, completionValue);
    }

    public static void SubmitAndPresent(
        in GpuCommands commands,
        in GpuSwapchainFrame frame,
        in GpuTimeline completion,
        ulong completionValue,
        TimeSpan minimumFrameTime)
    {
        GpuBackend.SubmitAndPresent(
            commands.State,
            frame.State,
            ref completion.State,
            completionValue,
            minimumFrameTime);
        frame.Release();
    }

    internal static bool CheckInGame()
    {
        var isInLibrary = !IsInitialized && Textures.IsAlive;
        if (isInLibrary)
        {
            Checks.Fail("Only the game can use the GPU: a plugin's library can only read the size of a GpuTexture."u8);
        }

        return !isInLibrary;
    }

    internal static void LogFrameMemoryFull(in GpuCommandPoolState state, long sizeBytes)
    {
        if (IsFrameMemoryFullLogged)
        {
            return;
        }

        IsFrameMemoryFullLogged = true;
        Log.Warning("A frame's GPU memory holds {0} bytes and has {1} in use, so {2} more don't fit, and what needs them isn't drawn: give AppOptions.FrameMemoryGpuBytes a larger size."u8, state.FrameMemoryBytes, state.FrameMemoryUsedBytes, sizeBytes);
    }

    internal static GpuRenderPipelineState GetRenderPipelineState(scoped in GpuRenderPipelineOptions options)
    {
        return new GpuRenderPipelineState
        {
            DepthCompare = options.DepthCompare,
            UsesDepth = options.DepthCompare != GpuCompare.None || options.IsDepthWritten,
            ColorFormat = options.ColorFormat,
            IsMultisampled = options.IsMultisampled,
            Cull = options.Cull
        };
    }

    internal static void Replace<T>(
        PoolBounded<T> pool,
        Handle<T> handle,
        in T state,
        out T old)
        where T : unmanaged
    {
        _lock.Enter();
        ref var current = ref pool.Get(handle);
        old = current;
        current = state;
        _lock.Exit();
    }

    internal static bool Remove<T>(
        PoolBounded<T> pool,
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

    internal static Result<GpuTexture> CreateSharedTexture(
        in GpuTextureOptions options,
        nint surface,
        int plane)
    {
        return CreateTexture(
            options,
            true,
            surface,
            plane);
    }

    private static Result<GpuTexture> CreateTexture(in GpuTextureOptions options, bool isRenderTarget)
    {
        return CreateTexture(
            options,
            isRenderTarget,
            0,
            0);
    }

    private static Result<GpuTexture> CreateTexture(
        in GpuTextureOptions options,
        bool isRenderTarget,
        nint surface,
        int plane)
    {
        if (!CheckInGame())
        {
            return new Error(ErrorCode.NotSupported, "Only the game can make a texture."u8);
        }

        if (options.Width is < 1 or > MaximumTextureSize || options.Height is < 1 or > MaximumTextureSize)
        {
            return Error.Create(ErrorCode.OutOfRange, "A texture can be 1 to {0} pixels wide and high, not {1} by {2}."u8, MaximumTextureSize, options.Width, options.Height);
        }

        if (options.Format is <= GpuPixelFormat.None or > GpuPixelFormat.Depth32Float)
        {
            return new Error(ErrorCode.NotSupported, "A texture needs a format."u8);
        }

        var state = new GpuTextureState
        {
            Width = options.Width,
            Height = options.Height,
            Format = options.Format,
            IsMultisampled = options.IsMultisampled
        };
        var created = surface == 0
            ? GpuBackend.CreateTexture(options, isRenderTarget, ref state)
            : GpuBackend.CreateSharedTexture(
                options,
                surface,
                plane,
                ref state);
        if (created.IsError)
        {
            return created.Error;
        }

        var handle = Add(Textures, state);
        if (handle.IsNone)
        {
            GpuBackend.DestroyTexture(state);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU textures at most."u8, MaximumTextureCount);
        }

        return new GpuTexture(handle);
    }

    private static Handle<T> Add<T>(PoolBounded<T> pool, in T state)
        where T : unmanaged
    {
        _lock.Enter();
        var handle = pool.Add(state);
        _lock.Exit();
        return handle;
    }

    private static void Destroy()
    {
        GpuBackend.WaitIdle();
        GpuShaderReloads.Shutdown();
        GpuTextureReloads.Shutdown();
        DestroyPools();
        GpuBackend.Shutdown();
        GpuMemoryInfo.OnGpuDestroyed();
        State.IsWithoutGpu = false;
        IsInitialized = false;
    }

    private static bool CreatePools(out Error error)
    {
        var allocator = Memory.Allocator;
        Heaps = PoolBounded.Create<GpuHeapState>(allocator, MaximumHeapCount);
        Textures = PoolBounded.Create<GpuTextureState>(allocator, MaximumTextureCount);
        Samplers = PoolBounded.Create<GpuSamplerState>(allocator, MaximumSamplerCount);
        RenderPipelines = PoolBounded.Create<GpuRenderPipelineState>(allocator, MaximumRenderPipelineCount);
        ComputePipelines = PoolBounded.Create<GpuComputePipelineState>(allocator, MaximumComputePipelineCount);
        Timelines = PoolBounded.Create<GpuTimelineState>(allocator, MaximumTimelineCount);
        CommandPools = PoolBounded.Create<GpuCommandPoolState>(allocator, MaximumCommandPoolCount);
        var isCreated = Heaps.IsAlive && Textures.IsAlive && Samplers.IsAlive && RenderPipelines.IsAlive && ComputePipelines.IsAlive && Timelines.IsAlive && CommandPools.IsAlive;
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

        if (Samplers.IsAlive)
        {
            foreach (var entry in Samplers)
            {
                new GpuSampler(entry.Handle).Destroy();
            }
        }

        if (Textures.IsAlive)
        {
            foreach (var entry in Textures)
            {
                if (entry.Value.IsSwapchain)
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
        Samplers.Destroy();
        Textures.Destroy();
        Heaps.Destroy();
        CommandPools = default;
        Timelines = default;
        ComputePipelines = default;
        RenderPipelines = default;
        Samplers = default;
        Textures = default;
        Heaps = default;
    }
}
