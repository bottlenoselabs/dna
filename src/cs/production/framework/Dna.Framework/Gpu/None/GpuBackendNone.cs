// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Framework;

internal static class GpuBackendNone
{
    private const int HeapAlignment = 256;

    private static MemoryAllocator _allocator;
    private static Window _window;
    private static GpuFormat _swapchainFormat;
    private static int _drawableWidth;
    private static int _drawableHeight;
    private static ulong _lastTextureId;

    public static Result Initialize(in GpuOptions options)
    {
        _allocator = Memory.CreateAllocator(Memory.GeneralBudget, "GPU heaps"u8);
        if (!_allocator.IsAlive)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the GPU's heaps."u8);
        }

        _window = options.Window;
        _swapchainFormat = options.SwapchainFormat;
        return Result.Success;
    }

    public static void Shutdown()
    {
        _allocator.Destroy();
        _allocator = default;
        _window = default;
        _swapchainFormat = default;
        _drawableWidth = 0;
        _drawableHeight = 0;
    }

    public static void WaitIdle()
    {
    }

    public static Result CreateHeap(ref GpuHeapState state)
    {
        if (state.Size is < 1 or > int.MaxValue)
        {
            return Error.Create(ErrorCode.OutOfRange, "Without a GPU, a heap can be 1 to {0} bytes, not {1}."u8, int.MaxValue, state.Size);
        }

        state.Block = _allocator.Allocate((int)state.Size, HeapAlignment);
        if (state.Block.IsEmpty)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for a heap of that size."u8);
        }

        state.CpuAddress = state.Block.Address;
        state.GpuAddress = (ulong)state.Block.Address;
        return Result.Success;
    }

    public static void DestroyHeap(in GpuHeapState state)
    {
        _allocator.Free(state.Block);
    }

    public static Result CreateSharedTexture(
        in GpuTextureOptions options,
        nint surface,
        int plane,
        ref GpuTextureState state)
    {
        return new Error(ErrorCode.NotSupported, "Textures can only be shared between programs with Metal."u8);
    }

    public static Result CreateTexture(
        in GpuTextureOptions options,
        bool isRenderTarget,
        ref GpuTextureState state)
    {
        var largestSide = (uint)Math.Max(options.Width, options.Height);
        state.MipmapCount = options.HasMipmaps ? BitOperations.Log2(largestSide) + 1 : 1;
        state.GpuId = Interlocked.Increment(ref _lastTextureId);
        return Result.Success;
    }

    public static void DestroyTexture(in GpuTextureState state)
    {
    }

    public static Result CreateSampler(in GpuSamplerOptions options, out GpuSamplerState state)
    {
        state = default;
        state.GpuId = Interlocked.Increment(ref _lastTextureId);
        return Result.Success;
    }

    public static void DestroySampler(in GpuSamplerState state)
    {
    }

    public static Result PrepareMipmaps(GpuFormat format)
    {
        return Result.Success;
    }

    public static void ReadPixels(in GpuTextureState state, Span<byte> destination)
    {
        destination.Clear();
    }

    public static Result CreateRenderPipeline(scoped in GpuRenderPipelineOptions options, ref GpuRenderPipelineState state)
    {
        return Result.Success;
    }

    public static void DestroyRenderPipeline(in GpuRenderPipelineState state)
    {
    }

    public static Result CreateComputePipeline(
        scoped in GpuComputePipelineOptions options,
        int groupHeight,
        out GpuComputePipelineState state)
    {
        state = default;
        return Result.Success;
    }

    public static void DestroyComputePipeline(in GpuComputePipelineState state)
    {
    }

    public static Result CreateTimeline(out GpuTimelineState state)
    {
        state = default;
        return Result.Success;
    }

    public static void DestroyTimeline(in GpuTimelineState state)
    {
    }

    public static ulong GetCompletedValue(ref GpuTimelineState state)
    {
        return Volatile.Read(ref state.Value);
    }

    public static void WaitForTimeline(in GpuTimelineState state, ulong value)
    {
    }

    public static Result CreateCommandPool(out GpuCommandPoolState state)
    {
        state = default;
        return Result.Success;
    }

    public static void DestroyCommandPool(in GpuCommandPoolState state)
    {
    }

    public static void ResetCommandPool(in GpuCommandPoolState state)
    {
    }

    public static void BeginCommands(in GpuCommandPoolState state)
    {
    }

    public static void EndCommands(in GpuCommandPoolState state)
    {
    }

    public static void BeginRenderPass(ref GpuCommandPoolState state, in GpuRenderPass renderPass)
    {
    }

    public static void SetViewport(in GpuCommandPoolState state, in GpuViewport viewport)
    {
    }

    public static void BindRenderPipeline(
        in GpuCommandPoolState state,
        in GpuRenderPipelineState pipeline,
        bool usesDepth)
    {
    }

    public static void Draw(
        in GpuCommandPoolState state,
        ulong arguments,
        int vertexCount,
        int instanceCount)
    {
    }

    public static void DrawIndexed(
        in GpuCommandPoolState state,
        ulong arguments,
        ulong indices,
        int indexCount,
        GpuIndexFormat indexFormat,
        int instanceCount)
    {
    }

    public static void EndRenderPass(ref GpuCommandPoolState state)
    {
    }

    public static void Compute(
        in GpuCommandPoolState state,
        in GpuComputePipelineState pipeline,
        ulong arguments,
        int width,
        int height)
    {
    }

    public static void CopyToTexture(
        in GpuCommandPoolState state,
        in GpuHeapState heap,
        long offset,
        in GpuTextureState texture)
    {
    }

    public static void GenerateMipmaps(in GpuCommandPoolState state, GpuTexture texture)
    {
    }

    public static bool Acquire(out GpuTextureState state)
    {
        state = default;
        if (!_window.IsAlive)
        {
            return false;
        }

        if (_window.TakeChangedDrawableSize(out var size))
        {
            _drawableWidth = (int)size.Width;
            _drawableHeight = (int)size.Height;
        }

        if (_drawableWidth < 1 || _drawableHeight < 1)
        {
            return false;
        }

        state.Width = _drawableWidth;
        state.Height = _drawableHeight;
        state.MipmapCount = 1;
        state.Format = _swapchainFormat;
        state.GpuId = Interlocked.Increment(ref _lastTextureId);
        state.IsSwapchain = true;
        return true;
    }

    public static void ReleaseFrame(in GpuTextureState state)
    {
    }

    public static void Submit(
        in GpuCommandPoolState commands,
        ref GpuTimelineState completion,
        ulong completionValue)
    {
        Volatile.Write(ref completion.Value, completionValue);
    }

    public static void SubmitAndPresent(
        in GpuCommandPoolState commands,
        in GpuTextureState frame,
        ref GpuTimelineState completion,
        ulong completionValue,
        TimeSpan minimumFrameTime)
    {
        Volatile.Write(ref completion.Value, completionValue);
    }

    public static long ReadMemoryBudget(ref GpuMemoryState state)
    {
        return 0;
    }

    public static long GetUsedMemory(in GpuMemoryState state)
    {
        return 0;
    }
}
