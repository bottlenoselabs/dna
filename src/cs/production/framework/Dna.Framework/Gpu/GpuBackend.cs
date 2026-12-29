// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuBackend
{
    private static bool _isWithoutGpu;

    public static Result Initialize(in GpuOptions options)
    {
        _isWithoutGpu = options.Api == GpuApi.None;
        return _isWithoutGpu ? NoneBackend.Initialize(options) : NativeBackend.Initialize(options);
    }

    public static void Shutdown()
    {
        if (_isWithoutGpu)
        {
            NoneBackend.Shutdown();
            _isWithoutGpu = false;
            return;
        }

        NativeBackend.Shutdown();
    }

    public static void WaitIdle()
    {
        if (_isWithoutGpu)
        {
            NoneBackend.WaitIdle();
            return;
        }

        NativeBackend.WaitIdle();
    }

    public static Result CreateHeap(ref GpuHeapState state)
    {
        return _isWithoutGpu ? NoneBackend.CreateHeap(ref state) : NativeBackend.CreateHeap(ref state);
    }

    public static void DestroyHeap(in GpuHeapState state)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.DestroyHeap(state);
            return;
        }

        NativeBackend.DestroyHeap(state);
    }

    public static Result CreateTexture(
        in GpuTextureOptions options,
        bool isRenderTarget,
        ref GpuTextureState state)
    {
        return _isWithoutGpu
            ? NoneBackend.CreateTexture(options, isRenderTarget, ref state)
            : NativeBackend.CreateTexture(options, isRenderTarget, ref state);
    }

    public static void DestroyTexture(in GpuTextureState state)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.DestroyTexture(state);
            return;
        }

        NativeBackend.DestroyTexture(state);
    }

    public static Result CreateSampler(in GpuSamplerOptions options, out GpuSamplerState state)
    {
        return _isWithoutGpu ? NoneBackend.CreateSampler(options, out state) : NativeBackend.CreateSampler(options, out state);
    }

    public static void DestroySampler(in GpuSamplerState state)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.DestroySampler(state);
            return;
        }

        NativeBackend.DestroySampler(state);
    }

    public static Result PrepareMipmaps(GpuFormat format)
    {
        return _isWithoutGpu ? NoneBackend.PrepareMipmaps(format) : NativeBackend.PrepareMipmaps(format);
    }

    public static void ReadPixels(in GpuTextureState state, Span<byte> destination)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.ReadPixels(state, destination);
            return;
        }

        NativeBackend.ReadPixels(state, destination);
    }

    public static Result CreateRenderPipeline(scoped in GpuRenderPipelineOptions options, ref GpuRenderPipelineState state)
    {
        return _isWithoutGpu
            ? NoneBackend.CreateRenderPipeline(options, ref state)
            : NativeBackend.CreateRenderPipeline(options, ref state);
    }

    public static void DestroyRenderPipeline(in GpuRenderPipelineState state)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.DestroyRenderPipeline(state);
            return;
        }

        NativeBackend.DestroyRenderPipeline(state);
    }

    public static Result CreateComputePipeline(
        scoped in GpuComputePipelineOptions options,
        int groupHeight,
        out GpuComputePipelineState state)
    {
        return _isWithoutGpu
            ? NoneBackend.CreateComputePipeline(options, groupHeight, out state)
            : NativeBackend.CreateComputePipeline(options, groupHeight, out state);
    }

    public static void DestroyComputePipeline(in GpuComputePipelineState state)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.DestroyComputePipeline(state);
            return;
        }

        NativeBackend.DestroyComputePipeline(state);
    }

    public static Result CreateTimeline(out GpuTimelineState state)
    {
        return _isWithoutGpu ? NoneBackend.CreateTimeline(out state) : NativeBackend.CreateTimeline(out state);
    }

    public static void DestroyTimeline(in GpuTimelineState state)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.DestroyTimeline(state);
            return;
        }

        NativeBackend.DestroyTimeline(state);
    }

    public static ulong GetCompletedValue(ref GpuTimelineState state)
    {
        return _isWithoutGpu ? NoneBackend.GetCompletedValue(ref state) : NativeBackend.GetCompletedValue(ref state);
    }

    public static void WaitForTimeline(in GpuTimelineState state, ulong value)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.WaitForTimeline(state, value);
            return;
        }

        NativeBackend.WaitForTimeline(state, value);
    }

    public static Result CreateCommandPool(out GpuCommandPoolState state)
    {
        return _isWithoutGpu ? NoneBackend.CreateCommandPool(out state) : NativeBackend.CreateCommandPool(out state);
    }

    public static void DestroyCommandPool(in GpuCommandPoolState state)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.DestroyCommandPool(state);
            return;
        }

        NativeBackend.DestroyCommandPool(state);
    }

    public static void ResetCommandPool(in GpuCommandPoolState state)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.ResetCommandPool(state);
            return;
        }

        NativeBackend.ResetCommandPool(state);
    }

    public static void BeginCommands(in GpuCommandPoolState state)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.BeginCommands(state);
            return;
        }

        NativeBackend.BeginCommands(state);
    }

    public static void EndCommands(in GpuCommandPoolState state)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.EndCommands(state);
            return;
        }

        NativeBackend.EndCommands(state);
    }

    public static void BeginRenderPass(ref GpuCommandPoolState state, in GpuRenderPass renderPass)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.BeginRenderPass(ref state, renderPass);
            return;
        }

        NativeBackend.BeginRenderPass(ref state, renderPass);
    }

    public static void SetViewport(in GpuCommandPoolState state, in GpuViewport viewport)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.SetViewport(state, viewport);
            return;
        }

        NativeBackend.SetViewport(state, viewport);
    }

    public static void BindRenderPipeline(
        in GpuCommandPoolState state,
        in GpuRenderPipelineState pipeline,
        bool usesDepth)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.BindRenderPipeline(state, pipeline, usesDepth);
            return;
        }

        NativeBackend.BindRenderPipeline(state, pipeline, usesDepth);
    }

    public static void Draw(
        in GpuCommandPoolState state,
        ulong arguments,
        int vertexCount,
        int instanceCount)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.Draw(state, arguments, vertexCount, instanceCount);
            return;
        }

        NativeBackend.Draw(state, arguments, vertexCount, instanceCount);
    }

    public static void DrawIndexed(
        in GpuCommandPoolState state,
        ulong arguments,
        ulong indices,
        int indexCount,
        GpuIndexFormat indexFormat,
        int instanceCount)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.DrawIndexed(state, arguments, indices, indexCount, indexFormat, instanceCount);
            return;
        }

        NativeBackend.DrawIndexed(state, arguments, indices, indexCount, indexFormat, instanceCount);
    }

    public static void EndRenderPass(ref GpuCommandPoolState state)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.EndRenderPass(ref state);
            return;
        }

        NativeBackend.EndRenderPass(ref state);
    }

    public static void Compute(
        in GpuCommandPoolState state,
        in GpuComputePipelineState pipeline,
        ulong arguments,
        int width,
        int height)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.Compute(state, pipeline, arguments, width, height);
            return;
        }

        NativeBackend.Compute(state, pipeline, arguments, width, height);
    }

    public static void CopyToTexture(
        in GpuCommandPoolState state,
        in GpuHeapState heap,
        long offset,
        in GpuTextureState texture)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.CopyToTexture(state, heap, offset, texture);
            return;
        }

        NativeBackend.CopyToTexture(state, heap, offset, texture);
    }

    public static void GenerateMipmaps(in GpuCommandPoolState state, GpuTexture texture)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.GenerateMipmaps(state, texture);
            return;
        }

        NativeBackend.GenerateMipmaps(state, texture);
    }

    public static bool Acquire(out GpuTextureState state)
    {
        return _isWithoutGpu ? NoneBackend.Acquire(out state) : NativeBackend.Acquire(out state);
    }

    public static void ReleaseFrame(in GpuTextureState state)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.ReleaseFrame(state);
            return;
        }

        NativeBackend.ReleaseFrame(state);
    }

    public static void Submit(
        in GpuCommandPoolState commands,
        ref GpuTimelineState completion,
        ulong completionValue)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.Submit(commands, ref completion, completionValue);
            return;
        }

        NativeBackend.Submit(commands, ref completion, completionValue);
    }

    public static void SubmitAndPresent(
        in GpuCommandPoolState commands,
        in GpuTextureState frame,
        ref GpuTimelineState completion,
        ulong completionValue,
        TimeSpan minimumFrameTime)
    {
        if (_isWithoutGpu)
        {
            NoneBackend.SubmitAndPresent(commands, frame, ref completion, completionValue, minimumFrameTime);
            return;
        }

        NativeBackend.SubmitAndPresent(commands, frame, ref completion, completionValue, minimumFrameTime);
    }

    public static long ReadMemoryBudget(ref GpuMemoryState state)
    {
        return _isWithoutGpu ? NoneBackend.ReadMemoryBudget(ref state) : NativeBackend.ReadMemoryBudget(ref state);
    }

    public static long GetUsedMemory(in GpuMemoryState state)
    {
        return _isWithoutGpu ? NoneBackend.GetUsedMemory(state) : NativeBackend.GetUsedMemory(state);
    }
}
