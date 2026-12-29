// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuBackendMacOS
{
    public const GpuApi Api = GpuApi.Metal;

    private static bool _isVulkan;

    public static bool Has(GpuApi api)
    {
        return api is GpuApi.Metal or GpuApi.Vulkan;
    }

    public static Result Initialize(in GpuOptions options)
    {
        _isVulkan = options.Api == GpuApi.Vulkan;
        return _isVulkan ? GpuBackendVulkan.Initialize(options) : GpuBackendMetal.Initialize(options);
    }

    public static void Shutdown()
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.Shutdown();
            _isVulkan = false;
            return;
        }

        GpuBackendMetal.Shutdown();
    }

    public static void WaitIdle()
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.WaitIdle();
            return;
        }

        GpuBackendMetal.WaitIdle();
    }

    public static Result CreateHeap(ref GpuHeapState state)
    {
        return _isVulkan ? GpuBackendVulkan.CreateHeap(ref state) : GpuBackendMetal.CreateHeap(ref state);
    }

    public static void DestroyHeap(in GpuHeapState state)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.DestroyHeap(state);
            return;
        }

        GpuBackendMetal.DestroyHeap(state);
    }

    public static Result CreateTexture(
        in GpuTextureOptions options,
        bool isRenderTarget,
        ref GpuTextureState state)
    {
        return _isVulkan
            ? GpuBackendVulkan.CreateTexture(options, isRenderTarget, ref state)
            : GpuBackendMetal.CreateTexture(options, isRenderTarget, ref state);
    }

    public static void DestroyTexture(in GpuTextureState state)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.DestroyTexture(state);
            return;
        }

        GpuBackendMetal.DestroyTexture(state);
    }

    public static Result CreateSampler(in GpuSamplerOptions options, out GpuSamplerState state)
    {
        return _isVulkan ? GpuBackendVulkan.CreateSampler(options, out state) : GpuBackendMetal.CreateSampler(options, out state);
    }

    public static void DestroySampler(in GpuSamplerState state)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.DestroySampler(state);
            return;
        }

        GpuBackendMetal.DestroySampler(state);
    }

    public static Result PrepareMipmaps(GpuFormat format)
    {
        return _isVulkan ? GpuBackendVulkan.PrepareMipmaps(format) : GpuBackendMetal.PrepareMipmaps(format);
    }

    public static void ReadPixels(in GpuTextureState state, Span<byte> destination)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.ReadPixels(state, destination);
            return;
        }

        GpuBackendMetal.ReadPixels(state, destination);
    }

    public static Result CreateRenderPipeline(scoped in GpuRenderPipelineOptions options, ref GpuRenderPipelineState state)
    {
        return _isVulkan
            ? GpuBackendVulkan.CreateRenderPipeline(options, ref state)
            : GpuBackendMetal.CreateRenderPipeline(options, ref state);
    }

    public static void DestroyRenderPipeline(in GpuRenderPipelineState state)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.DestroyRenderPipeline(state);
            return;
        }

        GpuBackendMetal.DestroyRenderPipeline(state);
    }

    public static Result CreateComputePipeline(
        scoped in GpuComputePipelineOptions options,
        int groupHeight,
        out GpuComputePipelineState state)
    {
        return _isVulkan
            ? GpuBackendVulkan.CreateComputePipeline(options, groupHeight, out state)
            : GpuBackendMetal.CreateComputePipeline(options, groupHeight, out state);
    }

    public static void DestroyComputePipeline(in GpuComputePipelineState state)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.DestroyComputePipeline(state);
            return;
        }

        GpuBackendMetal.DestroyComputePipeline(state);
    }

    public static Result CreateTimeline(out GpuTimelineState state)
    {
        return _isVulkan ? GpuBackendVulkan.CreateTimeline(out state) : GpuBackendMetal.CreateTimeline(out state);
    }

    public static void DestroyTimeline(in GpuTimelineState state)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.DestroyTimeline(state);
            return;
        }

        GpuBackendMetal.DestroyTimeline(state);
    }

    public static ulong GetCompletedValue(ref GpuTimelineState state)
    {
        return _isVulkan ? GpuBackendVulkan.GetCompletedValue(ref state) : GpuBackendMetal.GetCompletedValue(ref state);
    }

    public static void WaitForTimeline(in GpuTimelineState state, ulong value)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.WaitForTimeline(state, value);
            return;
        }

        GpuBackendMetal.WaitForTimeline(state, value);
    }

    public static Result CreateCommandPool(out GpuCommandPoolState state)
    {
        return _isVulkan ? GpuBackendVulkan.CreateCommandPool(out state) : GpuBackendMetal.CreateCommandPool(out state);
    }

    public static void DestroyCommandPool(in GpuCommandPoolState state)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.DestroyCommandPool(state);
            return;
        }

        GpuBackendMetal.DestroyCommandPool(state);
    }

    public static void ResetCommandPool(in GpuCommandPoolState state)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.ResetCommandPool(state);
            return;
        }

        GpuBackendMetal.ResetCommandPool(state);
    }

    public static void BeginCommands(in GpuCommandPoolState state)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.BeginCommands(state);
            return;
        }

        GpuBackendMetal.BeginCommands(state);
    }

    public static void EndCommands(in GpuCommandPoolState state)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.EndCommands(state);
            return;
        }

        GpuBackendMetal.EndCommands(state);
    }

    public static void BeginRenderPass(ref GpuCommandPoolState state, in GpuRenderPass renderPass)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.BeginRenderPass(ref state, renderPass);
            return;
        }

        GpuBackendMetal.BeginRenderPass(ref state, renderPass);
    }

    public static void SetViewport(in GpuCommandPoolState state, in GpuViewport viewport)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.SetViewport(state, viewport);
            return;
        }

        GpuBackendMetal.SetViewport(state, viewport);
    }

    public static void BindRenderPipeline(
        in GpuCommandPoolState state,
        in GpuRenderPipelineState pipeline,
        bool usesDepth)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.BindRenderPipeline(state, pipeline, usesDepth);
            return;
        }

        GpuBackendMetal.BindRenderPipeline(state, pipeline, usesDepth);
    }

    public static void Draw(
        in GpuCommandPoolState state,
        ulong arguments,
        int vertexCount,
        int instanceCount)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.Draw(state, arguments, vertexCount, instanceCount);
            return;
        }

        GpuBackendMetal.Draw(state, arguments, vertexCount, instanceCount);
    }

    public static void DrawIndexed(
        in GpuCommandPoolState state,
        ulong arguments,
        ulong indices,
        int indexCount,
        GpuIndexFormat indexFormat,
        int instanceCount)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.DrawIndexed(state, arguments, indices, indexCount, indexFormat, instanceCount);
            return;
        }

        GpuBackendMetal.DrawIndexed(state, arguments, indices, indexCount, indexFormat, instanceCount);
    }

    public static void EndRenderPass(ref GpuCommandPoolState state)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.EndRenderPass(ref state);
            return;
        }

        GpuBackendMetal.EndRenderPass(ref state);
    }

    public static void Compute(
        in GpuCommandPoolState state,
        in GpuComputePipelineState pipeline,
        ulong arguments,
        int width,
        int height)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.Compute(state, pipeline, arguments, width, height);
            return;
        }

        GpuBackendMetal.Compute(state, pipeline, arguments, width, height);
    }

    public static void CopyToTexture(
        in GpuCommandPoolState state,
        in GpuHeapState heap,
        long offset,
        in GpuTextureState texture)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.CopyToTexture(state, heap, offset, texture);
            return;
        }

        GpuBackendMetal.CopyToTexture(state, heap, offset, texture);
    }

    public static void GenerateMipmaps(in GpuCommandPoolState state, GpuTexture texture)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.GenerateMipmaps(state, texture);
            return;
        }

        GpuBackendMetal.GenerateMipmaps(state, texture);
    }

    public static bool Acquire(out GpuTextureState state)
    {
        return _isVulkan ? GpuBackendVulkan.Acquire(out state) : GpuBackendMetal.Acquire(out state);
    }

    public static void ReleaseFrame(in GpuTextureState state)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.ReleaseFrame(state);
            return;
        }

        GpuBackendMetal.ReleaseFrame(state);
    }

    public static void Submit(
        in GpuCommandPoolState commands,
        ref GpuTimelineState completion,
        ulong completionValue)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.Submit(commands, ref completion, completionValue);
            return;
        }

        GpuBackendMetal.Submit(commands, ref completion, completionValue);
    }

    public static void SubmitAndPresent(
        in GpuCommandPoolState commands,
        in GpuTextureState frame,
        ref GpuTimelineState completion,
        ulong completionValue,
        TimeSpan minimumFrameTime)
    {
        if (_isVulkan)
        {
            GpuBackendVulkan.SubmitAndPresent(commands, frame, ref completion, completionValue, minimumFrameTime);
            return;
        }

        GpuBackendMetal.SubmitAndPresent(commands, frame, ref completion, completionValue, minimumFrameTime);
    }

    public static long ReadMemoryBudget(ref GpuMemoryState state)
    {
        return _isVulkan ? GpuBackendVulkan.ReadMemoryBudget(ref state) : GpuBackendMetal.ReadMemoryBudget(ref state);
    }

    public static long GetUsedMemory(in GpuMemoryState state)
    {
        return _isVulkan ? GpuBackendVulkan.GetUsedMemory(state) : GpuBackendMetal.GetUsedMemory(state);
    }
}
