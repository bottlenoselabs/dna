// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ShapeFrameDrawer
{
    internal ArrayFrozen<ShapeDraw> Draws { get; init; }

    internal ArrayFrozen<ShapeLayerDraw> LayerDraws { get; init; }

    public void DrawLayers(GpuCommands commands)
    {
        if (!LayerDraws.IsAlive)
        {
            return;
        }

        var passIndex = 0;
        foreach (ref var draw in LayerDraws.AsSpan())
        {
            if (draw.PassIndex != passIndex)
            {
                if (passIndex != 0)
                {
                    commands.EndRenderPass();
                }

                commands.BeginRenderPass(new GpuRenderPass { ColorTarget = draw.Target });
                passIndex = draw.PassIndex;
            }

            draw.Draw(commands);
            draw.IsDrawn = true;
        }

        if (passIndex != 0)
        {
            commands.EndRenderPass();
        }
    }

    public void Draw(GpuCommands commands)
    {
        if (!Draws.IsAlive)
        {
            return;
        }

        if (LayerDraws.IsAlive && !LayerDraws[0].IsDrawn)
        {
            Checks.Fail("A ShapeFrameDrawer with layers was drawn without them: call DrawLayers before BeginRenderPass."u8);
        }

        foreach (ref readonly var draw in Draws.AsSpan())
        {
            draw.Draw(commands);
        }
    }
}
