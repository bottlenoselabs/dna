// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class GpuDevice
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

    private static GpuDeviceState* _state;
    private static MemoryLock _lock;

    public static bool IsInitialized { get; private set; }

    public static GpuApi Api => AreTestsWithoutGpu || State.IsWithoutGpu ? GpuApi.None : GpuBackendNative.Api;

    internal static bool AreTestsWithoutGpu { get; set; }

    internal static ObjectPoolBounded<GpuHeapState> Heaps { get; private set; }

    internal static ObjectPoolBounded<GpuTextureState> Textures
    {
        get => State.Textures;
        private set => State.Textures = value;
    }

    internal static ObjectPoolBounded<GpuSamplerState> Samplers { get; private set; }

    internal static ObjectPoolBounded<GpuRenderPipelineState> RenderPipelines { get; private set; }

    internal static ObjectPoolBounded<GpuComputePipelineState> ComputePipelines { get; private set; }

    internal static ObjectPoolBounded<GpuTimelineState> Timelines { get; private set; }

    internal static ObjectPoolBounded<GpuCommandPoolState> CommandPools { get; private set; }

    internal static ref GpuTimesState Times => ref State.Times;

    private static ref GpuDeviceState State
    {
        get
        {
            unsafe
            {
                if (_state == null)
                {
                    _state = Memory.GetSharedState<GpuDeviceState>("GpuDevice"u8, out _);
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

        State.IsWithoutGpu = options.IsWithoutGpu;
        State.IsFrameMemoryFullLogged = false;
        var initialized = CreatePools(out var error) ? GpuBackend.Initialize(options) : Result.FromError(error);
        if (initialized.IsError)
        {
            Destroy();
            return initialized.Error;
        }

        GpuShaderReloads.Initialize();
        GpuTextureReloads.Initialize();
        IsInitialized = true;
        GpuMemoryInfo.OnGpuDeviceMade();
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

    public static Result<GpuHeap> CreateHeap(long size)
    {
        var state = new GpuHeapState { Size = size };
        var created = GpuBackend.CreateHeap(ref state);
        if (created.IsError)
        {
            return created.Error;
        }

        var id = Add(Heaps, state);
        if (id.IsNone)
        {
            GpuBackend.DestroyHeap(state);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU heaps at most."u8, MaximumHeapCount);
        }

        return new GpuHeap(id);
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
        return CreateTexture(textureOptions, true);
    }

    public static Result<GpuTexture> CreateTexture(in GpuTextureOptions options)
    {
        if (options.Format == GpuFormat.Depth32Float)
        {
            return new Error(ErrorCode.NotSupported, "Make a depth texture with CreateRenderTexture."u8);
        }

        if (options.IsWrittenByShaders && options.Format != GpuFormat.Rgba8Unorm)
        {
            return new Error(ErrorCode.NotSupported, "A texture that shaders write needs GpuFormat.Rgba8Unorm."u8);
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
        if (options.ColorFormat == GpuFormat.Depth32Float)
        {
            return new Error(ErrorCode.NotSupported, "A pipeline's ColorFormat can't be a depth format: a DepthTarget gets the depth."u8);
        }

        if (options.ColorFormat != GpuFormat.None && options.FragmentEntryPoint.IsEmpty)
        {
            return new Error(ErrorCode.NotFound, "A pipeline with a ColorFormat needs a FragmentEntryPoint to choose the colors."u8);
        }

        if (options.ColorFormat == GpuFormat.None && options.DepthCompare == GpuCompare.None && !options.IsDepthWritten)
        {
            return new Error(ErrorCode.NotSupported, "A pipeline without a ColorFormat only draws depth, so it needs DepthCompare or IsDepthWritten."u8);
        }

        var state = GetRenderPipelineState(options);
        var created = GpuBackend.CreateRenderPipeline(options, ref state);
        if (created.IsError)
        {
            return created.Error;
        }

        var id = Add(RenderPipelines, state);
        if (id.IsNone)
        {
            GpuBackend.DestroyRenderPipeline(state);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU render pipelines at most."u8, MaximumRenderPipelineCount);
        }

        GpuShaderReloads.Add(options, id);
        return new GpuRenderPipeline(id);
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

        var id = Add(ComputePipelines, state);
        if (id.IsNone)
        {
            GpuBackend.DestroyComputePipeline(state);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU compute pipelines at most."u8, MaximumComputePipelineCount);
        }

        GpuShaderReloads.Add(options, id);
        return new GpuComputePipeline(id);
    }

    public static Result<GpuSampler> CreateSampler(in GpuSamplerOptions options)
    {
        var created = GpuBackend.CreateSampler(options, out var state);
        if (created.IsError)
        {
            return created.Error;
        }

        var id = Add(Samplers, state);
        if (id.IsNone)
        {
            GpuBackend.DestroySampler(state);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU samplers at most."u8, MaximumSamplerCount);
        }

        return new GpuSampler(id);
    }

    public static Result<GpuTimeline> CreateTimeline()
    {
        var created = GpuBackend.CreateTimeline(out var state);
        if (created.IsError)
        {
            return created.Error;
        }

        var id = Add(Timelines, state);
        if (id.IsNone)
        {
            GpuBackend.DestroyTimeline(state);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU timelines at most."u8, MaximumTimelineCount);
        }

        return new GpuTimeline(id);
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
        var id = Add(CommandPools, state);
        if (id.IsNone)
        {
            GpuBackend.DestroyCommandPool(state);
            frameMemory.Destroy();
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU command pools at most."u8, MaximumCommandPoolCount);
        }

        return new GpuCommandPool(id);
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

        var id = Add(Textures, state);
        if (id.IsNone)
        {
            GpuBackend.ReleaseFrame(state);
        }

        return new GpuSwapchainFrame(id);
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
        if (State.IsFrameMemoryFullLogged)
        {
            return;
        }

        State.IsFrameMemoryFullLogged = true;
        Log.Warning("A frame's GPU memory holds {0} bytes and has {1} in use, so {2} more don't fit, and what needs them isn't drawn: give AppOptions.FrameMemoryGpuBytes a larger size."u8, state.FrameMemoryBytes, state.FrameMemoryUsedBytes, sizeBytes);
    }

    internal static GpuRenderPipelineState GetRenderPipelineState(scoped in GpuRenderPipelineOptions options)
    {
        return new GpuRenderPipelineState
        {
            DepthCompare = options.DepthCompare,
            UsesDepth = options.DepthCompare != GpuCompare.None || options.IsDepthWritten,
            HasColor = options.ColorFormat != GpuFormat.None
        };
    }

    internal static void Replace<T>(
        ObjectPoolBounded<T> pool,
        Id<T> id,
        in T state,
        out T old)
        where T : unmanaged
    {
        _lock.Enter();
        ref var current = ref pool.Get(id);
        old = current;
        current = state;
        _lock.Exit();
    }

    internal static bool Remove<T>(
        ObjectPoolBounded<T> pool,
        Id<T> id,
        out T state)
        where T : unmanaged
    {
        _lock.Enter();
        var isRemoved = pool.IsAlive && pool.Contains(id);
        state = isRemoved ? pool.Get(id) : default;
        if (isRemoved)
        {
            _ = pool.Remove(id);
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

        if (options.Format is <= GpuFormat.None or > GpuFormat.Depth32Float)
        {
            return new Error(ErrorCode.NotSupported, "A texture needs a format."u8);
        }

        var state = new GpuTextureState
        {
            Width = options.Width,
            Height = options.Height,
            Format = options.Format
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

        var id = Add(Textures, state);
        if (id.IsNone)
        {
            GpuBackend.DestroyTexture(state);
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} GPU textures at most."u8, MaximumTextureCount);
        }

        return new GpuTexture(id);
    }

    private static Id<T> Add<T>(ObjectPoolBounded<T> pool, in T state)
        where T : unmanaged
    {
        _lock.Enter();
        var id = pool.Add(state);
        _lock.Exit();
        return id;
    }

    private static void Destroy()
    {
        GpuBackend.WaitIdle();
        GpuShaderReloads.Shutdown();
        GpuTextureReloads.Shutdown();
        DestroyPools();
        GpuBackend.Shutdown();
        GpuMemoryInfo.OnGpuDeviceDestroyed();
        State.IsWithoutGpu = false;
        IsInitialized = false;
    }

    private static bool CreatePools(out Error error)
    {
        var allocator = Memory.Allocator;
        Heaps = ObjectPoolBounded.Create<GpuHeapState>(allocator, MaximumHeapCount);
        Textures = ObjectPoolBounded.Create<GpuTextureState>(allocator, MaximumTextureCount);
        Samplers = ObjectPoolBounded.Create<GpuSamplerState>(allocator, MaximumSamplerCount);
        RenderPipelines = ObjectPoolBounded.Create<GpuRenderPipelineState>(allocator, MaximumRenderPipelineCount);
        ComputePipelines = ObjectPoolBounded.Create<GpuComputePipelineState>(allocator, MaximumComputePipelineCount);
        Timelines = ObjectPoolBounded.Create<GpuTimelineState>(allocator, MaximumTimelineCount);
        CommandPools = ObjectPoolBounded.Create<GpuCommandPoolState>(allocator, MaximumCommandPoolCount);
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
                new GpuCommandPool(entry.Id).Destroy();
            }
        }

        if (Timelines.IsAlive)
        {
            foreach (var entry in Timelines)
            {
                new GpuTimeline(entry.Id).Destroy();
            }
        }

        if (ComputePipelines.IsAlive)
        {
            foreach (var entry in ComputePipelines)
            {
                new GpuComputePipeline(entry.Id).Destroy();
            }
        }

        if (RenderPipelines.IsAlive)
        {
            foreach (var entry in RenderPipelines)
            {
                new GpuRenderPipeline(entry.Id).Destroy();
            }
        }

        if (Samplers.IsAlive)
        {
            foreach (var entry in Samplers)
            {
                new GpuSampler(entry.Id).Destroy();
            }
        }

        if (Textures.IsAlive)
        {
            foreach (var entry in Textures)
            {
                if (entry.Value.IsSwapchain)
                {
                    new GpuSwapchainFrame(entry.Id).Release();
                }
                else
                {
                    new GpuTexture(entry.Id).Destroy();
                }
            }
        }

        if (Heaps.IsAlive)
        {
            foreach (var entry in Heaps)
            {
                new GpuHeap(entry.Id).Destroy();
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
