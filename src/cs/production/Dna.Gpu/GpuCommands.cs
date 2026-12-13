// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Gpu.Apple;

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly unsafe struct GpuCommands : IEquatable<GpuCommands>
{
    private const nint LoadActionClear = 2;
    private const nint StoreActionStore = 1;
    private const nint VertexAndFragmentStages = 3;
    private const nint PrimitiveTriangle = 3;
    private const nint RootArgumentIndex = 0;

    private readonly CommandPoolState* _state;

    internal GpuCommands(CommandPoolState* state)
    {
        _state = state;
    }

    internal nint CommandBuffer => _state->CommandBuffer;

    public static bool operator ==(GpuCommands left, GpuCommands right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(GpuCommands left, GpuCommands right)
    {
        return !left.Equals(right);
    }

    public void BeginRenderPass(in GpuRenderPass renderPass)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var descriptor = Objects.New("MTL4RenderPassDescriptor"u8);
        var colorAttachments = ObjectiveC.Send(descriptor, Selectors.ColorAttachments);
        var colorAttachment = ObjectiveC.Send(colorAttachments, Selectors.ObjectAtIndexedSubscript, 0);
        ObjectiveC.SendVoid(colorAttachment, Selectors.SetTexture, renderPass.ColorTarget.Handle);
        ObjectiveC.SendVoid(colorAttachment, Selectors.SetLoadAction, LoadActionClear);
        ObjectiveC.SendVoid(colorAttachment, Selectors.SetStoreAction, StoreActionStore);
        var clearColor = renderPass.ClearColor;
        MetalMessages.SendVoid(colorAttachment, Selectors.SetClearColor, new MTLClearColor { Red = clearColor.X, Green = clearColor.Y, Blue = clearColor.Z, Alpha = clearColor.W });
        _state->Encoder = Objects.Retain(ObjectiveC.Send(_state->CommandBuffer, Selectors.RenderCommandEncoderWithDescriptor, descriptor));
        Objects.Release(descriptor);
        ObjectiveC.PopAutoreleasePool(pool);
        ObjectiveC.SendVoid(_state->Encoder, Selectors.SetArgumentTableAtStages, _state->ArgumentTable, VertexAndFragmentStages);
    }

    public void BindPipeline(GpuPipeline pipeline)
    {
        ObjectiveC.SendVoid(_state->Encoder, Selectors.SetRenderPipelineState, pipeline.Handle);
    }

    public void Draw(ulong rootArguments, int vertexCount)
    {
        ObjectiveC.SendVoid(_state->ArgumentTable, Selectors.SetAddressAtIndex, (nint)rootArguments, RootArgumentIndex);
        ObjectiveC.SendVoid(_state->Encoder, Selectors.DrawPrimitivesVertexStartVertexCount, PrimitiveTriangle, 0, vertexCount);
    }

    public void EndRenderPass()
    {
        ObjectiveC.SendVoid(_state->Encoder, Selectors.EndEncoding);
        Objects.Release(_state->Encoder);
        _state->Encoder = 0;
    }

    public void End()
    {
        ObjectiveC.SendVoid(_state->CommandBuffer, Selectors.EndCommandBuffer);
    }

    public bool Equals(GpuCommands other)
    {
        return _state == other._state;
    }

    public override bool Equals(object? obj)
    {
        return obj is GpuCommands other && Equals(other);
    }

    public override int GetHashCode()
    {
        return ((nint)_state).GetHashCode();
    }
}
