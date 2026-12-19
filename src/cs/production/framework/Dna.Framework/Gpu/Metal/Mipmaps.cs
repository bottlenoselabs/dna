// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class Mipmaps
{
    private const nint LoadActionDontCare = 0;
    private const nint StoreActionStore = 1;
    private const nint PrimitiveTriangle = 3;
    private const nint VisibleToGpu = 1;

    private static MipmapPipelines _pipelines;
    private static MemoryLock _lock;

    public static Result Prepare(GpuFormat format)
    {
        _lock.Enter();
        var isPrepared = _pipelines[(int)format].IsAlive;
        _lock.Exit();
        if (isPrepared)
        {
            return Result.Success;
        }

        var shader = GpuShader.FromBytes(MipmapShader.Source);
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = format
        };
        var created = GpuDevice.CreateRenderPipeline(pipelineOptions);
        shader.Destroy();
        if (created.IsError)
        {
            return created.Error;
        }

        var unused = created.Value;
        _lock.Enter();
        if (!_pipelines[(int)format].IsAlive)
        {
            _pipelines[(int)format] = unused;
            unused = default;
        }

        _lock.Exit();
        unused.Destroy();
        return Result.Success;
    }

    public static void Reset()
    {
        _lock.Enter();
        _pipelines = default;
        _lock.Exit();
    }

    public static void Generate(in GpuCommandPoolState state, GpuTexture texture)
    {
        _lock.Enter();
        var pipeline = _pipelines[(int)texture.Format];
        _lock.Exit();
        ObjectiveC.SendVoid(state.ArgumentTable, Selectors.SetTextureAtIndex, (nint)texture.GpuId, 0);
        var pool = ObjectiveC.PushAutoreleasePool();
        var count = texture.MipmapCount;
        for (var level = 1; level < count; level++)
        {
            DrawLevel(state, pipeline, texture, level);
        }

        ObjectiveC.PopAutoreleasePool(pool);
    }

    private static void DrawLevel(
        in GpuCommandPoolState state,
        GpuRenderPipeline pipeline,
        GpuTexture texture,
        int level)
    {
        var descriptor = Objects.New("MTL4RenderPassDescriptor"u8);
        var colorAttachments = ObjectiveC.Send(descriptor, Selectors.ColorAttachments);
        var colorAttachment = ObjectiveC.Send(colorAttachments, Selectors.ObjectAtIndexedSubscript, 0);
        ObjectiveC.SendVoid(colorAttachment, Selectors.SetTexture, texture.State.Texture);
        ObjectiveC.SendVoid(colorAttachment, Selectors.SetLevel, level);
        ObjectiveC.SendVoid(colorAttachment, Selectors.SetLoadAction, LoadActionDontCare);
        ObjectiveC.SendVoid(colorAttachment, Selectors.SetStoreAction, StoreActionStore);
        var encoder = ObjectiveC.Send(state.CommandBuffer, Selectors.RenderCommandEncoderWithDescriptor, descriptor);
        Objects.Release(descriptor);

        var sourceLevel = level - 1;
        ObjectiveC.SendVoid(encoder, Selectors.BarrierAfterQueueStages, MetalStages.ShadersAndCopies, MetalStages.Fragment, VisibleToGpu);
        ObjectiveC.SendVoid(encoder, Selectors.SetArgumentTableAtStages, state.ArgumentTable, MetalStages.Fragment);
        ObjectiveC.SendVoid(encoder, Selectors.SetRenderPipelineState, pipeline.State.Pipeline);
        MetalMessages.SendVoid(encoder, Selectors.DrawPrimitivesInstanced, PrimitiveTriangle, 0, 3, 1, sourceLevel);
        ObjectiveC.SendVoid(encoder, Selectors.BarrierAfterStages, MetalStages.Fragment, MetalStages.ShadersAndCopies, VisibleToGpu);
        ObjectiveC.SendVoid(encoder, Selectors.EndEncoding);
    }
}
