// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ShapeLayerDraw
{
    public GpuTexture Target { get; init; }

    public int PassIndex { get; init; }

    public GpuViewport Viewport { get; init; }

    public ArrayFrozen<ShapeDraw> Draws { get; init; }

    public bool IsDrawn { get; set; }

    public readonly void Draw(GpuCommands commands)
    {
        commands.SetViewport(Viewport);
        foreach (ref readonly var draw in Draws.AsSpan())
        {
            draw.Draw(commands);
        }
    }
}
