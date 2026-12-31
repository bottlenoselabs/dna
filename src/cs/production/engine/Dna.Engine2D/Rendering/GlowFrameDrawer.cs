// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public readonly struct GlowFrameDrawer
{
    private const int VertexCount = 3;

    public GpuRenderPass WorldPass { get; init; }

    internal GpuRenderPipeline SpritePipeline { get; init; }

    internal GpuRenderPipeline ShrinkPipeline { get; init; }

    internal GpuRenderPipeline BlurPipeline { get; init; }

    internal GpuRenderPipeline AddPipeline { get; init; }

    internal ulong SamplerId { get; init; }

    internal GpuTexture Glowing { get; init; }

    internal GpuTexture BlurredAcross { get; init; }

    internal GpuTexture Blurred { get; init; }

    public void Blur(GpuCommands commands, in WorldFrameDrawer world)
    {
        if (world.GlowingCount == 0 || !WorldPass.ColorTarget.IsAlive)
        {
            return;
        }

        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = Glowing });
        world.DrawGlowing(commands, SpritePipeline, WorldPass.DepthTarget.GpuId);
        commands.EndRenderPass();

        var blurredPixel = Vector2.One / new Vector2(Blurred.Width, Blurred.Height);
        BlurStep(
            commands,
            ShrinkPipeline,
            Glowing,
            Blurred,
            blurredPixel);
        BlurStep(
            commands,
            BlurPipeline,
            Blurred,
            BlurredAcross,
            new Vector2(blurredPixel.X, 0));
        BlurStep(
            commands,
            BlurPipeline,
            BlurredAcross,
            Blurred,
            new Vector2(0, blurredPixel.Y));
    }

    public void Draw(GpuCommands commands, in WorldFrameDrawer world)
    {
        if (!WorldPass.ColorTarget.IsAlive)
        {
            return;
        }

        var arguments = new GlowArguments
        {
            Image = WorldPass.ColorTarget.GpuId,
            BlurredImage = Blurred.GpuId,
            Sampler = SamplerId,
            Strength = world.GlowingCount > 0 ? GlowRenderer.MaximumStrength : 0
        };
        DrawImage(commands, AddPipeline, arguments);
    }

    private static void DrawImage(
        GpuCommands commands,
        GpuRenderPipeline pipeline,
        in GlowArguments values)
    {
        var arguments = commands.MemoryGpu.CreateArguments(values);
        if (arguments.IsAlive)
        {
            commands.BindPipeline(pipeline);
            commands.Draw(arguments.GpuAddress, VertexCount);
        }
    }

    private void BlurStep(
        GpuCommands commands,
        GpuRenderPipeline pipeline,
        GpuTexture source,
        GpuTexture target,
        Vector2 step)
    {
        var arguments = new GlowArguments
        {
            Image = source.GpuId,
            Sampler = SamplerId,
            Step = step
        };
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = target });
        DrawImage(commands, pipeline, arguments);
        commands.EndRenderPass();
    }
}
