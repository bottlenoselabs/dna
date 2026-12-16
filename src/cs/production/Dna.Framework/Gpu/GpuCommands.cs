// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuCommands
{
    private const nint LoadActionClear = 2;
    private const nint StoreActionDontCare = 0;
    private const nint StoreActionStore = 1;
    private const nint VertexAndFragmentStages = 3;
    private const nint PrimitiveTriangle = 3;
    private const nint IndexTypeUInt16 = 0;
    private const nint IndexTypeUInt32 = 1;
    private const nint ArgumentsIndex = 0;
    private const nint VisibleToGpu = 1;

    private readonly Handle<GpuCommandPoolState> _handle;

    internal GpuCommands(Handle<GpuCommandPoolState> handle)
    {
        _handle = handle;
    }

    internal nint CommandBuffer => State.CommandBuffer;

    private ref GpuCommandPoolState State
    {
        get
        {
            if (!GpuDevice.CommandPools.IsAlive || !GpuDevice.CommandPools.Contains(_handle))
            {
                Checks.Fail("GpuCommands were used after their GpuCommandPool was destroyed, or before they were begun."u8);
                return ref Unsafe.NullRef<GpuCommandPoolState>();
            }

            return ref GpuDevice.CommandPools.Get(_handle);
        }
    }

    public void BeginRenderPass(in GpuRenderPass renderPass)
    {
        ref var state = ref State;
        var pool = ObjectiveC.PushAutoreleasePool();
        var descriptor = Objects.New("MTL4RenderPassDescriptor"u8);
        var colorAttachments = ObjectiveC.Send(descriptor, Selectors.ColorAttachments);
        var colorAttachment = ObjectiveC.Send(colorAttachments, Selectors.ObjectAtIndexedSubscript, 0);
        ObjectiveC.SendVoid(colorAttachment, Selectors.SetTexture, renderPass.ColorTarget.Texture);
        ObjectiveC.SendVoid(colorAttachment, Selectors.SetLoadAction, LoadActionClear);
        ObjectiveC.SendVoid(colorAttachment, Selectors.SetStoreAction, StoreActionStore);
        var clearColor = renderPass.ClearColor;
        var metalClearColor = new MTLClearColor
        {
            Red = clearColor.X,
            Green = clearColor.Y,
            Blue = clearColor.Z,
            Alpha = clearColor.W
        };
        MetalMessages.SendVoid(colorAttachment, Selectors.SetClearColor, metalClearColor);
        state.HasDepth = !renderPass.DepthTarget.IsNone;
        state.ClearDepth = renderPass.ClearDepth;
        if (state.HasDepth)
        {
            CheckDepthTarget(renderPass);
            var depthAttachment = ObjectiveC.Send(descriptor, Selectors.DepthAttachment);
            ObjectiveC.SendVoid(depthAttachment, Selectors.SetTexture, renderPass.DepthTarget.Texture);
            ObjectiveC.SendVoid(depthAttachment, Selectors.SetLoadAction, LoadActionClear);
            ObjectiveC.SendVoid(depthAttachment, Selectors.SetStoreAction, StoreActionDontCare);
            MetalMessages.SendVoid(depthAttachment, Selectors.SetClearDepth, (double)renderPass.ClearDepth);
        }

        state.Encoder = Objects.Retain(ObjectiveC.Send(state.CommandBuffer, Selectors.RenderCommandEncoderWithDescriptor, descriptor));
        Objects.Release(descriptor);
        ObjectiveC.PopAutoreleasePool(pool);
        state.IsDrawingToTexture = !renderPass.ColorTarget.IsDrawable;
        if (state.HasDepth)
        {
            ObjectiveC.SendVoid(state.Encoder, Selectors.BarrierAfterQueueStages, MetalStages.Fragment, MetalStages.Fragment, VisibleToGpu);
        }

        ObjectiveC.SendVoid(state.Encoder, Selectors.SetArgumentTableAtStages, state.ArgumentTable, VertexAndFragmentStages);
    }

    public void BindPipeline(GpuRenderPipeline pipeline)
    {
        ref var state = ref State;
        var depthState = pipeline.DepthState;
        if (depthState != 0 && !state.HasDepth)
        {
            Checks.Fail("A pipeline that uses depth was bound in a render pass without a DepthTarget, so nothing hides what's behind it."u8);
            depthState = 0;
        }

        if (depthState != 0)
        {
            CheckClearDepth(pipeline.DepthCompare, state.ClearDepth);
        }

        ObjectiveC.SendVoid(state.Encoder, Selectors.SetRenderPipelineState, pipeline.Pipeline);
        ObjectiveC.SendVoid(state.Encoder, Selectors.SetDepthStencilState, depthState);
    }

    public void Draw(ulong arguments, int vertexCount)
    {
        ref var state = ref State;
        ObjectiveC.SendVoid(state.ArgumentTable, Selectors.SetAddressAtIndex, (nint)arguments, ArgumentsIndex);
        ObjectiveC.SendVoid(state.Encoder, Selectors.DrawPrimitivesVertexStartVertexCount, PrimitiveTriangle, 0, vertexCount);
    }

    public void DrawIndexed(
        ulong arguments,
        ulong indices,
        int indexCount,
        GpuIndexFormat indexFormat)
    {
        var isWide = indexFormat == GpuIndexFormat.UInt32;
        var indexSize = isWide ? sizeof(uint) : sizeof(ushort);
        if (indices % (ulong)indexSize != 0)
        {
            Checks.Fail("Indexes of {0} bytes have to start at a multiple of {0} bytes."u8, indexSize);
            return;
        }

        ref var state = ref State;
        ObjectiveC.SendVoid(state.ArgumentTable, Selectors.SetAddressAtIndex, (nint)arguments, ArgumentsIndex);
        MetalMessages.SendVoid(
            state.Encoder,
            Selectors.DrawIndexedPrimitives,
            PrimitiveTriangle,
            indexCount,
            isWide ? IndexTypeUInt32 : IndexTypeUInt16,
            (nint)indices,
            (nint)indexCount * indexSize);
    }

    public void EndRenderPass()
    {
        ref var state = ref State;
        if (state.IsDrawingToTexture)
        {
            ObjectiveC.SendVoid(state.Encoder, Selectors.BarrierAfterStages, MetalStages.Fragment, MetalStages.AfterDrawing, VisibleToGpu);
        }

        ObjectiveC.SendVoid(state.Encoder, Selectors.EndEncoding);
        Objects.Release(state.Encoder);
        state.Encoder = 0;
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

        ref var state = ref State;
        var groupSize = pipeline.GroupSize;
        var groupCount = new MTLSize
        {
            Width = ((nuint)width + groupSize.Width - 1) / groupSize.Width,
            Height = ((nuint)height + groupSize.Height - 1) / groupSize.Height,
            Depth = 1
        };
        var encoder = BeginComputing(MetalStages.Dispatch);
        ObjectiveC.SendVoid(encoder, Selectors.SetComputePipelineState, pipeline.Pipeline);
        ObjectiveC.SendVoid(encoder, Selectors.SetArgumentTable, state.ArgumentTable);
        ObjectiveC.SendVoid(state.ArgumentTable, Selectors.SetAddressAtIndex, (nint)arguments, ArgumentsIndex);
        MetalMessages.SendVoid(encoder, Selectors.DispatchThreadgroups, groupCount, groupSize);
        EndComputing(encoder, MetalStages.Dispatch);
    }

    public void CopyToTexture(
        GpuHeap heap,
        long offset,
        GpuTexture texture)
    {
        var width = texture.Width;
        var height = texture.Height;
        var bytesPerRow = (long)width * GpuTexture.BytesPerPixel;
        var length = bytesPerRow * height;
        if (offset < 0 || offset > heap.Size - length || offset % GpuTexture.BytesPerPixel != 0)
        {
            Checks.Fail("A texture's {0} bytes can't be copied from {1} in a heap of {2}: they don't fit, or they don't start at a whole pixel."u8, length, offset, heap.Size);
            return;
        }

        if (!IsOutsideRenderPass())
        {
            return;
        }

        var size = new MTLSize
        {
            Width = (nuint)width,
            Height = (nuint)height,
            Depth = 1
        };
        var encoder = BeginComputing(MetalStages.Blit);
        MetalMessages.SendVoid(
            encoder,
            Selectors.CopyFromBufferToTexture,
            heap.Buffer,
            (nint)offset,
            (nint)bytesPerRow,
            (nint)length,
            size,
            texture.Texture,
            0,
            0,
            default);
        EndComputing(encoder, MetalStages.Blit);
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
            Mipmaps.Generate(State, texture);
        }
    }

    public void End()
    {
        ObjectiveC.SendVoid(State.CommandBuffer, Selectors.EndCommandBuffer);
    }

    internal void Abandon()
    {
        if (State.Encoder != 0)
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
        if (depth.Format != GpuFormat.Depth32Float)
        {
            Checks.Fail("A DepthTarget has to be a depth texture, from CreateRenderTexture with GpuFormat.Depth32Float."u8);
        }
        else if (depth.Width != color.Width || depth.Height != color.Height)
        {
            Checks.Fail("A DepthTarget has to be as large as the ColorTarget: it's {0} by {1}, not {2} by {3}."u8, depth.Width, depth.Height, color.Width, color.Height);
        }
    }

    private static void EndComputing(nint encoder, nint stage)
    {
        ObjectiveC.SendVoid(encoder, Selectors.BarrierAfterStages, stage, MetalStages.ShadersAndCopies, VisibleToGpu);
        ObjectiveC.SendVoid(encoder, Selectors.EndEncoding);
        Objects.Release(encoder);
    }

    private bool IsOutsideRenderPass()
    {
        if (State.Encoder == 0)
        {
            return true;
        }

        Checks.Fail("Compute, CopyToTexture and GenerateMipmaps don't work in a render pass: call them before BeginRenderPass, or after EndRenderPass."u8);
        return false;
    }

    private nint BeginComputing(nint stage)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var encoder = Objects.Retain(ObjectiveC.Send(State.CommandBuffer, Selectors.ComputeCommandEncoder));
        ObjectiveC.PopAutoreleasePool(pool);
        ObjectiveC.SendVoid(encoder, Selectors.BarrierAfterQueueStages, MetalStages.ShadersAndCopies, stage, VisibleToGpu);
        return encoder;
    }
}
