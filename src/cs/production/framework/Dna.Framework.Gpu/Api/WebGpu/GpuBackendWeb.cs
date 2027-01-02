// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendWeb
{
    public const GpuApi Api = GpuApi.WebGpu;

    public static bool HasTimes => false;

    private const int ArgumentsAlignment = 256;

    private static MemoryAllocator _allocator;
    private static bool _hasSurface;
    private static ulong _lastFrameId;

    public static Result Initialize(in GpuOptions options)
    {
        if (options.SwapchainFormat != GpuPixelFormat.Bgra8Srgb)
        {
            return new Error(ErrorCode.NotSupported, "With WebGPU, the swapchain's format can only be Bgra8Srgb."u8);
        }

        _allocator = Memory.CreateAllocator(Memory.GeneralBudget, "GPU heaps"u8);
        if (!_allocator.IsAlive)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the GPU's heaps."u8);
        }

        _hasSurface = !options.Surface.IsNone;
        if (WebGpu.InitializeGpu() == 0)
        {
            return new Error(ErrorCode.NotSupported, "This browser has no WebGPU, or no GPU for it."u8);
        }

        return Result.Success;
    }

    public static void Shutdown()
    {
        WebGpu.ShutdownGpu();
        _allocator.Destroy();
        _allocator = default;
        _hasSurface = false;
        _heapsSize = 0;
        _textureCount = 0;
        _samplerCount = 0;
    }

    public static void WaitIdle()
    {
        WebGpu.WaitForGpu();
    }

    public static Result PrepareMipmaps(GpuPixelFormat format)
    {
        return new Error(ErrorCode.NotSupported, "DNA has no mipmaps with WebGPU yet."u8);
    }

    public static void ReadPixels(in GpuTextureState state, Span<byte> destination)
    {
        destination.Clear();
    }

    public static Result CreateRenderPipeline(scoped in GpuRenderPipelineOptions options, ref GpuRenderPipelineState state)
    {
        if (options.ColorFormat is not (GpuPixelFormat.Bgra8Srgb or GpuPixelFormat.Rgba16Float))
        {
            return new Error(ErrorCode.NotSupported, "With WebGPU, a pipeline can only draw to Bgra8Srgb or Rgba16Float yet."u8);
        }

        state.Pipeline = CreateRenderPipeline(options, false);
        state.DepthPipeline = CreateRenderPipeline(options, true);
        if (state.Pipeline == 0 || state.DepthPipeline == 0)
        {
            DestroyRenderPipeline(state);
            return new Error(ErrorCode.NativeFunctionFailed, "WebGPU couldn't make a render pipeline: the browser's console says why."u8);
        }

        return Result.Success;
    }

    public static void DestroyRenderPipeline(in GpuRenderPipelineState state)
    {
        DestroyRenderPipeline(state.Pipeline);
        DestroyRenderPipeline(state.DepthPipeline);
    }

    public static Result CreateComputePipeline(
        scoped in GpuComputePipelineOptions options,
        int groupHeight,
        out GpuComputePipelineState state)
    {
        state = default;
        return new Error(ErrorCode.NotSupported, "DNA has no compute pipelines with WebGPU yet."u8);
    }

    public static void DestroyComputePipeline(in GpuComputePipelineState state)
    {
    }

    public static Result CreateTimeline(out GpuTimelineState state)
    {
        state = new GpuTimelineState { Timeline = WebGpu.CreateTimeline() };
        return Result.Success;
    }

    public static void DestroyTimeline(in GpuTimelineState state)
    {
        WebGpu.DestroyTimeline(state.Timeline);
    }

    public static ulong GetCompletedValue(ref GpuTimelineState state)
    {
        return WebGpu.GetCompletedValue(state.Timeline);
    }

    public static void WaitForTimeline(in GpuTimelineState state, ulong value)
    {
        if (WebGpu.GetCompletedValue(state.Timeline) < value)
        {
            WebGpu.WaitForGpu();
        }
    }

    public static Result CreateCommandPool(out GpuCommandPoolState state)
    {
        state = new GpuCommandPoolState { Commands = WebGpu.CreateCommands() };
        return Result.Success;
    }

    public static void DestroyCommandPool(in GpuCommandPoolState state)
    {
        WebGpu.DestroyCommands(state.Commands);
    }

    public static void ResetCommandPool(in GpuCommandPoolState state)
    {
    }

    public static void BeginCommands(ref GpuCommandPoolState state)
    {
        WebGpu.BeginCommands(state.Commands);
    }

    public static void EndCommands(in GpuCommandPoolState state)
    {
    }

    public static void BeginRenderPass(ref GpuCommandPoolState state, in GpuRenderPass renderPass)
    {
        var color = renderPass.GetClearValues();
        var image = state.HasResolveTarget ? renderPass.ResolveTarget : renderPass.ColorTarget;
        var isTexture = state.HasColor && !image.State.IsSwapchain;
        WebGpu.BeginRenderPass(
            state.Commands,
            isTexture ? (int)image.GpuId : 0,
            state.IsMultisampled ? renderPass.ColorTarget.State.Attachment : 0,
            color.X,
            color.Y,
            color.Z,
            color.W,
            state.HasDepth ? renderPass.DepthTarget.State.Attachment : 0,
            renderPass.ClearDepth,
            state.IsDepthKept ? 1 : 0);
    }

    public static void SetViewport(in GpuCommandPoolState state, in GpuViewport viewport)
    {
        WebGpu.SetViewport(
            state.Commands,
            viewport.Position.X,
            viewport.Position.Y,
            viewport.Size.X,
            viewport.Size.Y);
    }

    public static void BindRenderPipeline(
        in GpuCommandPoolState state,
        in GpuRenderPipelineState pipeline,
        bool usesDepth)
    {
        WebGpu.BindRenderPipeline(state.Commands, state.HasDepth ? pipeline.DepthPipeline : pipeline.Pipeline);
    }

    public static void Draw(
        in GpuCommandPoolState state,
        ulong arguments,
        int vertexCount,
        int instanceCount)
    {
        if (arguments % ArgumentsAlignment != 0)
        {
            Checks.Fail("With WebGPU, a shader's arguments have to start at a multiple of {0} bytes, and these are at {1}."u8, ArgumentsAlignment, arguments);
            return;
        }

        WebGpu.Draw(
            state.Commands,
            (uint)arguments,
            vertexCount,
            instanceCount);
    }

    public static void DrawIndexed(
        in GpuCommandPoolState state,
        ulong arguments,
        ulong indices,
        int indexCount,
        GpuIndexFormat indexFormat,
        int instanceCount)
    {
        Checks.Fail("DNA has no indexed draws with WebGPU yet, so nothing is drawn."u8);
    }

    public static void EndRenderPass(ref GpuCommandPoolState state)
    {
        WebGpu.EndRenderPass(state.Commands);
    }

    public static void Compute(
        in GpuCommandPoolState state,
        in GpuComputePipelineState pipeline,
        ulong arguments,
        int width,
        int height)
    {
    }

    public static void GenerateMipmaps(in GpuCommandPoolState state, GpuTexture texture)
    {
    }

    public static bool Acquire(
        int width,
        int height,
        out GpuTextureState state)
    {
        state = default;
        if (!_hasSurface || WebGpu.WaitForFrame() == 0)
        {
            return false;
        }

        state.Width = width;
        state.Height = height;
        state.MipmapCount = 1;
        state.Format = GpuPixelFormat.Bgra8Srgb;
        state.GpuId = ++_lastFrameId;
        state.IsSwapchain = true;
        return true;
    }

    public static void ReleaseFrame(in GpuTextureState state)
    {
    }

    public static bool TryFinishTime(ref GpuTimeSlot slot)
    {
        return false;
    }

    public static void Submit(
        in GpuCommandPoolState commands,
        ref GpuTimelineState completion,
        ulong completionValue)
    {
        UploadHeaps();
        WebGpu.Submit(commands.Commands, completion.Timeline, completionValue);
    }

    public static void SubmitAndPresent(
        in GpuCommandPoolState commands,
        in GpuTextureState frame,
        ref GpuTimelineState completion,
        ulong completionValue,
        TimeSpan minimumFrameTime)
    {
        Submit(commands, ref completion, completionValue);
    }

    public static long ReadMemoryBudget(ref GpuMemoryState state)
    {
        return 0;
    }

    public static long GetUsedMemory(in GpuMemoryState state)
    {
        return 0;
    }

    private static int CreateRenderPipeline(scoped in GpuRenderPipelineOptions options, bool hasDepthTarget)
    {
        var shader = options.Shader.Bytes;
        fixed (byte* shaderStart = shader)
        fixed (byte* vertexStart = options.VertexEntryPoint.AsUtf8())
        fixed (byte* fragmentStart = options.FragmentEntryPoint.AsUtf8())
        {
            unsafe
            {
                return WebGpu.CreateRenderPipeline(
                    shaderStart,
                    shader.Length,
                    vertexStart,
                    options.VertexEntryPoint.Length,
                    fragmentStart,
                    options.FragmentEntryPoint.Length,
                    (int)options.ColorFormat,
                    options.IsMultisampled ? 1 : 0,
                    (int)options.Blend,
                    (int)options.Cull,
                    hasDepthTarget ? 1 : 0,
                    (int)options.DepthCompare,
                    options.IsDepthWritten ? 1 : 0);
            }
        }
    }

    private static void DestroyRenderPipeline(int pipeline)
    {
        if (pipeline != 0)
        {
            WebGpu.DestroyRenderPipeline(pipeline);
        }
    }
}
