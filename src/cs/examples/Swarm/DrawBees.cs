// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Swarm;

internal readonly struct DrawBees : IDrawJob
{
    private const float NearestDepth = 1;
    private const float KeysPerDepth = 4096;
    private const float BrightestVelocity = 2.5f;
    private const int CornerCount = 6;

    public ArrayFrozen<Bee> Bees { get; init; }

    public GpuRenderPipeline Pipeline { get; init; }

    public UiFrameDrawer TextDrawer { get; init; }

    public void Draw(in DrawFrame frame)
    {
        if (frame.TryGetRenderTarget(out var renderTarget))
        {
            Draw(frame.Commands, renderTarget);
        }
    }

    public void Draw(GpuCommands commands, GpuTexture renderTarget)
    {
        var bees = commands.MemoryGpu.CreateArray<DrawnBee>(Bees.Count);
        WriteFromBackToFront(bees.AsSpan());
        var swarm = new DrawnSwarm
        {
            Bees = bees.GetGpuSpan(),
            Scale = new Vector2((float)renderTarget.Height / renderTarget.Width, 1)
        };
        var renderPass = new GpuRenderPass
        {
            ColorTarget = renderTarget,
            ClearColor = Color.FromHex("#16181d"u8)
        };
        commands.BeginRenderPass(renderPass);
        commands.BindPipeline(Pipeline);
        commands.Draw(commands.MemoryGpu.CreateArguments(swarm).GpuAddress, CornerCount, bees.Count);
        TextDrawer.Draw(commands);
        commands.EndRenderPass();
    }

    private void WriteFromBackToFront(Span<DrawnBee> drawnBees)
    {
        var keys = Memory.LocalStack.CreateArrayFrozen<ulong>(Bees.Count);
        var order = Memory.LocalStack.CreateArrayFrozen<int>(Bees.Count);
        for (var i = 0; i < Bees.Count; i++)
        {
            var depth = Math.Max(Bees[i].Position.Z + SwarmGame.CameraDistance, NearestDepth);
            keys[i] = uint.MaxValue - (uint)(depth * KeysPerDepth);
            order[i] = i;
        }

        Sorting.SortByKey(keys.AsSpan(), order.AsSpan());
        for (var i = 0; i < drawnBees.Length; i++)
        {
            ref readonly var bee = ref Bees[order[i]];
            var position = bee.Position + new Vector3(0, 0, SwarmGame.CameraDistance);
            drawnBees[i] = new DrawnBee { PositionAndBrightness = new Vector4(position, GetBrightness(bee)) };
        }

        order.Destroy();
        keys.Destroy();
    }

    private static float GetBrightness(in Bee bee)
    {
        return Math.Min(bee.Velocity.Length() / BrightestVelocity, 1);
    }
}
