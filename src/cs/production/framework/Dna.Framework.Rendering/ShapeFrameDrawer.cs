// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ShapeFrameDrawer
{
    internal ArrayFrozen<ShapeDraw> Draws { get; init; }

    public void Draw(GpuCommands commands)
    {
        if (!Draws.IsAlive)
        {
            return;
        }

        foreach (ref readonly var draw in Draws.AsSpan())
        {
            draw.Draw(commands);
        }
    }
}
