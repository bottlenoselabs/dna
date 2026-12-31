// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct ShapeFrameDrawer
{
    private const int VerticesPerShape = 6;

    public GpuRenderPipeline Pipeline { get; init; }

    public ulong Arguments { get; init; }

    public int ShapeCount { get; init; }

    public void Draw(GpuCommands commands)
    {
        if (ShapeCount == 0)
        {
            return;
        }

        commands.BindPipeline(Pipeline);
        commands.Draw(Arguments, VerticesPerShape, ShapeCount);
    }
}
