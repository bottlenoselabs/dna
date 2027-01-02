// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuCommands
{
    private readonly Handle<GpuCommandPoolState> _handle;

    internal GpuCommands(Handle<GpuCommandPoolState> handle)
    {
        _handle = handle;
    }

    public MemoryAllocatorLinearGpu MemoryGpu => new(_handle);

    internal ref GpuCommandPoolState State
    {
        get
        {
            if (!Gpu.CommandPools.IsAlive || !Gpu.CommandPools.Contains(_handle))
            {
                Checks.Fail("GpuCommands were used after their GpuCommandPool was destroyed, or before they were begun."u8);
                return ref Unsafe.NullRef<GpuCommandPoolState>();
            }

            return ref Gpu.CommandPools.Get(_handle);
        }
    }

    public void BeginRenderPass(in GpuRenderPass renderPass)
    {
        ref var state = ref State;
        state.ColorFormat = renderPass.ColorTarget.IsNone ? GpuPixelFormat.None : renderPass.ColorTarget.Format;
        state.IsMultisampled = state.HasColor && renderPass.ColorTarget.IsMultisampled;
        state.HasResolveTarget = CheckResolveTarget(renderPass, state.IsMultisampled);
        state.HasDepth = !renderPass.DepthTarget.IsNone && CheckDepthSamples(renderPass.DepthTarget, state.IsMultisampled);
        state.IsDepthKept = renderPass.IsDepthKept && !state.IsMultisampled;
        state.ClearDepth = renderPass.ClearDepth;
        state.IsSkippingDraws = false;
        if (state.HasDepth)
        {
            CheckDepthTarget(renderPass);
        }

        GpuBackend.BeginRenderPass(ref state, renderPass);
        state.IsInRenderPass = true;
    }

    public void SetViewport(in GpuViewport viewport)
    {
        ref var state = ref State;
        if (!state.IsInRenderPass)
        {
            Checks.Fail("SetViewport only works in a render pass: call it after BeginRenderPass."u8);
            return;
        }

        var size = viewport.Size;
        if (!(size.X > 0 && size.Y > 0))
        {
            Checks.Fail("A viewport's size has to be above zero, and it's {0} by {1} pixels."u8, size.X, size.Y);
            return;
        }

        GpuBackend.SetViewport(state, viewport);
    }

    public void BindPipeline(GpuRenderPipeline pipeline)
    {
        ref var state = ref State;
        ref var pipelineState = ref pipeline.State;
        var usesDepth = pipelineState.UsesDepth;
        state.IsSkippingDraws = !CheckColor(pipelineState.ColorFormat, state.ColorFormat) || !CheckSamples(pipelineState.IsMultisampled, state.IsMultisampled);
        if (state.IsSkippingDraws)
        {
            return;
        }

        if (usesDepth && !state.HasDepth)
        {
            Checks.Fail("A pipeline that uses depth was bound in a render pass without a DepthTarget, so nothing hides what's behind it."u8);
            usesDepth = false;
        }

        if (usesDepth)
        {
            CheckClearDepth(pipelineState.DepthCompare, state.ClearDepth);
        }

        GpuBackend.BindRenderPipeline(state, pipelineState, usesDepth);
    }

    public void Draw(
        ulong arguments,
        int vertexCount,
        int instanceCount = 1)
    {
        if (!CheckInstanceCount(instanceCount) || instanceCount == 0 || State.IsSkippingDraws)
        {
            return;
        }

        GpuBackend.Draw(State, arguments, vertexCount, instanceCount);
    }

    public void DrawIndexed(
        ulong arguments,
        ulong indices,
        int indexCount,
        GpuIndexFormat indexFormat,
        int instanceCount = 1)
    {
        if (!CheckInstanceCount(instanceCount) || instanceCount == 0 || State.IsSkippingDraws)
        {
            return;
        }

        var indexSize = indexFormat == GpuIndexFormat.UInt32 ? sizeof(uint) : sizeof(ushort);
        if (indices % (ulong)indexSize != 0)
        {
            Checks.Fail("Indexes of {0} bytes have to start at a multiple of {0} bytes."u8, indexSize);
            return;
        }

        GpuBackend.DrawIndexed(
            State,
            arguments,
            indices,
            indexCount,
            indexFormat,
            instanceCount);
    }

    public void EndRenderPass()
    {
        ref var state = ref State;
        GpuBackend.EndRenderPass(ref state);
        state.IsInRenderPass = false;
    }

    public void Compute(
        GpuComputePipeline pipeline,
        ulong arguments,
        int count)
    {
        Compute(pipeline, arguments, count, 1);
    }

    public void Compute(
        GpuComputePipeline pipeline,
        ulong arguments,
        int width,
        int height)
    {
        if (width < 0 || height < 0)
        {
            Checks.Fail("A compute shader can't run {0} by {1} times."u8, width, height);
            return;
        }

        if (width == 0 || height == 0 || !IsOutsideRenderPass())
        {
            return;
        }

        GpuBackend.Compute(State, pipeline.State, arguments, width, height);
    }

    public void CopyToTexture(
        GpuHeap heap,
        long offset,
        GpuTexture texture)
    {
        if (texture.Format == GpuPixelFormat.Rgba16Float)
        {
            Checks.Fail("CopyToTexture doesn't work with GpuPixelFormat.Rgba16Float: only draw to its textures."u8);
            return;
        }

        if (texture.IsMultisampled)
        {
            Checks.Fail("CopyToTexture doesn't work with a multisampled texture: only draw to one."u8);
            return;
        }

        var length = (long)texture.Width * GpuTexture.BytesPerPixel * texture.Height;
        if (offset < 0 || offset > heap.Size - length || offset % GpuTexture.BytesPerPixel != 0)
        {
            Checks.Fail("A texture's {0} bytes can't be copied from {1} in a heap of {2}: they don't fit, or they don't start at a whole pixel."u8, length, offset, heap.Size);
            return;
        }

        if (IsOutsideRenderPass())
        {
            GpuBackend.CopyToTexture(State, heap.State, offset, texture.State);
        }
    }

    public void GenerateMipmaps(GpuTexture texture)
    {
        if (texture.MipmapCount < 2)
        {
            Checks.Fail("Mipmaps can't be generated for a texture that has none: create it with HasMipmaps."u8);
            return;
        }

        if (IsOutsideRenderPass())
        {
            GpuBackend.GenerateMipmaps(State, texture);
        }
    }

    public void End()
    {
        GpuBackend.EndCommands(State);
    }

    internal void Abandon()
    {
        if (State.IsInRenderPass)
        {
            EndRenderPass();
        }

        End();
    }

    private static void CheckClearDepth(GpuCompare compare, float clearDepth)
    {
        if (!Checks.IsEnabled)
        {
            return;
        }

        if (compare is GpuCompare.Less or GpuCompare.LessOrEqual && clearDepth <= 0)
        {
            Checks.Fail("Nothing has less depth than a ClearDepth of 0, so nothing is drawn: set ClearDepth to 1, or use GpuCompare.Greater with a near depth of 1."u8);
        }
        else if (compare is GpuCompare.Greater or GpuCompare.GreaterOrEqual && clearDepth >= 1)
        {
            Checks.Fail("Nothing has more depth than a ClearDepth of 1, so nothing is drawn: set ClearDepth to 0, or use GpuCompare.Less with a near depth of 0."u8);
        }
    }

    private static void CheckDepthTarget(in GpuRenderPass renderPass)
    {
        if (!Checks.IsEnabled)
        {
            return;
        }

        var color = renderPass.ColorTarget;
        var depth = renderPass.DepthTarget;
        if (depth.Format != GpuPixelFormat.Depth32Float)
        {
            Checks.Fail("A DepthTarget has to be a depth texture, from CreateRenderTexture with GpuPixelFormat.Depth32Float."u8);
        }
        else if (color.IsNone)
        {
            if (!renderPass.IsDepthKept)
            {
                Checks.Fail("A render pass without a ColorTarget only draws depth, so set IsDepthKept, or the depth is gone when it ends."u8);
            }
        }
        else if (depth.Width != color.Width || depth.Height != color.Height)
        {
            Checks.Fail("A DepthTarget has to be as large as the ColorTarget: it's {0} by {1}, not {2} by {3}."u8, depth.Width, depth.Height, color.Width, color.Height);
        }
        else if (depth.IsMultisampled && renderPass.IsDepthKept)
        {
            Checks.Fail("A multisampled DepthTarget can't be kept: leave out IsDepthKept."u8);
        }
    }

    private static bool CheckDepthSamples(GpuTexture depth, bool isMultisampled)
    {
        if (depth.IsMultisampled == isMultisampled)
        {
            return true;
        }

        Checks.Fail(isMultisampled
            ? "A multisampled ColorTarget needs a multisampled DepthTarget, so this render pass has no depth."u8
            : "A multisampled DepthTarget needs a multisampled ColorTarget, so this render pass has no depth."u8);
        return false;
    }

    private static bool CheckResolveTarget(in GpuRenderPass renderPass, bool isMultisampled)
    {
        var color = renderPass.ColorTarget;
        var resolve = renderPass.ResolveTarget;
        if (!isMultisampled)
        {
            if (!resolve.IsNone)
            {
                Checks.Fail("A ResolveTarget is only for a multisampled ColorTarget, so nothing is drawn to it."u8);
            }

            return false;
        }

        if (resolve.IsNone)
        {
            Checks.Fail("A multisampled ColorTarget needs a ResolveTarget, or what's drawn is gone when the render pass ends."u8);
            return false;
        }

        if (resolve.IsMultisampled || resolve.Format != color.Format)
        {
            Checks.Fail("A ResolveTarget has to have the ColorTarget's format and can't be multisampled, so nothing is drawn to it."u8);
            return false;
        }

        if (resolve.Width != color.Width || resolve.Height != color.Height)
        {
            Checks.Fail("A ResolveTarget has to be as large as the ColorTarget, so nothing is drawn to it: it's {0} by {1}, not {2} by {3}."u8, resolve.Width, resolve.Height, color.Width, color.Height);
            return false;
        }

        return true;
    }

    private bool IsOutsideRenderPass()
    {
        if (!State.IsInRenderPass)
        {
            return true;
        }

        Checks.Fail("Compute, CopyToTexture and GenerateMipmaps don't work in a render pass: call them before BeginRenderPass, or after EndRenderPass."u8);
        return false;
    }

    private static bool CheckColor(GpuPixelFormat pipelineFormat, GpuPixelFormat renderPassFormat)
    {
        if (pipelineFormat == renderPassFormat)
        {
            return true;
        }

        Checks.Fail(renderPassFormat == GpuPixelFormat.None
            ? "A pipeline with a ColorFormat was bound in a render pass without a ColorTarget, so its draws are skipped."u8
            : pipelineFormat == GpuPixelFormat.None
                ? "A pipeline without a ColorFormat was bound in a render pass with a ColorTarget, so its draws are skipped."u8
                : "A pipeline was bound in a render pass whose ColorTarget has another format than its ColorFormat, so its draws are skipped."u8);
        return false;
    }

    private static bool CheckSamples(bool isPipelineMultisampled, bool isRenderPassMultisampled)
    {
        if (isPipelineMultisampled == isRenderPassMultisampled)
        {
            return true;
        }

        Checks.Fail(isRenderPassMultisampled
            ? "A pipeline without IsMultisampled was bound in a render pass with a multisampled ColorTarget, so its draws are skipped."u8
            : "A pipeline with IsMultisampled was bound in a render pass without a multisampled ColorTarget, so its draws are skipped."u8);
        return false;
    }

    private static bool CheckInstanceCount(int instanceCount)
    {
        if (instanceCount < 0)
        {
            Checks.Fail("A draw's instance count, {0}, can't be less than 0."u8, instanceCount);
            return false;
        }

        return true;
    }
}
