// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuBackend
{
    private static bool _isWithoutGpu;

    public static bool HasTimes => !_isWithoutGpu && GpuBackendNative.HasTimes;

    public static Result Initialize(in GpuOptions options)
    {
        _isWithoutGpu = GpuDevice.Api == GpuApi.None;
        return _isWithoutGpu ? GpuBackendNone.Initialize(options) : GpuBackendNative.Initialize(options);
    }

    public static void Shutdown()
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.Shutdown();
            _isWithoutGpu = false;
            return;
        }

        GpuBackendNative.Shutdown();
    }

    public static void WaitIdle()
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.WaitIdle();
            return;
        }

        GpuBackendNative.WaitIdle();
    }

    public static Result CreateHeap(ref GpuHeapState state)
    {
        return _isWithoutGpu ? GpuBackendNone.CreateHeap(ref state) : GpuBackendNative.CreateHeap(ref state);
    }

    public static void DestroyHeap(in GpuHeapState state)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.DestroyHeap(state);
            return;
        }

        GpuBackendNative.DestroyHeap(state);
    }

    public static Result CreateSharedTexture(
        in GpuTextureOptions options,
        nint surface,
        int plane,
        ref GpuTextureState state)
    {
        return _isWithoutGpu
            ? GpuBackendNone.CreateSharedTexture(
                options,
                surface,
                plane,
                ref state)
            : GpuBackendNative.CreateSharedTexture(
                options,
                surface,
                plane,
                ref state);
    }

    public static Result CreateTexture(
        in GpuTextureOptions options,
        bool isRenderTarget,
        ref GpuTextureState state)
    {
        return _isWithoutGpu
            ? GpuBackendNone.CreateTexture(options, isRenderTarget, ref state)
            : GpuBackendNative.CreateTexture(options, isRenderTarget, ref state);
    }

    public static void DestroyTexture(in GpuTextureState state)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.DestroyTexture(state);
            return;
        }

        GpuBackendNative.DestroyTexture(state);
    }

    public static Result CreateSampler(in GpuSamplerOptions options, out GpuSamplerState state)
    {
        return _isWithoutGpu ? GpuBackendNone.CreateSampler(options, out state) : GpuBackendNative.CreateSampler(options, out state);
    }

    public static void DestroySampler(in GpuSamplerState state)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.DestroySampler(state);
            return;
        }

        GpuBackendNative.DestroySampler(state);
    }

    public static Result PrepareMipmaps(GpuFormat format)
    {
        return _isWithoutGpu ? GpuBackendNone.PrepareMipmaps(format) : GpuBackendNative.PrepareMipmaps(format);
    }

    public static void ReadPixels(in GpuTextureState state, Span<byte> destination)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.ReadPixels(state, destination);
            return;
        }

        GpuBackendNative.ReadPixels(state, destination);
    }

    public static Result CreateRenderPipeline(scoped in GpuRenderPipelineOptions options, ref GpuRenderPipelineState state)
    {
        return _isWithoutGpu
            ? GpuBackendNone.CreateRenderPipeline(options, ref state)
            : GpuBackendNative.CreateRenderPipeline(options, ref state);
    }

    public static void DestroyRenderPipeline(in GpuRenderPipelineState state)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.DestroyRenderPipeline(state);
            return;
        }

        GpuBackendNative.DestroyRenderPipeline(state);
    }

    public static Result CreateComputePipeline(
        scoped in GpuComputePipelineOptions options,
        int groupHeight,
        out GpuComputePipelineState state)
    {
        return _isWithoutGpu
            ? GpuBackendNone.CreateComputePipeline(options, groupHeight, out state)
            : GpuBackendNative.CreateComputePipeline(options, groupHeight, out state);
    }

    public static void DestroyComputePipeline(in GpuComputePipelineState state)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.DestroyComputePipeline(state);
            return;
        }

        GpuBackendNative.DestroyComputePipeline(state);
    }

    public static Result CreateTimeline(out GpuTimelineState state)
    {
        return _isWithoutGpu ? GpuBackendNone.CreateTimeline(out state) : GpuBackendNative.CreateTimeline(out state);
    }

    public static void DestroyTimeline(in GpuTimelineState state)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.DestroyTimeline(state);
            return;
        }

        GpuBackendNative.DestroyTimeline(state);
    }

    public static ulong GetCompletedValue(ref GpuTimelineState state)
    {
        return _isWithoutGpu ? GpuBackendNone.GetCompletedValue(ref state) : GpuBackendNative.GetCompletedValue(ref state);
    }

    public static void WaitForTimeline(in GpuTimelineState state, ulong value)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.WaitForTimeline(state, value);
            return;
        }

        GpuBackendNative.WaitForTimeline(state, value);
    }

    public static Result CreateCommandPool(out GpuCommandPoolState state)
    {
        return _isWithoutGpu ? GpuBackendNone.CreateCommandPool(out state) : GpuBackendNative.CreateCommandPool(out state);
    }

    public static void DestroyCommandPool(in GpuCommandPoolState state)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.DestroyCommandPool(state);
            return;
        }

        GpuBackendNative.DestroyCommandPool(state);
    }

    public static void ResetCommandPool(in GpuCommandPoolState state)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.ResetCommandPool(state);
            return;
        }

        GpuBackendNative.ResetCommandPool(state);
    }

    public static void BeginCommands(ref GpuCommandPoolState state)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.BeginCommands(ref state);
            return;
        }

        GpuBackendNative.BeginCommands(ref state);
    }

    public static void EndCommands(in GpuCommandPoolState state)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.EndCommands(state);
            return;
        }

        GpuBackendNative.EndCommands(state);
    }

    public static void BeginRenderPass(ref GpuCommandPoolState state, in GpuRenderPass renderPass)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.BeginRenderPass(ref state, renderPass);
            return;
        }

        GpuBackendNative.BeginRenderPass(ref state, renderPass);
    }

    public static void SetViewport(in GpuCommandPoolState state, in GpuViewport viewport)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.SetViewport(state, viewport);
            return;
        }

        GpuBackendNative.SetViewport(state, viewport);
    }

    public static void BindRenderPipeline(
        in GpuCommandPoolState state,
        in GpuRenderPipelineState pipeline,
        bool usesDepth)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.BindRenderPipeline(state, pipeline, usesDepth);
            return;
        }

        GpuBackendNative.BindRenderPipeline(state, pipeline, usesDepth);
    }

    public static void Draw(
        in GpuCommandPoolState state,
        ulong arguments,
        int vertexCount,
        int instanceCount)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.Draw(state, arguments, vertexCount, instanceCount);
            return;
        }

        GpuBackendNative.Draw(state, arguments, vertexCount, instanceCount);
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
            GpuBackendNone.DrawIndexed(state, arguments, indices, indexCount, indexFormat, instanceCount);
            return;
        }

        GpuBackendNative.DrawIndexed(state, arguments, indices, indexCount, indexFormat, instanceCount);
    }

    public static void EndRenderPass(ref GpuCommandPoolState state)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.EndRenderPass(ref state);
            return;
        }

        GpuBackendNative.EndRenderPass(ref state);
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
            GpuBackendNone.Compute(state, pipeline, arguments, width, height);
            return;
        }

        GpuBackendNative.Compute(state, pipeline, arguments, width, height);
    }

    public static void CopyToTexture(
        in GpuCommandPoolState state,
        in GpuHeapState heap,
        long offset,
        in GpuTextureState texture)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.CopyToTexture(state, heap, offset, texture);
            return;
        }

        GpuBackendNative.CopyToTexture(state, heap, offset, texture);
    }

    public static void GenerateMipmaps(in GpuCommandPoolState state, GpuTexture texture)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.GenerateMipmaps(state, texture);
            return;
        }

        GpuBackendNative.GenerateMipmaps(state, texture);
    }

    public static bool Acquire(
        int width,
        int height,
        out GpuTextureState state)
    {
        if (_isWithoutGpu)
        {
            return GpuBackendNone.Acquire(
                width,
                height,
                out state);
        }

        return GpuBackendNative.Acquire(
            width,
            height,
            out state);
    }

    public static void ReleaseFrame(in GpuTextureState state)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.ReleaseFrame(state);
            return;
        }

        GpuBackendNative.ReleaseFrame(state);
    }

    public static void Submit(
        in GpuCommandPoolState commands,
        ref GpuTimelineState completion,
        ulong completionValue)
    {
        if (_isWithoutGpu)
        {
            GpuBackendNone.Submit(commands, ref completion, completionValue);
            return;
        }

        GpuBackendNative.Submit(commands, ref completion, completionValue);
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
            GpuBackendNone.SubmitAndPresent(commands, frame, ref completion, completionValue, minimumFrameTime);
            return;
        }

        GpuBackendNative.SubmitAndPresent(commands, frame, ref completion, completionValue, minimumFrameTime);
    }

    public static long ReadMemoryBudget(ref GpuMemoryState state)
    {
        return _isWithoutGpu ? GpuBackendNone.ReadMemoryBudget(ref state) : GpuBackendNative.ReadMemoryBudget(ref state);
    }

    public static long GetUsedMemory(in GpuMemoryState state)
    {
        return _isWithoutGpu ? GpuBackendNone.GetUsedMemory(state) : GpuBackendNative.GetUsedMemory(state);
    }
}
